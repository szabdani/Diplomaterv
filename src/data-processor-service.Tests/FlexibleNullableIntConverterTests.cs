using System.Text.Json;
using DataProcessor.Processing;
using Xunit;

namespace DataProcessor.Tests;

/// <summary>
/// Tests the tolerant int? converter against the three shapes the  Wyscout dataset uses for currentTeamId: 
/// - number
/// - JSON null
/// - literal string "null"
/// </summary>
public class FlexibleNullableIntConverterTests
{
    private sealed class Holder
    {
        [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleNullableIntConverter))]
        public int? Value { get; set; }
    }

    private static int? Read(string rawValue)
    {
        var json = $"{{\"Value\": {rawValue}}}";
        return JsonSerializer.Deserialize<Holder>(json)!.Value;
    }

    [Fact]
    public void Reads_number() => Assert.Equal(4502, Read("4502"));

    [Fact]
    public void Reads_json_null() => Assert.Null(Read("null"));

    [Fact]
    public void Reads_literal_null_string() => Assert.Null(Read("\"null\""));

    [Fact]
    public void Reads_numeric_string() => Assert.Equal(4502, Read("\"4502\""));

    [Fact]
    public void Reads_empty_string_as_null() => Assert.Null(Read("\"\""));

    [Fact]
    public void Reads_non_numeric_string_as_null() => Assert.Null(Read("\"abc\""));

    [Fact]
    public void Writes_value_as_number()
    {
        var json = JsonSerializer.Serialize(new Holder { Value = 4502 });
        Assert.Contains("\"Value\":4502", json);
    }

    [Fact]
    public void Writes_null_as_null()
    {
        var json = JsonSerializer.Serialize(new Holder { Value = null });
        Assert.Contains("\"Value\":null", json);
    }
}
