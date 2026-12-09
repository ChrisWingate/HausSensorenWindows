using HausSensoren.Core;
using HausSensoren.Gateway;
using HausSensoren.Storage;
using System.Text.Json;

using var receiver = new Rs485Receiver();

var datenbankPfad = DatenbankSpeicherort.Ermitteln();
Directory.CreateDirectory(Path.GetDirectoryName(datenbankPfad)!);

var repository = new MesswertRepository(datenbankPfad);
repository.Initialisieren();
var letzteMessungen = repository.LetzteKlimaMessungen("zimmer01", 5);

foreach (var eintrag in letzteMessungen)
{
	Console.WriteLine(
		$"{eintrag.Id}: " +
		$"{eintrag.ZeitUtc.ToLocalTime():dd.MM.yyyy HH:mm:ss} | " +
		$"{eintrag.Messung.Temperatur:F2} °C | " +
		$"{eintrag.Messung.Co2} ppm"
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
            if (dokument.RootElement.TryGetProperty("type", out var type))
            {
                if (!dokument.RootElement.TryGetProperty("node", out var node) || node.GetString() != eintrag.Node || !string.Equals(type.GetString(), eintrag.Type, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"Unerwartete Antwort auf {eintrag.Node} / {eintrag.Type}");
                    continue;
                }
                switch (type.GetString())
                {
                    case "klima":
                        var klima = JsonSerializer.Deserialize<KlimaMessung>(message);
                        if (klima is not null)
                        {
                            repository.Speichern(klima);
                            Console.WriteLine($"{klima.Node}: Klima gespeichert");
                        }
                        continue;
                    case "mic":
                        var mikrofon = JsonSerializer.Deserialize<MikrofonMessung>(message);
                        if (mikrofon is not null)
                        {
                            repository.Speichern(mikrofon);
                            Console.WriteLine($"{mikrofon.Node}: Mikrofon gespeichert");
                        }
                        continue;

                    case "info":
                        if (dokument.RootElement.TryGetProperty("status", out var status) && status.GetString() == "ok")
                        {
                            Console.WriteLine($"{eintrag.Node}: Erreichbar");
                        }
                        else
                        {
                            Console.WriteLine($"{eintrag.Node}: Ungültiger Info-Status");
                        }
                        continue;
                    default:
                        Console.WriteLine($"Unbekannter Messungstyp: {type}");
                        continue;
                }
            }
            else
            {
                Console.WriteLine("Nachricht ohne Typ ignoriert.");
                continue;
            }
        }
        catch (JsonException)
        {
            Console.WriteLine($"Ungültiges JSON: {message}");
        }
	}
    //if(message != null )
    //{
    //    Console.WriteLine(message);
    //}
}