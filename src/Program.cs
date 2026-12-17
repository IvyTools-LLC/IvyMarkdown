using System.Diagnostics;
using System.Text;
using IvyPdf;
using IvyPdf.Layout;

namespace IvyMarkdown;

internal static class Program
{
    internal const string Help = """
        IvyMarkdown — PDF to Markdown
        Usage: ivymarkdown input.pdf [output.md] [options]
          --stdout                Write Markdown to stdout instead of a file
          --pages 1,3-5            Export selected physical pages (one-based)
          --remove-header-footer  Exclude detected running headers and footers
          --ocr none|images|pages Default: none. Pages replaces the text layer with OCR
          --help                  Show this help
          --version               Show the tool version
        Without an output path, writes input.md. Existing output files are replaced.
        Use -- before a filename beginning with a dash. Processing stays on this machine.
        Free for development, testing and evaluation. Production use requires an
        appropriate IvyPdf license. No activation or license key is required.
        Exit codes: 0 success; 2 arguments; 3 input/output; 4 conversion.
        """;

    public static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] is "--help" or "-h") { Console.WriteLine(Help); return 0; }
        if (args.Length == 1 && args[0] == "--version")
        {
            Console.WriteLine(typeof(Program).Assembly.GetName().Version); return 0;
        }
        Arguments options;
        try { options = Arguments.Parse(args); }
        catch (ArgumentException e) { Console.Error.WriteLine(e.Message); Console.Error.WriteLine(Help); return 2; }
        try
        {
            if (!File.Exists(options.Input)) throw new FileNotFoundException("Input PDF not found.", options.Input);
            License.SetStatus(LicenseStatus.Community);
            var clock = Stopwatch.StartNew();
            string markdown = Convert(options);
            if (options.Output == null)
            {
                Console.OutputEncoding = new UTF8Encoding(false);
                Console.Write(markdown);
            }
            else
            {
                // Finish conversion before touching the destination; replace from the same directory.
                string temporary = options.Output + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(temporary, markdown, new UTF8Encoding(false));
                    File.Move(temporary, options.Output, overwrite: true);
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }
            Console.Error.WriteLine($"Converted in {clock.Elapsed.TotalSeconds:F1}s.");
            return 0;
        }
        catch (ArgumentException e) { Console.Error.WriteLine(e.Message); return 2; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { Console.Error.WriteLine(e.Message); return 3; }
        catch (Exception e) { Console.Error.WriteLine($"Conversion failed: {e.Message}"); return 4; }
    }

    internal static string Convert(Arguments args)
    {
        var read = new PdfReadOptions
        {
            OCR = args.Ocr != "none",
            ReadImages = args.Ocr == "images",
            OcrSource = args.Ocr == "pages" ? OcrSource.Pages : OcrSource.Images,
            OcrPages = args.Pages.Length == 0 ? null : args.Pages
        };
        using var document = IvyDocumentReader.ReadPdf(args.Input, read);
        var parser = new PdfParser(document);
        if (args.Pages.Any(page => page > parser.GetPageCount()))
            throw new ArgumentException($"--pages exceeds the document's {parser.GetPageCount()} pages.");
        if (!parser.AllTokens.Any(t => !string.IsNullOrWhiteSpace(t.Text)))
            throw new InvalidOperationException("No text found. Try --ocr pages for scanned or outlined text.");
        parser.BuildLayout(new LayoutOptions
        {
            RequireModels = true,
            ModelDirectory = Path.Combine(AppContext.BaseDirectory, "layout-models")
        });
        if (args.RemoveHeaderFooter) parser.FilterBody();
        return parser.ToMarkdown(pages: args.Pages);
    }
}
