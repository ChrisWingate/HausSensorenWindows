using HausSensoren.Core;
using HausSensoren.Gateway;
using System.Text.Json;

using var receiver = new Rs485Receiver();

receiver.Start();

Console.WriteLine("RS485-Empfang gestartet...");

while(true)
{
    var message = receiver.Read();

    if (message == null) continue;

	try
	{
		var messung = JsonSerializer.Deserialize<SensorMessung>(message);
		if (messung == null) continue;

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

    if(message != null )
    {
        Console.WriteLine(message);
    }
}