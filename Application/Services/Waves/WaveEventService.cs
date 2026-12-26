using MaelstromEventHorizon.Domain.Entities;

namespace MaelstromEventHorizon.Application.Services.Waves;

internal sealed class WaveEventService
{
    internal void ScheduleEvents(GameEngine game, double dt)
    {
        if (game.IsBonusStage)
        {
            game.UpdateBonusAsteroidStream(dt);
            bool bonusClear = game.BonusAsteroidsRemaining == 0 && !HasAlive(game.Asteroids);

            if (bonusClear)
            {
                game.NextWaveTimer += dt;

                if (game.NextWaveTimer > 1.6)
                {
                    game.BeginWaveOutro();
                }
            }
            else
            {
                game.NextWaveTimer = 0;
            }

            return;
        }

        if (game.IsBossStage)
        {
            bool bossClear = !HasAlive(game.Bosses);

            if (bossClear)
            {
                game.NextWaveTimer += dt;

                if (game.NextWaveTimer > 1.8)
                {
                    game.BeginWaveOutro();
                }
            }
            else
            {
                game.NextWaveTimer = 0;
            }

            return;
        }

        if (game.RescueTimer > 0)
        {
            game.RescueTimer -= dt;

            if (game.RescueTimer <= 0)
            {
                game.SpawnRescueShip();
                game.RescueTimer = -1;
            }
        }

        if (game.RarePowerupTimer > 0)
        {
            game.RarePowerupTimer -= dt;

            if (game.RarePowerupTimer <= 0)
            {
                game.SpawnRarePowerup();
            }
        }

        if (game.CanisterTimer > 0)
        {
            game.CanisterTimer -= dt;

            if (game.CanisterTimer <= 0)
            {
                game.SpawnCanister();
            }
        }

        if (game.MultiplierTimer > 0)
        {
            game.MultiplierTimer -= dt;

            if (game.MultiplierTimer <= 0)
            {
                game.SpawnMultiplier();
            }
        }

        if (game.CometTimer > 0)
        {
            game.CometTimer -= dt;

            if (game.CometTimer <= 0)
            {
                game.SpawnComet();
            }
        }

        if (game.BlackHoleTimer > 0)
        {
            game.BlackHoleTimer -= dt;

            if (game.BlackHoleTimer <= 0)
            {
                game.SpawnVortex();
            }
        }

        if (game.CometStormRemaining > 0)
        {
            game.CometStormSpawnTimer -= dt;

            if (game.CometStormSpawnTimer <= 0)
            {
                game.SpawnCometEntity();
                game.CometStormRemaining--;
                game.CometStormSpawnTimer = .48 + game.Random.NextDouble() * .38;
            }
        }

        game.EventTimer -= dt;

        if (game.EventTimer <= 0)
        {
            game.EventTimer = Math.Max(4.5, 10.5 - game.Wave * .28) + game.Random.NextDouble() * 5;
            int assaultRoll = game.Random.Next(1000);

            switch (game.Wave)
            {
                case >= 3 when assaultRoll < 18:
                    game.SpawnFighterAssault();
                    break;
                case >= 6 when assaultRoll < 27:
                    game.SpawnVortexAssault();
                    break;
                case >= 4 when assaultRoll < 36:
                    game.SpawnNovaAssault();
                    break;
                default:
                    SpawnStandardEvent(game);
                    break;
            }
        }

        bool pendingStorm = game is { CometStormWave: true, CometSpawned: false } || game.CometStormRemaining > 0;

        bool waveClear = !game.PlayerRespawning &&
                         !HasAlive(game.Asteroids) &&
                         !HasAlive(game.Fighters) &&
                         !HasAlive(game.Vortices) &&
                         !pendingStorm &&
                         game.BlackHoleTimer <= 0;

        if (waveClear)
        {
            game.NextWaveTimer += dt;

            if (game.NextWaveTimer > 1.6)
            {
                game.BeginWaveOutro();
            }
        }
        else
        {
            game.NextWaveTimer = 0;
        }
    }

    private static void SpawnStandardEvent(GameEngine game)
    {
        int roll = game.Random.Next(100);

        switch (roll)
        {
            case < 31:
                game.SpawnFighter();
                break;
            case < 49 when game.Wave >= 2:
                game.SpawnMine();
                break;
            case < 63 when game.Wave >= 4:
                game.SpawnNova();
                break;
            case < 76:
            case < 90:
                game.SpawnBonusPickup();
                break;
            default:
                game.SpawnFighter();
                break;
        }
    }

    private static bool HasAlive<T>(List<T> entities) where T : Body
    {
        return entities.Any(entity => entity.Alive);
    }
}
