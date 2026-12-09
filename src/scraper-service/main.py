import os
import json
import pika
import gc
from contextlib import contextmanager
from collections import defaultdict
from dotenv import load_dotenv
from pathlib import Path
from time import perf_counter
from typing import Any, Generator

# Import database and message broker connections
from connections import get_mongo_connection, get_rabbitmq_connection, IS_DOCKER

# Import the three scraper pipelines
from wyscout_downloader import ensure_wyscout_data, EXPECTED_MATCH_FILES, EXPECTED_EVENT_FILES
from capology_scraper import scrape_all_top5_leagues
from transfermarkt_scraper import scrape_all_top5_transfermarkt

# Resolve paths: <repo_root>
REPO_ROOT = Path(__file__).resolve().parent.parent.parent
DATA_DIR = REPO_ROOT / "data"

# Explicitly load .env from repository root
load_dotenv(dotenv_path=REPO_ROOT / ".env")

# Transfermarkt API configuration
DEFAULT_TM_HOST = "transfermarkt-api" if IS_DOCKER else "localhost"
print(f"[INFO] Using Transfermarkt API host: {DEFAULT_TM_HOST}")
TM_API_URL = os.getenv("TM_API_URL", f"http://{DEFAULT_TM_HOST}:8000").rstrip("/")
print(f"[INFO] Transfermarkt API URL: {TM_API_URL}")

# =====================================================================
# Context Manager for Timing Pipeline Steps
# =====================================================================

@contextmanager
def timed_pipeline_step(step_name: str, step_timings: dict[str, float]) -> Generator[None, None, None]:
    """Measure and print the duration of a pipeline step."""
    started_at = perf_counter()
    try:
        yield
    finally:
        elapsed_seconds = perf_counter() - started_at
        step_timings[step_name] = elapsed_seconds
        print(f"[TIMING] {step_name}: {elapsed_seconds:.2f} seconds")

# =====================================================================
# Claim-Check Pattern Implementation
# =====================================================================

def save_and_publish_claim_check(
        raw_collection,
        channel,
        rabbitmq_queue: str,
        source: str,
        entity_type: str,
        raw_payload: dict,
        unique_key: str,
        metadata: dict | None = None,
) -> None:
    """
    Implements the Claim-Check pattern
    - Saves the heavy raw JSON payload in MongoDB.
    - Publishes a lightweight reference message to RabbitMQ.
    """
    # This is the unique identifier for the document in MongoDB
    # "wyscout:match_events:match_2499719"
    # "capology:club_salaries:2017-2018_arsenal"
    # "transfermarkt:player_details:player_96806"
    doc_id = f"{source}:{entity_type}:{unique_key}"
    now_iso = datetime.now(timezone.utc).isoformat()
    document = {
        "_id": doc_id,
        "source": source,             # e.g., 'wyscout', 'transfermarkt', 'capology'
        "entity_type": entity_type,   # e.g., 'match_events', 'team_squad', 'player_wage'
        "unique_key": unique_key,
        "metadata": metadata or {},
        "loaded_at": now_iso,
        "payload": raw_payload,
    }
    
    # Store in MongoDB
    raw_collection.replace_one({"_id": doc_id}, document, upsert=True)

    # Send lightweight Claim-Check to RabbitMQ
    claim_check_msg = {
        "document_id": doc_id,
        "source": source,
        "entity_type": entity_type,
        "unique_key": unique_key,
        "metadata": metadata or {},
        "timestamp": document["loaded_at"]
    }
    channel.basic_publish(
        exchange="",
        routing_key=rabbitmq_queue,
        body=json.dumps(claim_check_msg),
        properties=pika.BasicProperties(delivery_mode=2)  # Persistent message
    )
    print(f"[Claim-Check Sent] {source}:{entity_type} -> Mongo ID: {doc_id}")

# =====================================================================
# Loading Functions for Each Data Source
# =====================================================================

