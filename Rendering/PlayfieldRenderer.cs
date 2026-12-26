using System;
using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace EventHorizon;

internal sealed partial class PlayfieldRenderer
{
    private const float Width = (float)GameEngine.Width;
    private const float Height = (float)GameEngine.Height;
    private readonly Node2D canvas;
    private readonly Func<string, Texture2D> texture;
    private readonly Font font = ThemeDB.FallbackFont;
    private readonly Vector2[] copies = new Vector2[4];
    private Vector2 offset;
    private float zoom;
    private bool wrap;
    private int quality;

    internal PlayfieldRenderer(Node2D canvas, Func<string, Texture2D> texture)
    {
        this.canvas = canvas;
        this.texture = texture;
    }

    internal void Draw(GameEngine game, Vector2 pan)
    {
        quality = game.VisualQuality;
        SetCamera(game);
        DrawStars(game, pan);

        if (game.IsBonusStage)
        {
            DrawTrialGuides(game);
        }

        foreach (GravityVortex vortex in game.Vortices)
        {
            DrawVortex(vortex);
        }

        foreach (Nova nova in game.Novas)
        {
            DrawNova(nova);
        }

        foreach (Comet comet in game.Comets)
        {
            DrawComet(comet);
        }

        foreach (Pickup pickup in game.Pickups)
        {
            DrawPickup(pickup);
        }

        foreach (Asteroid rock in game.Asteroids)
        {
            DrawRock(rock, game.TotalTime);
        }

        foreach (Fighter fighter in game.Fighters)
        {
            DrawFighter(fighter);
        }

        foreach (AlienBoss boss in game.Bosses)
        {
            if (boss.Alive)
            {
                DrawBoss(game, boss);
            }
        }

        foreach (HomingMine mine in game.Mines)
        {
            float pulse = 1 + (float)Math.Sin(game.TotalTime * 14) * .22f;
            Color light = Tint(0xffff4014);

            foreach (Vector2 p in Positions(mine, 42))
            {
                Pose(p, mine.Angle);
                Glow(default, 34 * pulse, 34 * pulse, light);
                Sprite("hazard-mine-v2.png", 54);
                Pose(p);
                Glow(default, 11 * pulse, 11 * pulse, light);
                Glow(default, 32 * pulse, 1.2f, light);
            }
        }

        foreach (Shot shot in game.Shots)
        {
            DrawShot(game, shot);
        }

        DrawShip(game);
        DrawEffects(game);
        canvas.DrawSetTransform(Vector2.Zero);

        if (game.RicochetArenaActive)
        {
            DrawArena();
            canvas.DrawSetTransform(Vector2.Zero);
        }
    }

    private void SetCamera(GameEngine game)
    {
        wrap = !game.RicochetArenaActive && game.Mode is not (GameMode.WaveOutro or GameMode.WaveIntro);
        zoom = 1;
        offset = Point(game.ScreenShakeOffset);

        if (game.Mode is not (GameMode.WaveOutro or GameMode.WaveIntro))
        {
            return;
        }

        bool outro = game.Mode == GameMode.WaveOutro;
        double time = game.TransitionElapsed;
        float progress = outro
            ? Ease((time - GameEngine.WaveExitDelay) / 2.1)
            : Ease(time / GameEngine.WaveFadeInDuration);
        zoom = outro ? 1 + 2.5f * progress : 3.1f - 2.1f * progress;
        Vector2 center = new(Width / 2, Height / 2);
        Vector2 focus = center.Lerp(Point(game.Player.Position), outro ? Ease(time / GameEngine.WaveExitDelay) : 1);
        offset = center + (Point(game.ScreenShakeOffset) - focus) * zoom;

        static float Ease(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return (float)(t * t * (3 - 2 * t));
        }
    }

    private static Vector2 Point(V2 p) => new((float)p.X, (float)p.Y);
    private static Color Tint(uint argb) => new((argb << 8) | (argb >> 24));

    private void Pose(Vector2 position, double angle = 0, double scale = 1)
    {
        canvas.DrawSetTransform(offset + position * zoom, (float)angle, Vector2.One * (float)scale * zoom);
    }

    // Collisions use the shortest wrapped distance. Show the matching sliver on the opposite edge.
    private ReadOnlySpan<Vector2> Positions(Body body, float extent)
    {
        Vector2 p = Point(body.Position);
        copies[0] = p;
        int count = 1;

        if (wrap && body is not (Pickup { Kind: PickupKind.RescueShip } or Asteroid { ExitsArena: true }
                or Shot { BossShot: true }))
        {
            float dx = p.X < extent ? Width : p.X > Width - extent ? -Width : 0;
            float dy = p.Y < extent ? Height : p.Y > Height - extent ? -Height : 0;

            if (dx != 0)
            {
                copies[count++] = p + new Vector2(dx, 0);
            }

            if (dy != 0)
            {
                copies[count++] = p + new Vector2(0, dy);
            }

            if (dx != 0 && dy != 0)
            {
                copies[count++] = p + new Vector2(dx, dy);
            }
        }

        return copies.AsSpan(0, count);
    }

