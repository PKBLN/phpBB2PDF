using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using PHPBB2PDF.Localization;

namespace PHPBB2PDF
{
    public class ForumConverter
    {
        private readonly string databasePath;
        private readonly string forumPrefix;
        private readonly BBCodeProcessor bbCodeProcessor;

        public ForumConverter(string databasePath, string forumPrefix = "phpbb")
        {
            this.databasePath = databasePath;
            this.forumPrefix = forumPrefix;
            this.bbCodeProcessor = new BBCodeProcessor();
        }

        public class ForumPost
        {
            public string Username { get; set; }
            public string Timestamp { get; set; }
            public string TopicTitle { get; set; }
            public string PostText { get; set; }
            public string ForumName { get; set; }
            public int ForumId { get; set; }
        }

        public class PrivateMessage
        {
            public string From { get; set; }
            public string To { get; set; }
            public string FromEmail { get; set; }
            public string ToEmail { get; set; }
            public string Subject { get; set; }
            public string Text { get; set; }
            public string Timestamp { get; set; }
        }

        public void ConvertToHtmlAndPdf(string outputBaseName, bool createPdf = true, bool includePrivateMessages = true)
        {
            if (!File.Exists(databasePath))
            {
                throw new FileNotFoundException($"Datenbank nicht gefunden: {databasePath}");
            }

            Console.WriteLine(Strings.Get("ReadingForumData"));
            var posts = ReadForumPosts();
            
            List<PrivateMessage> privateMessages = null;
            if (includePrivateMessages)
            {
                Console.WriteLine("Lese private Nachrichten...");
                try
                {
                    privateMessages = ReadPrivateMessages();
                    Console.WriteLine($"Gefundene private Nachrichten: {privateMessages.Count}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Hinweis: Private Nachrichten konnten nicht gelesen werden: {ex.Message}");
                    privateMessages = new List<PrivateMessage>();
                }
            }

            Console.WriteLine(Strings.Get("PostsFound", posts.Count));
            Console.WriteLine(Strings.Get("CreatingHtml"));
            
            string html = GenerateHtml(posts, privateMessages, out List<string> topics);
            
            string outputDir = Path.Combine(Directory.GetCurrentDirectory(), "ForumExport");
            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            string htmlPath = Path.Combine(outputDir, outputBaseName + ".html");
            File.WriteAllText(htmlPath, html, Encoding.UTF8);
            Console.WriteLine(Strings.Get("HtmlCreated", htmlPath));

            if (createPdf)
            {
                Console.WriteLine(Strings.Get("CreatingPdf"));
                try
                {
                    string pdfPath = Path.Combine(outputDir, outputBaseName + ".pdf");
                    GeneratePdf(posts, privateMessages, topics, pdfPath, outputDir);
                    Console.WriteLine(Strings.Get("PdfCreated", pdfPath));
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"\n⚠ " + Strings.Get("PdfFailed", ex.Message));
                    Console.WriteLine();
                    Console.WriteLine(Strings.Get("PdfHint1"));
                    Console.WriteLine(Strings.Get("PdfHint2"));
                    Console.WriteLine($"\nStack Trace: {ex.StackTrace}");
                }
            }
        }

