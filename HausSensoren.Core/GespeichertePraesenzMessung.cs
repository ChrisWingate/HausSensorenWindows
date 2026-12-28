namespace HausSensoren.Core;

public sealed record GespeichertePraesenzMessung(
    long Id,
    DateTimeOffset ZeitUtc,
    string Node,
    bool Anwesend
);
