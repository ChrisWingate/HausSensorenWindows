using System;
using System.Collections.Generic;
using System.Text;

namespace HausSensoren.Gateway;

public sealed class PollingScheduler
{
    private readonly Dictionary<PollingEintrag, DateTimeOffset> _zeitplan;

    public PollingScheduler(PollingKonfiguration konfiguration)
    {
        if (konfiguration.Polling.Any(x => x.IntervalSeconds <= 0))
            throw new ArgumentException("Pollingintervalle müssen positiv sein.");

        _zeitplan = konfiguration.Polling.ToDictionary(x => x, _ => DateTimeOffset.UtcNow)  ;
    }

    public List<PollingEintrag> HoleFaelligeAbfrage()
    {
        var jetzt = DateTimeOffset.UtcNow;
        var faellig = _zeitplan.Where(x => x.Value <= jetzt).OrderBy(x => x.Value).Select(x => x.Key).ToList();

        foreach (var eintrag in faellig)
        {
            _zeitplan[eintrag] = jetzt.AddSeconds(eintrag.IntervalSeconds);
        }
        return faellig;
    }
}