        private List<ForumPost> ReadForumPosts()
        {
            var posts = new List<ForumPost>();

            string sql = $@"
                SELECT 
                    {forumPrefix}_users.username, 
                    strftime('%d.%m.%Y %H:%M', datetime({forumPrefix}_posts.post_time, 'unixepoch', 'localtime')) as Uhrzeit, 
                    {forumPrefix}_topics.topic_title,
                    {forumPrefix}_posts.post_text,
                    {forumPrefix}_forums.forum_name,
                    {forumPrefix}_forums.forum_id
                FROM (({forumPrefix}_topics INNER JOIN {forumPrefix}_posts ON
                    ({forumPrefix}_topics.forum_id = {forumPrefix}_posts.forum_id) AND
                    ({forumPrefix}_topics.topic_id = {forumPrefix}_posts.topic_id))
                INNER JOIN {forumPrefix}_forums ON 
                    {forumPrefix}_topics.forum_id = {forumPrefix}_forums.forum_id)
                LEFT OUTER JOIN {forumPrefix}_users ON 
                    {forumPrefix}_posts.poster_id = {forumPrefix}_users.user_id
                ORDER BY
                    {forumPrefix}_forums.forum_name,
                    topic_time desc,
                    {forumPrefix}_topics.topic_title,
                    post_time asc";

            try
            {
                using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
                {
                    connection.Open();
                    using (var command = new SQLiteCommand(sql, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            posts.Add(new ForumPost
                            {
                                Username = reader.IsDBNull(0) ? "Unbekannt" : reader.GetString(0),
                                Timestamp = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                TopicTitle = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                PostText = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                ForumName = reader.IsDBNull(4) ? "" : reader.GetString(4),
                                ForumId = reader.IsDBNull(5) ? 0 : reader.GetInt32(5)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception(Strings.Get("DbException", ex.Message) + "\n" + Strings.Get("ConversionAborted"), ex);
            }

            return posts;
        }

        private List<PrivateMessage> ReadPrivateMessages()
        {
            var messages = new List<PrivateMessage>();

            string sql = $@"
                SELECT 
                    author.username as from_user,
                    recipient.username as to_user,
                    author.user_email as from_email,
                    recipient.user_email as to_email,
                    {forumPrefix}_privmsgs.message_subject,
                    {forumPrefix}_privmsgs.message_text,
                    strftime('%d.%m.%Y %H:%M', datetime({forumPrefix}_privmsgs.message_time, 'unixepoch', 'localtime')) as msg_time
                FROM {forumPrefix}_privmsgs
                LEFT JOIN {forumPrefix}_users as author ON {forumPrefix}_privmsgs.author_id = author.user_id
                LEFT JOIN {forumPrefix}_privmsgs_to ON {forumPrefix}_privmsgs.msg_id = {forumPrefix}_privmsgs_to.msg_id
                LEFT JOIN {forumPrefix}_users as recipient ON {forumPrefix}_privmsgs_to.user_id = recipient.user_id
                ORDER BY message_time asc";

            using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
            {
                connection.Open();
                using (var command = new SQLiteCommand(sql, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        messages.Add(new PrivateMessage
                        {
                            From = reader.IsDBNull(0) ? "Unbekannt" : reader.GetString(0),
                            To = reader.IsDBNull(1) ? "Unbekannt" : reader.GetString(1),
                            FromEmail = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            ToEmail = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            Subject = reader.IsDBNull(4) ? "" : reader.GetString(4),
                            Text = reader.IsDBNull(5) ? "" : reader.GetString(5),
                            Timestamp = reader.IsDBNull(6) ? "" : reader.GetString(6)
                        });
                    }
                }
            }

            return messages;
        }

        private string GenerateHtml(List<ForumPost> posts, List<PrivateMessage> privateMessages, out List<string> topics)
        {
            topics = new List<string>();
            var html = new StringBuilder();
            string oldForum = "";
            string oldTopic = "";

            var postsByForum = posts.GroupBy(p => p.ForumName).OrderBy(g => g.Key);

            foreach (var forumGroup in postsByForum)
            {
                if (!oldForum.Equals(forumGroup.Key))
                {
                    oldForum = forumGroup.Key;
                    html.AppendLine($"<h2 style=\"color: #8bc34a; border-bottom: 2px solid #5a8f29;\">{oldForum}</h2>");
                }

                foreach (var post in forumGroup)
                {
                    if (!oldTopic.Equals(post.TopicTitle))
                    {
                        oldTopic = post.TopicTitle;
                        html.AppendLine($"<h3><a name=\"{topics.Count}\">{Strings.Get("Topic", post.TopicTitle)}</a></h3>");
                        topics.Add($"{oldForum}: {post.TopicTitle}");
                    }

                    string postText = HttpUtility.HtmlDecode(post.PostText);
                    postText = postText.Replace("\n", "<br>").Replace("\r", "");
                    postText = bbCodeProcessor.ProcessBBCommands(postText);
                    postText = postText.Replace("{SMILIES_PATH}/../../../../../images/smilies/", "smileys/");

                    html.AppendLine($"<div class=\"post\"><b>{Strings.Get("From", post.Username)}<br>{Strings.Get("At", post.Timestamp)}</b><br><div class=\"post-content\">{postText}</div></div>");
                    html.AppendLine("<hr>");
                }
            }

            if (privateMessages != null && privateMessages.Count > 0)
            {
                html.AppendLine("<h2 style=\"color: #8bc34a; border-bottom: 2px solid #5a8f29;\">Private Nachrichten</h2>");
                foreach (var pm in privateMessages)
                {
                    string pmText = HttpUtility.HtmlDecode(pm.Text);
                    pmText = pmText.Replace("\n", "<br>").Replace("\r", "");
                    pmText = bbCodeProcessor.ProcessBBCommands(pmText);

                    string fromInfo = pm.From + (!string.IsNullOrEmpty(pm.FromEmail) ? $" ({pm.FromEmail})" : "");
                    string toInfo = pm.To + (!string.IsNullOrEmpty(pm.ToEmail) ? $" ({pm.ToEmail})" : "");

                    html.AppendLine($"<div class=\"post pm\"><b>Von: {fromInfo} → An: {toInfo}<br>Betreff: {pm.Subject}<br>Am: {pm.Timestamp}</b><br><div class=\"post-content\">{pmText}</div></div>");
                    html.AppendLine("<hr>");
                }
            }

            var toc = new StringBuilder();
            string tocTitle = Strings.Get("TableOfContents");
            toc.AppendLine($"<h2>{tocTitle}</h2>");
            for (int i = 0; i < topics.Count; i++)
            {
                toc.AppendLine($"<a href=\"#{i}\">{topics[i]}</a><br>");
            }

            string forumTitle = Strings.Get("ForumBackup");
            string completeHtml = $@"
<html>
<head>
    <meta charset=""UTF-8"">
    <title>{forumTitle}</title>
    <style>
        body {{ background-color: #2b2b2b; color: #e0e0e0; font-family: Arial, sans-serif; margin: 20px; }}
        .post {{ border: 2px solid #5a8f29; padding: 15px; margin: 15px 0; background-color: #3a3a3a; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.3); }}
        .post.pm {{ border-color: #1976d2; }}
        .post-content {{ margin-top: 10px; line-height: 1.6; }}
        .quote-box {{ background-color: #4a4a4a !important; border-left-color: #7cb342 !important; color: #e0e0e0 !important; }}
        h1 {{ color: #8bc34a; border-bottom: 3px solid #5a8f29; padding-bottom: 10px; }}
        h2 {{ color: #8bc34a; border-bottom: 2px solid #5a8f29; padding-bottom: 8px; page-break-before: always; }}
        h3 {{ color: #9ccc65; page-break-before: always; }}
        hr {{ border: none; border-top: 1px solid #4a4a4a; margin: 20px 0; }}
        a {{ color: #66bb6a; text-decoration: none; }}
        a:hover {{ text-decoration: underline; }}
        img {{ max-width: 100%; height: auto; }}
    </style>
</head>
<body>
    <h1>{forumTitle}</h1>
    {toc}
    {html}
</body>
</html>";

            return completeHtml;
        }

        private void GeneratePdf(List<ForumPost> posts, List<PrivateMessage> privateMessages, List<string> topics, string outputPath, string exportDir)
        {
            string currentTopicTitle = "";
            
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                    // Dynamic header with current topic
                    page.Header().Height(30).Background(Colors.Green.Lighten4).Padding(5).Row(row =>
                    {
                        row.RelativeItem().Text(txt =>
                        {
                            txt.CurrentPageNumber();
                            txt.Span(" | ");
                            txt.Span(currentTopicTitle).FontSize(9).FontColor(Colors.Green.Darken2);
                        });
                    });

                    page.Content().Column(column =>
                    {
                        // Cover page
                        column.Item().PageBreak();
                        column.Item().PaddingVertical(100).Column(coverColumn =>
                        {
                            coverColumn.Item().AlignCenter().Text(Strings.Get("ForumBackup"))
                                .FontSize(32).Bold().FontColor(Colors.Green.Darken3);
                            coverColumn.Item().PaddingTop(20);
                            coverColumn.Item().AlignCenter().Text($"{posts.Count} Beiträge")
                                .FontSize(16).FontColor(Colors.Green.Darken1);
                            if (privateMessages != null && privateMessages.Count > 0)
                            {
                                coverColumn.Item().AlignCenter().Text($"{privateMessages.Count} Private Nachrichten")
                                    .FontSize(16).FontColor(Colors.Blue.Darken1);
                            }
                            coverColumn.Item().PaddingTop(40);
                            coverColumn.Item().AlignCenter().Text(DateTime.Now.ToString("dd.MM.yyyy"))
                                .FontSize(14).FontColor(Colors.Grey.Darken1);
                        });

                        // Table of Contents
                        column.Item().PageBreak();
                        column.Item().Background(Colors.Green.Lighten4).Padding(10).Text(Strings.Get("TableOfContents"))
                            .FontSize(18).SemiBold().FontColor(Colors.Green.Darken3);
                        column.Item().PaddingVertical(10);

                        for (int i = 0; i < topics.Count; i++)
                        {
                            column.Item().PaddingVertical(2).Text($"{i + 1}. {topics[i]}")
                                .FontSize(9).FontColor(Colors.Grey.Darken2);
                        }

                        column.Item().PageBreak();

                        // Posts grouped by forum and topic
                        var postsByForum = posts.GroupBy(p => p.ForumName).OrderBy(g => g.Key);
                        string currentForum = "";
                        string currentTopic = "";

                        foreach (var forumGroup in postsByForum)
                        {
                            if (!currentForum.Equals(forumGroup.Key))
                            {
                                currentForum = forumGroup.Key;
                                column.Item().PageBreak();
                                column.Item().Background(Colors.Green.Lighten3).Padding(10)
                                    .Text(currentForum)
                                    .FontSize(16).SemiBold().FontColor(Colors.Green.Darken3);
                                column.Item().PaddingBottom(10);
                            }

                            foreach (var post in forumGroup)
                            {
                                if (!currentTopic.Equals(post.TopicTitle))
                                {
                                    currentTopic = post.TopicTitle;
                                    currentTopicTitle = $"{currentForum}: {currentTopic}";
                                    
                                    column.Item().PaddingTop(15);
                                    column.Item().Text(Strings.Get("Topic", post.TopicTitle))
                                        .FontSize(13).SemiBold().FontColor(Colors.Green.Darken2);
                                    column.Item().PaddingBottom(8);
                                }

                                // Post box
                                column.Item().Border(1, Unit.Point).BorderColor(Colors.Green.Medium)
                                    .Background(Colors.White).Padding(10).Column(postColumn =>
                                {
                                    string fromLabel = Strings.Get("From", "");
                                    string atLabel = Strings.Get("At", "");
                                    
                                    postColumn.Item().Background(Colors.Green.Lighten4).Padding(5).Text(text =>
                                    {
                                        text.Span(fromLabel).SemiBold().FontColor(Colors.Green.Darken2);
                                        text.Span(post.Username);
                                        text.Span(" | " + atLabel).SemiBold().FontColor(Colors.Green.Darken2);
                                        text.Span(post.Timestamp);
                                    });

                                    postColumn.Item().PaddingTop(8);
                                    RenderFormattedTextWithQuotes(postColumn, post.PostText, exportDir);
                                });

                                column.Item().PaddingBottom(5);
                            }
                        }

                        // Private Messages
                        if (privateMessages != null && privateMessages.Count > 0)
                        {
                            column.Item().PageBreak();
                            currentTopicTitle = "Private Nachrichten";
                            column.Item().Background(Colors.Blue.Lighten3).Padding(10)
                                .Text("Private Nachrichten")
                                .FontSize(16).SemiBold().FontColor(Colors.Blue.Darken3);

                            foreach (var pm in privateMessages)
                            {
                                column.Item().Border(1, Unit.Point).BorderColor(Colors.Blue.Medium)
                                    .Background(Colors.White).Padding(10).Column(pmColumn =>
                                {
                                    string fromInfo = pm.From + (!string.IsNullOrEmpty(pm.FromEmail) ? $" ({pm.FromEmail})" : "");
                                    string toInfo = pm.To + (!string.IsNullOrEmpty(pm.ToEmail) ? $" ({pm.ToEmail})" : "");
                                    
                                    pmColumn.Item().Background(Colors.Blue.Lighten4).Padding(5).Text(text =>
                                    {
                                        text.Span("Von: ").SemiBold();
                                        text.Span(fromInfo);
                                        text.Span(" → An: ").SemiBold();
                                        text.Span(toInfo);
                                        text.Span($"\nBetreff: ").SemiBold();
                                        text.Span(pm.Subject);
                                        text.Span($"\nAm: ").SemiBold();
                                        text.Span(pm.Timestamp);
                                    });

                                    pmColumn.Item().PaddingTop(8);
                                    RenderFormattedTextWithQuotes(pmColumn, pm.Text, exportDir);
                                });

                                column.Item().PaddingBottom(5);
                            }
                        }
                    });

                    page.Footer()
                        .AlignCenter()
                        .DefaultTextStyle(style => style.FontSize(8).FontColor(Colors.Grey.Darken1))
                        .Text(x =>
                        {
                            x.Span("Seite ");
                            x.CurrentPageNumber();
                            x.Span(" von ");
                            x.TotalPages();
                        });
                });
            })
            .GeneratePdf(outputPath);
        }

        private void RenderFormattedTextWithQuotes(ColumnDescriptor column, string html, string exportDir)
        {
            // Process text
            string text = HttpUtility.HtmlDecode(html);
            text = bbCodeProcessor.ProcessBBCommands(text);

            // Extract and render quote boxes separately
            var quoteMatches = System.Text.RegularExpressions.Regex.Matches(text, @"<div class='quote-box'[^>]*>(.*?)</div>", System.Text.RegularExpressions.RegexOptions.Singleline);
            
            if (quoteMatches.Count > 0)
            {
                int lastIndex = 0;
                foreach (System.Text.RegularExpressions.Match match in quoteMatches)
                {
                    // Render text before quote
                    if (match.Index > lastIndex)
                    {
                        string beforeQuote = text.Substring(lastIndex, match.Index - lastIndex);
                        RenderPlainText(column, beforeQuote);
                    }

                    // Render quote box
                    string quoteContent = match.Groups[1].Value;
                    column.Item().Background(Colors.Green.Lighten4).BorderLeft(4, Unit.Point)
                        .BorderColor(Colors.Green.Medium).Padding(8)
                        .Column(quoteColumn =>
                        {
                            RenderPlainText(quoteColumn, quoteContent);
                        });

                    lastIndex = match.Index + match.Length;
                }

                // Render remaining text
                if (lastIndex < text.Length)
                {
                    string remaining = text.Substring(lastIndex);
                    RenderPlainText(column, remaining);
                }
            }
            else
            {
                RenderPlainText(column, text);
            }
        }

        private void RenderPlainText(ColumnDescriptor column, string html)
        {
            string text = html
                .Replace("<br>", "\n")
                .Replace("<br/>", "\n")
                .Replace("<br />", "\n")
                .Replace("</p>", "\n\n")
                .Replace("</div>", "\n");

            text = HttpUtility.HtmlDecode(text);
            text = System.Text.RegularExpressions.Regex.Replace(text, @"<[^>]+>", "");
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\n{3,}", "\n\n");
            text = text.Trim();

            if (!string.IsNullOrWhiteSpace(text))
            {
                column.Item().DefaultTextStyle(style => style.FontSize(9).LineHeight(1.4f)).Text(text);
            }
        }
    }
}
