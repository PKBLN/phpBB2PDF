using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using PHPBB2PDF.Localization;

namespace PHPBB2PDF
{
    public class BBCodeProcessor
    {
        private int quoteDepth = 0;
        private Dictionary<int, string> quoteColors = new Dictionary<int, string>
        {
            { 0, "#e8f5e9" }, // Light green
            { 1, "#f3e5f5" }, // Light purple  
            { 2, "#e3f2fd" }, // Light blue
            { 3, "#fff3e0" }, // Light orange
            { 4, "#fce4ec" }  // Light pink
        };

        public string ProcessBBCommands(string post)
        {
            quoteDepth = 0;
            
            // Remove ALL BBCode IDs from ALL tags (quote:id, i:id, b:id, *:id, /m:id etc.)
            post = Regex.Replace(post, @"\[([a-z*]+):([^\]]+)\]", "[$1]", RegexOptions.IgnoreCase);
            post = Regex.Replace(post, @"\[/([a-z*]+):([^\]]+)\]", "[/$1]", RegexOptions.IgnoreCase);
            post = Regex.Replace(post, @"\[/m:([^\]]+)\]", "", RegexOptions.IgnoreCase); // Remove /m: tags
            post = Regex.Replace(post, @"\[quote=""([^""]*?)"":([^\]]+)\]", "[quote=\"$1\"]", RegexOptions.IgnoreCase);
            
            // Process quotes with styled div boxes
            post = ProcessQuotes(post);
            
            // Process other BB codes
            post = ProcessUrls(post);
            post = ProcessImages(post);
            post = ProcessFormatting(post);
            
            return post;
        }

        private string ProcessQuotes(string post)
        {
            // Process quotes with proper nesting
            int maxIterations = 20;
            int iteration = 0;
            
            while (post.Contains("[quote") && iteration < maxIterations)
            {
                iteration++;
                int startIdx = post.IndexOf("[quote");
                if (startIdx == -1) break;
                
                int endBracket = post.IndexOf(']', startIdx);
                if (endBracket == -1) break;
                
                string quoteTag = post.Substring(startIdx, endBracket - startIdx + 1);
                string username = "";
                
                // Extract username if present
                Match usernameMatch = Regex.Match(quoteTag, @"\[quote=""([^""]+)""\]", RegexOptions.IgnoreCase);
                if (usernameMatch.Success)
                {
                    username = usernameMatch.Groups[1].Value;
                }
                
                // Find matching closing tag
                int closeIdx = FindMatchingQuoteClose(post, endBracket + 1);
                if (closeIdx == -1) break;
                
                string quoteContent = post.Substring(endBracket + 1, closeIdx - endBracket - 1);
                string color = quoteColors[quoteDepth % quoteColors.Count];
                
                string quoteLabel = string.IsNullOrEmpty(username) 
                    ? Strings.Get("Quote", "") 
                    : Strings.Get("Quote", username);
                
                string styledQuote = $"<div class='quote-box' style='background-color: {color}; border-left: 4px solid #5a8f29; padding: 10px; margin: 10px 0; border-radius: 4px;'><strong style='color: #2d5016;'>{quoteLabel}</strong><br>{quoteContent}</div>";
                
                // Find end of [/quote] tag
                int quoteEndTagEnd = post.IndexOf(']', closeIdx);
                if (quoteEndTagEnd == -1) break;
                quoteEndTagEnd++;
                
                // Replace the entire quote block
                post = post.Substring(0, startIdx) + styledQuote + post.Substring(quoteEndTagEnd);
                
                quoteDepth++;
            }
            
            return post;
        }

        private int FindMatchingQuoteClose(string post, int startFrom)
        {
            int depth = 1;
            int idx = startFrom;
            
            while (idx < post.Length && depth > 0)
            {
                int nextOpen = post.IndexOf("[quote", idx, StringComparison.OrdinalIgnoreCase);
                int nextClose = post.IndexOf("[/quote]", idx, StringComparison.OrdinalIgnoreCase);
                
                if (nextClose == -1) return -1;
                
                if (nextOpen != -1 && nextOpen < nextClose)
                {
                    depth++;
                    idx = nextOpen + 6;
                }
                else
                {
                    depth--;
                    if (depth == 0) return nextClose;
                    idx = nextClose + 8;
                }
            }
            
            return -1;
        }

        private string ProcessUrls(string post)
        {
            // [url=...]...[/url]
            post = Regex.Replace(post, @"\[url=([^\]]+)\]([^\[]+)\[/url\]", "<a href='$1'>$2</a>", RegexOptions.IgnoreCase);
            // [url]...[/url]
            post = Regex.Replace(post, @"\[url\]([^\[]+)\[/url\]", "<a href='$1'>$1</a>", RegexOptions.IgnoreCase);
            return post;
        }

        private string ProcessImages(string post)
        {
            post = Regex.Replace(post, @"\[img\]([^\[]+)\[/img\]", "<img src='$1' alt='image' style='max-width: 100%; height: auto;'>", RegexOptions.IgnoreCase);
            return post;
        }

        private string ProcessFormatting(string post)
        {
            // Bold
            post = Regex.Replace(post, @"\[b\](.*?)\[/b\]", "<b>$1</b>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            // Italic
            post = Regex.Replace(post, @"\[i\](.*?)\[/i\]", "<i>$1</i>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            // Underline
            post = Regex.Replace(post, @"\[u\](.*?)\[/u\]", "<u>$1</u>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            // Size
            post = Regex.Replace(post, @"\[size=[^\]]+\](.*?)\[/size\]", "<span style='font-size: 1.2em;'>$1</span>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            // Color
            post = Regex.Replace(post, @"\[color=([^\]]+)\](.*?)\[/color\]", "<span style='color: $1;'>$2</span>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            // Lists
            post = Regex.Replace(post, @"\[list\]", "<ul>", RegexOptions.IgnoreCase);
            post = Regex.Replace(post, @"\[/list\]", "</ul>", RegexOptions.IgnoreCase);
            post = Regex.Replace(post, @"\[\*\]", "<li>", RegexOptions.IgnoreCase);
            
            return post;
        }
    }
}
