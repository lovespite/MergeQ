using SkiaSharp;

namespace MergeQ;

public sealed class ImageMerger
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".jfif",
        ".webp", ".bmp", ".gif", ".ico",
        ".avif", ".heif", ".heic",
        ".tiff", ".tif",
        ".wbmp", ".dng"
    };

    private readonly CliOptions _options;

    public ImageMerger(CliOptions options)
    {
        _options = options;
    }

    public int Run()
    {
        var files = DiscoverImages();
        if (files.Count == 0)
        {
            Console.Error.WriteLine($"Error: no supported image files found in \"{_options.InputDir}\"");
            return 1;
        }

        files.Sort(string.CompareOrdinal);

        // Pass 1: measure and compute target width
        var originals = new List<(string FilePath, int Width, int Height)>();

        foreach (var file in files)
        {
            try
            {
                using var bitmap = SKBitmap.Decode(file);
                if (bitmap == null)
                {
                    Console.Error.WriteLine($"Warning: skipping \"{file}\": unable to decode");
                    continue;
                }
                originals.Add((file, bitmap.Width, bitmap.Height));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Warning: skipping \"{file}\": {ex.Message}");
            }
        }

        if (originals.Count == 0)
        {
            Console.Error.WriteLine($"Error: no valid images to merge in \"{_options.InputDir}\"");
            return 1;
        }

        if (originals.Count == 1)
            Console.Error.WriteLine("Warning: only 1 valid image found; output will be the image itself at the requested width");

        // Determine target width: user-specified or widest original
        int canvasWidth = _options.MaxWidth > 0 ? _options.MaxWidth : originals.Max(o => o.Width);

        // Compute scaled dimensions for every image
        var entries = new List<(string FilePath, int ScaledWidth, int ScaledHeight)>();
        foreach (var (filePath, w, h) in originals)
        {
            float scale = (float)canvasWidth / w;
            int newW = canvasWidth;
            int newH = (int)(h * scale);
            entries.Add((filePath, newW, newH));
        }

        int totalHeight = entries.Sum(e => e.ScaledHeight);

        // Pass 2: render
        SKEncodedImageFormat format = ResolveFormat();
        using var surface = SKSurface.Create(new SKImageInfo(canvasWidth, totalHeight));
        if (surface == null)
        {
            Console.Error.WriteLine("Error: failed to create output surface");
            return 1;
        }

        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        int currentY = 0;
        int index = 0;
        foreach (var (filePath, scaledWidth, scaledHeight) in entries)
        {
            index++;
            Console.Error.WriteLine($"Processing {index}/{entries.Count}: {Path.GetFileName(filePath)} ({scaledWidth}x{scaledHeight})");

            try
            {
                using var bitmap = SKBitmap.Decode(filePath);
                if (bitmap == null)
                {
                    Console.Error.WriteLine($"Warning: skipping \"{filePath}\": unable to decode on second pass");
                    continue;
                }

                if (bitmap.Width != scaledWidth || bitmap.Height != scaledHeight)
                {
                    var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
                    using var resized = bitmap.Resize(new SKSizeI(scaledWidth, scaledHeight), sampling);
                    canvas.DrawBitmap(resized, 0, currentY, sampling);
                }
                else
                {
                    var sampling = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
                    canvas.DrawBitmap(bitmap, 0, currentY, sampling);
                }

                currentY += scaledHeight;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Warning: skipping \"{filePath}\": {ex.Message}");
                continue;
            }
        }

        // Encode and save
        using var image = surface.Snapshot();
        using var data = image.Encode(format, _options.Quality);
        if (data == null)
        {
            Console.Error.WriteLine("Error: failed to encode output image");
            return 1;
        }

        using var stream = File.Open(_options.OutputPath, FileMode.Create);
        data.SaveTo(stream);

        Console.WriteLine($"Merged {entries.Count} images -> {_options.OutputPath} ({canvasWidth}x{totalHeight})");
        return 0;
    }

    private List<string> DiscoverImages()
    {
        var option = _options.NoRecurse ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories;
        var allFiles = Directory.EnumerateFiles(_options.InputDir, "*", option);
        return allFiles
            .Where(f => SupportedExtensions.Contains(Path.GetExtension(f)))
            .ToList();
    }

    private SKEncodedImageFormat ResolveFormat()
    {
        // Explicit --format flag takes priority
        if (_options.Format is "jpg" or "jpeg")
            return SKEncodedImageFormat.Jpeg;
        if (_options.Format is "webp")
            return SKEncodedImageFormat.Webp;
        if (_options.Format is "bmp")
            return SKEncodedImageFormat.Bmp;
        if (_options.Format is "png")
            return SKEncodedImageFormat.Png;

        // Fall back to output file extension
        var ext = Path.GetExtension(_options.OutputPath).TrimStart('.').ToLowerInvariant();
        return ext switch
        {
            "jpg" or "jpeg" => SKEncodedImageFormat.Jpeg,
            "webp" => SKEncodedImageFormat.Webp,
            "bmp" => SKEncodedImageFormat.Bmp,
            _ => SKEncodedImageFormat.Png
        };
    }
}
