using System.Globalization;
using System.IO.Ports;
using System.Text;
using System.Text.Json;

if (args.Length != 0 && (args.Length != 2 || args[0] != "--port" || string.IsNullOrWhiteSpace(args[1])))
{
    Console.Error.WriteLine("Verwendung: HausSensoren.Simulator [--port COM8]");
    return 2;
}

var portName = ReadPortName(args);
var knoten = new Dictionary<string, SimulierterKnoten>(StringComparer.Ordinal)
{
    ["wohnzimmer"] = new("scd41", true, 21.8, 45.0, 620),
    ["schlafzimmer"] = new("scd41", true, 20.7, 48.0, 540),
    ["arbeitszimmer"] = new("scd41", true, 22.1, 42.0, 710),
    ["kinderzimmer"] = new("scd41", true, 21.4, 50.0, 680),
    ["kueche"] = new("sht40", false, 23.0, 51.0, null),
    ["bad"] = new("sht40", false, 24.2, 61.0, null),
    ["gang"] = new("sht40", false, 20.9, 47.0, null),
    ["flur"] = new("sht40", false, 21.2, 43.0, null),
    ["naehzimmer"] = new("sht40", false, 20.5, 49.0, null)
};

using var port = new SerialPort(portName, 9600)
{
    Encoding = Encoding.UTF8,
    NewLine = "\n",
    ReadTimeout = 1000,
    WriteTimeout = 1000
};

var inputBuffer = new StringBuilder();
var inputLock = new object();
port.DataReceived += (_, _) =>
{
    lock (inputLock)
    {
        inputBuffer.Append(port.ReadExisting());
        while (true)
        {
            var text = inputBuffer.ToString();
            var terminator = FindTerminator(text);
            if (terminator < 0)
                break;

            var line = text[..terminator];
            var consumed = terminator + 1;
            if (text[terminator] == '\r' && consumed < text.Length && text[consumed] == '\n')
                consumed++;
            inputBuffer.Remove(0, consumed);

            var response = HandleRequest(line, knoten);
            if (response is not null)
            {
                try
                {
                    port.WriteLine(response);
                    Console.WriteLine($"TX {response}");
                }
                catch (Exception exception) when (exception is IOException or InvalidOperationException or TimeoutException)
                {
                    Console.Error.WriteLine($"Antwort konnte nicht über {portName} gesendet werden: {exception.Message}");
                }
            }
        }
    }
};

try
{
    port.Open();
}
catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
{
    Console.Error.WriteLine($"COM-Port {portName} konnte nicht geöffnet werden: {exception.Message}");
    return 1;
}

Console.WriteLine($"Firmware-Simulator läuft auf {portName} (9600 Baud).");
Console.WriteLine("Erwartetes Setup: virtuelles COM-Paar, Gateway am Gegenport.");
PrintHelp();

while (true)
{
    var command = Console.ReadLine();
    if (command is null || string.Equals(command.Trim(), "quit", StringComparison.OrdinalIgnoreCase))
        break;

    HandleCommand(command, knoten);
}

return 0;

static string ReadPortName(string[] arguments)
{
    if (arguments.Length == 0)
        return Environment.GetEnvironmentVariable("HAUSSENSOREN_SIM_COM_PORT") ?? "COM8";

    if (arguments.Length == 2 && arguments[0] == "--port" && !string.IsNullOrWhiteSpace(arguments[1]))
        return arguments[1];

    throw new ArgumentException("Ungültiger Portparameter.", nameof(arguments));
}

static int FindTerminator(string text)
{
    var carriageReturn = text.IndexOf('\r');
    var lineFeed = text.IndexOf('\n');
    if (carriageReturn < 0)
        return lineFeed;
    if (lineFeed < 0)
        return carriageReturn;
    return Math.Min(carriageReturn, lineFeed);
}

static string? HandleRequest(string line, IReadOnlyDictionary<string, SimulierterKnoten> knoten)
{
    var tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (tokens.Length < 2 || !string.Equals(tokens[0], "GET", StringComparison.Ordinal))
        return null;

    if (!knoten.TryGetValue(tokens[1], out var sensor))
        return null;

    if (tokens.Length != 3)
        return Error(tokens[1], "invalid_request");

    var node = tokens[1];
    var resource = tokens[2];
    lock (sensor)
    {
        if (resource == "info")
            return JsonSerializer.Serialize(new { node, type = "info", sensor = sensor.SensorName, status = sensor.Online ? "ok" : "error" });

        if (resource is "presence" or "presence.detected")
        {
            if (!sensor.Online)
                return Error(node, "presence_unavailable");
            return JsonSerializer.Serialize(new { node, type = "presence", present = sensor.Present });
        }

        if (resource.StartsWith("climate", StringComparison.Ordinal))
        {
            if (!sensor.Online)
                return Error(node, "sensor_unavailable");

            return resource switch
            {
                "climate" => ClimateResponse(node, sensor),
                "climate.temperature" => JsonSerializer.Serialize(new { node, type = "climate", temperature_c = sensor.TemperatureC }),
                "climate.humidity" => JsonSerializer.Serialize(new { node, type = "climate", humidity_pct = sensor.HumidityPct }),
                "climate.co2" when sensor.HasCo2 => JsonSerializer.Serialize(new { node, type = "climate", co2_ppm = sensor.Co2Ppm }),
                "climate.co2" => Error(node, "field_unavailable"),
                _ => Error(node, "invalid_request")
            };
        }

        return Error(node, "invalid_request");
    }
}

