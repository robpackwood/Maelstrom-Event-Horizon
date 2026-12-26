using System;
using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;

namespace EventHorizon;

internal sealed partial class PlayfieldRenderer
{
    private sealed class BossArt
    {
        public readonly Rect2 Bounds;
        public readonly Color Light;
        public readonly Vector2 Focus;
        public readonly Vector2[] Lamps;
        private readonly string[] frames;

        public BossArt(string name, int width, int height, uint tint, Vector2 focus, params Vector2[] lamps)
        {
            Bounds = new Rect2(-width / 2f, -height / 2f, width, height);
            Light = Tint(tint);
            Focus = focus;
            Lamps = lamps;
            frames = lamps.Length == 0 ? new string[12] : [$"boss-{name}.png"];

            if (frames.Length > 1)
            {
                for (int i = 0; i < frames.Length; i++)
                {
                    frames[i] = $"boss-{name}-{i:00}.png";
                }
            }
        }

        public string Frame(double age)
        {
            if (frames.Length == 1)
            {
                return frames[0];
            }

            // Reverse at either end without holding the first or last frame twice.
            int period = 2 * (frames.Length - 1);
            int phase = (int)(age * 12) % period;
            return frames[Math.Min(phase, period - phase)];
        }
    }

    // Light coordinates on the two armoured sprites are fractions of their full texture size.
    private static readonly Dictionary<AlienBossKind, BossArt> BossSprites = new()
    {
        [AlienBossKind.SludgeMaw] = new("sludgemaw", 220, 206, 0xff8fe84f, new(9, 23)),
        [AlienBossKind.EyeTyrant] = new("eyetyrant", 210, 210, 0xffd976ff, new(12, -3)),
        [AlienBossKind.BoneBroodmother] = new("bonebroodmother", 232, 210, 0xffff8c4d, new(0, 33)),
        [AlienBossKind.VoidLeech] = new("voidleech", 216, 216, 0xff56f1d2, default),
        [AlienBossKind.DreadHarvester] = new("dreadharvester", 168, 168, 0xffbff22a, new(0, 12),
            new(.137f, -.403f), new(.34f, -.205f), new(.411f, -.065f), new(.416f, .088f),
            new(.348f, .245f), new(.22f, .363f), new(0, .074f)),
        [AlienBossKind.SolarWarden] = new("solarwarden", 182, 182, 0xffff941d, new(0, -3),
            new(0, -.265f), new(.265f, -.138f), new(.247f, .2f), new(0, .307f))
    };

    private void DrawBoss(GameEngine game, AlienBoss boss)
    {
        BossArt art = BossSprites[boss.Kind];
        Texture2D frame = texture(art.Frame(boss.Age));
        float age = (float)boss.Age;
        float hover = MathF.Sin(age * (boss.Kind == AlienBossKind.BoneBroodmother ? 1.1f : 1.65f)) *
                      (boss.Kind == AlienBossKind.EyeTyrant ? 5 : 2.5f);
        float breathe = MathF.Sin(age * 2.25f);
        Vector2 scale = new(1 + breathe * (boss.Kind == AlienBossKind.VoidLeech ? .025f : .012f),
            1 - breathe * (boss.Kind == AlienBossKind.SludgeMaw ? .025f : .012f));
        float halo = (float)boss.Radius * (1.83f + .09f * breathe);

        foreach (Vector2 position in Positions(boss, halo))
        {
            Vector2 center = position + new Vector2(0, hover);
            Pose(center);

            if (game.BossCountdownActive || game.BossInvulnerability > 0)
            {
                DrawBossWard(game, (float)boss.Radius);
            }

            Glow(default, halo, halo, new Color(art.Light, .8f));
            canvas.DrawSetTransform(offset + center * zoom, 0, scale * (float)boss.VisualScale * zoom);

            if (quality > 0)
            {
                DrawBossMotes(boss, art.Light);
            }

            canvas.DrawTextureRect(frame, art.Bounds, false);

            if (quality > 0)
            {
                DrawArmourLights(art, age, boss.Kind == AlienBossKind.SolarWarden ? 1.3f : .7f);
            }

            DrawAttackCharge(boss, art);

            if (boss.HurtFlash > 0)
            {
                // Brighten the same alpha silhouette without a per-frame texture readback.
                float fade = (float)Math.Clamp(boss.HurtFlash / .14, 0, 1);
                canvas.DrawTextureRect(frame, art.Bounds, false, new Color(16, 16, 16, fade * .82f));
            }
        }
    }

