using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Enums;

namespace EventHorizon;

internal sealed partial class PlayfieldRenderer
{
    private void DrawStars(GameEngine game, Vector2 pan)
    {
        // The ship can fly outside the arena. Repeat just the visible stars
        // in world space so they continue past the camera throughout departure.
        Pose(default);
        Vector2 arena = new(Width, Height);
        Vector2 margin = new(20, 20);
        Vector2 min = -offset / zoom - margin;
        Vector2 max = (arena - offset) / zoom + margin;
        Vector2 trail = game.Player.Thrusting && !game.IsBonusStage
            ? Vector2.FromAngle((float)game.Player.Angle) * -10
            : Vector2.Zero;

        foreach (var star in game.Stars)
        {
            float depth = (float)star.Depth;
            float phase = (float)star.Phase;
            Vector2 drift = game.IsBonusStage
                ? TrialDrift(game.BonusStageVariant, phase) * (float)game.BonusTravelTime * (.45f + depth * .72f)
                : pan * (.45f + depth * 1.3f);
            Vector2 first = min + (Point(star.Position) + drift - min).PosMod(arena);
            if (first.X > max.X || first.Y > max.Y) continue;

            float twinkle = .5f + .5f * MathF.Sin((float)game.TotalTime * (.8f + depth * 1.7f) + phase);
            float size = .36f + depth * depth * (.46f + twinkle * .65f);
            float alpha = (72 + twinkle * 145) / 255;
            Color core = phase < 1.1f ? new Color(1, .86f, .69f, alpha) : new Color(.79f, .89f, 1, alpha);
            for (float y = first.Y; y <= max.Y; y += Height)
            for (float x = first.X; x <= max.X; x += Width)
            {
                Vector2 p = new(x, y);
                if (depth > .7f && quality > 0)
                {
                    Color halo = Tint(phase < 1.1f ? 0x8aff7727u : phase > 5.2f ? 0x8a8f60ffu : 0x8a379effu);
                    Glow(p, size * 8, size * 8, halo);
                    if (depth > .92f && quality == 2)
                    {
                        Glow(p, size * 14, .65f, halo);
                        Glow(p, .65f, size * 14, halo);
                    }
                }
                if (trail != Vector2.Zero && depth > .6f)
                    canvas.DrawLine(p + trail * ((depth - .5f) * 1.6f), p, new Color(.57f, .83f, 1, alpha * .28f), .75f, true);
                canvas.DrawCircle(p, size, core, true, -1, true);
            }
        }
    }

    private static Vector2 TrialDrift(BonusStageKind kind, float phase) => kind switch
    {
        BonusStageKind.Crossfire => new(MathF.Sin(phase) * 110, MathF.Cos(phase) * 95),
        BonusStageKind.SlalomGates => new(-138, 0),
        BonusStageKind.SpiralSwarm => new(-52, 78),
        _ => new(-92, 56)
    };
}
