using System.Text.Json.Serialization;

namespace HausSensoren.Core;

public sealed class PraesenzMessung : KnotenMessung
{
    [JsonPropertyName("present")]
    public bool Anwesend { get; set; }
}
