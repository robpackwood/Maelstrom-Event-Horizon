using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Presentation.Drawing;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal sealed class ShipLighting
{
    private static readonly Brush JetBloom = Bloom(Color.FromRgb(26, 186, 255));
    private static readonly Brush LampBloom = Bloom(Color.FromRgb(255, 139, 30));
    private static readonly Brush Flash = Bloom(Color.FromRgb(152, 245, 255));
    private static readonly BitmapSource Jet = BuildJet();
    private readonly BitmapSource shield = BuildShield(Color.FromRgb(43, 195, 255));
    private readonly BitmapSource spawn = BuildShield(Color.FromRgb(42, 255, 151));
    private readonly BitmapSource mirror = BuildShield(Color.FromRgb(255, 157, 37));
    private readonly BitmapSource mirrorRim = BuildShield(Color.FromRgb(255, 157, 37), lattice: false);
    private readonly BitmapSource impactRim = BuildShield(Color.FromRgb(130, 241, 255), lattice: false);

    internal void DrawHull(DrawingContext dc, GameEngine game, BitmapSource texture, bool fallback)
    {
        Ship ship = game.Player;
        double time = game.TotalTime;
        double size = ship.Giant ? 80 : 72;
        // Match the three different hull silhouettes, including the vector fallback.
        var (wing, aft, nozzle, canopy, lampX, lampY) = (fallback, ship.Giant) switch
        {
            (true, _) => (11d, -9d, -17d, 10d, -7d, 12d),
            (_, true) => (11.6, -16d, -24d, 17.1, -3.9, 16.1),
            _ => (14.8, -14.4, -25.2, 11.6, -7.5, 15d)
        };
        double beat = Math.Sin(time * 7.5);
        double flicker = Math.Sin(time * 36) + .6 * Math.Sin(time * 57);

        if (ship.Thrusting)
        {
            double length = 35 + 16 * game.ThrustRamp + 3 * flicker;
            dc.DrawImage(Jet, new Rect(aft - length, -9, length + 2, 18));
            double side = 11 + 12 * game.ThrustRamp - flicker;
            dc.DrawImage(Jet, new Rect(nozzle - side, -wing - 6, side + 2, 12));
            dc.DrawImage(Jet, new Rect(nozzle - side, wing - 6, side + 2, 12));
        }

        dc.DrawImage(texture, new Rect(-size / 2, -size / 2, size, size));
        double flare = ship.Thrusting ? 10 + flicker : 5 + beat * .6;
        dc.DrawEllipse(JetBloom, null, new Point(aft, 0), flare * 1.6, flare);
        dc.DrawEllipse(JetBloom, null, new Point(nozzle, -wing), flare, flare);
        dc.DrawEllipse(JetBloom, null, new Point(nozzle, wing), flare, flare);
        dc.DrawEllipse(LampBloom, null, new Point(canopy, 0), 7 + beat, 6 + beat);

        if (game.VisualQuality > 0)
        {
            dc.DrawEllipse(ship.Giant ? JetBloom : LampBloom, null, new Point(lampX, -lampY), 4 + beat, 4 + beat);
            dc.DrawEllipse(LampBloom, null, new Point(lampX, lampY), 4 + beat, 4 + beat);
            dc.DrawEllipse(JetBloom, null, new Point(1, 0), 10, 8);
        }
    }

    internal void DrawShields(GameView view, DrawingContext dc)
    {
        GameEngine game = view.Game;
        Ship ship = game.Player;
        Point center = view.Pt(ship.Position);
        double radius = ship.VisualScale * (ship.Giant ? 38 : 34);
        double time = game.TotalTime;
        bool active = ship.Shielding || ship.SpawnShieldTime > 0;

        if (active)
        {
            bool spawning = ship.SpawnShieldTime > 0;
            double r = radius + 1.25 * Math.Sin(time * 8);
            DrawShell(dc, spawning ? spawn : shield, center, r);

            if (game.VisualQuality > 0)
            {
                DrawGlint(dc, center, r, time * 1.8);
            }
        }

        if (game.ReflectionShieldActive)
        {
            double r = radius + 6 * ship.VisualScale + 1.75 * Math.Sin(time * 7);
            DrawShell(dc, active ? mirrorRim : mirror, center, r);
            DrawGlint(dc, center, r, -time * 2);
            DrawGlint(dc, center, r, -time * 2 + Math.PI);
        }

        if (game.ShieldImpactTime > 0)
        {
            double power = Math.Clamp(game.ShieldImpactTime / .42, 0, 1);
            double r = radius + 24 * (1 - power);
            dc.PushOpacity(power);
            DrawShell(dc, impactRim, center, r);
            Point impact = view.Pt(game.ShieldImpactPoint);
            dc.DrawEllipse(Flash, null, impact, 27, 27);
            dc.DrawEllipse(Flash, null, impact, 44, 3);
            dc.DrawEllipse(Brushes.White, null, impact, 3, 3);
            dc.Pop();
        }
    }

    private static void DrawShell(DrawingContext dc, BitmapSource shell, Point center, double radius)
    {
        double half = radius * 1.25;
        dc.DrawImage(shell, new Rect(center.X - half, center.Y - half, half * 2, half * 2));
    }

    private static void DrawGlint(DrawingContext dc, Point center, double radius, double angle)
    {
        Point p = new(center.X + Math.Cos(angle) * radius, center.Y + Math.Sin(angle) * radius);
        dc.DrawEllipse(Flash, null, p, 10, 10);
        dc.DrawEllipse(Brushes.White, null, p, 1.45, 1.45);
    }

    private static Brush Bloom(Color color)
    {
        RadialGradientBrush glow = new();
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(235, 246, 255, 255), 0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(153, color.R, color.G, color.B), .18));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(44, color.R, color.G, color.B), .48));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1));
        glow.Freeze();
        return glow;
    }

    // Analytic cross-section of a tapered ion plume. The bright expanding
    // pressure cells share one texture across all three animated nozzles.
    private static BitmapSource BuildJet()
    {
        const int width = 256;
        const int height = 96;
        byte[] pixels = new byte[width * height * 4];

        for (int x = 0; x < width; x++)
        {
            double t = (x + .5) / width;
            double cell = .87 + .13 * Math.Cos(31 * t);
            double spread = (.08 + .25 * t) * cell;

            for (int y = 0; y < height; y++)
            {
                double d = (y + .5) * 2 / height - 1;
                double halo = Math.Exp(-d * d * 4) * t;
                double flame = Math.Exp(-d * d / (spread * spread));
                double core = flame * flame * t * t * cell;
                int i = (y * width + x) * 4;
                double a = Math.Min(1, t * flame * 2.6 + halo * .45);
                pixels[i] = (byte)(255 * a);
                pixels[i + 1] = (byte)(Math.Min(a, .19 * halo + 1.85 * t * t * flame) * 255);
                pixels[i + 2] = (byte)(Math.Min(a, 1.95 * core + .17 * halo) * 255);
                pixels[i + 3] = (byte)(255 * a);
            }
        }

        BitmapSource jet = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, pixels, width * 4);
        jet.Freeze();
        return jet;
    }

    private static BitmapSource BuildShield(Color color, bool lattice = true)
    {
        return GameView.PrerenderSprite(320, 250, dc =>
        {
            Color Tint(byte opacity) => Color.FromArgb(opacity, color.R, color.G, color.B);
            RadialGradientBrush glow = new();
            glow.GradientStops.Add(new GradientStop(Tint(0), .18));
            glow.GradientStops.Add(new GradientStop(Tint(17), .60));
            glow.GradientStops.Add(new GradientStop(Tint(79), .74));
            glow.GradientStops.Add(new GradientStop(Tint(233), .79));
            glow.GradientStops.Add(new GradientStop(Colors.White, .80));
            glow.GradientStops.Add(new GradientStop(Tint(166), .81));
            glow.GradientStops.Add(new GradientStop(Tint(34), .87));
            glow.GradientStops.Add(new GradientStop(Tint(0), 1));
            dc.DrawEllipse(glow, null, default, 125, 125);

            if (lattice)
            {
                RadialGradientBrush grid = new(Tint(0), Tint(142));
                grid.GradientStops.Add(new GradientStop(Tint(12), .6));
                dc.DrawGeometry(null, new Pen(grid, 1.1), ShieldLattice());
            }

            Pen reflection = new(new SolidColorBrush(Color.FromArgb(170, 221, 254, 255)), 1.4);
            dc.DrawArc(reflection, default, 94, 206, 30);
            dc.DrawArc(reflection, default, 94, 240, 10);
            dc.DrawArc(reflection, default, 96, 28, 31);
        });
    }

    private static Geometry ShieldLattice()
    {
        // Project the lattice onto the near hemisphere to compress cells at the limb.
        static Point Project(double x, double y)
        {
            double radius = Math.Sqrt(x * x + y * y);
            double scale = radius < .001 ? 1 : 100 * Math.Sin(Math.Min(radius / 100, Math.PI / 2)) / radius;
            return new Point(x * scale, y * scale);
        }

        StreamGeometry grid = new();
        using StreamGeometryContext pen = grid.Open();

        for (int column = -7; column <= 7; column++)
        {
            for (int row = -6; row <= 6; row++)
            {
                double x = column * 22.5;
                double y = (row + .5 * (column & 1)) * 15 * Math.Sqrt(3);

                if (x * x + y * y > 150 * 150)
                {
                    continue;
                }

                double h = 7.5 * Math.Sqrt(3);
                pen.BeginFigure(Project(x - 15, y), false, false);
                pen.LineTo(Project(x - 7.5, y - h), true, false);
                pen.LineTo(Project(x + 7.5, y - h), true, false);
                pen.LineTo(Project(x + 15, y), true, false);
            }
        }

        return grid;
    }
}
