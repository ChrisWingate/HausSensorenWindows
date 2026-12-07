using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace HausSensoren.Core;

public sealed class KlimaMessung : KnotenMessung
{
    [JsonPropertyName("temp_c")]
    public double Temperatur { get; set; }

    [JsonPropertyName("rh_pct")]
    public double Luftfeuchtigkeit { get; set; } 
    
    [JsonPropertyName("co2_ppm")]
    public int Co2 { get; set; } 

    [JsonPropertyName("scd_temp_c")]
    public double ScdTemperatur { get; set; } 

    [JsonPropertyName("scd_rh_pct")]
    public double ScdLuftfeuchtigkeit { get; set; } 
}
