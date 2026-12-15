using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Effects;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Math;
using MaelstromEventHorizon.Presentation.Drawing;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal sealed partial class EffectsHudRenderer
{
    private DrawingGroup? arenaFrame;
    private readonly Dictionary<Color, Brush> projectileCores = [];
    private readonly Dictionary<uint, Brush> sludgeBrushes = [];
    private readonly Dictionary<(Color Color, int Power), Pen> shotOrbitPens = [];
    private readonly SpriteLighting lights = new();

    internal void DrawFloatingTexts(GameView view, DrawingContext dc)
    {
        foreach (FloatingText text in view.Game.FloatingTexts)
        {
            double life = Math.Clamp(1 - text.Age / text.Lifetime, 0, 1);
            double y = text.Position.Y - text.Age * 34;

            if (!Visible(text.Position.X, y, 140))
            {
                continue;
            }

            byte alpha = (byte)(255 * Math.Min(1, life * 2.4));
            Color color = view.FromArgb(text.Color, alpha);

            view.DrawCenteredText(
                dc, text.Text, text.Position.X + 1.5, y + 1.5, 18,
                view.Brush(Color.FromArgb((byte)(alpha * .7), 2, 7, 14)), FontWeights.Black);

            view.DrawCenteredText(dc, text.Text, text.Position.X, y, 18, view.Brush(color), FontWeights.Black);
        }
    }

    internal void DrawShots(GameView view, DrawingContext dc)
    {
        DrawShots(view, dc, false);
    }

    internal void DrawSpriteShots(GameView view, DrawingContext dc)
    {
        DrawShots(view, dc, true);
    }

    internal void DrawArenaFrame(DrawingContext dc)
    {
        dc.DrawDrawing(arenaFrame ??= BuildArenaFrame());
    }

    private static DrawingGroup BuildArenaFrame()
    {
        const double inset = GameEngine.ArenaWallInset;
        const double width = GameEngine.Width;
        const double height = GameEngine.Height;
        Rect wall = new(inset, inset, width - inset * 2, height - inset * 2);
        DrawingGroup frame = new();
        Brush steel = FrozenBrush(Color.FromRgb(10, 28, 43));
        Brush gold = FrozenBrush(Color.FromRgb(255, 209, 127));
        Pen core = FrozenPen(new SolidColorBrush(Color.FromRgb(139, 255, 231)), 1.5);
        Pen trace = FrozenPen(new SolidColorBrush(Color.FromArgb(140, 41, 225, 208)), 1);
        Pen bloom = FrozenPen(new SolidColorBrush(Color.FromArgb(58, 17, 231, 219)), 5);
        SpriteLighting.Light light = new(Color.FromRgb(67, 254, 224));

        using (DrawingContext dc = frame.Open())
        {
            // Build four rails from the same profile, with the light strip on the
            // playing side. The inner edge coincides with the bounce boundary.
            for (int side = 0; side < 4; side++)
            {
                double length = side % 2 == 0 ? width : height;
                double x = side is 1 or 2 ? width : 0;
                double y = side is 2 or 3 ? height : 0;
                dc.PushTransform(new TranslateTransform(x, y));
                dc.PushTransform(new RotateTransform(90 * side));
                dc.DrawRectangle(steel, null, new Rect(0, 0, length, inset));
                dc.DrawLine(trace, new Point(inset, 3.5), new Point(length - inset, 3.5));

                for (double p = 36; p < length - 35; p += 36)
                {
                    double size = p % 180 == 0 ? 4 : 1.5;
                    dc.DrawLine(trace, new Point(p, 4), new Point(p, 4 + size));
                }

                dc.DrawEllipse(light.Flare, null, new Point(length / 2, inset), 80, 3);
                dc.DrawRectangle(gold, null, new Rect(length / 2 - 8, 3, 16, 2));
                dc.Pop();
                dc.Pop();
            }

            dc.DrawRoundedRectangle(null, bloom, wall, 6, 6);
            dc.DrawRoundedRectangle(null, core, wall, 6, 6);
            foreach (Point corner in new[] { wall.TopLeft, wall.TopRight, wall.BottomRight, wall.BottomLeft })
            {
                dc.DrawEllipse(light.Flare, null, corner, 13, 13);
                dc.DrawEllipse(steel, core, corner, 5, 5);
                dc.DrawEllipse(gold, null, corner, 2.5, 2.5);
            }
        }

        frame.Freeze();
        return frame;
    }

    private void DrawShots(GameView view, DrawingContext dc, bool spriteShotsOnly)
    {
        foreach (Shot shot in view.Game.Shots)
        {
            if (view.Game.RicochetArenaActive)
            {
                DrawRicochetShot(view, dc, shot);
                continue;
            }

            if (spriteShotsOnly && shot.Enemy)
            {
                continue;
            }

            if (shot.Sludge)
            {
                DrawSludgeShot(view, dc, shot);
                continue;
            }

            double radius = shot.BossShot
                ? Math.Max(6.2, shot.Radius)
                : shot.Enemy
                    ? 5.2
                    : Math.Max(4.3, shot.Radius);

            Color color = shot.BossShot
                ? view.FromArgb(shot.Tint)
                : shot.Enemy
                    ? Color.FromRgb(255, 61, 71)
                    : shot.PowerLevel switch
                    {
                        1 => Color.FromRgb(53, 238, 210),
                        2 => Color.FromRgb(167, 116, 255),
                        3 => Color.FromRgb(255, 104, 168),
                        _ => Color.FromRgb(47, 201, 255)
                    };

            Point center = view.Pt(shot.Position);
            SpriteLighting.Light light = lights[color];
            int quality = view.Game.VisualQuality;
            if (quality > 0)
            {
                light.DrawHalo(view, dc, center, radius * (quality == 2 ? 3.9 : 2.8));
            }

            if (shot.Laser && view.LaserShotSprite is not null)
            {
                // The bright tip is 81% of the way across the square texture.
                // Anchor that point on the shot and leave the tail behind it.
                double length = Math.Min(100, radius * 12);
                dc.PushOpacity(.9 + .1 * Math.Sin(view.Game.TotalTime * 25 + shot.Age * 17));
                DrawProjectileSprite(dc, view.LaserShotSprite, shot, length, .81);
                dc.Pop();
            }
            else
            {
                if (shot.Laser || quality == 2)
                {
                    DrawShotTrail(view, dc, shot, color, radius);
                }

                if (!shot.Enemy && view.PlayerShotSprite is not null)
                {
                    double size = radius * 4.2;
                    dc.DrawImage(view.PlayerShotSprite,
                        new Rect(center.X - size / 2, center.Y - size / 2, size, size));
                }
                else
                {
                    dc.DrawEllipse(ProjectileCore(view, color), view.Pen(view.Lighten(color, .42), 1.1),
                        center, radius, radius);
                }
            }

            if (shot is { Enemy: false, PowerLevel: > 0 })
            {
                double orbit = radius * (1.38 + .05 * Math.Sin(view.Game.TotalTime * 18 + shot.Age * 9));
                dc.DrawArc(
                    GetOrbitPen(color, shot.PowerLevel), center, orbit, shot.Angle * 180 / Math.PI,
                    155 + shot.PowerLevel * 28);
            }
        }
    }

    private Brush ProjectileCore(GameView view, Color color)
    {
        if (!projectileCores.TryGetValue(color, out Brush? brush))
        {
            RadialGradientBrush core = new()
            {
                GradientStops =
                {
                    new GradientStop(Colors.White, .26),
                    new GradientStop(color, .57),
                    new GradientStop(view.Darken(color, .54), 1)
                }
            };

            core.Freeze();
            projectileCores.Add(color, core);
            brush = core;
        }

        return brush;
    }

    private static void DrawShotTrail(GameView view, DrawingContext dc, Shot shot, Color color, double radius)
    {
        V2 length = shot.Laser ? shot.Velocity.Normalized * (radius * 6) : shot.Velocity * .038;
        if (length.LengthSquared < radius * radius)
        {
            return;
        }

        Color edge = Color.FromArgb(85, color.R, color.G, color.B);
        Color core = shot.Laser ? Colors.White : view.Lighten(color, .22);
        Point start = view.Pt(shot.Position);
        dc.DrawLine(view.Pen(edge, radius * .65), start, view.Pt(shot.Position - length));
        dc.DrawLine(view.Pen(core, radius * .25), start, view.Pt(shot.Position - length * .78));
    }

    private Pen GetOrbitPen(Color color, int power)
    {
        (Color color, int power) key = (color, power);

        if (shotOrbitPens.TryGetValue(key, out Pen? pen))
        {
            return pen;
        }

        return shotOrbitPens[key] =
            FrozenPen(
                new SolidColorBrush(Color.FromArgb((byte)(95 + power * 35), color.R, color.G, color.B)),
                .7 + power * .28);
    }

    private void DrawSludgeShot(GameView view, DrawingContext dc, Shot shot)
    {
        double radius = Math.Max(4.2, shot.Radius);
        Color color = view.FromArgb(shot.Tint);
        V2 heading = shot.Velocity.Normalized;
        V2 trail = -heading;
        int trailDrops = shot.SludgeVomit ? 2 : 4;

        for (int i = trailDrops; i >= 1; i--)
        {
            double size = radius * (.18 + i * .08);

            V2 position = shot.Position + trail * (radius * (.55 + i * .54)) +
                          new V2(-heading.Y, heading.X) * Math.Sin(shot.Angle + i * 1.9) * radius * .2;

            dc.DrawEllipse(
                view.Brush(Color.FromArgb((byte)(35 + i * 17), color.R, color.G, color.B)), null, view.Pt(position),
                size, size * .8);
        }

        view.DrawGlowEllipse(dc, shot.Position, radius * 1.18, color, shot.SplitAge > 0 ? 4 : 2, .3);
        dc.PushTransform(new TranslateTransform(shot.Position.X, shot.Position.Y));
        dc.PushTransform(new RotateTransform(Math.Atan2(heading.Y, heading.X) * 180 / Math.PI));

        if (shot.SludgeVomit)
        {
            dc.PushTransform(new ScaleTransform(1.32, .82));
        }

        if (!sludgeBrushes.TryGetValue(shot.Tint, out Brush? body))
        {
            RadialGradientBrush gradient = new()
            {
                GradientOrigin = new Point(.28, .22),
                Center = new Point(.35, .3),
                RadiusX = .72,
                RadiusY = .72
            };

            gradient.GradientStops.Add(new GradientStop(Color.FromRgb(225, 255, 157), 0));
            gradient.GradientStops.Add(new GradientStop(view.Lighten(color, .28), .3));
            gradient.GradientStops.Add(new GradientStop(color, .67));
            gradient.GradientStops.Add(new GradientStop(view.Darken(color, .68), 1));
            gradient.Freeze();
            body = gradient;
            sludgeBrushes.Add(shot.Tint, body);
        }

        int lobes = shot.SplitAge > 0 ? 7 : 4;

        for (int i = 0; i < lobes; i++)
        {
            double angle = i * Math.PI * 2 / lobes + shot.Angle * .31;
            double wobble = .68 + Math.Sin(shot.Age * 11 + i * 2.1) * .08;
            Point center = new(Math.Cos(angle) * radius * wobble, Math.Sin(angle) * radius * wobble);
            double lobe = radius * (.34 + .09 * Math.Sin(i * 3.7 + shot.Angle));
            dc.DrawEllipse(body, null, center, lobe, lobe * .9);
        }

        dc.DrawEllipse(
            body, view.Pen(Color.FromArgb(205, 168, 235, 91), .85), new Point(), radius, radius * .91);

        dc.DrawEllipse(
            view.Brush(Color.FromArgb(175, 230, 255, 161)), null, new Point(-radius * .3, -radius * .27), radius * .18,
            radius * .13);

        dc.DrawEllipse(
            view.Brush(Color.FromArgb(145, 42, 83, 27)), null, new Point(radius * .27, radius * .21), radius * .15,
            radius * .19);

        if (shot.SludgeVomit)
        {
            dc.Pop();
        }

        dc.Pop();
        dc.Pop();
    }

    private void DrawRicochetShot(GameView view, DrawingContext dc, Shot shot)
    {
        double radius = Math.Max(7.5, shot.Radius * 1.35);

        Color glowColor = shot.Enemy ? Color.FromRgb(255, 68, 78) : Color.FromRgb(91, 226, 255);

        if (view.Game.VisualQuality > 0)
        {
            lights[glowColor].DrawHalo(view, dc, view.Pt(shot.Position), radius * 2.8);
        }

        if (view.RicochetShotSprite is not null)
        {
            DrawProjectileSprite(dc, view.RicochetShotSprite, shot, radius * 3.6, .625);
            return;
        }

        dc.PushTransform(new TranslateTransform(shot.Position.X, shot.Position.Y));
        dc.PushTransform(new RotateTransform(shot.Angle * 180 / Math.PI));
        dc.PushClip(new EllipseGeometry(new Point(), radius, radius));
        dc.DrawEllipse(Brushes.White, null, new Point(), radius, radius);

        Color[] colors = shot.Enemy
            ? [Color.FromRgb(255, 76, 67), Color.FromRgb(255, 221, 75), Color.FromRgb(63, 174, 255)]
            : [Color.FromRgb(41, 196, 255), Color.FromRgb(255, 214, 64), Color.FromRgb(255, 91, 116)];

        for (int i = 0; i < 6; i++)
        {
            double a0 = (i * 60 - 8) * Math.PI / 180;
            double a1 = (i * 60 + 30) * Math.PI / 180;

            dc.DrawGeometry(view.Brush(colors[i % colors.Length]), null,
                view.Polygon(
                    (0, 0), (Math.Cos(a0) * radius * 1.35, Math.Sin(a0) * radius * 1.35),
                    (Math.Cos(a1) * radius * 1.35, Math.Sin(a1) * radius * 1.35)));
        }

        RadialGradientBrush shade = new()
        {
            GradientOrigin = new Point(.32, .25),
            Center = new Point(.42, .38),
            RadiusX = .72,
            RadiusY = .72
        };

        shade.GradientStops.Add(new GradientStop(Color.FromArgb(120, 255, 255, 255), 0));
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), .42));
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(105, 0, 18, 36), 1));
        dc.DrawEllipse(shade, null, new Point(), radius, radius);
        dc.Pop();
        dc.DrawEllipse(null, view.Pen(Color.FromRgb(232, 251, 255), 1.1), new Point(), radius, radius);

        dc.DrawEllipse(
            Brushes.White, view.Pen(Color.FromRgb(44, 95, 121), .6), new Point(), radius * .22,
            radius * .22);

        dc.Pop();
        dc.Pop();
    }

    private static void DrawProjectileSprite(
        DrawingContext dc, BitmapSource sprite, Shot shot, double size, double anchor)
    {
        dc.PushTransform(new TranslateTransform(shot.Position.X, shot.Position.Y));
        double direction = Math.Atan2(shot.Velocity.Y, shot.Velocity.X) * 180 / Math.PI;
        dc.PushTransform(new RotateTransform(direction));
        dc.DrawImage(sprite, new Rect(-size * anchor, -size / 2, size, size));
        dc.Pop();
        dc.Pop();
    }

    private static Brush FrozenGradient(Color start, Color end, double angle = 0)
    {
        LinearGradientBrush brush = new(start, end, angle);
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush FrozenBrush(Color color)
    {
        SolidColorBrush brush = new(color);
        brush.Freeze();
        return brush;
    }

    private static Pen FrozenPen(Brush brush, double thickness)
    {
        brush.Freeze();
        Pen pen = new(brush, thickness);
        pen.Freeze();
        return pen;
    }

    private static bool Visible(double x, double y, double padding)
    {
        return x >= -padding && x <= GameEngine.Width + padding && y >= -padding && y <= GameEngine.Height + padding;
    }
}
