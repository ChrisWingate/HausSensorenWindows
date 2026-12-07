using System;
using System.Collections.Generic;
using System.Text;

namespace HausSensoren.Gateway;

public sealed class PollingKonfiguration
{
    public List<PollingEintrag> Polling { get; set; } = [];
}

public sealed class PollingEintrag
{
    public string Node { get; set; } = "";
    public string Type { get; set; } = "";
    public int IntervalSeconds { get; set; }
}