    private void Sprite(string file, float size, Color? color = null, float anchor = .5f)
    {
        canvas.DrawTextureRect(texture(file), new Rect2(-size * anchor, -size / 2, size, size), false, color);
    }

    private void Label(Vector2 point, string value, int size, Color color, bool outline = true)
    {
        Vector2 baseline = point - new Vector2(240, 0);

        if (outline)
        {
            canvas.DrawStringOutline(font, baseline, value, HorizontalAlignment.Center, 480, size, 3,
                new Color(.01f, .03f, .08f, color.A * .9f));
        }

        canvas.DrawString(font, baseline, value, HorizontalAlignment.Center, 480, size, color);
    }

    private void DrawRock(Asteroid rock, double time)
    {
        int material = (rock.Seed & int.MaxValue) % 3;
        (string file, Color tint) = rock.Steel
            ? ("asteroid-metal.png", new Color(.8f, 1.12f, 1.4f))
            : material switch
            {
                0 => ("asteroid-basalt.png", new Color(1.23f, 1.09f, .93f)),
                1 => ("asteroid-fractured.png", new Color(1.03f, 1.12f, 1.21f)),
                _ => ("asteroid-iron.png", new Color(1.23f, 1, .86f))
            };

        Texture2D sprite = texture(file);
        float size = (float)rock.Radius * (rock.Steel ? 2.3f : 2.2f);
        Rect2 bounds = new(-size / 2, -size / 2, size, size);

        foreach (Vector2 p in Positions(rock, size * (rock.Mega ? .68f : .55f)))
        {
            Pose(p, rock.Angle);

            if (rock.Mega && quality > 0)
            {
                float halo = (float)rock.Radius * 1.47f;
                Glow(default, halo, halo, Tint(rock.Colossal ? 0xffff2071 : 0xffff4f12));
            }

            canvas.DrawTextureRect(sprite, bounds, false, tint);

            if (rock.Mega)
            {
                DrawFissures(rock, sprite, material, bounds, time);
            }
        }
    }

    private void DrawShip(GameEngine game)
    {
        Ship ship = game.Player;

        // Lives counts spare ships. The current ship stays visible when no spares remain.
        if (game.PlayerRespawning || game.Mode is GameMode.WaveSummary or GameMode.WaveSummaryExit
                or GameMode.GameOverDelay or GameMode.GameOver or GameMode.NameEntry ||
#if TOOLS
            !TrailerPilot.Active &&
#endif
            (game.Mode == GameMode.Playing && ship is { Invulnerable: > 0, SpawnShieldTime: <= 0 } &&
             ((int)(game.TotalTime * 12) & 1) == 0))
        {
            return;
        }

        float time = (float)game.TotalTime;
        float flicker = MathF.Sin(time * 36) + .6f * MathF.Sin(time * 57);
        float beat = MathF.Sin(time * 7.5f);
        float flare = ship.Thrusting ? 10 + flicker : 5 + beat * .6f;
        float aft = ship.Giant ? -16 : -14.4f;
        float wing = ship.Giant ? 11.6f : 14.8f;
        float nozzle = ship.Giant ? -24 : -25.2f;

        foreach (Vector2 p in Positions(ship, 76 * (float)ship.VisualScale))
        {
            Pose(p, ship.Angle, ship.VisualScale);

            if (ship.Thrusting)
            {
                float length = 35 + 16 * (float)game.ThrustRamp + 3 * flicker;
                float side = 11 + 12 * (float)game.ThrustRamp - flicker;
                canvas.DrawTextureRect(jet, new Rect2(aft - length, -9, length + 2, 18), false);
                canvas.DrawTextureRect(jet, new Rect2(nozzle - side, -wing - 6, side + 2, 12), false);
                canvas.DrawTextureRect(jet, new Rect2(nozzle - side, wing - 6, side + 2, 12), false);
            }

            Sprite(ship.Giant ? "player-ship-giant.png" : "player-ship.png", ship.Giant ? 80 : 72,
                new Color(1.2f, 1.38f, 1.55f));
            Color blue = Tint(0xff45dfff);
            Glow(new Vector2(aft, 0), flare * 1.6f, flare, blue);
            Glow(new Vector2(nozzle, -wing), flare, flare, blue);
            Glow(new Vector2(nozzle, wing), flare, flare, blue);
            Color amber = Tint(0xffffae31);
            Glow(new Vector2(ship.Giant ? 17.1f : 11.6f, 0), 7 + beat, 6 + beat, amber);

            if (quality > 0)
            {
                Vector2 lamp = ship.Giant ? new(-3.9f, 16.1f) : new(-7.5f, 15);
                Glow(lamp, 4 + beat, 4 + beat, amber);
                Glow(new Vector2(lamp.X, -lamp.Y), 4 + beat, 4 + beat, ship.Giant ? blue : amber);
                Glow(new Vector2(1, 0), 10, 8, new Color(blue, .55f));
            }

            Pose(p);
            DrawShields(game, time);
        }
    }