def load_wyscout_to_datapipeline(wyscout_dir: Path, raw_collection, channel, rabbitmq_queue: str) -> None:
    """
    Reads local Wyscout JSON files and dispatches them via Claim-Check.
    Splits large match/event files into manageable chunks.
    """
    # 1. Competitions & Teams
    for name, entity_type in [("competitions.json", "competitions"), ("teams.json", "teams")]:
        file_path = wyscout_dir / name
        if file_path.exists():
            with open(file_path, "r", encoding="utf-8") as f:
                data = json.load(f)
            save_and_publish_claim_check(
                raw_collection=raw_collection,
                channel=channel,
                rabbitmq_queue=rabbitmq_queue,
                source="wyscout",
                entity_type=entity_type,
                raw_payload={"items": data},
                unique_key=entity_type,
            )
            del data
            gc.collect()

    # 2. Players
    players_file = wyscout_dir / "players.json"
    if players_file.exists():
        with open(players_file, "r", encoding="utf-8") as f:
            players = json.load(f)
        batch_size = 500
        for i in range(0, len(players), batch_size):
            batch = players[i : i + batch_size]
            batch_key = f"players_batch_{i // batch_size}"
            save_and_publish_claim_check(
                raw_collection=raw_collection,
                channel=channel,
                rabbitmq_queue=rabbitmq_queue,
                source="wyscout",
                entity_type="players_batch",
                raw_payload={"players": batch},
                unique_key=batch_key,
                metadata={"count": len(batch)},
            )
        del players
        gc.collect()

    # 3. Matches per competition file
    matches_dir = wyscout_dir / "matches"
    for match_filename in EXPECTED_MATCH_FILES:
        file_path = matches_dir / match_filename
        if file_path.exists():
            competition_label = match_filename.replace("matches_", "").replace(".json", "")
            with open(file_path, "r", encoding="utf-8") as f:
                matches = json.load(f)
            save_and_publish_claim_check(
                raw_collection=raw_collection,
                channel=channel,
                rabbitmq_queue=rabbitmq_queue,
                source="wyscout",
                entity_type="matches",
                raw_payload={"competition": competition_label, "matches": matches},
                unique_key=f"matches_{competition_label}",
                metadata={"competition": competition_label, "match_count": len(matches)},
            )
            del matches
            gc.collect()

    # 4. Spatial Events grouped by matchId
    events_dir = wyscout_dir / "events"
    for event_filename in EXPECTED_EVENT_FILES:
        file_path = events_dir / event_filename
        if not file_path.exists():
            continue

        competition_label = event_filename.replace("events_", "").replace(".json", "")
        print(f"[WYSCOUT] Grouping spatial events by matchId from {event_filename}...")
        with open(file_path, "r", encoding="utf-8") as f:
            all_events = json.load(f)

        events_by_match: dict[int | str, list[dict[str, Any]]] = defaultdict(list)

        # Group events by matchId to avoid sending huge payloads in one Claim-Check
        while all_events:
            ev = all_events.pop()
            events_by_match[ev.get("matchId", "Unknown")].append(ev)
        
        del all_events
        gc.collect()

        # Dispatch Claim-Checks for each match's events
        total_matches = len(events_by_match)
        idx = 0

        while events_by_match:
            idx += 1
            match_id, match_events = events_by_match.popitem()
            save_and_publish_claim_check(
                raw_collection=raw_collection,
                channel=channel,
                rabbitmq_queue=rabbitmq_queue,
                source="wyscout",
                entity_type="match_events",
                raw_payload={
                    "competition": competition_label,
                    "matchId": match_id,
                    "events": match_events,
                },
                unique_key=f"match_{match_id}",
                metadata={
                    "competition": competition_label,
                    "match_id": match_id,
                    "event_count": len(match_events),
                },
            )
            if idx % 50 == 0 or idx == total_matches:
                print(f"  -> Dispatched [{idx}/{total_matches}] matches for {competition_label}")

        del events_by_match
        gc.collect()

def load_capology_to_datapipeline(capology_clubs_dir: Path, raw_collection, channel, rabbitmq_queue: str) -> None:
    """
    Reads cached Capology club salary JSONs and dispatches one Claim-Check per club.
    """
    club_files = sorted(capology_clubs_dir.glob("*.json"))
    if not club_files:
        print(f"[WARNING] No Capology club JSON files found in {capology_clubs_dir}.")
        return
    
    for club_file in sorted(capology_clubs_dir.glob("*.json")):
        with open(club_file, "r", encoding="utf-8") as f:
            salaries = json.load(f)

        if not salaries:
            print(f"[WARNING] No salaries found in {club_file.name}.")
            continue

        club_slug = club_file.stem
        league = salaries[0].get("league", "Unknown")
        league_slug = salaries[0].get("league_slug", "Unknown")
        season = salaries[0].get("season", "Unknown")

        save_and_publish_claim_check(
            raw_collection=raw_collection,
            channel=channel,
            rabbitmq_queue=rabbitmq_queue,
            source="capology",
            entity_type="club_salaries",
            raw_payload={
                "club": club_slug, 
                "league": league,
                "league_slug": league_slug,
                "season": season,
                "salaries": salaries,
            },
            unique_key=f"{season}_{club_slug}",
            metadata={"club": club_slug, "league": league, "player_count": len(salaries)},
        )

