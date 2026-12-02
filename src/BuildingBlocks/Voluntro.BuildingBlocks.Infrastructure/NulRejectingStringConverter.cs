using System.Text.Json;
using System.Text.Json.Serialization;

namespace Voluntro.BuildingBlocks.Infrastructure;

/// <summary>
/// Reads strings as the built-in converter does, but rejects one containing U+0000, which Postgres can't store in
/// <c>text</c> or <c>jsonb</c>: the client gets a 400 <c>invalid_value</c> on that field instead of a 500 from the save.
/// Dictionary keys are checked too. Writing is unchanged.
/// </summary>
internal sealed class NulRejectingStringConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Checked(reader.GetString()!);

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value);
    }

    public override string ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Checked(reader.GetString()!);

    public override void WriteAsPropertyName(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WritePropertyName(value);
    }

    // The message never reaches the client: every binding error is answered with invalid_value and no English text.
    private static string Checked(string value) =>
        value.Contains('\0', StringComparison.Ordinal) ? throw new JsonException("A string can't contain U+0000.") : value;
}