    private void DrawFighter(Fighter fighter)
    {
        // Each engine position is a fraction of the source art relative to its center.
        (string file, uint tint, float width, float aft, float spread, float yOffset, bool triple) =
            fighter.Kind switch
            {
                FighterKind.Interceptor => ("enemy-interceptor.png", 0xff3fe4ff, 52f, -.355f, .095f, -.008f, false),
                FighterKind.Wisp => ("enemy-wisp.png", 0xff9d70ff, 54f, -.27f, .213f, -.012f, true),
                FighterKind.Bulwark => ("enemy-bulwark.png", 0xffffa540, 92f, -.408f, .19f, -.015f, true),
                FighterKind.Lancer => ("enemy-lancer.png", 0xffff3faf, 66f, -.344f, .103f, -.01f, true),
                _ => ("enemy-raider.png", 0xffff3970, 72f, -.444f, .1f, .024f, false)
            };

        Texture2D hull = texture(file);
        width *= fighter.Elite ? 1.12f : 1;
        float height = width * hull.GetHeight() / hull.GetWidth();
        float throttle = .55f + MathF.Min(.65f, (float)fighter.Velocity.Length / 180);
        float length = width * throttle * (.29f + MathF.Sin((float)fighter.Age * 31) * .04f);
        Color glow = Tint(fighter.Elite ? 0xffffb530 : tint);
        float halo = (float)fighter.Radius * (fighter.Elite ? 1.95f : 1.58f);

        foreach (Vector2 p in Positions(fighter, width))
        {
            Pose(p, fighter.Angle);
            Glow(default, halo, halo, new Color(glow, .82f));

            for (int side = -1; side <= 1; side += triple ? 1 : 2)
            {
                float y = height * (yOffset + side * spread);
                Glow(new Vector2(aft * width - 2, y), length, height * .088f, glow);

                if (quality > 0)
                {
                    Glow(new Vector2(aft * width - length * .28f, y), length * 1.5f, 1.5f, glow.Lightened(.5f));
                }
            }

            canvas.DrawTextureRect(hull, new Rect2(-width / 2, -height / 2, width, height), false);
        }
    }

    private void DrawShot(GameEngine game, Shot shot)
    {
        bool ricochet = game.RicochetArenaActive;
        if (shot.Sludge && !ricochet)
        {
            DrawSludge(shot);
            return;
        }

        float radius = ricochet ? MathF.Max(7.5f, (float)shot.Radius * 1.35f) :
            shot.BossShot ? MathF.Max(6.2f, (float)shot.Radius) :
            shot.Enemy ? 5.2f : MathF.Max(4.3f, (float)shot.Radius);
        Color color = shot.BossShot ? Tint(shot.Tint) : shot.Enemy ? Tint(0xffff3d47) : shot.PowerLevel switch
        {
            1 => Tint(0xff35eed2),
            2 => Tint(0xffa774ff),
            3 => Tint(0xffff68a8),
            _ => Tint(0xff2fc9ff)
        };

        foreach (Vector2 p in Positions(shot, shot.Laser ? 100 : 36))
        {
            Pose(p, Math.Atan2(shot.Velocity.Y, shot.Velocity.X));
            if (quality > 0)
            {
                float halo = radius * (quality == 2 && !ricochet ? 3.9f : 2.8f);
                Glow(default, halo, halo, new Color(color, .8f));
            }

            if (ricochet)
            {
                Sprite("ricochet-shot-sprite.png", radius * 3.6f, anchor: .625f);
                continue;
            }

            if (shot.Laser)
            {
                float pulse = .9f + .1f * (float)Math.Sin(game.TotalTime * 25 + shot.Age * 17);
                Sprite("laser-shot-sprite.png", MathF.Min(100, radius * 12), new Color(Colors.White, pulse), .81f);
            }
            else
            {
                if (quality == 2)
                {
                    float length = (float)shot.Velocity.Length * .038f;
                    Glow(new Vector2(-length * .45f, 0), length * .75f, radius * .68f, color);
                }

                if (shot.Enemy)
                {
                    canvas.DrawCircle(default, radius, color);
                    canvas.DrawCircle(default, radius * .55f, Colors.White);
                }
                else
                {
                    Sprite("player-shot-sprite.png", radius * 4.2f);
                }
            }

            if (!shot.Enemy && shot.PowerLevel > 0)
            {
                float angle = (float)shot.Angle;
                canvas.DrawArc(default, radius * 1.38f, angle, angle + 2.7f + shot.PowerLevel * .49f,
                    24, color, .7f + shot.PowerLevel * .28f, true);
            }
        }
    }

