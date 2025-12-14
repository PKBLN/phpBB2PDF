using System;
using System.IO;
using System.Linq;
using QuestPDF.Infrastructure;
using PHPBB2PDF.Localization;

namespace PHPBB2PDF
{
    class Program
    {
        static void Main(string[] args)
        {
            // Language selection FIRST
            Console.Write("Language / Sprache (de/en, Default: de): ");
            string langChoice = Console.ReadLine()?.ToLower().Trim();
            if (langChoice == "en" || langChoice == "e")
            {
                Strings.SetLanguage("en");
            }
            Console.WriteLine();

            // QuestPDF License at start
            try
            {
                QuestPDF.Settings.License = LicenseType.Community;
            }
            catch (Exception ex)
            {
                Console.WriteLine(Strings.Get("WarningQuestPdf", ex.Message));
                Console.WriteLine(Strings.Get("PdfMayNotWork"));
                Console.WriteLine();
            }

            Console.WriteLine(Strings.Get("AppTitle"));
            Console.WriteLine();

            try
            {
                // Search for .sql files in current directory
                string currentDir = Directory.GetCurrentDirectory();
                string[] sqlFiles = Directory.GetFiles(currentDir, "*.sql");

                if (sqlFiles.Length == 0)
                {
                    Console.WriteLine(Strings.Get("NoSqlFile"));
                    Console.WriteLine(Strings.Get("PlaceSqlFile"));
                    Console.WriteLine();
                    Console.WriteLine(Strings.Get("PressKey"));
                    Console.ReadKey();
                    return;
                }

                string sqlFile = sqlFiles[0];
                Console.WriteLine(Strings.Get("SqlFileFound", Path.GetFileName(sqlFile)));
                Console.WriteLine();

                // Step 1: Convert MySQL to SQLite
                string sqliteDb = "output.db";
                string errorLog = "conversion_errors.log";
                
                if (File.Exists(sqliteDb))
                {
                    Console.WriteLine(Strings.Get("DeleteOldDb"));
                    File.Delete(sqliteDb);
                }

                if (File.Exists(errorLog))
                {
                    File.Delete(errorLog);
                }

                Console.WriteLine(Strings.Get("ConvertingMysql"));
                MySQL2SQLite.ConvertMySQLToSQLite(sqlFile, sqliteDb, errorLog);
                Console.WriteLine();

                // Step 2: Auto-detect table prefix
                string detectedPrefix = MySQL2SQLite.DetectTablePrefix(sqliteDb);
                Console.WriteLine(Strings.Get("DetectedPrefix", detectedPrefix));
                Console.Write(Strings.Get("ChangePrefixPrompt", detectedPrefix));
                string prefix = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(prefix))
                {
                    prefix = detectedPrefix;
                }
                Console.WriteLine(Strings.Get("UsingPrefix", prefix));
                Console.WriteLine();

                // Step 3: Create PDF?
                Console.Write(Strings.Get("CreatePdfPrompt"));
                string pdfChoice = Console.ReadLine()?.ToLower();
                bool createPdf = string.IsNullOrWhiteSpace(pdfChoice) || pdfChoice == "j" || pdfChoice == "y";
                Console.WriteLine();

                // Step 3b: Include Private Messages?
                Console.Write("Private Nachrichten einbeziehen? (j/n, Standard: j): ");
                string pmChoice = Console.ReadLine()?.ToLower();
                bool includePMs = string.IsNullOrWhiteSpace(pmChoice) || pmChoice == "j" || pmChoice == "y";
                Console.WriteLine();

                // Step 4: Create ForumConverter
                var converter = new ForumConverter(sqliteDb, prefix);
                
                string outputName = Path.GetFileNameWithoutExtension(sqlFile);
                
                // Create ForumExport folder if not exists
                string exportDir = Path.Combine(currentDir, "ForumExport");
                if (!Directory.Exists(exportDir))
                {
                    Directory.CreateDirectory(exportDir);
                }
                
                // Create Smileys folder and inform user
                string smileysDir = Path.Combine(exportDir, "smileys");
                if (!Directory.Exists(smileysDir))
                {
                    Directory.CreateDirectory(smileysDir);
                    Console.WriteLine(Strings.Get("SmileysCreated", smileysDir));
                    Console.WriteLine();
                    Console.WriteLine(Strings.Get("SmileysHint"));
                    Console.WriteLine(Strings.Get("SmileysStep1"));
                    Console.WriteLine(Strings.Get("SmileysStep2", smileysDir));
                    Console.WriteLine(Strings.Get("SmileysStep3"));
                    Console.WriteLine();
                    Console.Write(Strings.Get("PressEnterToContinue"));
                    Console.ReadLine();
                    Console.WriteLine();
                }
                
                converter.ConvertToHtmlAndPdf(outputName, createPdf, includePMs);

                Console.WriteLine();
                Console.WriteLine(Strings.Get("ConversionComplete"));
                Console.WriteLine();
                Console.WriteLine(Strings.Get("OutputDirectory"));
                Console.WriteLine($"  - {outputName}.html");
                if (createPdf)
                {
                    Console.WriteLine($"  - {outputName}.pdf");
                }
                
                // Check if smileys are present
                if (Directory.Exists(smileysDir))
                {
                    int smileyCount = Directory.GetFiles(smileysDir, "*.*").Length;
                    if (smileyCount > 0)
                    {
                        Console.WriteLine($"\n✓ " + Strings.Get("SmileysFoundCount", smileyCount));
                    }
                    else
                    {
                        Console.WriteLine($"\n⚠ " + Strings.Get("NoSmileysFound"));
                        Console.WriteLine(Strings.Get("CopySmileysTo", smileysDir));
                    }
                }
                Console.WriteLine();

                // Cleanup
                if (File.Exists(sqliteDb))
                {
                    File.Delete(sqliteDb);
                }
                
                if (File.Exists(errorLog) && new FileInfo(errorLog).Length == 0)
                {
                    File.Delete(errorLog);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine(Strings.Get("Error", ex.Message));
                if (ex.InnerException != null)
                {
                    Console.WriteLine(Strings.Get("Details", ex.InnerException.Message));
                }
                Console.WriteLine();
                Console.WriteLine(Strings.Get("StackTrace"));
                Console.WriteLine(ex.StackTrace);
            }

            Console.WriteLine();
            Console.WriteLine(Strings.Get("PressKey"));
            Console.ReadKey();
        }
    }
}
