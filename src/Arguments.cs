namespace IvyMarkdown;

internal sealed record Arguments(string Input, string? Output, int[] Pages, string Ocr, bool RemoveHeaderFooter)
{
    public static Arguments Parse(string[] args)
    {
        var positional = new List<string>();
        int[] pages = [];
        string ocr = "none";
        bool stdout = false, remove = false, literal = false;
        for (int i = 0; i < args.Length; i++)
        {
            string value = args[i];
            if (!literal && value == "--") { literal = true; continue; }
            if (literal || !value.StartsWith('-')) { positional.Add(value); continue; }
            switch (value)
            {
                case "--stdout": stdout = true; break;
                case "--remove-header-footer": remove = true; break;
                case "--pages": pages = ParsePages(Next()); break;
                case "--ocr":
                    ocr = Next().ToLowerInvariant();
                    if (ocr is not ("none" or "images" or "pages")) throw new ArgumentException("--ocr expects none, images or pages.");
                    break;
                default: throw new ArgumentException($"Unknown option: {value}");
            }
            string Next() => ++i < args.Length ? args[i] : throw new ArgumentException($"Missing value for {value}.");
        }
        if (positional.Count is < 1 or > 2) throw new ArgumentException("Supply an input PDF and optionally an output Markdown path.");
        if (stdout && positional.Count == 2) throw new ArgumentException("Use either an output path or --stdout.");
        string input = Path.GetFullPath(positional[0]);
        string? output = stdout ? null : Path.GetFullPath(positional.Count == 2 ? positional[1] : Path.ChangeExtension(input, ".md"));
        if (string.Equals(input, output, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new ArgumentException("The output path must differ from the input PDF.");
        return new(input, output, pages, ocr, remove);
    }

    internal static int[] ParsePages(string text)
    {
        var result = new SortedSet<int>();
        foreach (string part in text.Split(','))
        {
            string[] range = part.Split('-');
            if (range.Length is < 1 or > 2 || !int.TryParse(range[0], out int start) || start < 1 ||
                !int.TryParse(range[^1], out int end) || end < start || end > 100000)
                throw new ArgumentException("--pages expects one-based page numbers or ranges, for example 1,3-5 (maximum 100000).");
            for (int page = start; page <= end; page++) result.Add(page);
        }
        return result.ToArray();
    }
}
