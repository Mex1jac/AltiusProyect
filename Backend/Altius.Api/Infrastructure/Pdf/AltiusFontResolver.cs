using System.Collections.Concurrent;
using PdfSharp.Fonts;

namespace Altius.Api.Infrastructure.Pdf;

/// <summary>
/// Resolves the fonts used by the quote PDF. Windows system fonts are used
/// when available and common Linux font packages are used as a fallback,
/// because PDFsharp 6 no longer resolves platform fonts automatically.
/// </summary>
public sealed class AltiusFontResolver : IFontResolver
{
    private const string SansRegular = "AltiusSans#regular";
    private const string SansBold = "AltiusSans#bold";
    private const string MonoRegular = "AltiusMono#regular";
    private const string MonoBold = "AltiusMono#bold";

    private static readonly ConcurrentDictionary<string, byte[]> FontCache = new();

    public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic)
    {
        var isMono = familyName.Contains("Courier", StringComparison.OrdinalIgnoreCase) ||
                     familyName.Contains("Mono", StringComparison.OrdinalIgnoreCase);
        var faceName = isMono
            ? bold ? MonoBold : MonoRegular
            : bold ? SansBold : SansRegular;

        return new FontResolverInfo(faceName);
    }

    public byte[]? GetFont(string faceName) =>
        FontCache.GetOrAdd(faceName, LoadFace);

    private static byte[] LoadFace(string faceName)
    {
        var candidates = faceName switch
        {
            SansBold => new[]
            {
                FontPath("arialbd.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
                "/usr/share/fonts/dejavu/DejaVuSans-Bold.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"
            },
            MonoRegular => new[]
            {
                FontPath("cour.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf",
                "/usr/share/fonts/dejavu/DejaVuSansMono.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationMono-Regular.ttf"
            },
            MonoBold => new[]
            {
                FontPath("courbd.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSansMono-Bold.ttf",
                "/usr/share/fonts/dejavu/DejaVuSansMono-Bold.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationMono-Bold.ttf"
            },
            _ => new[]
            {
                FontPath("arial.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"
            }
        };

        var path = candidates.FirstOrDefault(File.Exists)
            ?? throw new InvalidOperationException(
                "No usable font was found to render the quote PDF. Install Arial, Liberation Sans or DejaVu Sans.");

        return File.ReadAllBytes(path);
    }

    private static string FontPath(string fileName) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), fileName);
}
