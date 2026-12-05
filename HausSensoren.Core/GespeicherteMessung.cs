namespace HausSensoren.Core;

public record GespeicherteMessung(
    long Id,
    DateTimeOffset ZeitUtc,
    SensorMessung Messung
);