    private void DrawBossWard(GameEngine game, float radius)
    {
        float time = (float)game.TotalTime;
        float start = time * MathF.PI;
        float ring = radius * (1.1f + MathF.Sin(time * 7) * .06f);
        Color ward = Tint(game.BossCountdownActive ? 0xffffd25b : 0xff69deff);
        Glow(default, ring * 1.65f, ring * 1.65f, new Color(ward, .8f));
        canvas.DrawArc(default, ring, start, start + 2.234f, 48, new Color(ward, .73f), 1.5f, true);
        start *= -.72f;
        canvas.DrawArc(default, ring * 1.17f, start, start + 1.501f, 32, new Color(ward, .47f), 1, true);
    }

    private void DrawBossMotes(AlienBoss boss, Color light)
    {
        int count = quality == 2 ? 18 : 8;
        float radius = (float)(boss.Radius / boss.VisualScale);

        for (int i = 0; i < count; i++)
        {
            float progress = (float)((boss.Age * .51 + i * .414) % 1);
            float angle = i * 2.4f + progress * .65f + (int)boss.Kind;
            float size = MathF.Sin(MathF.PI * progress) * (1.7f + i % 5);
            Vector2 mote = Vector2.FromAngle(angle) * radius * (.72f + progress * .83f);
            Glow(mote, size, size, light);
        }
    }

    private void DrawArmourLights(BossArt art, float age, float scale)
    {
        for (int i = 0; i < art.Lamps.Length; i++)
        {
            float amplitude = .5f + .5f * MathF.Cos(age * 5 - i * 1.26f);
            float size = (3 + 14 * amplitude * amplitude) * scale;
            Vector2 p = art.Lamps[i] * art.Bounds.Size;
            Glow(p, size, size, art.Light);

            if (p.X > 0)
            {
                Glow(new Vector2(-p.X, p.Y), size, size, art.Light);
            }
            else
            {
                Glow(p, size * 2, 1.4f, Colors.White);
            }
        }
    }

    private void DrawAttackCharge(AlienBoss boss, BossArt art)
    {
        double timer = boss.Kind is AlienBossKind.SludgeMaw or AlienBossKind.BoneBroodmother
            ? Math.Min(boss.AttackTimer, boss.SpecialTimer)
            : boss.AttackTimer;

        if (timer is <= 0 or >= .7)
        {
            return;
        }

        float charge = (float)(1 - timer / .7);
        float radius = 6 + charge * 32;
        Glow(art.Focus, radius, radius, art.Light);
        Glow(art.Focus, radius * 2.35f, 1 + charge, Colors.White);

        if (quality > 0)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * MathF.PI * .25f + charge * 2.8f;
                float distance = (1 - charge) * (47 + 8 * (i % 3));
                Glow(art.Focus + Vector2.FromAngle(angle) * distance, 4, 4, art.Light);
            }
        }
    }

    private void DrawSludge(Shot shot)
    {
        float radius = MathF.Max(4.2f, (float)shot.Radius);
        float angle = (float)shot.Angle;
        Color color = Tint(shot.Tint);
        Vector2 stretch = shot.SludgeVomit ? new Vector2(1.32f, .82f) : Vector2.One;
        canvas.DrawSetTransform(offset + Point(shot.Position) * zoom, Point(shot.Velocity).Angle(), stretch * zoom);

        if (quality > 0)
        {
            int count = shot.SludgeVomit ? 2 : 4;

            for (int i = count; i > 0; i--)
            {
                float size = radius * (.18f + i * .08f);
                Vector2 p = new(-radius * (.55f + i * .54f), MathF.Sin(angle + i * 1.9f) * radius * .2f);
                canvas.DrawCircle(p, size, new Color(color, .14f + i * .067f));
            }

            Glow(default, radius * 2.6f, radius * 2.6f, new Color(color, .58f));
        }

        int lobes = shot.SplitAge > 0 ? 7 : 4;
        for (int i = 0; i < lobes; i++)
        {
            float wobble = .68f + MathF.Sin((float)shot.Age * 11 + i * 2.1f) * .08f;
            float size = radius * (.34f + .09f * MathF.Sin(i * 3.7f + angle));
            Vector2 p = Vector2.FromAngle(i * MathF.Tau / lobes + angle * .31f) * radius * wobble;
            canvas.DrawCircle(p, size, color);
        }

        canvas.DrawCircle(default, radius, color.Darkened(.32f));
        canvas.DrawArc(default, radius, 0, MathF.Tau, 28, Tint(0xcda8eb5b), .85f, true);
        Glow(Vector2.One * (-radius * .23f), radius * 1.3f, radius * 1.3f, color.Lightened(.32f));
        canvas.DrawCircle(new Vector2(-.3f, -.27f) * radius, radius * .18f, Tint(0xafe6ffa1));
        canvas.DrawCircle(new Vector2(.27f, .21f) * radius, radius * .15f, Tint(0x912a531b));
    }
}
