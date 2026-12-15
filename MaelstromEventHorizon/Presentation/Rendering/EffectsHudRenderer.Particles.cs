using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaelstromEventHorizon.Domain.Effects;
using MaelstromEventHorizon.Domain.Math;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal sealed partial class EffectsHudRenderer
{
    private readonly Dictionary<(uint Color, int Phase), Brush> sparkBrushes = [];
    private readonly Dictionary<uint, Brush> waveBrushes = [];

    internal void DrawParticles(GameView view, DrawingContext dc)
    {
        int quality = view.Game.VisualQuality;
        int maximum = quality switch { 0 => 220, 1 => 520, _ => 900 };
        int stride = Math.Max(1, (view.Game.Particles.Count + maximum - 1) / maximum);

        for (int index = 0; index < view.Game.Particles.Count; index += stride)
        {
            Particle p = view.Game.Particles[index];

            if (!Visible(p.Position.X, p.Position.Y, p.ShipExplosion ? p.StartSize * 2 : 42))
            {
                continue;
            }

            double life = Math.Clamp(1 - p.Age / p.Lifetime, 0, 1);

            if (p.ShipExplosion && view.ShipExplosionFrames[0] is not null)
            {
                DrawShipExplosionSprite(view, dc, p, life);
                continue;
            }

            Point center = view.Pt(p.Position);
            double radius = p.StartSize * (.22 + .78 * life);
            double spread = radius * (quality == 2 ? 2.45 : 1.85);
            double halo = quality > 0 ? spread * view.TransparentEffects.ReserveDisk(spread) : 0;

            if (halo < 1.5)
            {
                Color color = view.FromArgb(p.Color, (byte)(255 * life));
                dc.DrawEllipse(view.Brush(color), null, center, radius * .5, radius * .5);
                continue;
            }

            // Use a short exposure while the spark is moving quickly. Drag naturally
            // turns the streak into a small, cooling ember without storing a trail.
            if (quality == 2 && p.Velocity.LengthSquared > 75 * 75 && life > .18)
            {
                V2 trail = p.Velocity * (.045 * life);
                Color tint = view.FromArgb(p.Color, (byte)(145 * life));
                dc.DrawLine(view.Pen(tint, Math.Clamp(radius * .35, .75, 2)), center, view.Pt(p.Position - trail));
            }

            dc.DrawEllipse(SparkBrush(view, p.Color, life), null, center, halo, halo);
        }
    }

    private Brush SparkBrush(GameView view, uint tint, double life)
    {
        // Cache opacity steps for the fixed effect palette. A single soft disk
        // contains the incandescent pin, saturated fringe and scattered light.
        int phase = (int)Math.Round(life * 15);
        if (!sparkBrushes.TryGetValue((tint, phase), out Brush? brush))
        {
            RadialGradientBrush spark = new()
            {
                Opacity = phase / 15d,
                GradientStops =
                {
                    new GradientStop(Colors.White, 0),
                    new GradientStop(view.FromArgb(tint), .135),
                    new GradientStop(view.FromArgb(tint, 96), .29),
                    new GradientStop(view.FromArgb(tint, 24), .55),
                    new GradientStop(view.FromArgb(tint, 0), 1)
                }
            };

            spark.Freeze();
            sparkBrushes.Add((tint, phase), spark);
            brush = spark;
        }

        return brush;
    }

    internal void DrawShockwaves(GameView view, DrawingContext dc)
    {
        foreach (Shockwave ring in view.Game.Shockwaves)
        {
            double progress = Math.Clamp(ring.Age / ring.Lifetime, 0, 1);
            double life = 1 - progress;
            double r = ring.MaxRadius * view.EaseOut(progress);
            Point center = view.Pt(ring.Position);
            if (!Visible(center.X, center.Y, r + 12))
            {
                continue;
            }

            double thickness = .65 + 2.25 * life;
            double scale = view.TransparentEffects.ReserveRing(r, thickness);
            if (scale == 0)
            {
                continue;
            }

            Color tint = view.FromArgb(ring.Color);
            int quality = view.Game.VisualQuality;

            if (quality > 0)
            {
                // Keep the outer crest at the exact simulation radius. The
                // refraction is drawn inside it and decays earlier than the rim.
                double outer = r * 1.1;
                if (outer < 260 && view.TransparentEffects.ReserveDisk(outer) == 1)
                {
                    dc.PushOpacity(life * life);
                    dc.DrawEllipse(WaveBrush(view, ring.Color), null, center, outer, outer);
                    dc.Pop();
                }
                else if (view.TransparentEffects.ReserveRing(r, 10) == 1)
                {
                    Color glow = view.FromArgb(ring.Color, (byte)(42 * life));
                    dc.DrawEllipse(null, view.Pen(glow, 10), center, r, r);
                }

                if (quality == 2 && progress < .4 && ring.MaxRadius > 40)
                {
                    double size = Math.Min(68, ring.MaxRadius * .45) * (1 - progress / .4);
                    SpriteLighting.Light light = lights[tint];
                    light.DrawHalo(view, dc, center, size);
                    dc.DrawEllipse(light.Flare, null, center, size * 1.8, size * .09);
                }
            }

            Color rim = view.Lighten(tint, .28);
            rim.A = (byte)(223 * life);
            dc.DrawEllipse(null, view.Pen(rim, thickness * scale), center, r, r);
        }
    }

    private Brush WaveBrush(GameView view, uint tint)
    {
        if (!waveBrushes.TryGetValue(tint, out Brush? brush))
        {
            RadialGradientBrush wave = new()
            {
                GradientStops =
                {
                    new GradientStop(view.FromArgb(tint, 0), .55),
                    new GradientStop(view.FromArgb(tint, 17), .75),
                    new GradientStop(view.FromArgb(tint, 98), .89),
                    new GradientStop(view.FromArgb(tint, 45), .92),
                    new GradientStop(view.FromArgb(tint, 0), 1)
                }
            };

            wave.Freeze();
            waveBrushes.Add(tint, wave);
            brush = wave;
        }

        return brush;
    }

    internal void DrawShipExplosionSprites(GameView view, DrawingContext dc)
    {
        if (view.ShipExplosionFrames[0] is null)
        {
            return;
        }

        foreach (Particle particle in view.Game.Particles)
        {
            if (!particle.ShipExplosion || !Visible(particle.Position.X, particle.Position.Y, particle.StartSize * 2))
            {
                continue;
            }

            DrawShipExplosionSprite(view, dc, particle, Math.Clamp(1 - particle.Age / particle.Lifetime, 0, 1));
        }
    }

    private static void DrawShipExplosionSprite(GameView view, DrawingContext dc, Particle particle, double life)
    {
        int frameIndex = Math.Min(
            view.ShipExplosionFrames.Length - 1,
            (int)(particle.Age / particle.Lifetime * view.ShipExplosionFrames.Length));

        BitmapSource? frame = view.ShipExplosionFrames[frameIndex];

        if (frame is null)
        {
            return;
        }

        double size = particle.StartSize * (.55 + life * .8);
        dc.PushOpacity(Math.Min(1, life * 1.5));
        dc.DrawImage(frame, new Rect(particle.Position.X - size, particle.Position.Y - size, size * 2, size * 2));
        dc.Pop();
    }
}
