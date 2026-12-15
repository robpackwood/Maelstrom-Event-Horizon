using System.Windows;
using System.Windows.Media;

namespace MaelstromEventHorizon.Presentation.Rendering;

// Palette entries belong to the renderer, one per fixed sprite tint.
// Animate dimensions instead of allocating gradients with changing stops.
internal sealed class SpriteLighting
{
    private readonly Dictionary<Color, Light> palette = [];

    internal Light this[Color tint]
    {
        get
        {
            if (!palette.TryGetValue(tint, out Light? light))
            {
                light = new Light(tint);
                palette.Add(tint, light);
            }

            return light;
        }
    }

    internal sealed class Light
    {
        private readonly Brush halo;
        internal Brush Flare { get; }

        internal Light(Color color)
        {
            Color Tint(byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);

            RadialGradientBrush diffuse = new()
            {
                GradientStops =
                {
                    new GradientStop(Tint(218), 0),
                    new GradientStop(Tint(107), .33),
                    new GradientStop(Tint(32), .64),
                    new GradientStop(Tint(0), 1)
                }
            };
            diffuse.Freeze();
            halo = diffuse;

            RadialGradientBrush core = new()
            {
                GradientStops =
                {
                    new GradientStop(Colors.White, 0),
                    new GradientStop(Tint(245), .15),
                    new GradientStop(Tint(89), .41),
                    new GradientStop(Tint(0), 1)
                }
            };
            core.Freeze();
            Flare = core;
        }

        internal void DrawHalo(GameView view, DrawingContext dc, Point center, double radius)
        {
            double extent = radius * view.TransparentEffects.ReserveDisk(radius);

            if (extent > 0)
            {
                dc.DrawEllipse(halo, null, center, extent, extent);
            }
        }
    }
}
