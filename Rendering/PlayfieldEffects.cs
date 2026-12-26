using System;
using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Effects;
using MaelstromEventHorizon.Domain.Entities;

namespace EventHorizon;

internal sealed partial class PlayfieldRenderer
{
    // Bake each falloff once. Every particle, engine and shield reuses these small mipmapped textures.
    private readonly Texture2D bloom = Bake(128, 128, (x, y) =>
        new Color(Colors.White, MathF.Max(0, MathF.Exp(-5.7f * (x * x + y * y)) - .004f)));
    private readonly Texture2D jet = Bake(256, 96, JetPixel);
    private readonly Texture2D shell = Bake(256, 256, ShieldPixel);
    private readonly Texture2D shockFront = Bake(256, 256, (x, y) =>
    {
        float radius = MathF.Sqrt(x * x + y * y);
        float alpha = radius switch
        {
            < .55f => 0,
            < .75f => 17 * (radius - .55f) / .2f,
            < .89f => 17 + 81 * (radius - .75f) / .14f,
            < .92f => 98 - 53 * (radius - .89f) / .03f,
            < 1 => 45 * (1 - radius) / .08f,
            _ => 0
        };
        return new Color(Colors.White, alpha / 255);
    });

    private static Texture2D Bake(int width, int height, Func<float, float, Color> sample)
    {
        byte[] pixels = new byte[width * height * 4];
        int i = 0;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color color = sample((2f * x + 1) / width - 1, (2f * y + 1) / height - 1);
                pixels[i++] = (byte)color.R8;
                pixels[i++] = (byte)color.G8;
                pixels[i++] = (byte)color.B8;
                pixels[i++] = (byte)color.A8;
            }
        }

        using Image image = Image.CreateFromData(width, height, false, Image.Format.Rgba8, pixels);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private static Color JetPixel(float x, float y)
    {
        float t = (x + 1) * .5f;
        float cell = .87f + .13f * MathF.Cos(31 * t);
        float spread = (.08f + .25f * t) * cell;
        float halo = MathF.Exp(-y * y * 4) * t;
        float flame = MathF.Exp(-y * y / (spread * spread));
        float core = flame * flame * t * t * cell;
        float alpha = MathF.Min(1, t * flame * 2.6f + halo * .45f);
        return new Color(MathF.Min(1, (1.95f * core + .17f * halo) / alpha),
            MathF.Min(1, (.19f * halo + 1.85f * t * t * flame) / alpha), 1, alpha);
    }

    private static Color ShieldPixel(float x, float y)
    {
        float r = 1.25f * MathF.Sqrt(x * x + y * y);
        float edge = MathF.Abs(r - 1);
        float alpha = .85f * MathF.Exp(-edge * 31) + .22f * MathF.Exp(-edge * 10);

        if (r < 1)
        {
            // Project the honeycomb onto a hemisphere, tightening the pattern at the limb.
            float scale = 125 * MathF.Asin(r) / MathF.Max(.001f, r);
            float u = MathF.Abs(MathF.IEEERemainder(x * scale, 45));
            float v = MathF.Abs(MathF.IEEERemainder(y * scale, 25.98076f));
            float side = MathF.Min(Hex(u, v), Hex(22.5f - u, 12.99038f - v));
            float lattice = Math.Clamp(side - 11.65f, 0, 1);
            alpha += r * r * (.08f + lattice * .34f);
        }

        return new Color(Colors.White, MathF.Min(1, alpha));

        static float Hex(float u, float v) => MathF.Max(v, .866025f * u + .5f * v);
    }

    private void Glow(Vector2 p, float rx, float ry, Color tint)
    {
        canvas.DrawTextureRect(bloom, new Rect2(p.X - rx, p.Y - ry, 2 * rx, 2 * ry), false, tint);
    }

    private void DrawShields(GameEngine game, float time)
    {
        Ship ship = game.Player;
        float radius = (float)ship.VisualScale * (ship.Giant ? 38 : 34);
        bool active = ship.Shielding || ship.SpawnShieldTime > 0;

        if (active)
        {
            Color color = Tint(ship.SpawnShieldTime > 0 ? 0xff2aff97 : 0xff2bc3ff);
            DrawShell(radius + 1.25f * MathF.Sin(time * 8), color, time * 1.8f, true, false);
        }

        if (game.ReflectionShieldActive)
        {
            float r = radius + 6 * (float)ship.VisualScale + 1.75f * MathF.Sin(time * 7);
            DrawShell(r, Tint(0xffff9d25), -time * 2, !active, true);
        }

        if (game.ShieldImpactTime > 0)
        {
            float power = Math.Clamp((float)game.ShieldImpactTime / .42f, 0, 1);
            Color flash = new(.62f, .97f, 1, power);
            canvas.DrawArc(default, radius + 24 * (1 - power), 0, MathF.Tau, 96, flash, 2, true);
            Vector2 impact = Point(game.ArenaDelta(ship.Position, game.ShieldImpactPoint));
            Glow(impact, 27, 27, flash);
            Glow(impact, 44, 3, flash);
        }
    }

    private void DrawShell(float radius, Color color, float angle, bool lattice, bool mirror)
    {
        if (lattice)
        {
            float half = radius * 1.25f;
            canvas.DrawTextureRect(shell, new Rect2(-half, -half, 2 * half, 2 * half), false, color);
        }

        canvas.DrawArc(default, radius, 0, MathF.Tau, 96, color.Lightened(.52f), 1.25f, true);
        canvas.DrawArc(default, radius * .94f, 3.6f, 4.12f, 20, new Color(Colors.White, .69f), 1, true);
        canvas.DrawArc(default, radius * .96f, .49f, 1.03f, 20, new Color(Colors.White, .57f), 1, true);

        int glints = mirror ? 2 : quality > 0 ? 1 : 0;
        for (int i = 0; i < glints; i++)
        {
            Vector2 glint = Vector2.FromAngle(angle + i * MathF.PI) * radius;
            Glow(glint, 11, 11, color);
            canvas.DrawCircle(glint, 1.5f, Colors.White);
        }
    }

    private static readonly Vector2[][] Wreck =
    [
        [new(27, 0), new(5, -8), new(0, 0), new(5, 8)],
        [new(4, -7), new(-14, -16), new(-18, -8), new(-9, 0), new(0, 0)],
        [new(0, 0), new(-9, 0), new(-18, 8), new(-14, 16), new(4, 7)],
        [new(-17, -7), new(-8, -4), new(-8, 4), new(-17, 7)],
        [new(-5, -6), new(10, 0), new(-5, 6), new(0, 0)],
        [new(-18, -15), new(-8, -16), new(-7, -6), new(-17, -4)],
        [new(-17, 4), new(-7, 6), new(-8, 16), new(-18, 15)]
    ];

    private static readonly Vector2[][] WreckUv =
        Array.ConvertAll(Wreck, shape => Array.ConvertAll(shape, p => p / 72 + Vector2.One * .5f));

    private void DrawEffects(GameEngine game)
    {
        foreach (ShipDebris piece in game.ShipDebrisPieces)
        {
            Pose(Point(piece.Position), piece.Angle, Ship.BaseVisualScale);
            float fade = (float)Math.Clamp((1 - piece.Age / piece.Lifetime) * 1.8, 0, 1);
            canvas.DrawColoredPolygon(Wreck[piece.Kind], new Color(Colors.White, fade), WreckUv[piece.Kind],
                texture("player-ship.png"));
            canvas.DrawPolyline(Wreck[piece.Kind], new Color(.71f, .94f, .97f, fade * .78f), .9f, true);
        }

        Pose(default);

        foreach (Particle particle in game.Particles)
        {
            float life = (float)Math.Clamp(1 - particle.Age / particle.Lifetime, 0, 1);
            Vector2 p = Point(particle.Position);

            if (particle.ShipExplosion)
            {
                int frame = Math.Min(15, (int)((1 - life) * 16));
                float size = (float)particle.StartSize * (.55f + life * .8f);
                Rect2 bounds = new(p.X - size, p.Y - size, size * 2, size * 2);
                canvas.DrawTextureRect(texture($"ship-explosion-{frame}.png"), bounds, false,
                    new Color(Colors.White, MathF.Min(1, life * 1.5f)));
                continue;
            }

            float radius = (float)particle.StartSize * (.22f + .78f * life);
            Color color = Tint(particle.Color);

            if (quality == 0)
            {
                canvas.DrawCircle(p, radius * .5f, new Color(color, life));
                continue;
            }

            if (quality == 2 && particle.Velocity.LengthSquared > 75 * 75 && life > .18f)
            {
                Vector2 tail = p - Point(particle.Velocity) * (.045f * life);
                canvas.DrawLine(p, tail, new Color(color, life * .57f), Math.Clamp(radius * .35f, .75f, 2));
            }

            float spread = radius * (quality == 2 ? 2.45f : 1.85f);
            Glow(p, spread, spread, new Color(color, life));

            if (quality == 2)
            {
                Glow(p, radius * .95f, radius * .95f, new Color(Colors.White, life * .8f));
            }
        }

        foreach (Shockwave ring in game.Shockwaves)
        {
            float life = (float)Math.Clamp(1 - ring.Age / ring.Lifetime, 0, 1);
            float radius = (float)ring.MaxRadius * (1 - life * life * life);
            Color tint = Tint(ring.Color);
            Vector2 p = Point(ring.Position);

            if (radius > 1)
            {
                float outer = radius * 1.1f;

                if (quality > 0 && outer < 260)
                {
                    Rect2 bounds = new(p.X - outer, p.Y - outer, 2 * outer, 2 * outer);
                    canvas.DrawTextureRect(shockFront, bounds, false, new Color(tint, life * life));
                }
                else if (quality > 0)
                {
                    canvas.DrawArc(p, radius, 0, MathF.Tau, 96, new Color(tint, .17f * life), 10);
                }

                canvas.DrawArc(p, radius, 0, MathF.Tau, 96, new Color(tint.Lightened(.28f), .88f * life),
                    .65f + 2.25f * life, true);
            }

            if (quality == 2 && life > .6f && ring.MaxRadius > 40)
            {
                float size = MathF.Min(68, (float)ring.MaxRadius * .45f) * (life - .6f) * 2.5f;
                Glow(p, size, size, tint);
                Glow(p, size * 1.8f, size * .09f, Colors.White);
            }
        }

        foreach (FloatingText text in game.FloatingTexts)
        {
            float fade = (float)Math.Clamp((1 - text.Age / text.Lifetime) * 2.4, 0, 1);
            Vector2 p = Point(text.Position) - new Vector2(0, (float)text.Age * 34);
            Label(p, text.Text, 18, new Color(Tint(text.Color), fade));
        }
    }

    private void DrawArena()
    {
        const float inset = (float)GameEngine.ArenaWallInset;
        Color steel = Tint(0xff0a1c2b);
        Color light = Tint(0xff8bffe7);
        Color trace = Tint(0x8c29e1d0);
        Color gold = Tint(0xffffd17f);

        for (int side = 0; side < 4; side++)
        {
            float length = side % 2 == 0 ? Width : Height;
            Vector2 origin = new(side is 1 or 2 ? Width : 0, side is 2 or 3 ? Height : 0);
            canvas.DrawSetTransform(origin, side * MathF.PI / 2);
            canvas.DrawRect(new Rect2(0, 0, length, inset), steel);
            canvas.DrawLine(new Vector2(inset, 3.5f), new Vector2(length - inset, 3.5f), trace, 1);

            for (int x = 36; x < length - 35; x += 36)
            {
                canvas.DrawLine(new Vector2(x, 4), new Vector2(x, x % 180 == 0 ? 8 : 5.5f), trace, 1);
            }

            Glow(new Vector2(length / 2, inset), 80, 3, light);
            canvas.DrawRect(new Rect2(length / 2 - 8, 3, 16, 2), gold);
        }

        canvas.DrawSetTransform(Vector2.Zero);
        Rect2 wall = new(inset, inset, Width - inset * 2, Height - inset * 2);
        canvas.DrawRect(wall, Tint(0x3a11e7db), false, 5);
        canvas.DrawRect(wall, light, false, 1.5f, true);

        for (int i = 0; i < 4; i++)
        {
            Vector2 p = new(i % 2 == 0 ? inset : Width - inset, i < 2 ? inset : Height - inset);
            Glow(p, 13, 13, light);
            canvas.DrawCircle(p, 5, steel);
            canvas.DrawCircle(p, 2.5f, gold);
        }
    }
}
