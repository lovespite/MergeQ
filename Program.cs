namespace MergeQ;

public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            CliOptions options;
            try
            {
                options = CliOptions.Parse(args);
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                Console.Error.WriteLine("Run with --help for usage.");
                return 1;
            }

            if (options.ShowHelp)
            {
                Console.WriteLine(CliOptions.HelpText);
                return 0;
            }

            if (string.IsNullOrWhiteSpace(options.InputDir))
            {
                Console.Error.WriteLine("Error: --input <directory> is required.");
                Console.Error.WriteLine("Run with --help for usage.");
                return 1;
            }

            if (!Directory.Exists(options.InputDir))
            {
                Console.Error.WriteLine($"Error: directory not found: \"{options.InputDir}\"");
                return 1;
            }

            if (options.MaxWidth < 0)
            {
                Console.Error.WriteLine("Error: --max-width must be >= 0");
                return 1;
            }

            if (options.Quality is < 1 or > 100)
            {
                Console.Error.WriteLine("Error: --quality must be 1-100");
                return 1;
            }

            var validFormats = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "png", "jpg", "jpeg", "webp", "bmp" };
            if (!validFormats.Contains(options.Format))
            {
                Console.Error.WriteLine($"Error: unsupported format \"{options.Format}\". Use: png, jpg, webp, bmp");
                return 1;
            }

            var merger = new ImageMerger(options);
            return merger.Run();
        }
        catch (OutOfMemoryException)
        {
            Console.Error.WriteLine("Error: out of memory. Try using --max-width to reduce image dimensions.");
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }
}
