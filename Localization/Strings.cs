using System.Collections.Generic;

namespace PHPBB2PDF.Localization
{
    public class Strings
    {
        private static Dictionary<string, Dictionary<string, string>> translations = new Dictionary<string, Dictionary<string, string>>
        {
            ["de"] = new Dictionary<string, string>
            {
                ["AppTitle"] = "=== Forum zu PDF/HTML Konverter ===",
                ["LanguagePrompt"] = "Sprache / Language (de/en, Standard/Default: de): ",
                ["NoSqlFile"] = "Keine .sql Datei gefunden!",
                ["PlaceSqlFile"] = "Bitte eine MySQL Dump Datei (.sql) in das Programmverzeichnis kopieren.",
                ["PressKey"] = "Drücken Sie eine Taste zum Beenden...",
                ["SqlFileFound"] = "SQL-Datei gefunden: {0}",
                ["DeleteOldDb"] = "Lösche alte output.db...",
                ["ConvertingMysql"] = "Konvertiere MySQL Dump zu SQLite...",
                ["Converting"] = "Konvertiere {0} zu SQLite...",
                ["Statistics"] = "Statistik:",
                ["Successful"] = "  Erfolgreich: {0} Statements",
                ["Errors"] = "  Fehler: {0} Statements",
                ["NoErrors"] = "Keine Fehler bei der Konvertierung",
                ["ConvertSuccess"] = "Erfolgreich konvertiert: {0}",
                ["DetectedPrefix"] = "Erkannter Tabellenprefix: {0}",
                ["ChangePrefixPrompt"] = "Tabellenprefix ändern? (Enter='{0}' verwenden, sonst neuen Prefix eingeben): ",
                ["UsingPrefix"] = "Verwende Prefix: {0}",
                ["CreatePdfPrompt"] = "PDF erstellen? (j/n, Standard: j): ",
                ["SmileysCreated"] = "Smileys-Ordner erstellt: {0}",
                ["SmileysHint"] = "HINWEIS: Um Smileys im HTML anzuzeigen:",
                ["SmileysStep1"] = "  1. Kopieren Sie jetzt die Smiley-Bilder aus Ihrem Forum",
                ["SmileysStep2"] = "     nach: {0}",
                ["SmileysStep3"] = "  2. Oder drücken Sie Enter um fortzufahren (Smileys werden dann nicht angezeigt)",
                ["PressEnterToContinue"] = "Enter drücken zum Fortfahren...",
                ["ReadingForumData"] = "Lese Forum-Daten aus SQLite...",
                ["PostsFound"] = "Gefundene Posts: {0}",
                ["CreatingHtml"] = "Erstelle HTML...",
                ["HtmlCreated"] = "HTML erstellt: {0}",
                ["CreatingPdf"] = "Erstelle PDF...",
                ["PdfCreated"] = "PDF erstellt: {0}",
                ["PdfFailed"] = "PDF-Erstellung fehlgeschlagen: {0}",
                ["PdfHint1"] = "HINWEIS: Sie können die HTML-Datei im Browser öffnen und",
                ["PdfHint2"] = "         mit Strg+P als PDF speichern (\\\"Als PDF speichern\\\" wählen).",
                ["PdfTechnical1"] = "TECHNISCH: QuestPDF benötigt native Bibliotheken, die auf diesem",
                ["PdfTechnical2"] = "           System nicht verfügbar sind. Erweitern Sie auf .NET 6/8",
                ["PdfTechnical3"] = "           für bessere Unterstützung.",
                ["ConversionComplete"] = "=== Konvertierung abgeschlossen! ===",
                ["OutputDirectory"] = "Ausgabe im Verzeichnis: ForumExport\\\\",
                ["SmileysFoundCount"] = "{0} Smiley-Dateien gefunden im smileys-Ordner",
                ["NoSmileysFound"] = "Keine Smileys gefunden. Smileys werden im HTML nicht angezeigt.",
                ["CopySmileysTo"] = "   Kopieren Sie Smiley-Bilder nach: {0}",
                ["Error"] = "FEHLER: {0}",
                ["Details"] = "Details: {0}",
                ["StackTrace"] = "Stack Trace:",
                ["WarningQuestPdf"] = "WARNUNG: QuestPDF Lizenz konnte nicht gesetzt werden: {0}",
                ["PdfMayNotWork"] = "PDF-Erstellung wird möglicherweise nicht funktionieren.",
                ["DbException"] = "Exception: {0}",
                ["DbExceptionInner"] = "{0}",
                ["ConversionAborted"] = "Konvertierung abgebrochen! Tabellenprefix richtig?",
                ["TableOfContents"] = "Inhaltsverzeichnis",
                ["Topic"] = "Thema: {0}",
                ["From"] = "Von: {0}",
                ["At"] = "Am: {0}",
                ["Quote"] = "Zitat {0}: ",
                ["ForumBackup"] = "Forum-Backup"
            },
            ["en"] = new Dictionary<string, string>
            {
                ["AppTitle"] = "=== Forum to PDF/HTML Converter ===",
                ["LanguagePrompt"] = "Language / Sprache (de/en, Default: de): ",
                ["NoSqlFile"] = "No .sql file found!",
                ["PlaceSqlFile"] = "Please copy a MySQL dump file (.sql) to the program directory.",
                ["PressKey"] = "Press any key to exit...",
                ["SqlFileFound"] = "SQL file found: {0}",
                ["DeleteOldDb"] = "Deleting old output.db...",
                ["ConvertingMysql"] = "Converting MySQL dump to SQLite...",
                ["Converting"] = "Converting {0} to SQLite...",
                ["Statistics"] = "Statistics:",
                ["Successful"] = "  Successful: {0} statements",
                ["Errors"] = "  Errors: {0} statements",
                ["NoErrors"] = "No errors during conversion",
                ["ConvertSuccess"] = "Successfully converted: {0}",
                ["DetectedPrefix"] = "Detected table prefix: {0}",
                ["ChangePrefixPrompt"] = "Change table prefix? (Enter to use '{0}', or enter new prefix): ",
                ["UsingPrefix"] = "Using prefix: {0}",
                ["CreatePdfPrompt"] = "Create PDF? (y/n, Default: y): ",
                ["SmileysCreated"] = "Smileys folder created: {0}",
                ["SmileysHint"] = "NOTE: To display smileys in HTML:",
                ["SmileysStep1"] = "  1. Copy smiley images from your forum now",
                ["SmileysStep2"] = "     to: {0}",
                ["SmileysStep3"] = "  2. Or press Enter to continue (smileys won't be displayed)",
                ["PressEnterToContinue"] = "Press Enter to continue...",
                ["ReadingForumData"] = "Reading forum data from SQLite...",
                ["PostsFound"] = "Posts found: {0}",
                ["CreatingHtml"] = "Creating HTML...",
                ["HtmlCreated"] = "HTML created: {0}",
                ["CreatingPdf"] = "Creating PDF...",
                ["PdfCreated"] = "PDF created: {0}",
                ["PdfFailed"] = "PDF creation failed: {0}",
                ["PdfHint1"] = "NOTE: You can open the HTML file in a browser and",
                ["PdfHint2"] = "      use Ctrl+P to save as PDF (choose \\\"Save as PDF\\\").",
                ["PdfTechnical1"] = "TECHNICAL: QuestPDF requires native libraries that are not",
                ["PdfTechnical2"] = "           available on this system. Upgrade to .NET 6/8",
                ["PdfTechnical3"] = "           for better support.",
                ["ConversionComplete"] = "=== Conversion complete! ===",
                ["OutputDirectory"] = "Output in directory: ForumExport\\\\",
                ["SmileysFoundCount"] = "{0} smiley files found in smileys folder",
                ["NoSmileysFound"] = "No smileys found. Smileys won't be displayed in HTML.",
                ["CopySmileysTo"] = "   Copy smiley images to: {0}",
                ["Error"] = "ERROR: {0}",
                ["Details"] = "Details: {0}",
                ["StackTrace"] = "Stack Trace:",
                ["WarningQuestPdf"] = "WARNING: Could not set QuestPDF license: {0}",
                ["PdfMayNotWork"] = "PDF creation may not work.",
                ["DbException"] = "Exception: {0}",
                ["DbExceptionInner"] = "{0}",
                ["ConversionAborted"] = "Conversion aborted! Is the table prefix correct?",
                ["TableOfContents"] = "Table of Contents",
                ["Topic"] = "Topic: {0}",
                ["From"] = "From: {0}",
                ["At"] = "At: {0}",
                ["Quote"] = "Quote {0}: ",
                ["ForumBackup"] = "Forum Backup"
            }
        };

        private static string currentLanguage = "de";

        public static void SetLanguage(string lang)
        {
            if (translations.ContainsKey(lang))
                currentLanguage = lang;
        }

        public static string Get(string key, params object[] args)
        {
            if (translations[currentLanguage].ContainsKey(key))
            {
                string text = translations[currentLanguage][key];
                if (args.Length > 0)
                    return string.Format(text, args);
                return text;
            }
            return key;
        }
    }
}
