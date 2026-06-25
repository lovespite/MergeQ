namespace MergeQ;

public sealed record CliOptions
{
    public string InputDir { get; init; } = "";
    public string OutputPath { get; init; } = "merged.png";
    public int MaxWidth { get; init; }
    public string Format { get; init; } = "png";
    public int Quality { get; init; } = 90;
    public bool NoRecurse { get; init; }
    public bool ShowHelp { get; init; }

    public static CliOptions Parse(string[] args)
    {
        var options = new CliOptions();
        var positional = new List<string>();

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--input" or "-i":
                    options = options with { InputDir = NextArg(args, ref i, "--input") };
                    break;
                case "--output" or "-o":
                    options = options with { OutputPath = NextArg(args, ref i, "--output") };
                    break;
                case "--max-width" or "-w":
                    options = options with { MaxWidth = int.Parse(NextArg(args, ref i, "--max-width")) };
                    break;
                case "--format" or "-f":
                    options = options with { Format = NextArg(args, ref i, "--format").ToLowerInvariant() };
                    break;
                case "--quality" or "-q":
                    options = options with { Quality = int.Parse(NextArg(args, ref i, "--quality")) };
                    break;
                case "--no-recurse":
                    options = options with { NoRecurse = true };
                    break;
                case "--help" or "-h":
                    options = options with { ShowHelp = true };
                    break;
                default:
                    if (!args[i].StartsWith('-'))
                        positional.Add(args[i]);
                    else
                        throw new ArgumentException($"Unknown option: {args[i]}");
                    break;
            }
        }

        // Support positional arg for input directory
        if (positional.Count > 0 && options.InputDir.Length == 0)
            options = options with { InputDir = positional[0] };

        return options;
    }

    private static string NextArg(string[] args, ref int i, string optionName)
    {
        if (i + 1 >= args.Length)
            throw new ArgumentException($"Missing value for {optionName}");
        return args[++i];
    }

    public static readonly string HelpText = """
        MergeQ — Merge multiple images into one long vertical image.

        Usage:
          MergeQ --input <directory> [options]

        Options:
          --input, -i      Source directory to scan for images (required)
          --output, -o     Output file path (default: merged.png)
          --max-width, -w  Max width in pixels (default: widest input)
          --format, -f     Output format: png | jpg | webp | bmp (default: png)
          --quality, -q    JPEG/WebP quality 1-100 (default: 90)
          --no-recurse     Do not search subdirectories
          --help, -h       Show this help

        Examples:
          MergeQ -i ./photos -o result.jpg -f jpg -q 85
          MergeQ --input ./screenshots --max-width 1200
        """;
}
