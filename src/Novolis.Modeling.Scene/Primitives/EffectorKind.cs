using System.Text.Json.Serialization;

namespace Novolis.Modeling;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EffectorKind
{
    Plain,
    Random,
    Step,
}
