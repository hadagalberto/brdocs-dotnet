using System.Text.Json;

namespace BrDocs.Json;

internal static class JsonText
{
    // The caller has already checked that this is a string or property name token.
    internal static string Read(ref Utf8JsonReader reader)
    {
        try
        {
            return reader.GetString()!;
        }
        catch (InvalidOperationException ex)
        {
            // Utf8JsonReader reports invalid UTF-8/UTF-16 this way. Expose the
            // error as input data failure so the serializer can add path information.
            throw new JsonException("The JSON string contains invalid Unicode text.", ex);
        }
    }
}
