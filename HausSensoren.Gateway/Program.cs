using HausSensoren.Core;
using HausSensoren.Gateway;
using HausSensoren.Storage;
using System.Text.Json;

using var receiver = new Rs485Receiver();

var datenbankPfad = DatenbankSpeicherort.Ermitteln();
Directory.CreateDirectory(Path.GetDirectoryName(datenbankPfad)!);

var repository = new MesswertRepository(datenbankPfad);
repository.Initialisieren();
var letzteMessungen = repository.LetzteKlimaMessungen("wohnzimmer", 5);

foreach (var eintrag in letzteMessungen)
{
	Console.WriteLine(
		$"{eintrag.Id}: " +
		$"{eintrag.ZeitUtc.ToLocalTime():dd.MM.yyyy HH:mm:ss} | " +
		$"{eintrag.Messung.Temperatur:F2} °C | " +
		$"{eintrag.Messung.Co2?.ToString() ?? "—"} ppm"
		);
}

Console.WriteLine($"Datenbank: {datenbankPfad}");

string pfad = Path.Combine(AppContext.BaseDirectory, "polling.json");

string json = File.ReadAllText(pfad);

var konfiguration = JsonSerializer.Deserialize<PollingKonfiguration>(json) ?? throw new InvalidOperationException("Polling Konfiguration ist leer.");

foreach (var eintrag in konfiguration.Polling)
{
	Console.WriteLine($"{eintrag.Node}: {eintrag.Type} alle {eintrag.IntervalSeconds} s");
}

var scheduler = new PollingScheduler(konfiguration);

receiver.Start();

using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));

while(await timer.WaitForNextTickAsync())
{
	foreach (var eintrag in scheduler.HoleFaelligeAbfrage())
	{
		//Console.WriteLine($"Fällig: {eintrag.Node} / {eintrag.Type}");
        receiver.Send($"GET {eintrag.Node} {eintrag.Type}");
        var message = receiver.Read();

        if (message == null)
        {
            Console.WriteLine($"Timeout {eintrag.Node} / {eintrag.Type}");
            continue;
        }

        try
        {
            using var dokument = JsonDocument.Parse(message);
            var antwort = dokument.RootElement;
            if (!antwort.TryGetProperty("type", out var typeElement)
                || typeElement.ValueKind != JsonValueKind.String
                || !antwort.TryGetProperty("node", out var nodeElement)
                || nodeElement.ValueKind != JsonValueKind.String
                || !string.Equals(nodeElement.GetString(), eintrag.Node, StringComparison.Ordinal))
            {
                Console.WriteLine($"Unerwartete Antwort auf {eintrag.Node} / {eintrag.Type}");
                continue;
            }

            var antwortTyp = typeElement.GetString();
            if (antwortTyp == "error")
            {
                var fehler = antwort.TryGetProperty("code", out var code) ? code.GetString() : "unknown_error";
                Console.WriteLine($"{eintrag.Node} / {eintrag.Type}: Firmwarefehler {fehler}");
                continue;
            }

            switch (antwortTyp)
            {
                case "climate" when eintrag.Type == "climate":
                    var klima = JsonSerializer.Deserialize<FirmwareKlimaMessung>(message)
                        ?? throw new JsonException("Klimamessung war leer.");
                    repository.Speichern(klima);
                    Console.WriteLine($"{klima.Node}: Klima gespeichert");
                    continue;
                case "presence" when eintrag.Type == "presence":
                    if (!antwort.TryGetProperty("present", out var presentElement)
                        || presentElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                        throw new JsonException("Präsenzantwort enthält keinen booleschen 'present'-Wert.");
                    var praesenz = JsonSerializer.Deserialize<PraesenzMessung>(message)
                        ?? throw new JsonException("Präsenzmessung war leer.");
                    if (repository.Speichern(praesenz))
                        Console.WriteLine($"{praesenz.Node}: Präsenzwechsel gespeichert ({(praesenz.Anwesend ? "anwesend" : "abwesend")})");
                    continue;
                case "mic" when eintrag.Type == "mic":
                    var mikrofon = JsonSerializer.Deserialize<MikrofonMessung>(message)
                        ?? throw new JsonException("Mikrofonmessung war leer.");
                    repository.Speichern(mikrofon);
                    Console.WriteLine($"{mikrofon.Node}: Mikrofon gespeichert");
                    continue;
                case "info" when eintrag.Type == "info":
                    if (antwort.TryGetProperty("status", out var status) && status.GetString() == "ok")
                        Console.WriteLine($"{eintrag.Node}: Erreichbar");
                    else
                        Console.WriteLine($"{eintrag.Node}: Ungültiger Info-Status");
                    continue;
                default:
                    Console.WriteLine($"Unerwarteter Antworttyp für {eintrag.Node} / {eintrag.Type}: {antwortTyp}");
                    continue;
            }
        }
        catch (JsonException)
        {
            Console.WriteLine($"Ungültiges JSON: {message}");
        }
	}
    //if (message != null)
    //{
    //    Console.WriteLine(message);
    //}
}