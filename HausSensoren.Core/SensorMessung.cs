using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace HausSensoren.Core
{
    public class SensorMessung
    {
        [JsonPropertyName("node")]
        public string Node { get; set; } = "";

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
        
        [JsonPropertyName("mic_level")]
        public int MikrofonPegel { get; set; } 

        [JsonPropertyName("mic_freq_hz")]
        public double MikrofonFrequenz { get; set; } 
    }
}
