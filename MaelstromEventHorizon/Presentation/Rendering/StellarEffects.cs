using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Presentation.Drawing;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal static class StellarEffects
{
    private static readonly BitmapSource DustDisk = CreateDustDisk();
    private static readonly RectangleGeometry NearSide = NearSideClip();

    internal static void DrawVortex(
        GameView view, DrawingContext dc, GravityVortex vortex, SpriteLighting.Light light)
    {
        double phase = vortex.Angle * 180 / Math.PI;
        double pulse = Math.Sin(vortex.Age * 4);
        light.DrawHalo(view, dc, view.Pt(vortex.Position), 86 + pulse * 4);

        // Project an orbiting cloud into an inclined plane. Its far side disappears
        // behind the core while the near side passes in front of the lower limb.
        dc.PushTransform(new TranslateTransform(vortex.Position.X, vortex.Position.Y));
        dc.PushTransform(new RotateTransform(-18 + pulse * 2));
        RotateTransform orbit = new(phase * .48);
        ScaleTransform tilt = new(1, .34 + .024 * pulse);
        bool showDisk = view.Game.VisualQuality > 0 && view.TransparentEffects.ReserveDisk(60) > 0;

        if (showDisk)
        {
            dc.PushTransform(tilt);
            dc.PushTransform(orbit);
            dc.DrawImage(DustDisk, new Rect(-96, -96, 192, 192));
            dc.Pop();
            dc.Pop();
        }

        dc.PushTransform(new RotateTransform(phase));
        dc.DrawImage(view.VortexCoreSprite, new Rect(-60, -60, 120, 120));
        dc.Pop();

        if (showDisk)
        {
            dc.PushClip(NearSide);
            dc.PushTransform(tilt);
            dc.PushTransform(orbit);
            dc.DrawImage(DustDisk, new Rect(-96, -96, 192, 192));
            dc.Pop();
            dc.Pop();
            dc.Pop();
            dc.DrawEllipse(light.Flare, null, new Point(-49, 0), 46, 2);
            dc.DrawEllipse(light.Flare, null, new Point(49, 0), 35, 1.3);
        }

        dc.Pop();
        dc.Pop();
    }

    internal static void DrawNova(GameView view, DrawingContext dc, Nova nova, SpriteLighting.Light light)
    {
        double progress = Math.Clamp(nova.Age / Nova.Fuse, 0, 1);
        double pulse = 1 + Math.Sin(nova.Age * (5 + progress * 22)) * (.08 + progress * .13);
        double radius = (20 + progress * 30) * pulse;
        double scale = radius / 50;
        Point center = view.Pt(nova.Position);
        light.DrawHalo(view, dc, center, radius * 2.4);
        dc.PushTransform(new TranslateTransform(center.X, center.Y));
        dc.PushTransform(new ScaleTransform(scale, scale));
        dc.PushTransform(new RotateTransform(nova.Angle * 180 / Math.PI));

        // Align the diffraction spikes with the star's six luminous prominences.
        for (int i = 0; i < 3; i++)
        {
            dc.PushTransform(new RotateTransform(30 + i * 60));
            dc.DrawEllipse(light.Flare, null, new Point(), 110, 6);
            dc.DrawEllipse(light.Flare, null, new Point(), 118, 2);
            dc.Pop();
        }

        dc.DrawImage(view.NovaCoreSprite, new Rect(-52, -52, 104, 104));
        dc.Pop();
        dc.DrawEllipse(light.Flare, null, new Point(), 95 + progress * 40, 3);
        dc.Pop();
        dc.Pop();

        // Keep the warning legible even if decorative glow has been budgeted out.
        double rim = radius * 2.15;
        dc.DrawEllipse(null, view.Pen(Color.FromArgb(68, 255, 137, 53), 1), center, rim, rim);

        if (progress > .001 && progress < 1)
        {
            dc.DrawArc(view.Pen(Color.FromArgb(182, 255, 213, 143), 1.4), center, rim, -90, 360 * progress);
            (double sin, double cos) = Math.SinCos(progress * Math.Tau);
            Point ember = new(center.X + rim * sin, center.Y - rim * cos);
            dc.DrawEllipse(light.Flare, null, ember, 8, 8);
            dc.DrawEllipse(Brushes.White, null, ember, 1.3, 1.3);
        }
    }

    private static RectangleGeometry NearSideClip()
    {
        RectangleGeometry clip = new(new Rect(-96, 0, 192, 96));
        clip.Freeze();
        return clip;
    }

    private static BitmapSource CreateDustDisk()
    {
        return GameView.PrerenderSprite(384, 192, dc =>
        {
            RadialGradientBrush dust = new()
            {
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(0, 130, 51, 255), .44),
                    new GradientStop(Color.FromArgb(205, 171, 76, 255), .54),
                    new GradientStop(Color.FromArgb(123, 102, 83, 255), .63),
                    new GradientStop(Color.FromArgb(0, 45, 129, 250), 1)
                }
            };
            dc.DrawEllipse(dust, null, new Point(), 96, 96);
            Random noise = new(811);

            for (int i = 0; i < 120; i++)
            {
                double t = noise.NextDouble();
                double radius = 45 + t * t * 46;
                byte opacity = (byte)(170 - 155 * t);
                Color color = i % 3 == 0
                    ? Color.FromArgb(opacity, 117, 201, 255)
                    : Color.FromArgb(opacity, 255, 204, 251);

                Pen thread = new(new SolidColorBrush(color), .55 + noise.NextDouble());
                dc.DrawArc(thread, new Point(), radius, noise.NextDouble() * 360, 6 + noise.NextDouble() * 73);
            }
        });
    }
}
