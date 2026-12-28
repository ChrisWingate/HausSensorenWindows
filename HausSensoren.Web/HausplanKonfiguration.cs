namespace HausSensoren.Web;

public sealed class HausplanKonfiguration
{
    public List<HausetageKonfiguration> Etagen { get; set; } = [];
}

public sealed class HausetageKonfiguration
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Breite { get; set; }
    public int Hoehe { get; set; }
    public List<HausraumKonfiguration> Raeume { get; set; } = [];
}

public sealed class HausraumKonfiguration
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Knoten { get; set; } = "";
    public bool TemperaturAnzeigen { get; set; } = true;
    public bool LuftfeuchtigkeitAnzeigen { get; set; } = true;
    public bool Co2Verfuegbar { get; set; }
    public bool Co2Anzeigen { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Breite { get; set; }
    public int Hoehe { get; set; }
}
