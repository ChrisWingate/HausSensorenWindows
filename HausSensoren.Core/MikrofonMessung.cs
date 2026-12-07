using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace HausSensoren.Core;

public sealed class MikrofonMessung : KnotenMessung
{
    [JsonPropertyName("mic_level")]
    public int MikrofonPegel { get; set; } 

    [JsonPropertyName("mic_freq_hz")]
    public double MikrofonFrequenz { get; set; } 
}
