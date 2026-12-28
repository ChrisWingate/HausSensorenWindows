namespace HausSensoren.Storage;

public sealed record TabellarischeMessung(
    long Id,
    DateTimeOffset ZeitUtc,
    string Node,
    string Typ,
    double? Temperatur,
    double? Luftfeuchtigkeit,
    int? Co2,
    int? MikrofonPegel,
    double? MikrofonFrequenz,
    bool? Anwesend
);
