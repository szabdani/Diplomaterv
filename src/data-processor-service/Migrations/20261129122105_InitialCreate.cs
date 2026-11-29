using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DataProcessor.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dwh");

            migrationBuilder.CreateTable(
                name: "dim_competition",
                schema: "dwh",
                columns: table => new
                {
                    competition_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    wy_competition_id = table.Column<int>(type: "integer", nullable: true),
                    tm_competition_id = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    cap_competition_slug = table.Column<string>(type: "text", nullable: true),
                    name = table.Column<string>(type: "text", nullable: false),
                    country = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_competition", x => x.competition_id);
                });

            migrationBuilder.CreateTable(
                name: "dim_event_type",
                schema: "dwh",
                columns: table => new
                {
                    event_type_id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    wy_event_type_id = table.Column<int>(type: "integer", nullable: false),
                    event_name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_event_type", x => x.event_type_id);
                });

            migrationBuilder.CreateTable(
                name: "dim_position",
                schema: "dwh",
                columns: table => new
                {
                    position_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    wy_position_code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    wy_position_name = table.Column<string>(type: "text", nullable: true),
                    tm_detailed_name = table.Column<string>(type: "text", nullable: true),
                    position_group = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_position", x => x.position_id);
                });

            migrationBuilder.CreateTable(
                name: "dim_role",
                schema: "dwh",
                columns: table => new
                {
                    role_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    role_name = table.Column<string>(type: "text", nullable: false),
                    role_code = table.Column<string>(type: "text", nullable: true),
                    w_att = table.Column<decimal>(type: "numeric(4,3)", precision: 4, scale: 3, nullable: false),
                    w_play = table.Column<decimal>(type: "numeric(4,3)", precision: 4, scale: 3, nullable: false),
                    w_def = table.Column<decimal>(type: "numeric(4,3)", precision: 4, scale: 3, nullable: false),
                    w_eff = table.Column<decimal>(type: "numeric(4,3)", precision: 4, scale: 3, nullable: false),
                    w_gks = table.Column<decimal>(type: "numeric(4,3)", precision: 4, scale: 3, nullable: false),
                    w_gkd = table.Column<decimal>(type: "numeric(4,3)", precision: 4, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_role", x => x.role_id);
                });

            migrationBuilder.CreateTable(
                name: "dim_sub_event_type",
                schema: "dwh",
                columns: table => new
                {
                    sub_event_type_id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    wy_sub_event_type_id = table.Column<int>(type: "integer", nullable: false),
                    sub_event_name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_sub_event_type", x => x.sub_event_type_id);
                });

            migrationBuilder.CreateTable(
                name: "dim_team",
                schema: "dwh",
                columns: table => new
                {
                    team_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    competition_id = table.Column<int>(type: "integer", nullable: true),
                    wy_team_id = table.Column<int>(type: "integer", nullable: true),
                    tm_club_id = table.Column<string>(type: "text", nullable: true),
                    cap_club_slug = table.Column<string>(type: "text", nullable: true),
                    official_name = table.Column<string>(type: "text", nullable: false),
                    short_name = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_team", x => x.team_id);
                    table.ForeignKey(
                        name: "FK_dim_team_dim_competition_competition_id",
                        column: x => x.competition_id,
                        principalSchema: "dwh",
                        principalTable: "dim_competition",
                        principalColumn: "competition_id");
                });

            migrationBuilder.CreateTable(
                name: "dim_match",
                schema: "dwh",
                columns: table => new
                {
                    match_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    competition_id = table.Column<int>(type: "integer", nullable: true),
                    home_team_id = table.Column<int>(type: "integer", nullable: true),
                    away_team_id = table.Column<int>(type: "integer", nullable: true),
                    wy_match_id = table.Column<int>(type: "integer", nullable: true),
                    match_date = table.Column<DateOnly>(type: "date", nullable: true),
                    gameweek = table.Column<int>(type: "integer", nullable: true),
                    home_score = table.Column<short>(type: "smallint", nullable: true),
                    away_score = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_match", x => x.match_id);
                    table.ForeignKey(
                        name: "FK_dim_match_dim_competition_competition_id",
                        column: x => x.competition_id,
                        principalSchema: "dwh",
                        principalTable: "dim_competition",
                        principalColumn: "competition_id");
                    table.ForeignKey(
                        name: "FK_dim_match_dim_team_away_team_id",
                        column: x => x.away_team_id,
                        principalSchema: "dwh",
                        principalTable: "dim_team",
                        principalColumn: "team_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dim_match_dim_team_home_team_id",
                        column: x => x.home_team_id,
                        principalSchema: "dwh",
                        principalTable: "dim_team",
                        principalColumn: "team_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dim_player",
                schema: "dwh",
                columns: table => new
                {
                    player_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    position_id = table.Column<int>(type: "integer", nullable: true),
                    current_team_id = table.Column<int>(type: "integer", nullable: true),
                    wy_player_id = table.Column<int>(type: "integer", nullable: true),
                    tm_player_id = table.Column<string>(type: "text", nullable: true),
                    cap_matched = table.Column<bool>(type: "boolean", nullable: false),
                    full_name = table.Column<string>(type: "text", nullable: false),
                    short_name = table.Column<string>(type: "text", nullable: true),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: true),
                    nationality = table.Column<string>(type: "text", nullable: true),
                    foot = table.Column<string>(type: "text", nullable: true),
                    height_cm = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dim_player", x => x.player_id);
                    table.ForeignKey(
                        name: "FK_dim_player_dim_position_position_id",
                        column: x => x.position_id,
                        principalSchema: "dwh",
                        principalTable: "dim_position",
                        principalColumn: "position_id");
                    table.ForeignKey(
                        name: "FK_dim_player_dim_team_current_team_id",
                        column: x => x.current_team_id,
                        principalSchema: "dwh",
                        principalTable: "dim_team",
                        principalColumn: "team_id");
                });

            migrationBuilder.CreateTable(
                name: "fact_injury",
                schema: "dwh",
                columns: table => new
                {
                    injury_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    player_id = table.Column<int>(type: "integer", nullable: false),
                    injury_type = table.Column<string>(type: "text", nullable: true),
                    from_date = table.Column<DateOnly>(type: "date", nullable: true),
                    until_date = table.Column<DateOnly>(type: "date", nullable: true),
                    days_out = table.Column<int>(type: "integer", nullable: true),
                    games_missed = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_injury", x => x.injury_id);
                    table.ForeignKey(
                        name: "FK_fact_injury_dim_player_player_id",
                        column: x => x.player_id,
                        principalSchema: "dwh",
                        principalTable: "dim_player",
                        principalColumn: "player_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fact_market_value",
                schema: "dwh",
                columns: table => new
                {
                    market_value_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    player_id = table.Column<int>(type: "integer", nullable: false),
                    market_value_date = table.Column<DateOnly>(type: "date", nullable: false),
                    market_value_eur = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    club_at_valuation = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_market_value", x => x.market_value_id);
                    table.ForeignKey(
                        name: "FK_fact_market_value_dim_player_player_id",
                        column: x => x.player_id,
                        principalSchema: "dwh",
                        principalTable: "dim_player",
                        principalColumn: "player_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fact_match_event",
                schema: "dwh",
                columns: table => new
                {
                    match_event_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    wy_event_id = table.Column<long>(type: "bigint", nullable: false),
                    match_id = table.Column<int>(type: "integer", nullable: false),
                    player_id = table.Column<int>(type: "integer", nullable: true),
                    team_id = table.Column<int>(type: "integer", nullable: true),
                    event_type_id = table.Column<short>(type: "smallint", nullable: true),
                    sub_event_type_id = table.Column<short>(type: "smallint", nullable: true),
                    match_period = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                    event_sec = table.Column<float>(type: "real", nullable: true),
                    pos_orig_x = table.Column<short>(type: "smallint", nullable: true),
                    pos_orig_y = table.Column<short>(type: "smallint", nullable: true),
                    pos_dest_x = table.Column<short>(type: "smallint", nullable: true),
                    pos_dest_y = table.Column<short>(type: "smallint", nullable: true),
                    tags = table.Column<int[]>(type: "integer[]", nullable: true),
                    is_accurate = table.Column<bool>(type: "boolean", nullable: true),
                    is_goal = table.Column<bool>(type: "boolean", nullable: true),
                    xg = table.Column<float>(type: "real", nullable: true),
                    xt = table.Column<float>(type: "real", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_match_event", x => x.match_event_id);
                    table.ForeignKey(
                        name: "FK_fact_match_event_dim_event_type_event_type_id",
                        column: x => x.event_type_id,
                        principalSchema: "dwh",
                        principalTable: "dim_event_type",
                        principalColumn: "event_type_id");
                    table.ForeignKey(
                        name: "FK_fact_match_event_dim_match_match_id",
                        column: x => x.match_id,
                        principalSchema: "dwh",
                        principalTable: "dim_match",
                        principalColumn: "match_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_fact_match_event_dim_player_player_id",
                        column: x => x.player_id,
                        principalSchema: "dwh",
                        principalTable: "dim_player",
                        principalColumn: "player_id");
                    table.ForeignKey(
                        name: "FK_fact_match_event_dim_sub_event_type_sub_event_type_id",
                        column: x => x.sub_event_type_id,
                        principalSchema: "dwh",
                        principalTable: "dim_sub_event_type",
                        principalColumn: "sub_event_type_id");
                    table.ForeignKey(
                        name: "FK_fact_match_event_dim_team_team_id",
                        column: x => x.team_id,
                        principalSchema: "dwh",
                        principalTable: "dim_team",
                        principalColumn: "team_id");
                });

            migrationBuilder.CreateTable(
                name: "fact_player_salary",
                schema: "dwh",
                columns: table => new
                {
                    salary_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    player_id = table.Column<int>(type: "integer", nullable: false),
                    team_id = table.Column<int>(type: "integer", nullable: true),
                    season_label = table.Column<string>(type: "text", nullable: false),
                    weekly_wage_eur = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    annual_wage_eur = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    source_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_player_salary", x => x.salary_id);
                    table.ForeignKey(
                        name: "FK_fact_player_salary_dim_player_player_id",
                        column: x => x.player_id,
                        principalSchema: "dwh",
                        principalTable: "dim_player",
                        principalColumn: "player_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_fact_player_salary_dim_team_team_id",
                        column: x => x.team_id,
                        principalSchema: "dwh",
                        principalTable: "dim_team",
                        principalColumn: "team_id");
                });

            migrationBuilder.CreateTable(
                name: "fact_player_season",
                schema: "dwh",
                columns: table => new
                {
                    player_season_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    player_id = table.Column<int>(type: "integer", nullable: false),
                    team_id = table.Column<int>(type: "integer", nullable: true),
                    competition_id = table.Column<int>(type: "integer", nullable: true),
                    position_id = table.Column<int>(type: "integer", nullable: true),
                    season_label = table.Column<string>(type: "text", nullable: false),
                    matches_played = table.Column<int>(type: "integer", nullable: true),
                    minutes_played = table.Column<int>(type: "integer", nullable: true),
                    matches_available = table.Column<int>(type: "integer", nullable: true),
                    spatial_xg_p90 = table.Column<double>(type: "double precision", nullable: true),
                    finishing_eff_p90 = table.Column<double>(type: "double precision", nullable: true),
                    goal_conversion_pct = table.Column<double>(type: "double precision", nullable: true),
                    penalty_area_touches_p90 = table.Column<double>(type: "double precision", nullable: true),
                    progressive_passes_p90 = table.Column<double>(type: "double precision", nullable: true),
                    xt_p90 = table.Column<double>(type: "double precision", nullable: true),
                    final_third_box_entries_p90 = table.Column<double>(type: "double precision", nullable: true),
                    key_passes_p90 = table.Column<double>(type: "double precision", nullable: true),
                    xa_p90 = table.Column<double>(type: "double precision", nullable: true),
                    offensive_vaep_p90 = table.Column<double>(type: "double precision", nullable: true),
                    high_press_recoveries_p90 = table.Column<double>(type: "double precision", nullable: true),
                    interceptions_p90 = table.Column<double>(type: "double precision", nullable: true),
                    def_duels_won_p90 = table.Column<double>(type: "double precision", nullable: true),
                    def_duel_win_pct = table.Column<double>(type: "double precision", nullable: true),
                    aerial_duels_won_p90 = table.Column<double>(type: "double precision", nullable: true),
                    aerial_duel_win_pct = table.Column<double>(type: "double precision", nullable: true),
                    padj_def_actions_p90 = table.Column<double>(type: "double precision", nullable: true),
                    defensive_vaep_p90 = table.Column<double>(type: "double precision", nullable: true),
                    pass_completion_pct = table.Column<double>(type: "double precision", nullable: true),
                    overall_duel_win_pct = table.Column<double>(type: "double precision", nullable: true),
                    fouls_committed_p90 = table.Column<double>(type: "double precision", nullable: true),
                    foul_to_card_pct = table.Column<double>(type: "double precision", nullable: true),
                    availability_pct = table.Column<double>(type: "double precision", nullable: true),
                    goals_prevented_p90 = table.Column<double>(type: "double precision", nullable: true),
                    xg_weighted_save_pct = table.Column<double>(type: "double precision", nullable: true),
                    sweeper_box_command_p90 = table.Column<double>(type: "double precision", nullable: true),
                    progressive_distribution_p90 = table.Column<double>(type: "double precision", nullable: true),
                    score_att = table.Column<double>(type: "double precision", nullable: true),
                    score_play = table.Column<double>(type: "double precision", nullable: true),
                    score_def = table.Column<double>(type: "double precision", nullable: true),
                    score_eff = table.Column<double>(type: "double precision", nullable: true),
                    score_gks = table.Column<double>(type: "double precision", nullable: true),
                    score_gkd = table.Column<double>(type: "double precision", nullable: true),
                    computed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_player_season", x => x.player_season_id);
                    table.ForeignKey(
                        name: "FK_fact_player_season_dim_competition_competition_id",
                        column: x => x.competition_id,
                        principalSchema: "dwh",
                        principalTable: "dim_competition",
                        principalColumn: "competition_id");
                    table.ForeignKey(
                        name: "FK_fact_player_season_dim_player_player_id",
                        column: x => x.player_id,
                        principalSchema: "dwh",
                        principalTable: "dim_player",
                        principalColumn: "player_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_fact_player_season_dim_position_position_id",
                        column: x => x.position_id,
                        principalSchema: "dwh",
                        principalTable: "dim_position",
                        principalColumn: "position_id");
                    table.ForeignKey(
                        name: "FK_fact_player_season_dim_team_team_id",
                        column: x => x.team_id,
                        principalSchema: "dwh",
                        principalTable: "dim_team",
                        principalColumn: "team_id");
                });

            migrationBuilder.CreateTable(
                name: "fact_transfer",
                schema: "dwh",
                columns: table => new
                {
                    transfer_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    player_id = table.Column<int>(type: "integer", nullable: false),
                    transfer_date = table.Column<DateOnly>(type: "date", nullable: true),
                    from_club = table.Column<string>(type: "text", nullable: true),
                    to_club = table.Column<string>(type: "text", nullable: true),
                    fee_eur = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    is_loan = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fact_transfer", x => x.transfer_id);
                    table.ForeignKey(
                        name: "FK_fact_transfer_dim_player_player_id",
                        column: x => x.player_id,
                        principalSchema: "dwh",
                        principalTable: "dim_player",
                        principalColumn: "player_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "dwh",
                table: "dim_event_type",
                columns: new[] { "event_type_id", "event_name", "wy_event_type_id" },
                values: new object[,]
                {
                    { (short)1, "Duel", 1 },
                    { (short)2, "Foul", 2 },
                    { (short)3, "Free Kick", 3 },
                    { (short)4, "Goalkeeper leaving line", 4 },
                    { (short)5, "Interruption", 5 },
                    { (short)6, "Offside", 6 },
                    { (short)7, "Others on the ball", 7 },
                    { (short)8, "Pass", 8 },
                    { (short)9, "Save attempt", 9 },
                    { (short)10, "Shot", 10 }
                });

            migrationBuilder.InsertData(
                schema: "dwh",
                table: "dim_role",
                columns: new[] { "role_id", "role_code", "role_name", "w_att", "w_def", "w_eff", "w_gkd", "w_gks", "w_play" },
                values: new object[,]
                {
                    { 1, "GK", "Shot-Stopper (GK)", 0.00m, 0.00m, 0.15m, 0.15m, 0.70m, 0.00m },
                    { 2, "GK", "Sweeper-Keeper (GK)", 0.00m, 0.00m, 0.15m, 0.45m, 0.35m, 0.05m },
                    { 3, "CB", "Centre-Back (CB)", 0.05m, 0.45m, 0.35m, 0.00m, 0.00m, 0.15m },
                    { 4, "FB", "Full-Back (LB/RB)", 0.10m, 0.35m, 0.25m, 0.00m, 0.00m, 0.30m },
                    { 5, "DM", "Defensive Midfielder (DM)", 0.05m, 0.40m, 0.25m, 0.00m, 0.00m, 0.30m },
                    { 6, "CM", "Central Midfielder (CM)", 0.15m, 0.25m, 0.20m, 0.00m, 0.00m, 0.40m },
                    { 7, "AM", "Attacking Midfielder (AM)", 0.30m, 0.10m, 0.15m, 0.00m, 0.00m, 0.45m },
                    { 8, "W", "Winger (RW/LW)", 0.35m, 0.10m, 0.15m, 0.00m, 0.00m, 0.40m },
                    { 9, "ST", "Striker (ST)", 0.55m, 0.05m, 0.15m, 0.00m, 0.00m, 0.25m }
                });

            migrationBuilder.InsertData(
                schema: "dwh",
                table: "dim_sub_event_type",
                columns: new[] { "sub_event_type_id", "sub_event_name", "wy_sub_event_type_id" },
                values: new object[,]
                {
                    { (short)1, "Air duel", 10 },
                    { (short)2, "Ground attacking duel", 11 },
                    { (short)3, "Ground defending duel", 12 },
                    { (short)4, "Ground loose ball duel", 13 },
                    { (short)5, "Foul", 20 },
                    { (short)6, "Hand foul", 21 },
                    { (short)7, "Late card foul", 22 },
                    { (short)8, "Out of game foul", 23 },
                    { (short)9, "Protest", 24 },
                    { (short)10, "Simulation", 25 },
                    { (short)11, "Time lost foul", 26 },
                    { (short)12, "Violent Foul", 27 },
                    { (short)13, "Corner", 30 },
                    { (short)14, "Free Kick", 31 },
                    { (short)15, "Free kick cross", 32 },
                    { (short)16, "Free kick shot", 33 },
                    { (short)17, "Goal kick", 34 },
                    { (short)18, "Penalty", 35 },
                    { (short)19, "Throw in", 36 },
                    { (short)20, "Goalkeeper leaving line", 40 },
                    { (short)21, "Ball out of the field", 50 },
                    { (short)22, "Whistle", 51 },
                    { (short)23, "Acceleration", 70 },
                    { (short)24, "Clearance", 71 },
                    { (short)25, "Touch", 72 },
                    { (short)26, "Cross", 80 },
                    { (short)27, "Hand pass", 81 },
                    { (short)28, "Head pass", 82 },
                    { (short)29, "High pass", 83 },
                    { (short)30, "Launch", 84 },
                    { (short)31, "Simple pass", 85 },
                    { (short)32, "Smart pass", 86 },
                    { (short)33, "Reflexes", 90 },
                    { (short)34, "Save attempt", 91 },
                    { (short)35, "Shot", 100 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_dim_competition_cap_competition_slug",
                schema: "dwh",
                table: "dim_competition",
                column: "cap_competition_slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_competition_tm_competition_id",
                schema: "dwh",
                table: "dim_competition",
                column: "tm_competition_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_competition_wy_competition_id",
                schema: "dwh",
                table: "dim_competition",
                column: "wy_competition_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_event_type_wy_event_type_id",
                schema: "dwh",
                table: "dim_event_type",
                column: "wy_event_type_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_match_away_team_id",
                schema: "dwh",
                table: "dim_match",
                column: "away_team_id");

            migrationBuilder.CreateIndex(
                name: "IX_dim_match_competition_id",
                schema: "dwh",
                table: "dim_match",
                column: "competition_id");

            migrationBuilder.CreateIndex(
                name: "IX_dim_match_home_team_id",
                schema: "dwh",
                table: "dim_match",
                column: "home_team_id");

            migrationBuilder.CreateIndex(
                name: "IX_dim_match_match_date",
                schema: "dwh",
                table: "dim_match",
                column: "match_date");

            migrationBuilder.CreateIndex(
                name: "IX_dim_match_wy_match_id",
                schema: "dwh",
                table: "dim_match",
                column: "wy_match_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_player_current_team_id",
                schema: "dwh",
                table: "dim_player",
                column: "current_team_id");

            migrationBuilder.CreateIndex(
                name: "IX_dim_player_position_id",
                schema: "dwh",
                table: "dim_player",
                column: "position_id");

            migrationBuilder.CreateIndex(
                name: "IX_dim_player_tm_player_id",
                schema: "dwh",
                table: "dim_player",
                column: "tm_player_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_player_wy_player_id",
                schema: "dwh",
                table: "dim_player",
                column: "wy_player_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_role_role_name",
                schema: "dwh",
                table: "dim_role",
                column: "role_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_sub_event_type_wy_sub_event_type_id",
                schema: "dwh",
                table: "dim_sub_event_type",
                column: "wy_sub_event_type_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_team_cap_club_slug",
                schema: "dwh",
                table: "dim_team",
                column: "cap_club_slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_team_competition_id",
                schema: "dwh",
                table: "dim_team",
                column: "competition_id");

            migrationBuilder.CreateIndex(
                name: "IX_dim_team_tm_club_id",
                schema: "dwh",
                table: "dim_team",
                column: "tm_club_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dim_team_wy_team_id",
                schema: "dwh",
                table: "dim_team",
                column: "wy_team_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fact_injury_player_id",
                schema: "dwh",
                table: "fact_injury",
                column: "player_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_market_value_player_id",
                schema: "dwh",
                table: "fact_market_value",
                column: "player_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_market_value_player_id_market_value_date",
                schema: "dwh",
                table: "fact_market_value",
                columns: new[] { "player_id", "market_value_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fact_match_event_event_type_id_sub_event_type_id",
                schema: "dwh",
                table: "fact_match_event",
                columns: new[] { "event_type_id", "sub_event_type_id" });

            migrationBuilder.CreateIndex(
                name: "IX_fact_match_event_match_id",
                schema: "dwh",
                table: "fact_match_event",
                column: "match_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_match_event_player_id",
                schema: "dwh",
                table: "fact_match_event",
                column: "player_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_match_event_sub_event_type_id",
                schema: "dwh",
                table: "fact_match_event",
                column: "sub_event_type_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_match_event_team_id",
                schema: "dwh",
                table: "fact_match_event",
                column: "team_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_match_event_wy_event_id",
                schema: "dwh",
                table: "fact_match_event",
                column: "wy_event_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fact_player_salary_player_id_season_label",
                schema: "dwh",
                table: "fact_player_salary",
                columns: new[] { "player_id", "season_label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fact_player_salary_team_id",
                schema: "dwh",
                table: "fact_player_salary",
                column: "team_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_player_season_competition_id",
                schema: "dwh",
                table: "fact_player_season",
                column: "competition_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_player_season_player_id_season_label",
                schema: "dwh",
                table: "fact_player_season",
                columns: new[] { "player_id", "season_label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fact_player_season_position_id",
                schema: "dwh",
                table: "fact_player_season",
                column: "position_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_player_season_team_id",
                schema: "dwh",
                table: "fact_player_season",
                column: "team_id");

            migrationBuilder.CreateIndex(
                name: "IX_fact_transfer_player_id",
                schema: "dwh",
                table: "fact_transfer",
                column: "player_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dim_role",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "fact_injury",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "fact_market_value",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "fact_match_event",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "fact_player_salary",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "fact_player_season",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "fact_transfer",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "dim_event_type",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "dim_match",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "dim_sub_event_type",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "dim_player",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "dim_position",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "dim_team",
                schema: "dwh");

            migrationBuilder.DropTable(
                name: "dim_competition",
                schema: "dwh");
        }
    }
}
