using System;
using System.Collections.Generic;
using System.Text;

namespace HausSensoren.Storage
{
    public static class DatenbankSpeicherort
    {
        public static string Ermitteln()
        {
            var pfad = Environment.GetEnvironmentVariable("HAUSSENSOREN_DB_PATH");
            if (!string.IsNullOrWhiteSpace(pfad))
            {
                if (!Path.IsPathFullyQualified(pfad))
                    throw new InvalidOperationException("Der Datenbankpfad muss abolut sein.");
                return pfad;
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HausSensoren", "haussensoren.db");
        } 
    }
}