    private void DrawPickup(Pickup pickup)
    {
        (string file, float size, uint tint) = pickup.Kind switch
        {
            PickupKind.Canister => ("item-canister.png", 42, 0xff50eaff),
            PickupKind.Multiplier => ("bonus-multiplier.png", 44, 0xffc265ff),
            PickupKind.Bonus => ("bonus-dollar.png", 44, 0xffffd54b),
            PickupKind.TimeFreeze => ("pickup-time-freeze.png", 56, 0xff7eeeff),
            PickupKind.SmartBomb => ("pickup-smart-bomb.png", 56, 0xffff5b4a),
            PickupKind.RicochetArena => ("pickup-ricochet-arena.png", 56, 0xffffae5d),
            _ => ("rescue-ship.png", 72 * (float)Ship.BaseVisualScale, 0xff5bff94)
        };

        bool coin = pickup.Kind is PickupKind.Multiplier or PickupKind.Bonus;
        float beat = (float)Math.Sin(pickup.Age * (coin ? 6 : 8.5) + (int)pickup.Kind);
        float pulse = coin ? 1 + beat * .08f : 1 + (beat + 1) * .115f;
        float halo = (float)pickup.Radius * pulse * 2.45f;
        Color color = Tint(tint);

        foreach (Vector2 p in Positions(pickup, halo))
        {
            Pose(p, pickup.Angle);
            Glow(default, halo, halo, color);

            if (pickup.Kind is PickupKind.TimeFreeze or PickupKind.SmartBomb or PickupKind.RicochetArena)
            {
                float radius = ((float)pickup.Radius + 9 + beat * 2) * pulse;
                canvas.DrawArc(default, radius, 0, MathF.Tau, 72, new Color(color, .7f), 1.5f, true);
                canvas.DrawArc(default, radius + 4, 0, 1.47f, 24, Colors.White, 2, true);
            }

            Sprite(file, coin ? size : size * pulse);

            if (pickup.Kind == PickupKind.RescueShip)
            {
                float lamp = .7f + .18f * MathF.Sin((float)pickup.Age * 8.5f);
                Vector2 nose = new(10 * (float)Ship.BaseVisualScale * pulse, 0);
                Glow(nose, 9, 9, color);
                canvas.DrawCircle(nose, 2.75f, new Color(Colors.White, lamp));
            }

            if (coin)
            {
                Pose(p);
                string label = pickup.Kind == PickupKind.Multiplier ? $"{pickup.Value}x" : $"${pickup.Value / 1000}K";
                Label(new Vector2(0, 4), label, 11, Colors.White);
            }
        }
    }

    private void DrawComet(Comet comet)
    {
        const float length = (float)Comet.TrailLength;
        const float width = length * 256 / 152;
        float pulse = 1 + ((float)Math.Sin(comet.Age * 9) + 1) * .09f;
        Color color = Tint(comet.Tint);

        foreach (Vector2 p in Positions(comet, length + 60))
        {
            Pose(p, Math.Atan2(comet.Velocity.Y, comet.Velocity.X));
            Glow(new Vector2(-length * .46f, 0), length * .55f, 11, color);
            canvas.DrawTextureRect(texture("comet-tail-v2.png"), new Rect2(-width * 201 / 256, -40, width, 80), false);

            int streaks = quality switch { 0 => 0, 1 => 5, _ => 9 };
            for (int i = 0; i < streaks; i++)
            {
                float t = (float)((comet.Age * .95 + i * .618) % 1);
                float y = MathF.Sin(i * 13.1f) * (13 - 10 * t);
                Glow(new Vector2(-t * length, y), 22 * (1 - t), 1.9f - t, color);
            }

            Pose(p);
            Glow(default, 52 * pulse, 52 * pulse, color);
            Glow(default, 68 * pulse, 1.6f, Colors.White);
            Sprite($"comet-head-{comet.Tint:x8}.png", 80 * pulse);
            Label(new Vector2(0, 4), $"${comet.Value / 1000}K", 11, Tint(0xff1e161c), false);
        }
    }
}
