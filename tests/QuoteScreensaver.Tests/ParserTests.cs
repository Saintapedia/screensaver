using QuoteScreensaver.Services;

namespace QuoteScreensaver.Tests;

public class CsvParserTests
{
    [Fact]
    public void Splits_simple_rows()
    {
        var rows = CsvParser.Parse("a,b\nc,d\n");
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { "a", "b" }, rows[0]);
        Assert.Equal(new[] { "c", "d" }, rows[1]);
    }

    [Fact]
    public void Quoted_field_keeps_commas_and_doubled_quotes()
    {
        var rows = CsvParser.Parse("\"He said, \"\"go forth\"\" and they went.\",Traditional");
        Assert.Single(rows);
        Assert.Equal("He said, \"go forth\" and they went.", rows[0][0]);
        Assert.Equal("Traditional", rows[0][1]);
    }

    [Fact]
    public void Quoted_field_may_span_lines()
    {
        var rows = CsvParser.Parse("\"line one\nline two\",Author\r\nnext,row");
        Assert.Equal(2, rows.Count);
        Assert.Equal("line one\nline two", rows[0][0]);
        Assert.Equal("Author", rows[0][1]);
        Assert.Equal(new[] { "next", "row" }, rows[1]);
    }

    [Fact]
    public void Skips_comments_blank_lines_and_bom()
    {
        var rows = CsvParser.Parse("﻿# comment with \"a quote\n\na,b\r\n# another\nc,d");
        Assert.Equal(2, rows.Count);
        Assert.Equal("a", rows[0][0]);
        Assert.Equal("c", rows[1][0]);
    }

    [Fact]
    public void Trailing_comma_means_empty_last_field()
    {
        Assert.Equal(new[] { "Quote with no author", "" }, CsvParser.Parse("Quote with no author,")[0]);
        Assert.Equal(new[] { "x", "" }, CsvParser.Parse("x,\ny,z")[0]);
    }

    [Fact]
    public void Unterminated_quote_does_not_swallow_following_rows()
    {
        var rows = CsvParser.Parse("\"broken start,Author\nsecond,row\n");
        Assert.Equal(2, rows.Count);
        Assert.Equal("\"broken start", rows[0][0]);
        Assert.Equal(new[] { "second", "row" }, rows[1]);
    }
}

public class QuoteParserCsvTests
{
    [Fact]
    public void Header_row_is_skipped()
    {
        var quotes = QuoteParser.ParseCsv("Quote,Author\n\"Be kind.\",Someone\n", "set");
        var q = Assert.Single(quotes);
        Assert.Equal("Be kind.", q.Text);
        Assert.Equal("Someone", q.Author);
        Assert.Equal("set", q.SourceName);
    }

    [Theory]
    [InlineData("The author of life has conquered death.,St. Example")]
    [InlineData("\"A quote is only a text until it is lived.\",Nobody")]
    public void First_row_that_merely_mentions_a_header_word_is_kept(string firstRow)
    {
        var quotes = QuoteParser.ParseCsv(firstRow + "\nSecond quote,Other\n", "set");
        Assert.Equal(2, quotes.Count);
    }

    [Fact]
    public void Works_without_a_header()
    {
        var quotes = QuoteParser.ParseCsv("First,A\nSecond,B", "set");
        Assert.Equal(2, quotes.Count);
        Assert.Equal("A", quotes[0].Author);
    }

    [Fact]
    public void Source_column_is_read_and_shown_in_attribution()
    {
        var quotes = QuoteParser.ParseCsv(
            "Quote,Author,Source\n\"Late have I loved You.\",St. Augustine,Confessions X.27\nNo source,Someone\n", "set");

        Assert.Equal("Confessions X.27", quotes[0].Source);
        Assert.Equal("“Late have I loved You.”\n— St. Augustine, Confessions X.27", quotes[0].GetDisplayText(true));
        Assert.Equal("“Late have I loved You.”", quotes[0].GetDisplayText(false));
        Assert.Equal("", quotes[1].Source);
        Assert.Equal("“No source”\n— Someone", quotes[1].GetDisplayText(true));
    }

    [Fact]
    public void Header_columns_may_be_in_any_order_with_extras()
    {
        var quotes = QuoteParser.ParseCsv("Author,Tags,Quote\nSeneca,stoic,\"Luck is preparation.\"\n", "set");
        var q = Assert.Single(quotes);
        Assert.Equal("Luck is preparation.", q.Text);
        Assert.Equal("Seneca", q.Author);
    }

    [Fact]
    public void Quote_only_file_has_no_authors()
    {
        var quotes = QuoteParser.ParseCsv("Quote\nBe the change.\nStart now.\n", "set");
        Assert.Equal(2, quotes.Count);
        Assert.All(quotes, q => Assert.False(q.HasAuthor));
    }

