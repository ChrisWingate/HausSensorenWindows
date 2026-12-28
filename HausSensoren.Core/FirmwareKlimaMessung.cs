using System.Text.Json.Serialization;

namespace HausSensoren.Core;

public sealed class FirmwareKlimaMessung : KnotenMessung
{
    [JsonPropertyName("temperature_c")]
    public double Temperatur { get; set; }

    [JsonPropertyName("humidity_pct")]
    public double Luftfeuchtigkeit { get; set; }

    [JsonPropertyName("co2_ppm")]
    public int? Co2 { get; set; }
}
