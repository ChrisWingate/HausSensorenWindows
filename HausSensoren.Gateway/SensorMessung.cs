using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace HausSensoren.Gateway
{
    public class SensorMessung
    {
        [JsonPropertyName("node")]
        public string node { get; set; } = "";

        [JsonPropertyName("temp_c")]
        public double Temperatur { get; set; }

        [JsonPropertyName("rh_pct")]
        public double Luftfeuchtigkeit { get; set; } 
    }
}
