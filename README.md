# MergeQ

Merge multiple images into one long vertical image. All images are scaled to the same uniform width (maintaining aspect ratio) and stacked vertically.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio 2022+ with C++ build tools (for AOT publish only)

## Build

```bash
dotnet build -c Release
```

## AOT Publish

```bash
# Requires VS C++ linker. Run from Developer PowerShell, or add vswhere to PATH:
# $env:Path = "C:\Program Files (x86)\Microsoft Visual Studio\Installer;" + $env:Path

dotnet publish -c Release -r win-x64 --self-contained -o ./publish
```

The publish output includes `MergeQ.exe` and `libSkiaSharp.dll` — no .NET runtime required.

## Usage

```
MergeQ --input <directory> [options]
```

| Option | Short | Description |
|---|---|---|
| `--input` | `-i` | Source directory to scan for images **(required)** |
| `--output` | `-o` | Output file path (default: `merged.png`) |
| `--max-width` | `-w` | Maximum width in pixels (default: widest input image) |
| `--format` | `-f` | Output format: `png`, `jpg`, `webp`, `bmp` (default: inferred from output extension) |
| `--quality` | `-q` | JPEG/WebP quality 1–100 (default: 90) |
| `--no-recurse` | — | Do not search subdirectories |
| `--help` | `-h` | Show help |

## Examples

```bash
# Merge all images in a folder, auto-detect width, output as PNG
MergeQ -i ./photos

# Specify output path and format
MergeQ -i ./screenshots -o result.jpg -f jpg -q 85

# Force all images to 1200px wide
MergeQ --input ./images --max-width 1200

# Only top-level images, no subdirectories
MergeQ -i ./images --no-recurse -o combined.webp -f webp
```

## Supported Input Formats

PNG, JPEG, WebP, BMP, GIF, ICO, TIFF, AVIF, HEIF/HEIC, DNG, WBMP.
