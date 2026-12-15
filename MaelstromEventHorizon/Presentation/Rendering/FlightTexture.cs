using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaelstromEventHorizon.Application;

namespace MaelstromEventHorizon.Presentation.Rendering;

// A small, frozen mip chain keeps the fine panel lines and craters stable while
// rotating, even when the bonus stage switches WPF to bilinear sampling.
internal sealed class FlightTexture
{
    internal enum Material { Hull, Basalt, Stone, Iron, Steel }

    private readonly BitmapSource[] levels;

    internal FlightTexture(BitmapSource source, Material material)
    {
        BitmapSource full = Illuminate(Resize(source, 512), material);
        levels = material == Material.Hull
            ? [Resize(full, 128), Resize(full, 256), full]
            : [Resize(full, 32), Resize(full, 64), Resize(full, 128), Resize(full, 256), full];
    }

    internal BitmapSource Sample(double pixelWidth)
    {
        foreach (BitmapSource level in levels)
        {
            if (pixelWidth <= level.PixelWidth)
            {
                return level;
            }
        }

        return levels[^1];
    }

    internal static double PixelScale(GameView view)
    {
        double scale = Math.Min(view.ActualWidth / GameEngine.Width, view.ActualHeight / GameEngine.Height);
        return scale > 0 ? scale * VisualTreeHelper.GetDpi(view).DpiScaleX : 1;
    }

    private static BitmapSource Resize(BitmapSource source, int width)
    {
        if (source.PixelWidth <= width)
        {
            return source;
        }

        double scale = (double)width / source.PixelWidth;
        TransformedBitmap resized = new(source, new ScaleTransform(scale, scale));
        CachedBitmap result = new(resized, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        result.Freeze();
        return result;
    }

    private static BitmapSource Illuminate(BitmapSource source, Material material)
    {
        int width = source.PixelWidth;
        int height = source.PixelHeight;
        int stride = width * 4;
        byte[] pixels = new byte[stride * height];
        new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, stride, 0);
        bool hull = material == Material.Hull;
        bool steel = material == Material.Steel;
        int edge = Math.Max(1, width / 90);
        int shoulder = edge * 4;

        // Sample the original silhouette in the key and rim directions. Alpha
        // is left intact so even narrow gaps in the hull catch the light.
        double Exposure(int x, int y) => (uint)x < width && (uint)y < height
            ? 1 - pixels[y * stride + x * 4 + 3] / 255d
            : 1;

        (double red, double green, double blue) = material switch
        {
            Material.Hull => (1.12, 1.25, 1.38),
            Material.Basalt => (1.23, 1.09, .93),
            Material.Stone => (1.03, 1.12, 1.21),
            Material.Iron => (1.23, 1, .86),
            _ => (.72, 1.08, 1.45)
        };

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = y * stride + x * 4;
                byte alpha = pixels[i + 3];

                if (alpha == 0)
                {
                    pixels[i] = pixels[i + 1] = pixels[i + 2] = 0;
                    continue;
                }

                byte b = pixels[i], g = pixels[i + 1], r = pixels[i + 2];
                double light = 1 - (.44 * x / width + .56 * y / height);
                double key = .68 * Exposure(x - edge, y - edge) + .32 * Exposure(x - shoulder, y - shoulder);
                double rim = .6 * Exposure(x + edge, y + edge) + .4 * Exposure(x + shoulder, y + shoulder);
                double value = (.23 * r + .65 * g + .12 * b) / 255;
                double contrast = .82 + .4 * value;
                double shade = hull ? 1 : Math.Clamp((light - .25) * 1.9, 0, 1);
                double diffuse = (hull ? 1.18 : .36 + .78 * shade) * contrast;
                double cool = rim * (.4 + value) + (1 - shade) * .15;
                double warm = key * (.48 + value);

                if (steel)
                {
                    // Bloom around the four blue conduits on the steel panels.
                    cool += Conduit(x - 267, y - 135, .2) + Conduit(x - 199, y - 301, .3)
                        + Conduit(x - 429, y - 231, -.3) + Conduit(y - 390, x - 230, -.4);
                }

                if (steel || hull)
                {
                    // Keep the small power conduits and amber lamps emissive.
                    cool += Math.Max(0, Math.Min(b, g) - r) / 115d;
                    warm += Math.Max(0, r - b - 30) / 215d;
                }

                pixels[i] = Channel(b * diffuse * blue + 167 * cool + 60 * warm + 9, alpha);
                pixels[i + 1] = Channel(g * diffuse * green + 102 * cool + 92 * warm + 4, alpha);
                pixels[i + 2] = Channel(r * diffuse * red + 35 * cool + 118 * warm + 3, alpha);
            }
        }

        BitmapSource result = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, stride);
        result.Freeze();
        return result;
    }

    private static byte Channel(double value, byte alpha) => (byte)(Math.Min(value, 255) * (alpha / 255d));

    private static double Conduit(int x, int y, double slope)
    {
        double dx = x + slope * y;
        double falloff = 1 + dx * dx * .004 + y * y * .001;
        return 3.7 / (falloff * falloff);
    }
}