static string ClimateResponse(string node, SimulierterKnoten sensor) => sensor.HasCo2
    ? JsonSerializer.Serialize(new { node, type = "climate", temperature_c = sensor.TemperatureC, humidity_pct = sensor.HumidityPct, co2_ppm = sensor.Co2Ppm })
    : JsonSerializer.Serialize(new { node, type = "climate", temperature_c = sensor.TemperatureC, humidity_pct = sensor.HumidityPct });

static string Error(string node, string code) => JsonSerializer.Serialize(new { node, type = "error", code });

static void HandleCommand(string command, IReadOnlyDictionary<string, SimulierterKnoten> knoten)
{
    var parts = command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length == 0)
        return;

    if (parts[0] is "help" or "?")
    {
        PrintHelp();
        return;
    }

    if (parts[0] == "presence" && parts.Length == 3 && TryGetNode(parts[1], knoten, out var presenceNode) && TryParseSwitch(parts[2], out var present))
    {
        lock (presenceNode)
            presenceNode.Present = present;
        Console.WriteLine($"{parts[1]} Präsenz: {(present ? "anwesend" : "abwesend")}");
        return;
    }

    if (parts[0] == "offline" && parts.Length == 3 && TryGetNode(parts[1], knoten, out var offlineNode) && TryParseSwitch(parts[2], out var offline))
    {
        lock (offlineNode)
            offlineNode.Online = !offline;
        Console.WriteLine($"{parts[1]}: {(offline ? "offline" : "online")}");
        return;
    }

    if (parts[0] == "climate" && parts.Length is 4 or 5 && TryGetNode(parts[1], knoten, out var climateNode)
        && double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var temperature)
        && double.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var humidity)
        && double.IsFinite(temperature) && double.IsFinite(humidity))
    {
        int? co2 = null;
        if (parts.Length == 5)
        {
            if (!climateNode.HasCo2 || !int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedCo2) || parsedCo2 < 0)
            {
                Console.WriteLine("CO2 muss für den gewählten Knoten verfügbar und ein nicht-negativer Integer sein.");
                return;
            }
            co2 = parsedCo2;
        }

        lock (climateNode)
        {
            climateNode.TemperatureC = temperature;
            climateNode.HumidityPct = humidity;
            if (climateNode.HasCo2 && co2.HasValue)
                climateNode.Co2Ppm = co2.Value;
        }
        Console.WriteLine($"{parts[1]} Klima aktualisiert.");
        return;
    }

    Console.WriteLine("Unbekannter oder ungültiger Befehl. 'help' zeigt die Befehle.");
}

static bool TryGetNode(string node, IReadOnlyDictionary<string, SimulierterKnoten> knoten, out SimulierterKnoten sensor)
{
    if (knoten.TryGetValue(node, out var found))
    {
        sensor = found;
        return true;
    }

    sensor = null!;
    Console.WriteLine($"Unbekannter Knoten: {node}");
    return false;
}

static bool TryParseSwitch(string value, out bool enabled)
{
    if (value is "on" or "true" or "1")
    {
        enabled = true;
        return true;
    }

    if (value is "off" or "false" or "0")
    {
        enabled = false;
        return true;
    }

    enabled = false;
    return false;
}

static void PrintHelp()
{
    Console.WriteLine("Befehle:");
    Console.WriteLine("  presence <node> on|off");
    Console.WriteLine("  climate <node> <tempC> <humidityPct> [co2Ppm]");
    Console.WriteLine("  offline <node> on|off");
    Console.WriteLine("  help | quit");
}

sealed class SimulierterKnoten(string sensorName, bool hasCo2, double temperatureC, double humidityPct, int? co2Ppm)
{
    public string SensorName { get; } = sensorName;
    public bool HasCo2 { get; } = hasCo2;
    public double TemperatureC { get; set; } = temperatureC;
    public double HumidityPct { get; set; } = humidityPct;
    public int? Co2Ppm { get; set; } = co2Ppm;
    public bool Present { get; set; }
    public bool Online { get; set; } = true;
}