    [Fact]
    public void Comment_rows_and_empty_authors_are_handled()
    {
        var quotes = QuoteParser.ParseCsv("Quote,Author\n# ---- Saints ----\n\"Joy.\",St. Teresa\nNo author here,\n", "set");
        Assert.Equal(2, quotes.Count);
        Assert.False(quotes[1].HasAuthor);
    }
}

public class QuoteParserTxtTests
{
    [Theory]
    [InlineData("Every day is a gift. -- Unknown", "Every day is a gift.", "Unknown")]
    [InlineData("\"Pray, hope, and don't worry.\" — St. Padre Pio", "Pray, hope, and don't worry.", "St. Padre Pio")]
    [InlineData("A quote – Author Name", "A quote", "Author Name")]
    [InlineData("A quote - Martin Luther King Jr.", "A quote", "Martin Luther King Jr.")]
    public void Author_separators(string line, string text, string author)
    {
        var q = Assert.Single(QuoteParser.ParseTxt(line, "set"));
        Assert.Equal(text, q.Text);
        Assert.Equal(author, q.Author);
    }

    [Fact]
    public void Splits_at_the_last_separator_so_dashes_inside_the_quote_survive()
    {
        var q = Assert.Single(QuoteParser.ParseTxt(
            "To have courage for whatever comes in life — everything lies in that. -- St. Teresa of Ávila", "set"));
        Assert.Equal("To have courage for whatever comes in life — everything lies in that.", q.Text);
        Assert.Equal("St. Teresa of Ávila", q.Author);

        q = Assert.Single(QuoteParser.ParseTxt("Work - then rest - Anonymous", "set"));
        Assert.Equal("Work - then rest", q.Text);
        Assert.Equal("Anonymous", q.Author);
    }

    [Theory]
    [InlineData("Keep going — you're closer than you think.")]
    [InlineData("Is this the end - or the beginning?")]
    [InlineData("No separator at all.")]
    public void Sentence_tail_is_not_mistaken_for_an_author(string line)
    {
        var q = Assert.Single(QuoteParser.ParseTxt(line, "set"));
        Assert.Equal(line, q.Text);
        Assert.False(q.HasAuthor);
    }

    [Fact]
    public void Skips_comments_and_blank_lines()
    {
        var quotes = QuoteParser.ParseTxt("# heading\r\n\r\nOne.\r\n   \r\n# more\r\nTwo.\r\n", "set");
        Assert.Equal(new[] { "One.", "Two." }, quotes.Select(q => q.Text));
    }

    [Theory]
    [InlineData("\"Wrapped\"", "Wrapped")]
    [InlineData("“Curly”", "Curly")]
    [InlineData("\"Go,\" he said, \"now.\"", "\"Go,\" he said, \"now.\"")]
    [InlineData("He said \"go\"", "He said \"go\"")]
    public void Strips_only_a_single_wrapping_pair_of_quotes(string input, string expected) =>
        Assert.Equal(expected, QuoteParser.StripOuterQuotes(input));
}

/// <summary>Every quote pack shipped in the repository must load cleanly.</summary>
public class BundledQuoteFileTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "QuoteScreensaver.csproj")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found");
    }

    public static IEnumerable<object[]> QuoteFiles() =>
        new[] { "quotes", "Resources" }
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(RepoRoot(), folder)))
            .Where(f => f.EndsWith(".csv") || f.EndsWith(".txt"))
            .Select(f => new object[] { Path.GetRelativePath(RepoRoot(), f) });

    [Theory]
    [MemberData(nameof(QuoteFiles))]
    public void Pack_loads_with_clean_rows(string relativePath)
    {
        var set = new LocalQuoteLoader().LoadFile(Path.Combine(RepoRoot(), relativePath));

        Assert.NotEmpty(set.Quotes);
        Assert.All(set.Quotes, q =>
        {
            Assert.False(string.IsNullOrWhiteSpace(q.Text));
            Assert.DoesNotContain('\n', q.Text);
            Assert.False(q.Text.StartsWith('#'), $"comment row loaded as a quote: {q.Text}");
            Assert.True(q.Author.Length <= 80, $"suspicious author: {q.Author}");
        });
    }

    [Theory]
    [InlineData("quotes/catholic_saints.csv")]
    [InlineData("quotes/church_fathers.csv")]
    [InlineData("quotes/scripture.csv")]
    [InlineData("quotes/virtues_and_wisdom.csv")]
    [InlineData("quotes/western_civilization.csv")]
    [InlineData("quotes/faith_inspiration.csv")]
    public void Saintapedia_packs_attribute_every_quote_and_repeat_none(string relativePath)
    {
        var set = new LocalQuoteLoader().LoadFile(Path.Combine(RepoRoot(), relativePath));

        Assert.All(set.Quotes, q => Assert.True(q.HasAuthor, $"no author: {q.Text}"));

        var repeated = set.Quotes.GroupBy(q => QuoteSetManager.DedupKey(q.Text))
                                 .Where(g => g.Count() > 1)
                                 .Select(g => g.First().Text);
        Assert.Empty(repeated);
    }
}
