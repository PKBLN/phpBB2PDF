using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PHPBB2PDF
{
    /// <summary>
    /// Konvertiert MySQL Dump zu SQLite Datenbank
    /// </summary>
    public class MySQL2SQLite
    {
        private static long INT_MAX_HALF;
        private static bool inTrigger = false;
        private static bool inView = false;
        private static string tableName = "";
        private static int aInc = 0;
        private static string prev = "";
        private static bool firstInTable = true;
        private static Dictionary<string, StringBuilder> keys = new Dictionary<string, StringBuilder>();
        private static bool caseIssue = false;
        private static int lineNumber = 0;
        private static List<string> sqlStatements = new List<string>();
        private static StringBuilder currentStatement = new StringBuilder();
        private static bool inCreateTable = false;

        public static string DetectTablePrefix(string databasePath)
        {
            var prefixCounts = new Dictionary<string, int>();

            try
            {
                using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
                {
                    connection.Open();
                    
                    // Hole alle Tabellennamen
                    var tableNames = new List<string>();
                    using (var command = new SQLiteCommand("SELECT name FROM sqlite_master WHERE type='table';", connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tableNames.Add(reader.GetString(0));
                        }
                    }

                    // Suche nach den 4 wichtigsten PHPBB-Tabellen
                    var coreTableSuffixes = new[] { "_users", "_posts", "_topics", "_forums" };
                    
                    foreach (var suffix in coreTableSuffixes)
                    {
                        var matchingTables = tableNames.Where(t => t.EndsWith(suffix)).ToList();
                        
                        foreach (var tableName in matchingTables)
                        {
                            // Extrahiere Prefix (alles bis zum letzten Suffix)
                            int suffixPos = tableName.LastIndexOf(suffix);
                            if (suffixPos > 0)
                            {
                                string prefix = tableName.Substring(0, suffixPos);
                                
                                if (!prefixCounts.ContainsKey(prefix))
                                    prefixCounts[prefix] = 0;
                                
                                prefixCounts[prefix]++;
                            }
                        }
                    }

                    // Finde Prefix mit den meisten Treffern (sollte alle 4 Kerntabellen haben)
                    if (prefixCounts.Count > 0)
                    {
                        var bestPrefix = prefixCounts.OrderByDescending(kvp => kvp.Value).First();
                        
                        // Nur zurückgeben wenn mindestens 3 von 4 Kerntabellen gefunden wurden
                        if (bestPrefix.Value >= 3)
                        {
                            return bestPrefix.Key;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Fehler bei Prefix-Erkennung: {ex.Message}");
            }

            return "phpbb"; // Fallback
        }

        public static void ConvertMySQLToSQLite(string inputFile, string outputDb, string errorLogPath = "conversion_errors.log")
        {
            if (!File.Exists(inputFile))
            {
                throw new FileNotFoundException($"MySQL Dump Datei nicht gefunden: {inputFile}");
            }

            Console.WriteLine($"Konvertiere {inputFile} zu SQLite...");

            // Reset all state
            inTrigger = false;
            inView = false;
            tableName = "";
            aInc = 0;
            prev = "";
            firstInTable = true;
            keys.Clear();
            caseIssue = false;
            lineNumber = 0;
            sqlStatements.Clear();
            currentStatement.Clear();
            inCreateTable = false;

            DetermineIntMaxHalf();
            ParseMySQLDump(inputFile);
            WriteToSQLite(outputDb, errorLogPath);

            if (caseIssue)
            {
                Console.WriteLine("INFO: SQLite Identifier sind case insensitive (auch wenn quoted)");
                Console.WriteLine("      Mögliche Fehler wie \"table T has no column named F\" können auftreten.");
            }

            Console.WriteLine($"✓ Erfolgreich konvertiert: {outputDb}");
        }

        static void DetermineIntMaxHalf()
        {
            long s = 127;
            INT_MAX_HALF = 63;
            
            s = 32767;
            if (s.ToString() == "32767") INT_MAX_HALF = 16383;
            
            s = 2147483647;
            if (s.ToString() == "2147483647") INT_MAX_HALF = 1073741823;
            
            s = 9223372036854775807;
            if (s.ToString() == "9223372036854775807") INT_MAX_HALF = 4611686018427387904;
        }

        static long BitToInt(string strBit)
        {
            long powtwo = 1;
            long res = 0;
            bool overflow = false;

            for (int i = strBit.Length - 1; i >= 0; i--)
            {
                int bit = strBit[i] - '0';
                if (overflow || (bit == 1 && res > INT_MAX_HALF))
                {
                    Console.WriteLine($"Zeile {lineNumber}: WARN Bit field overflow, Zahl gekürzt (LSBs gespeichert, MSBs ignoriert).");
                    break;
                }
                res = res + bit * powtwo;
                if (powtwo > INT_MAX_HALF)
                {
                    overflow = true;
                    continue;
                }
                powtwo = powtwo * 2;
            }
            return res;
        }

        static void AddStatement(string stmt)
        {
            if (!string.IsNullOrWhiteSpace(stmt))
            {
                sqlStatements.Add(stmt);
            }
        }

        static void FlushCurrentStatement()
        {
            if (currentStatement.Length > 0)
            {
                string stmt = currentStatement.ToString().Trim();
                if (!string.IsNullOrWhiteSpace(stmt))
                {
                    sqlStatements.Add(stmt);
                }
                currentStatement.Clear();
            }
        }

        static void ParseMySQLDump(string inputFile)
        {
            // PRAGMA statements werden separat vor der Transaktion ausgeführt
            // Nicht zu sqlStatements hinzufügen

            using (StreamReader sr = new StreamReader(inputFile, Encoding.UTF8))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    lineNumber++;
                    ProcessLine(line);
                }
            }

            // Flush any remaining statement
            FlushCurrentStatement();

            // Add all index creation statements
            foreach (var kvp in keys)
            {
                string[] indexStatements = kvp.Value.ToString().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string stmt in indexStatements)
                {
                    if (!string.IsNullOrWhiteSpace(stmt))
                        sqlStatements.Add(stmt);
                }
            }

            // END TRANSACTION wird nicht benötigt, C# managed die Transaktion
        }

        static void ProcessLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;

            // CREATE TRIGGER handling
            if (Regex.IsMatch(line, @"^/\*.*CREATE.*TRIGGER", RegexOptions.IgnoreCase))
            {
                FlushCurrentStatement();
                line = Regex.Replace(line, @"^.*(TRIGGER|trigger)", "CREATE TRIGGER");
                AddStatement(line);
                inTrigger = true;
                return;
            }

            if (Regex.IsMatch(line, @"(END|end) \*\/;;"))
            {
                line = line.Replace("*/", "");
                AddStatement(line);
                inTrigger = false;
                return;
            }

            if (inTrigger)
            {
                AddStatement(line);
                return;
            }

            // CREATE VIEW handling
            if (Regex.IsMatch(line, @"^/\*.*CREATE.*TABLE", RegexOptions.IgnoreCase))
            {
                inView = true;
                return;
            }

            if (Regex.IsMatch(line, @"^\).*ENGINE.*\*/;", RegexOptions.IgnoreCase))
            {
                inView = false;
                return;
            }

            if (inView) return;

            // Skip comments
            if (line.StartsWith("/*")) return;

            // Skip PARTITION statements
            if (Regex.IsMatch(line, @"^ *[(]?(PARTITION|partition) +[^ ]+")) return;

            // INSERT/REPLACE statements
            if ((line.TrimStart().StartsWith("(") && Regex.IsMatch(line, @"\) *[,;] *$")) ||
                Regex.IsMatch(line, @"^(INSERT|insert|REPLACE|replace)"))
            {
                FlushCurrentStatement();
                line = ProcessInsertLine(line);
                AddStatement(line);
                return;
            }

            // CREATE DATABASE - skip
            if (Regex.IsMatch(line, @"^(CREATE.*DATABASE|create.*database)")) return;

            // CREATE TABLE
            if (Regex.IsMatch(line, @"^(CREATE|create)"))
            {
                FlushCurrentStatement();
                
                if (Regex.IsMatch(line, @"IF NOT EXISTS|if not exists") || 
                    Regex.IsMatch(line, @"TEMPORARY|temporary"))
                {
                    caseIssue = true;
                    Console.WriteLine($"Zeile {lineNumber}: WARN Mögliche Case-Sensitivity Probleme mit Tabellen/Spaltennamen");
                }

                Match m = Regex.Match(line, @"`([^`]+)");
                if (m.Success)
                {
                    tableName = m.Groups[1].Value;
                }

                aInc = 0;
                prev = "";
                firstInTable = true;
                inCreateTable = true;
                currentStatement.AppendLine(line);
                return;
            }

            // If we're in a CREATE TABLE, collect lines
            if (inCreateTable)
            {
                // FULLTEXT KEY replacement
                if (Regex.IsMatch(line, @"^  (FULLTEXT KEY|fulltext key)"))
                {
                    line = Regex.Replace(line, @".+(KEY|key)", "  KEY");
                }

                // Remove field lengths in KEY lines
                if (Regex.IsMatch(line, @" (PRIMARY |primary )?(KEY|key)"))
                {
                    line = Regex.Replace(line, @"\([0-9]+\)", "");
                }

                // Skip PRIMARY KEY if AUTO_INCREMENT was found
                if (aInc == 1 && Regex.IsMatch(line, @"PRIMARY KEY|primary key")) return;

                // Replace COLLATE statements
                if (Regex.IsMatch(line, @" (COLLATE|collate) [a-z0-9_]*"))
                {
                    line = Regex.Replace(line, @"(COLLATE|collate) [a-z0-9_]*", "COLLATE BINARY");
                }

                // Field definitions
                if (line.StartsWith("  ") && !Regex.IsMatch(line, @"^  (KEY|key)") && line.Trim() != ");")
                {
                    line = ProcessFieldDefinition(line);
                    
                    if (!string.IsNullOrEmpty(prev))
                    {
                        if (firstInTable)
                        {
                            currentStatement.AppendLine("  " + prev);
                            firstInTable = false;
                        }
                        else
                        {
                            currentStatement.AppendLine("  ," + prev);
                        }
                    }
                    else if (Regex.IsMatch(line.Trim(), @"(CONSTRAINT|constraint) "".*"" (FOREIGN KEY|foreign key)"))
                    {
                        currentStatement.AppendLine("  ,");
                    }
                    
                    prev = line.Trim();
                    return;
                }

                // ENGINE line - end of CREATE TABLE
                if (Regex.IsMatch(line, @" ENGINE| engine"))
                {
                    if (!string.IsNullOrEmpty(prev))
                    {
                        if (firstInTable)
                        {
                            currentStatement.AppendLine("  " + prev);
                        }
                        else
                        {
                            currentStatement.AppendLine("  ," + prev);
                        }
                    }
                    prev = "";
                    currentStatement.AppendLine(");");
                    FlushCurrentStatement();
                    inCreateTable = false;
                    return;
                }

                // KEY definitions - collect for later
                if (Regex.IsMatch(line, @"^  (KEY|key)") || line.Trim() == ");")
                {
                    if (!string.IsNullOrEmpty(prev))
                    {
                        if (firstInTable)
                        {
                            currentStatement.AppendLine("  " + prev);
                        }
                        else
                        {
                            currentStatement.AppendLine("  ," + prev);
                        }
                    }
                    prev = "";

                    if (line.Trim() == ");")
                    {
                        currentStatement.AppendLine(");");
                        FlushCurrentStatement();
                        inCreateTable = false;
                    }
                    else
                    {
                        Match indexNameMatch = Regex.Match(line, @"`([^`]+)");
                        string indexName = indexNameMatch.Success ? indexNameMatch.Groups[1].Value : "";

                        Match indexKeyMatch = Regex.Match(line, @"\(([^()]+)");
                        string indexKey = indexKeyMatch.Success ? indexKeyMatch.Groups[1].Value : "";

                        if (!string.IsNullOrEmpty(indexName) && !string.IsNullOrEmpty(indexKey))
                        {
                            if (!keys.ContainsKey(tableName))
                                keys[tableName] = new StringBuilder();

                            keys[tableName].AppendLine($"CREATE INDEX \"idx_{tableName}_{indexName}\" ON \"{tableName}\" ({indexKey});");
                        }
                    }
                    return;
                }
            }
        }

        static string ProcessInsertLine(string line)
        {
            line = line.Replace("\\\\", "\\_");
            line = line.Replace("\\'", "''");
            line = line.Replace("\\n", "\n");
            line = line.Replace("\\r", "\r");
            line = line.Replace("\\\"", "\"");
            line = line.Replace("\\\x1a", "\x1a");
            line = line.Replace("\\_", "\\");

            bool hexIssue = false;
            while (Regex.IsMatch(line, @"0x[0-9a-fA-F]{17}"))
            {
                hexIssue = true;
                Match m = Regex.Match(line, @"0x[0-9a-fA-F]{17,}");
                if (m.Success)
                {
                    string replacement = m.Value.Substring(0, m.Value.Length - 1);
                    line = line.Substring(0, m.Index) + replacement + line.Substring(m.Index + m.Length);
                }
            }

            if (hexIssue)
            {
                Console.WriteLine($"Zeile {lineNumber}: WARN Hex-Zahl gekürzt (Länge > 16 Zeichen).");
            }

            return line;
        }

        static string ProcessFieldDefinition(string line)
        {
            if (Regex.IsMatch(line, @"[^""`]AUTO_INCREMENT|auto_increment[^""`]"))
            {
                aInc = 1;
                line = Regex.Replace(line, @"AUTO_INCREMENT|auto_increment", "PRIMARY KEY AUTOINCREMENT", RegexOptions.IgnoreCase);
            }

            line = Regex.Replace(line, @"(UNIQUE KEY|unique key) (`[^`]*`|""[^""]*"") ", "UNIQUE ", RegexOptions.IgnoreCase);
            line = Regex.Replace(line, @"(CHARACTER SET|character set) [^ ]+[ ,]", "", RegexOptions.IgnoreCase);
            line = Regex.Replace(line, @"ON UPDATE CURRENT_TIMESTAMP|on update current_timestamp", "", RegexOptions.IgnoreCase);
            line = Regex.Replace(line, @"(COLLATE|collate) [^ ]+ ", "", RegexOptions.IgnoreCase);
            line = Regex.Replace(line, @"(ENUM|enum)\([^)]+\)", "text ", RegexOptions.IgnoreCase);
            line = Regex.Replace(line, @"(SET|set)\([^)]+\)", "text ", RegexOptions.IgnoreCase);
            line = Regex.Replace(line, @"UNSIGNED|unsigned", "", RegexOptions.IgnoreCase);
            line = Regex.Replace(line, @"` [^ ]*(INT|int|BIT|bit)[^ ]*", "` integer", RegexOptions.IgnoreCase);
            line = Regex.Replace(line, @""" [^ ]*(INT|int|BIT|bit)[^ ]*", "\" integer", RegexOptions.IgnoreCase);

            // Handle bit fields
            Match bitMatch = Regex.Match(line, @"[bB]'([10]+)'");
            if (bitMatch.Success)
            {
                long intValue = BitToInt(bitMatch.Groups[1].Value);
                line = line.Substring(0, bitMatch.Index) + intValue.ToString() + line.Substring(bitMatch.Index + bitMatch.Length);
            }

            line = Regex.Replace(line, @" (COMMENT|comment).+$", "", RegexOptions.IgnoreCase);
            line = Regex.Replace(line, @",.?$", "");

            return line;
        }

        static void WriteToSQLite(string outputDb, string errorLogPath)
        {
            if (File.Exists(outputDb))
                File.Delete(outputDb);

            var errors = new List<string>();
            int successCount = 0;
            int errorCount = 0;

            try
            {
                using (var connection = new SQLiteConnection($"Data Source={outputDb};Version=3;"))
                {
                    connection.Open();

                    // PRAGMA Statements VOR der Transaktion ausführen
                    try
                    {
                        using (var cmd = new SQLiteCommand("PRAGMA synchronous = OFF;", connection))
                        {
                            cmd.ExecuteNonQuery();
                            successCount++;
                        }
                        using (var cmd = new SQLiteCommand("PRAGMA journal_mode = MEMORY;", connection))
                        {
                            cmd.ExecuteNonQuery();
                            successCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"WARNUNG: PRAGMA Statements fehlgeschlagen: {ex.Message}");
                    }

                    SQLiteTransaction transaction = null;

                    try
                    {
                        transaction = connection.BeginTransaction();

                        foreach (string sql in sqlStatements)
                        {
                            if (string.IsNullOrWhiteSpace(sql)) continue;

                            try
                            {
                                using (var command = new SQLiteCommand(sql, connection, transaction))
                                {
                                    command.ExecuteNonQuery();
                                    successCount++;
                                }
                            }
                            catch (Exception ex)
                            {
                                errorCount++;
                                string errorMsg = $"\n=== FEHLER #{errorCount} ===\nSQL:\n{sql}\n\nFehler: {ex.Message}\n";
                                errors.Add(errorMsg);
                                
                                // Nur erste 10 Fehler auf Console ausgeben
                                if (errorCount <= 10)
                                {
                                    Console.WriteLine($"FEHLER #{errorCount} (siehe {errorLogPath} für Details)");
                                }
                                else if (errorCount == 11)
                                {
                                    Console.WriteLine($"... weitere Fehler werden nur im Log gespeichert ...");
                                }
                            }
                        }

                        if (transaction != null)
                        {
                            transaction.Commit();
                        }
                    }
                    catch (Exception ex)
                    {
                        if (transaction != null)
                        {
                            try { transaction.Rollback(); } catch { }
                        }
                        throw new Exception($"Transaktion fehlgeschlagen: {ex.Message}", ex);
                    }
                    finally
                    {
                        if (transaction != null)
                        {
                            transaction.Dispose();
                        }
                    }
                }

                Console.WriteLine($"\nStatistik:");
                Console.WriteLine($"  Erfolgreich: {successCount} Statements");
                Console.WriteLine($"  Fehler: {errorCount} Statements");
            }
            finally
            {
                // Schreibe Error-Log immer, auch wenn Exception auftritt
                if (errors.Count > 0)
                {
                    try
                    {
                        File.WriteAllText(errorLogPath, string.Join("\n", errors), Encoding.UTF8);
                        Console.WriteLine($"\n⚠ Fehlerdetails wurden in {errorLogPath} gespeichert");
                    }
                    catch (Exception logEx)
                    {
                        Console.WriteLine($"\n⚠ Konnte Log-Datei nicht schreiben: {logEx.Message}");
                        // Gebe wenigstens die ersten paar Fehler auf Console aus
                        Console.WriteLine("\nErste Fehler:");
                        for (int i = 0; i < Math.Min(3, errors.Count); i++)
                        {
                            Console.WriteLine(errors[i]);
                        }
                    }
                }
                else if (errorCount == 0)
                {
                    Console.WriteLine("\n✓ Keine Fehler bei der Konvertierung");
                }
            }
        }
    }
}