def load_transfermarkt_to_datapipeline(
        transfermarkt_players_dir: Path,
        raw_collection,
        channel,
        rabbitmq_queue: str,
) -> None:
    """
    Reads cached Transfermarkt player JSONs and dispatches one Claim-Check per player.
    """
    for player_file in sorted(transfermarkt_players_dir.glob("*.json")):
        with open(player_file, "r", encoding="utf-8") as f:
            player_data = json.load(f)

        if not player_data:
            print(f"[WARNING] No data found in {player_file.name}.")
            continue

        player_id_value = player_data.get("tm_player_id")
        player_id = str(player_id_value) if player_id_value is not None else player_file.stem

        save_and_publish_claim_check(
            raw_collection=raw_collection,
            channel=channel,
            rabbitmq_queue=rabbitmq_queue,
            source="transfermarkt",
            entity_type="player_details",
            raw_payload=player_data,
            unique_key=f"player_{player_id}",
            metadata={
                "player_id": player_id, 
                "player_name": player_data.get("player_name"),
                "league": player_data.get("league"),
                "club_name": player_data.get("club_name"),
                },
        )

# =====================================================================
# Main Pipeline: Extract, Load, and Claim-Check
# =====================================================================

def run_pipeline():
    """
    Full extraction and Claim-Check loading pipeline:
    1. Ensures Wyscout dataset is downloaded & extracted.
    2. Scrapes Capology 2017/18 salaries locally. Docker uses the pre-scraped JSON files.
    3. Scrapes Transfermarkt 2017/18 squads & player histories (uses local cache if already scraped).
    4. Stores all raw JSON documents in MongoDB and publishes Claim-Check tickets to RabbitMQ.
    """
    step_timings: dict[str, float] = {}
    mongo_client = None
    raw_collection = None
    rabbit_conn = None
    channel = None
    rabbitmq_queue = None

    try:
        with timed_pipeline_step("STEP 1", step_timings):
            print("\n" + "=" * 60)
            print("STEP 1: Ensuring Wyscout 2017/18 Dataset")
            print("=" * 60)
            wyscout_dir = DATA_DIR / "wyscout"
            ensure_wyscout_data(wyscout_dir)

        with timed_pipeline_step("STEP 2", step_timings):
            print("\n" + "=" * 60)
            print("STEP 2: Scraping Capology 2017/18 Club Salaries")
            print("=" * 60)
            if IS_DOCKER:
                # Capology is protected by Cloudflare Turnstile, which blocks the containerized browser.
                # The scrape must be run locally beforehand.
                print("[SKIP] Running in Docker: skipping the Capology scrape.")
                print("       Expecting cached club JSONs in data/capology/clubs_2017_2018/")
            else:
                scrape_all_top5_leagues(season="2017-2018")

        with timed_pipeline_step("STEP 3", step_timings):
            print("\n" + "=" * 60)
            print("STEP 3: Scraping Transfermarkt 2017/18 Players")
            print("=" * 60)
            scrape_all_top5_transfermarkt(season_year=2017, TM_API_URL=TM_API_URL)

        mongo_client, raw_collection = get_mongo_connection()
        rabbit_conn, channel, rabbitmq_queue = get_rabbitmq_connection()

        with timed_pipeline_step("STEP 4A", step_timings):
            print("\n" + "=" * 60)
            print("STEP 4A: Loading Wyscout Data into MongoDB & RabbitMQ")
            print("=" * 60)
            load_wyscout_to_datapipeline(wyscout_dir, raw_collection, channel, rabbitmq_queue)

        with timed_pipeline_step("STEP 4B", step_timings):
            print("\n" + "=" * 60)
            print("STEP 4B: Loading Capology Data into MongoDB & RabbitMQ")
            print("=" * 60)
            load_capology_to_datapipeline(
                DATA_DIR / "capology" / "clubs_2017_2018",
                raw_collection,
                channel,
                rabbitmq_queue,
            )

        with timed_pipeline_step("STEP 4C", step_timings):
            print("\n" + "=" * 60)
            print("STEP 4C: Loading Transfermarkt Player Data into MongoDB & RabbitMQ")
            print("=" * 60)
            load_transfermarkt_to_datapipeline(
                DATA_DIR / "transfermarkt" / "players_2017_2018",
                raw_collection,
                channel,
                rabbitmq_queue,
            )

        print("\n" + "=" * 60)
        print("[PIPELINE COMPLETE] All sources scraped, stored in MongoDB, and queued in RabbitMQ!")
        print("\nStep durations:")
        for step_name, elapsed_seconds in step_timings.items():
            total_seconds = round(elapsed_seconds)
            minutes, seconds = divmod(total_seconds, 60)
            print(f"  {step_name}: {minutes} minute(s), {seconds} second(s)")
        print("=" * 60)

    finally:
        if rabbit_conn and rabbit_conn.is_open:
            rabbit_conn.close()
        if mongo_client:
            mongo_client.close()


if __name__ == "__main__":
    run_pipeline()