using System;
using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;

namespace EventHorizon;

internal sealed partial class PlayfieldRenderer
{
    private Texture2D? dust;

    private void DrawTrialGuides(GameEngine game)
    {
        Pose(default);
        float time = (float)game.BonusTravelTime;

        switch (game.BonusStageVariant)
        {
            case BonusStageKind.SlalomGates:
                for (int lane = 1; lane < 9; lane++)
                {
                    float y = Height * lane / 9;
                    canvas.DrawLine(new Vector2(0, y), new Vector2(Width, y), Tint(0x1761f3bc), 1);
                }

                break;
            case BonusStageKind.SpiralSwarm:
                for (int i = 0; i < 5; i++)
                {
                    float angle = Mathf.DegToRad(time * (12 + i * 2) + i * 43);
                    Color color = new(Tint(0xffd27eff), (25 + i * 7) / 255f);
                    canvas.DrawArc(new Vector2(Width, Height) / 2, 130 + i * 105, angle,
                        angle + Mathf.DegToRad(215), 128, color, 1.2f, true);
                }

                break;
            default:
                bool crossfire = game.BonusStageVariant == BonusStageKind.Crossfire;
                Color guide = Tint(crossfire ? 0x19ff6874u : 0x1969dbffu);
                float slope = crossfire ? 0 : .56f;

                for (int i = -3; i < 10; i++)
                {
                    float y = Mathf.PosMod(i * 105 + time * 95, Height + 210) - 105;
                    canvas.DrawLine(new Vector2(0, y), new Vector2(Width, y + Width * slope), guide, 1.2f, true);
                }

                break;
        }
    }

    private void DrawVortex(GravityVortex vortex)
    {
        float pulse = (float)Math.Sin(vortex.Age * 4);
        float tilt = Mathf.DegToRad(-18 + pulse * 2);
        float phase = (float)vortex.Angle;
        float halo = 86 + 4 * pulse;
        float height = 96 * (.34f + .024f * pulse);
        Color violet = Tint(0xff703cf8);

        foreach (Vector2 p in Positions(vortex, 96))
        {
            Pose(p, tilt);
            Glow(default, halo, halo, violet);

            if (quality > 0)
            {
                DrawDiskHalf(phase * .48f, -height);
            }

            Pose(p, tilt + phase);
            Sprite("hazard-black-hole-core-v2.png", 120);

            if (quality > 0)
            {
                Pose(p, tilt);
                DrawDiskHalf(phase * .48f, height);
                Glow(new Vector2(-49, 0), 46, 2, violet.Lightened(.6f));
                Glow(new Vector2(49, 0), 35, 1.3f, violet.Lightened(.4f));
            }
        }
    }

    private void DrawDiskHalf(float angle, float height)
    {
        // Rotate only the texture coordinates. The inclined disk always occludes the lower limb.
        dust ??= Bake(384, 384, DustPixel);
        ReadOnlySpan<Vector2> points = [new(-96, 0), new(96, 0), new(96, height), new(-96, height)];
        Span<Vector2> uv = stackalloc Vector2[4];

        for (int i = 0; i < uv.Length; i++)
        {
            Vector2 point = new(points[i].X / 192, points[i].Y / (2 * MathF.Abs(height)));
            uv[i] = point.Rotated(-angle) + Vector2.One * .5f;
        }

        canvas.DrawColoredPolygon(points, Colors.White, uv, dust);
    }

    private static Color DustPixel(float x, float y)
    {
        float r = MathF.Sqrt(x * x + y * y);
        if (r < .44f || r > 1)
        {
            return Colors.Transparent;
        }

        float angle = MathF.Atan2(y, x);
        float fade = MathF.Min(1, (r - .44f) * 10) * MathF.Min(1, (1 - r) * 2.2f);
        float strand = MathF.Sin(310 * r + .6f * MathF.Sin(175 * r) + .4f * MathF.Sin(angle));
        float ripple = MathF.Sin(4 * angle + 90 * r);
        float light = MathF.Pow(MathF.Abs(strand), 9) * (.5f + .5f * ripple);
        Color violet = Tint(0xffac4bff).Lerp(Tint(0xff3282ff), Math.Clamp((r - .54f) * 2, 0, 1));
        return new Color(violet.Lerp(Tint(0xffffcdfb), light), fade * (.53f + .47f * light));
    }

    private void DrawNova(Nova nova)
    {
        float progress = (float)Math.Clamp(nova.Age / Nova.Fuse, 0, 1);
        float pulse = 1 + MathF.Sin((float)nova.Age * (5 + progress * 22)) * (.08f + progress * .13f);
        float radius = (20 + progress * 30) * pulse;
        float scale = radius / 50;
        float rim = radius * 2.15f;
        Color flame = Tint(0xffff6416);

        foreach (Vector2 p in Positions(nova, radius * 2.8f))
        {
            Pose(p, 0, scale);
            Glow(default, 120, 120, flame);

            if (quality > 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    Pose(p, nova.Angle + Mathf.DegToRad(30 + i * 60), scale);
                    Glow(default, 110, 6, flame);
                    Glow(default, 118, 2, Colors.White);
                }
            }

            Pose(p, nova.Angle, scale);
            Sprite("hazard-supernova-core-v2.png", 104);
            Pose(p, 0, scale);
            Glow(default, 95 + progress * 40, 3, Colors.White);

            // The bright arc is a fuse indicator, visible even at the lowest graphics setting.
            Pose(p);
            canvas.DrawArc(default, rim, 0, MathF.Tau, 128, Tint(0x44ff8935), 1, true);

            if (progress is > .001f and < 1)
            {
                float end = MathF.Tau * progress - MathF.PI / 2;
                canvas.DrawArc(default, rim, -MathF.PI / 2, end, 128, Tint(0xb6ffd58f), 1.4f, true);
                Vector2 spark = Vector2.FromAngle(end) * rim;
                Glow(spark, 8, 8, flame);
                canvas.DrawCircle(spark, 1.3f, Colors.White);
            }
        }
    }
}
