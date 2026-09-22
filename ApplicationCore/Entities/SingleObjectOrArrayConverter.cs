using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ApplicationCore.Entities;

public sealed class SingleObjectOrArrayConverter<T> : JsonConverter<List<T>>
    where T : class
{
    public override List<T> ReadJson(
        JsonReader reader,
        Type objectType,
        List<T>? existingValue,
        bool hasExistingValue,
        JsonSerializer serializer)
    {
        JToken token = JToken.Load(reader);

        return token.Type switch
        {
            JTokenType.Null => [],
            JTokenType.Array => token.ToObject<List<T>>(serializer) ?? [],
            JTokenType.Object => [token.ToObject<T>(serializer)
                ?? throw new JsonSerializationException($"Could not deserialize {typeof(T).Name}.")],
            _ => throw new JsonSerializationException(
                $"Expected an object or array for {typeof(T).Name}, but found {token.Type}.")
        };
    }

    public override void WriteJson(JsonWriter writer, List<T>? value, JsonSerializer serializer) =>
        serializer.Serialize(writer, value ?? []);
}
