// Services/CsvParser.cs
// RFC 4180-style CSV reader: quoted fields, doubled quotes, embedded commas and line breaks.
using System.Text;

namespace QuoteScreensaver.Services;

/// <summary>
/// Splits CSV text into rows of fields.
/// <list type="bullet">
///   <item>A field wrapped in double quotes may contain commas, line breaks and <c>""</c> (a literal quote).</item>
///   <item>Lines starting with <c>#</c> are comments and are skipped.</item>
///   <item>Blank lines are skipped. Both <c>\n</c> and <c>\r\n</c> line endings work.</item>
///   <item>An opening quote that is never closed is treated as a literal character
///         rather than swallowing the rest of the file.</item>
/// </list>
/// </summary>
internal static class CsvParser
{
    public static List<List<string>> Parse(string content)
    {
        var rows = new List<List<string>>();
        if (string.IsNullOrEmpty(content)) return rows;

        // Strip a UTF-8 byte-order mark if one survived decoding.
        int pos = content[0] == '﻿' ? 1 : 0;
        int n = content.Length;

        // Positions of opening quotes that turned out to have no closing quote.
        HashSet<int>? literalQuotes = null;

        var row = new List<string>();
        var field = new StringBuilder();

        while (pos < n)
        {
            // ── Start of a row: skip comment lines ────────────────────────────
            if (row.Count == 0 && field.Length == 0 && content[pos] == '#')
            {
                while (pos < n && content[pos] != '\n') pos++;
                if (pos < n) pos++;
                continue;
            }

            // ── Read one field ────────────────────────────────────────────────
            int fieldStart = pos;
            while (pos < n && (content[pos] == ' ' || content[pos] == '\t')) pos++;

            bool rowEnded = false;

            if (pos < n && content[pos] == '"' && literalQuotes?.Contains(pos) != true)
            {
                int openQuote = pos++;
                bool closed = false;

                while (pos < n)
                {
                    char c = content[pos++];
                    if (c != '"') { field.Append(c); continue; }
                    if (pos < n && content[pos] == '"') { field.Append('"'); pos++; continue; }
                    closed = true;
                    break;
                }

                if (!closed)
                {
                    // Unterminated quote: rewind and re-read this field as plain text.
                    (literalQuotes ??= new HashSet<int>()).Add(openQuote);
                    field.Clear();
                    pos = fieldStart;
                    continue;
                }

                // Anything between the closing quote and the next comma is kept as-is.
                rowEnded = ReadUnquoted(content, ref pos, field, trimTail: true);
            }
            else
            {
                pos = fieldStart;
                rowEnded = ReadUnquoted(content, ref pos, field, trimTail: false);
            }

            row.Add(field.ToString());
            field.Clear();

            if (rowEnded || pos >= n)
            {
                // A trailing comma at end of input still means one more (empty) field.
                if (!rowEnded && pos >= n && n > 0 && content[n - 1] == ',') row.Add(string.Empty);
                AddRow(rows, row);
                row = new List<string>();
            }
        }

        if (row.Count > 0) AddRow(rows, row);
        return rows;
    }

    /// <summary>
    /// Appends characters up to the next comma or line break. Consumes the delimiter.
    /// Returns true if the row ended (line break), false if a comma or end of input was hit.
    /// </summary>
    private static bool ReadUnquoted(string s, ref int pos, StringBuilder field, bool trimTail)
    {
        int startLen = field.Length;
        while (pos < s.Length)
        {
            char c = s[pos];
            if (c == ',') { pos++; Finish(); return false; }
            if (c == '\n') { pos++; Finish(); return true; }
            if (c == '\r')
            {
                pos++;
                if (pos < s.Length && s[pos] == '\n') pos++;
                Finish();
                return true;
            }
            field.Append(c);
            pos++;
        }
        Finish();
        return false;

        void Finish()
        {
            // After a quoted field, stray whitespace before the delimiter is not content.
            if (!trimTail) return;
            int end = field.Length;
            while (end > startLen && char.IsWhiteSpace(field[end - 1])) end--;
            field.Length = end;
        }
    }

    private static void AddRow(List<List<string>> rows, List<string> row)
    {
        // Skip blank lines (a single empty/whitespace field).
        if (row.Count == 0) return;
        if (row.Count == 1 && string.IsNullOrWhiteSpace(row[0])) return;
        rows.Add(row);
    }
}
