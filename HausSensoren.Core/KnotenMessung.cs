using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace HausSensoren.Core;

public abstract class KnotenMessung
{
    [JsonPropertyName("node")]
    public string Node { get; set; } = "";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";
}
