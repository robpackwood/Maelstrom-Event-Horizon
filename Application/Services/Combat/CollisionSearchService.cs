using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;

namespace MaelstromEventHorizon.Application.Services.Combat;

internal sealed partial class CollisionService
{
    private static Asteroid? FindBonusImpact(GameEngine game)
    {
        if (game is not { PlayerRespawning: false, IsBonusStage: true, BonusStageFailed: false })
        {
            return null;
        }

        foreach (Asteroid asteroid in game.Asteroids)
        {
            if (asteroid is { Alive: true, ExitsArena: true } && game.Touching(game.Player, asteroid))
            {
                return asteroid;
            }
        }

        return null;
    }

    private static Asteroid? FindHitAsteroid(GameEngine game, Shot shot, CollisionSpatialHash hash)
    {
        if (game.Asteroids.Count == 0)
        {
            return null;
        }

        foreach (List<Body> cell in hash.NearbyCells(shot))
        {
            for (int i = 0; i < cell.Count; i++)
            {
                if (cell[i] is Asteroid { Alive: true } asteroid &&
                    asteroid != shot.LastPiercedAsteroid &&
                    game.Touching(shot, asteroid))
                {
                    return asteroid;
                }
            }
        }

        return null;
    }

    private static Body? FindPlayerShotTarget(GameEngine game, Shot shot, CollisionSpatialHash hash)
    {
        Body? target = null;
        int bestPriority = int.MaxValue;

        foreach (List<Body> cell in hash.NearbyCells(shot))
        {
            for (int i = 0; i < cell.Count; i++)
            {
                Body body = cell[i];

                if (!body.Alive || body == shot.LastPiercedAsteroid)
                {
                    continue;
                }

                // Keep the first hit of each type and only test candidates that can outrank it.
                int priority = body switch
                {
                    Asteroid => 0,
                    Fighter => 1,
                    AlienBoss => 2,
                    HomingMine => 3,
                    GravityVortex => 4,
                    Nova { Detonated: false } => 5,
                    Comet => 6,
                    Pickup { Kind: PickupKind.Multiplier or PickupKind.Bonus } => 7,
                    _ => int.MaxValue
                };

                if (priority >= bestPriority)
                {
                    continue;
                }

                bool hit = body is Comet comet ? game.TouchingComet(shot, comet) : game.Touching(shot, body);

                if (!hit)
                {
                    continue;
                }

                if (body is Asteroid)
                {
                    return body;
                }

                target = body;
                bestPriority = priority;
            }
        }

        return target;
    }

    private static Body? FindPlayerDanger(GameEngine game)
    {
        return FirstTouchingPlayer(game, game.Asteroids) ??
               FirstTouchingPlayer(game, game.Fighters) ??
               FirstTouchingPlayer(game, game.Bosses) ??
               FirstTouchingPlayer(game, game.Mines) ??
               FirstTouchingPlayer(game, game.Vortices);
    }

    private static Body? FirstTouchingPlayer<T>(GameEngine game, List<T> bodies) where T : Body
    {
        for (int i = 0; i < bodies.Count; i++)
        {
            T body = bodies[i];

            if (body.Alive && game.Touching(game.Player, body))
            {
                return body;
            }
        }

        return null;
    }
}
