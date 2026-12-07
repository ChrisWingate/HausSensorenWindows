using Microsoft.Data.Sqlite;
using System.Collections.Generic;
using System.Data.Common;
using System.Text;
using HausSensoren.Core;
using System.Globalization;
using System.Data;

namespace HausSensoren.Storage;

public class MesswertRepository
{
    private readonly string _connectionString;

    public MesswertRepository(string datenbankPfad)
    {
           _connectionString = new SqliteConnectionStringBuilder
           {
               DataSource = datenbankPfad
           }.ToString();
    }
    
    public void Initialisieren()
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Messungen (
                Id INTEGER PRIMARY KEY,
                ZeitUtc TEXT NOT NULL,
                Node TEXT NOT NULL,
                TempC REAL NOT NULL,
                RhPct REAL NOT NULL,
                Co2Ppm INTEGER NOT NULL,
                scdTempC REAL NOT NULL,
                ScdRhPct REAL NOT NULL,
                MicLevel INTEGER NOT NULL,
                MicFreqHz REAL NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_Messungen_Node_Zeit
            ON Messungen (Node, ZeitUtc);

            CREATE TABLE IF NOT EXISTS KlimaMessungen (
                Id INTEGER PRIMARY KEY,
                ZeitUtc TEXT NOT NULL,
                Node TEXT NOT NULL,
                TempC REAL NOT NULL,
                RhPct REAL NOT NULL,
                Co2Ppm INTEGER NOT NULL,
                scdTempC REAL NOT NULL,
                ScdRhPct REAL NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_KlimaMessungen_Node_Zeit
            ON KlimaMessungen (Node, ZeitUtc);

            CREATE TABLE IF NOT EXISTS MikrofonMessungen (
                Id INTEGER PRIMARY KEY,
                ZeitUtc TEXT NOT NULL,
                Node TEXT NOT NULL,
                MicLevel INTEGER NOT NULL,
                MicFreqHz REAL NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_MikrofonMessungen_Node_Zeit
            ON MikrofonMessungen (Node, ZeitUtc);
            """;


        command.ExecuteNonQuery();
    }

    public void Speichern(SensorMessung messung)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            INSERT INTO Messungen (
                ZeitUtc, Node, TempC, RhPct, Co2Ppm,
                ScdTempC, ScdRhPct, MicLevel, MicFreqHz
            )
            VALUES (
                $zeit, $node, $temp, $rh, $co2,
                $scdTemp, $scdRh, $micLevel, $micFreq
            );
            """;
        command.Parameters.AddWithValue(
            "$zeit", DateTime.UtcNow.ToString("O"));

        command.Parameters.AddWithValue("$node", messung.Node);
        command.Parameters.AddWithValue("$temp", messung.Temperatur);
        command.Parameters.AddWithValue("$rh", messung.Luftfeuchtigkeit);
        command.Parameters.AddWithValue("$co2", messung.Co2);
        command.Parameters.AddWithValue("$scdTemp", messung.ScdTemperatur);
        command.Parameters.AddWithValue("$scdRh", messung.ScdLuftfeuchtigkeit);
        command.Parameters.AddWithValue("$micLevel", messung.MikrofonPegel);
        command.Parameters.AddWithValue("$micFreq", messung.MikrofonFrequenz);

        command.ExecuteNonQuery();
    }

    public void Speichern(KlimaMessung messung)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            INSERT INTO KlimaMessungen (
                ZeitUtc, Node, TempC, RhPct, Co2Ppm,
                ScdTempC, ScdRhPct
            )
            VALUES (
                $zeit, $node, $temp, $rh, $co2,
                $scdTemp, $scdRh
            );
            """;
        command.Parameters.AddWithValue(
            "$zeit", DateTime.UtcNow.ToString("O"));

        command.Parameters.AddWithValue("$node", messung.Node);
        command.Parameters.AddWithValue("$temp", messung.Temperatur);
        command.Parameters.AddWithValue("$rh", messung.Luftfeuchtigkeit);
        command.Parameters.AddWithValue("$co2", messung.Co2);
        command.Parameters.AddWithValue("$scdTemp", messung.ScdTemperatur);
        command.Parameters.AddWithValue("$scdRh", messung.ScdLuftfeuchtigkeit);

        command.ExecuteNonQuery();
    }
    public void Speichern(MikrofonMessung messung)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            INSERT INTO MikrofonMessungen (
                ZeitUtc, Node, MicLevel, MicFreqHz
            )
            VALUES (
                $zeit, $node, $micLevel, $micFreq
            );
            """;
        command.Parameters.AddWithValue(
            "$zeit", DateTime.UtcNow.ToString("O"));

        command.Parameters.AddWithValue("$node", messung.Node);
        command.Parameters.AddWithValue("$micLevel", messung.MikrofonPegel);
        command.Parameters.AddWithValue("$micFreq", messung.MikrofonFrequenz);

        command.ExecuteNonQuery();
    }
    public List<GespeicherteMessung> LetzteMessungen(string node, int anzahl)
    {
        var ergebnis = new List<GespeicherteMessung>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT Id, ZeitUtc, Node, TempC, RhPct,
                Co2Ppm, ScdTempC, ScdRhPct,
                MicLevel, MicFreqHz
            FROM Messungen
            WHERE Node = $node
            ORDER BY ZeitUtc DESC, Id DESC
            LIMIT $anzahl;
            """;

        command.Parameters.AddWithValue("$node", node);
        command.Parameters.AddWithValue("$anzahl", anzahl);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            var messung = new SensorMessung
            {
                Node = reader.GetString(2),
                Temperatur = reader.GetDouble(3),
                Luftfeuchtigkeit = reader.GetDouble(4),
                Co2 = reader.GetInt32(5),
                ScdTemperatur = reader.GetDouble(6),
                ScdLuftfeuchtigkeit = reader.GetDouble(7),
                MikrofonPegel = reader.GetInt32(8),
                MikrofonFrequenz = reader.GetDouble(9)
            };

            var zeit = DateTimeOffset.Parse(reader.GetString(1),CultureInfo.InvariantCulture);

            ergebnis.Add(new GespeicherteMessung(reader.GetInt64(0), zeit, messung));
        }
        return ergebnis;
    }

    public List<DiagrammPunkt> DiagrammDaten(string node, DateTimeOffset von, DateTimeOffset bis)
    {
        var ergebnis = new List<DiagrammPunkt>();
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                MIN(ZeitUtc),
                AVG(TempC),
                AVG(RhPct),
                AVG(Co2Ppm)
            FROM Messungen
            WHERE Node = $node
                AND ZeitUtc >= $von
                AND ZeitUtc < $bis
            GROUP BY CAST (strftime('%s', ZeitUtc) as integer) / 300
            ORDER BY MIN(ZeitUtc);
            """;
        command.Parameters.AddWithValue("$node", node);
        command.Parameters.AddWithValue("$von", von.UtcDateTime.ToString("O"));
        command.Parameters.AddWithValue("$bis", bis.UtcDateTime.ToString("O"));

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            ergebnis.Add(new DiagrammPunkt(DateTimeOffset.Parse(reader.GetString(0)),reader.GetDouble(1), reader.GetDouble(2), reader.GetDouble(3)));
        }
        return ergebnis;
    }
}
