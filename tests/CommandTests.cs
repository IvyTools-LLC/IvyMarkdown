using IvyMarkdown;
using IvyPdf;
using Xunit;

public class CommandTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("3-1")]
    [InlineData("1,")]
    [InlineData("100001")]
    public void InvalidPagesAreRejected(string pages)
        => Assert.Throws<ArgumentException>(() => Arguments.ParsePages(pages));

    [Fact]
    public void PageRangesAreOrderedAndDeduplicated()
        => Assert.Equal(new[] { 1, 2, 3, 5 }, Arguments.ParsePages("5,1-3,2"));

    [Fact]
    public void ConflictingDestinationsAndInputOverwriteAreRejected()
    {
        Assert.Throws<ArgumentException>(() => Arguments.Parse(["a.pdf", "a.md", "--stdout"]));
        Assert.Throws<ArgumentException>(() => Arguments.Parse(["a.pdf", "a.pdf"]));
        Assert.Throws<ArgumentException>(() => Arguments.Parse(["a.pdf", "--ocr", "unknown"]));
    }

    [Fact]
    public void ModelBackedConversionMatchesSampleAndRestrictsPages()
    {
        License.SetStatus(LicenseStatus.Community);
        string input = Path.Combine(AppContext.BaseDirectory, "samples", "example.pdf");
        var args = Arguments.Parse([input, "--stdout"]);
        string actual = Program.Convert(args);
        string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "samples", "example.md"));
        Assert.Equal(expected.Replace("\r\n", "\n"), actual.Replace("\r\n", "\n"));
        string first = Program.Convert(args with { Pages = [1] });
        Assert.Contains("Business performance", first);
        Assert.DoesNotContain("## Page 2", first);
        Assert.Throws<ArgumentException>(() => Program.Convert(args with { Pages = [999] }));
    }
}
