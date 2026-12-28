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
            CREATE TABLE IF NOT EXISTS KlimaMessungen (
                Id INTEGER PRIMARY KEY,
                ZeitUtc TEXT NOT NULL,
                Node TEXT NOT NULL,
                TempC REAL NOT NULL,
                RhPct REAL NOT NULL,
                Co2Ppm INTEGER NOT NULL,
                ScdTempC REAL NOT NULL,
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

            CREATE TABLE IF NOT EXISTS FirmwareKlimaMessungen (
                Id INTEGER PRIMARY KEY,
                ZeitUtc TEXT NOT NULL,
                Node TEXT NOT NULL,
                TempC REAL NOT NULL,
                RhPct REAL NOT NULL,
                Co2Ppm INTEGER NULL
            );

            CREATE INDEX IF NOT EXISTS IX_FirmwareKlimaMessungen_Node_Zeit
            ON FirmwareKlimaMessungen (Node, ZeitUtc);

            CREATE TABLE IF NOT EXISTS PraesenzEreignisse (
                Id INTEGER PRIMARY KEY,
                ZeitUtc TEXT NOT NULL,
                Node TEXT NOT NULL,
                Present INTEGER NOT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_PraesenzEreignisse_Node_Zeit
            ON PraesenzEreignisse (Node, ZeitUtc);

            CREATE TABLE IF NOT EXISTS PraesenzStatus (
                Id INTEGER PRIMARY KEY,
                Node TEXT NOT NULL UNIQUE,
                ZeitUtc TEXT NOT NULL,
                Present INTEGER NOT NULL
            );
            """;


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
    public void Speichern(FirmwareKlimaMessung messung)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO FirmwareKlimaMessungen (ZeitUtc, Node, TempC, RhPct, Co2Ppm)
            VALUES ($zeit, $node, $temp, $rh, $co2);
            """;
        command.Parameters.AddWithValue("$zeit", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$node", messung.Node);
        command.Parameters.AddWithValue("$temp", messung.Temperatur);
        command.Parameters.AddWithValue("$rh", messung.Luftfeuchtigkeit);
        command.Parameters.AddWithValue("$co2", (object?)messung.Co2 ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    public bool Speichern(PraesenzMessung messung)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var zeit = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        var aktuellerWert = messung.Anwesend ? 1 : 0;

        using var statusCommand = connection.CreateCommand();
        statusCommand.Transaction = transaction;
        statusCommand.CommandText = "SELECT Present FROM PraesenzStatus WHERE Node = $node;";
        statusCommand.Parameters.AddWithValue("$node", messung.Node);
        var letzterWert = statusCommand.ExecuteScalar();
        var zustandswechsel = letzterWert is null || letzterWert is DBNull
            || Convert.ToInt32(letzterWert, CultureInfo.InvariantCulture) != aktuellerWert;

        using var updateCommand = connection.CreateCommand();
        updateCommand.Transaction = transaction;
        updateCommand.CommandText = """
            INSERT INTO PraesenzStatus (Node, ZeitUtc, Present)
            VALUES ($node, $zeit, $present)
            ON CONFLICT(Node) DO UPDATE SET ZeitUtc = excluded.ZeitUtc, Present = excluded.Present;
            """;
        updateCommand.Parameters.AddWithValue("$node", messung.Node);
        updateCommand.Parameters.AddWithValue("$zeit", zeit);
        updateCommand.Parameters.AddWithValue("$present", aktuellerWert);
        updateCommand.ExecuteNonQuery();

        if (zustandswechsel)
        {
            using var eventCommand = connection.CreateCommand();
            eventCommand.Transaction = transaction;
            eventCommand.CommandText = """
                INSERT INTO PraesenzEreignisse (ZeitUtc, Node, Present)
                VALUES ($zeit, $node, $present);
                """;
            eventCommand.Parameters.AddWithValue("$zeit", zeit);
            eventCommand.Parameters.AddWithValue("$node", messung.Node);
            eventCommand.Parameters.AddWithValue("$present", aktuellerWert);
            eventCommand.ExecuteNonQuery();
        }

        transaction.Commit();
        return zustandswechsel;
    }

    public GespeichertePraesenzMessung? LetzterPraesenzStatus(string node)
    {
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, ZeitUtc, Node, Present
            FROM PraesenzStatus
            WHERE Node = $node;
            """;
        command.Parameters.AddWithValue("$node", node);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return new GespeichertePraesenzMessung(
            reader.GetInt64(0),
            DateTimeOffset.Parse(reader.GetString(1), CultureInfo.InvariantCulture),
            reader.GetString(2),
            reader.GetInt32(3) != 0);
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

    public List<GespeicherteKnotenMessung<KlimaMessung>> LetzteKlimaMessungen(string node, int anzahl)
    {
        var ergebnis = new List<GespeicherteKnotenMessung<KlimaMessung>>();

        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT Id, ZeitUtc, Node, TempC, RhPct, Co2Ppm, ScdTempC, ScdRhPct
            FROM (
                SELECT Id, ZeitUtc, Node, TempC, RhPct, Co2Ppm, ScdTempC, ScdRhPct
                FROM KlimaMessungen WHERE Node = $node
                UNION ALL
                SELECT Id, ZeitUtc, Node, TempC, RhPct, Co2Ppm, NULL, NULL
                FROM FirmwareKlimaMessungen WHERE Node = $node
            )
            ORDER BY ZeitUtc DESC, Id DESC
            LIMIT $anzahl;
            """;

        command.Parameters.AddWithValue("$node", node);
        command.Parameters.AddWithValue("$anzahl", anzahl);

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            var messung = new KlimaMessung
            {
                Node = reader.GetString(2),
                Temperatur = reader.GetDouble(3),
                Luftfeuchtigkeit = reader.GetDouble(4),
                Co2 = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                ScdTemperatur = reader.IsDBNull(6) ? reader.GetDouble(3) : reader.GetDouble(6),
                ScdLuftfeuchtigkeit = reader.IsDBNull(7) ? reader.GetDouble(4) : reader.GetDouble(7)
            };

            var zeit = DateTimeOffset.Parse(reader.GetString(1),CultureInfo.InvariantCulture);

            ergebnis.Add(new GespeicherteKnotenMessung<KlimaMessung>(reader.GetInt64(0), zeit, messung));
        }
        return ergebnis;
    }


    public List<string> MesswertKnoten()
    {
        var ergebnis = new List<string>();
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Node FROM KlimaMessungen
            UNION SELECT Node FROM FirmwareKlimaMessungen
            UNION SELECT Node FROM MikrofonMessungen
            UNION SELECT Node FROM PraesenzEreignisse
            ORDER BY Node;
            """;

        using var reader = command.ExecuteReader();
        while (reader.Read())
            ergebnis.Add(reader.GetString(0));

        return ergebnis;
    }

    public List<TabellarischeMessung> TabellarischeMesswerte(string? node, string? typ, DateTimeOffset? seitUtc, int anzahl)
    {
        var ergebnis = new List<TabellarischeMessung>();
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, ZeitUtc, Node, 'Klima' AS Typ, TempC, RhPct, Co2Ppm,
                NULL AS MicLevel, NULL AS MicFreqHz, NULL AS Present
            FROM KlimaMessungen
            WHERE ($node IS NULL OR Node = $node)
                AND ($typ IS NULL OR $typ = 'Klima')
                AND ($seit IS NULL OR ZeitUtc >= $seit)
            UNION ALL
            SELECT Id, ZeitUtc, Node, 'Klima' AS Typ, TempC, RhPct, Co2Ppm,
                NULL, NULL, NULL
            FROM FirmwareKlimaMessungen
            WHERE ($node IS NULL OR Node = $node)
                AND ($typ IS NULL OR $typ = 'Klima')
                AND ($seit IS NULL OR ZeitUtc >= $seit)
            UNION ALL
            SELECT Id, ZeitUtc, Node, 'Mikrofon' AS Typ, NULL AS TempC, NULL AS RhPct, NULL AS Co2Ppm,
                MicLevel, MicFreqHz, NULL
            FROM MikrofonMessungen
            WHERE ($node IS NULL OR Node = $node)
                AND ($typ IS NULL OR $typ = 'Mikrofon')
                AND ($seit IS NULL OR ZeitUtc >= $seit)
            UNION ALL
            SELECT Id, ZeitUtc, Node, 'Präsenz' AS Typ, NULL, NULL, NULL,
                NULL, NULL, Present
            FROM PraesenzEreignisse
            WHERE ($node IS NULL OR Node = $node)
                AND ($typ IS NULL OR $typ = 'Präsenz')
                AND ($seit IS NULL OR ZeitUtc >= $seit)
            ORDER BY ZeitUtc DESC, Id DESC
            LIMIT $anzahl;
            """;
        command.Parameters.AddWithValue("$node", (object?)node ?? DBNull.Value);
        command.Parameters.AddWithValue("$typ", (object?)typ ?? DBNull.Value);
        command.Parameters.AddWithValue("$seit", (object?)seitUtc?.UtcDateTime.ToString("O") ?? DBNull.Value);
        command.Parameters.AddWithValue("$anzahl", anzahl);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            ergebnis.Add(new TabellarischeMessung(
                reader.GetInt64(0),
                DateTimeOffset.Parse(reader.GetString(1), CultureInfo.InvariantCulture),
                reader.GetString(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetDouble(4),
                reader.IsDBNull(5) ? null : reader.GetDouble(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.IsDBNull(7) ? null : reader.GetInt32(7),
                reader.IsDBNull(8) ? null : reader.GetDouble(8),
                reader.IsDBNull(9) ? null : reader.GetInt32(9) != 0));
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
            WITH klima AS (
                SELECT ZeitUtc, Node, TempC, RhPct, Co2Ppm FROM KlimaMessungen
                UNION ALL
                SELECT ZeitUtc, Node, TempC, RhPct, Co2Ppm FROM FirmwareKlimaMessungen
            )
            SELECT MIN(ZeitUtc), AVG(TempC), AVG(RhPct), AVG(Co2Ppm)
            FROM klima
            WHERE Node = $node
                AND ZeitUtc >= $von
                AND ZeitUtc < $bis
            GROUP BY CAST(strftime('%s', ZeitUtc) AS INTEGER) / 300
            ORDER BY MIN(ZeitUtc);
            """;
        command.Parameters.AddWithValue("$node", node);
        command.Parameters.AddWithValue("$von", von.UtcDateTime.ToString("O"));
        command.Parameters.AddWithValue("$bis", bis.UtcDateTime.ToString("O"));

        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            ergebnis.Add(new DiagrammPunkt(
                DateTimeOffset.Parse(reader.GetString(0), CultureInfo.InvariantCulture),
                reader.GetDouble(1),
                reader.GetDouble(2),
                reader.IsDBNull(3) ? null : reader.GetDouble(3)));
        }

        var mitLuecken = new List<DiagrammPunkt>();

        for (var i = 0; i < ergebnis.Count; i++)
        {
            if (i > 0)
            {
                var vorherigerZeitpunkt = ergebnis[i - 1].ZeitUtc;
                var zeitpunkt = ergebnis[i].ZeitUtc;

                if (zeitpunkt - vorherigerZeitpunkt > TimeSpan.FromMinutes(10))
                {
                    var lueckenZeitpunkt = vorherigerZeitpunkt.AddMinutes(5);

                    while (lueckenZeitpunkt < zeitpunkt)
                    {
                        mitLuecken.Add(new DiagrammPunkt(lueckenZeitpunkt, null, null, null));
                        lueckenZeitpunkt = lueckenZeitpunkt.AddMinutes(5);
                    }
                }
            }

            mitLuecken.Add(ergebnis[i]);
        }

        return mitLuecken;
    }
}
