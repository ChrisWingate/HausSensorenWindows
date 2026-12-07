using HausSensoren.Core;
using HausSensoren.Gateway;
using HausSensoren.Storage;
using System.Text.Json;

using var receiver = new Rs485Receiver();

var datenbankPfad = DatenbankSpeicherort.Ermitteln();
Directory.CreateDirectory(Path.GetDirectoryName(datenbankPfad)!);

var repository = new MesswertRepository(datenbankPfad);
repository.Initialisieren();
var letzteMessungen = repository.LetzteMessungen("zimmer01", 5);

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

receiver.Start();

Console.WriteLine("RS485-Empfang gestartet...");

using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));

while(await timer.WaitForNextTickAsync())
{
	receiver.Send("GET zimmer01");
	var message = receiver.Read();
	if (message == null)
		continue;

	try
	{
		var messung = JsonSerializer.Deserialize<SensorMessung>(message);
		if (messung == null) continue;

		repository.Speichern(messung);

		Console.WriteLine(
			$"{messung.Node} | " +
			$"SHT40: {messung.Temperatur:F2} °C, " +
			$"{messung.Luftfeuchtigkeit:F1} % | " +
			$"SCD41: {messung.Co2} ppm, " +
			$"{messung.ScdTemperatur:F2} °C, " +
			$"{messung.ScdLuftfeuchtigkeit:F1} % | " +
			$"Mikrofon: {messung.MikrofonPegel}, " +
			$"{messung.MikrofonFrequenz} Hz"
			);
	}
	catch (JsonException)
	{
		Console.WriteLine($"Ungültiges JSON: {message}");
	}

    //if(message != null )
    //{
    //    Console.WriteLine(message);
    //}
}