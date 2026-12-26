using System;
using Godot;
using MaelstromEventHorizon.Domain.Entities;

namespace EventHorizon;

internal sealed partial class PlayfieldRenderer
{
    private const int Size = 512;
    private readonly Texture2D?[,] fissures = new Texture2D?[3, 2];

    private void DrawFissures(Asteroid rock, Texture2D sprite, int material, Rect2 bounds, double time)
    {
        int palette = rock.Colossal ? 1 : 0;
        Texture2D seams = fissures[material, palette] ??= BuildFissures(sprite, material, rock.Colossal);
        double health = rock.HitPoints / (rock.Colossal ? 6d : 3d);
        double pulse = Math.Sin(time * (6 - health * 3) + rock.Seed);
        float opacity = (float)(.94 - .19 * health + .06 * pulse);
        canvas.DrawTextureRect(seams, bounds, false, new Color(Colors.White, opacity));
    }

    private static Texture2D BuildFissures(Texture2D sprite, int material, bool colossal)
    {
        // Keep the fissures stable as the asteroid rotates.
        // They line up with individual craters on each 512 px sprite.
        float[] heat = new float[Size * Size];
        Random noise = new(3988 + material);

        void Trace(double width, params (int X, int Y)[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                (int x, int y) = points[i - 1];
                int dx = points[i].X - x;
                int dy = points[i].Y - y;
                int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
                double wobble = 0;

                for (int j = 0; j < steps; j++)
                {
                    double t = (double)j / steps;
                    wobble = .87 * wobble + noise.NextDouble() * 3 - 1.5;
                    double taper = Math.Min(1, Math.Min(i - 1 + t, points.Length - i - t));
                    double radius = width * (.2 + .8 * taper) * (.58 + noise.NextDouble() * .39);
                    radius *= .83 + .26 * Math.Sin(1.8 * (i + t)) + .25 * Math.Sin(8 * (i + t));
                    int px = x + (int)(t * dx + dy * wobble / steps);
                    int py = y + (int)(t * dy - dx * wobble / steps);
                    DepositHeat(heat, px, py, radius);

                    if (width > 2 && j == 0 && i % 2 == 0)
                    {
                        int side = noise.Next(2) == 0 ? -1 : 1;
                        Trace(1.1, (px, py), (x + side * dy / 3, y - side * dx / 3),
                            (x + side * dy / 2 + dx / 3, y - side * dx / 2 + dy / 3));
                    }
                }
            }
        }

        switch (material)
        {
            case 0: // Basalt
                Trace(3.8, (150, 317), (163, 298), (213, 286), (230, 258), (220, 242), (249, 230),
                    (284, 212), (305, 202), (318, 177), (307, 147), (335, 122), (366, 119), (376, 89));
                Trace(2.2, (220, 242), (205, 184), (178, 192), (193, 161), (223, 146), (234, 122));
                Trace(4.2, (305, 202), (302, 233), (338, 242), (377, 228), (384, 285), (360, 327),
                    (347, 353), (330, 370), (341, 392), (308, 430), (292, 456));
                Trace(2.3, (347, 353), (282, 329), (266, 338), (233, 378), (171, 356));
                Trace(1.6, (384, 285), (402, 295), (427, 275));
                break;
            case 1: // Fractured stone
                Trace(4.6, (100, 318), (119, 265), (153, 262), (183, 211), (213, 200), (239, 190),
                    (266, 137), (283, 145), (325, 108), (339, 99), (357, 58));
                Trace(4.8, (239, 190), (263, 211), (273, 224), (308, 267), (293, 324), (254, 365),
                    (242, 380), (234, 409), (214, 439));
                Trace(2.5, (213, 200), (204, 235), (174, 265), (172, 293), (216, 350));
                Trace(2.2, (266, 137), (231, 93), (205, 87));
                Trace(2.5, (293, 324), (334, 314), (343, 337), (366, 329), (392, 359));
                Trace(1.5, (183, 211), (169, 154), (152, 130));
                break;
            default: // Iron
                Trace(4, (151, 145), (166, 203), (194, 224), (226, 215), (251, 262), (230, 293),
                    (210, 323), (181, 345), (201, 384), (193, 427));
                Trace(3.8, (226, 215), (231, 173), (293, 147), (318, 110), (314, 73));
                Trace(4.3, (201, 384), (250, 382), (301, 350), (300, 318), (341, 308),
                    (374, 267), (376, 229), (363, 198));
                Trace(2.1, (374, 267), (425, 249), (451, 217));
                Trace(2.6, (301, 350), (343, 374), (381, 359), (397, 385));
                Trace(2.4, (181, 345), (148, 317), (135, 278), (92, 271));
                break;
        }

        // Use the rock silhouette and relief once, then pulse the resulting texture during play.
        using Image? rock = sprite.GetImage();
        byte[]? surface = null;
        if (rock is not null && rock.GetWidth() == Size && rock.GetHeight() == Size)
        {
            rock.Convert(Image.Format.Rgba8);
            surface = rock.GetData();
        }

        byte[] pixels = new byte[Size * Size * 4];

        for (int i = 0; i < heat.Length; i++)
        {
            int p = i * 4;
            float h = heat[i];
            if (surface is not null)
            {
                float visibility = surface[p + 3] / 255f;
                float relief = 1.2f - surface[p + 1] / 255f;
                h = Math.Min(1, h * relief * visibility);
            }

            pixels[p] = 255;
            pixels[p + 1] = (byte)(255 * (colossal ? h * h * .85 : .06 + .94 * h));
            pixels[p + 2] = (byte)(255 * (colossal ? .42 + .58 * h : h * h * .72));
            pixels[p + 3] = (byte)(255 * Math.Clamp(h * 3.8 - .1, 0, 1));
        }

        using Image image = Image.CreateFromData(Size, Size, false, Image.Format.Rgba8, pixels);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private static void DepositHeat(float[] heat, int x, int y, double radius)
    {
        int reach = (int)Math.Ceiling(radius * 6);
        float scale = (float)(1 / (radius * radius));

        for (int row = Math.Max(0, y - reach); row <= Math.Min(Size - 1, y + reach); row++)
        {
            int dy = row - y;

            for (int col = Math.Max(0, x - reach); col <= Math.Min(Size - 1, x + reach); col++)
            {
                int dx = col - x;
                float intensity = 1 / (1 + scale * (dx * dx + dy * dy));
                int index = row * Size + col;
                heat[index] = Math.Max(heat[index], intensity);
            }
        }
    }
}
