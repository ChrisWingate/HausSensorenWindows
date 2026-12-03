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

		Console.WriteLine($"{messung.node}: " + $"{messung.Temperatur:F2} °C, " + $"{messung.Luftfeuchtigkeit:F1} %");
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