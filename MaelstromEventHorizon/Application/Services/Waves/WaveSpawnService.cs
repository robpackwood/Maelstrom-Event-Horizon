using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace MaelstromEventHorizon.Application.Services.Waves;

internal sealed class WaveSpawnService
{

    internal void BeginNextWave(GameEngine game)
    {
        game.Mode = GameMode.Playing;
        game.BossCountdown = 0;
        game.BossInvulnerability = 0;
        game.CenterPlayerWithShield();

        game.Wave = game.BonusOnlyMode
            ? game.Wave < 5
                ? 5
                : game.Wave + 5
            : game.BossOnlyMode
                ? game.Wave < 6
                    ? 6
                    : game.Wave + 5
                : game.Wave + 1;

        game.WaveStartedAt = game.TotalTime;

        game.IsBonusStage = game.BonusOnlyMode ||
                            (!game.BossOnlyMode && game.BonusStagesEnabled && game.Wave % 5 == 0);

        game.IsBossStage = game.BossOnlyMode ||
                           (game is { BonusOnlyMode: false, Wave: > 1 } &&
                            game.BossFightsEnabled &&
                            game.Wave % 5 == 1);

        if (game.IsBonusStage && game.Player.Giant)
        {
            game.RestoreGiantShipAfterBonus = true;
            game.Player.SetGiant(false);
        }
        else if (!game.IsBonusStage && game.RestoreGiantShipAfterBonus)
        {
            game.Player.SetGiant(true);
            game.RestoreGiantShipAfterBonus = false;
        }

        bool standardWave = game is { IsBonusStage: false, IsBossStage: false };

        if (standardWave)
        {
            game.AdvanceTemporaryUpgrades();
        }

        game.BonusStageFailed = false;
        game.RespawnTimer = 0;
        game.ThreatRetreatTime = 0;
        game.FighterSpawnedThisWave = false;
        game.MineSpawnedThisWave = false;
        game.BonusTravelTime = 0;
        game.BonusAsteroidsDodged = 0;
        game.WaveBaseCash = 0;
        game.WaveCometCash = 0;
        game.Multiplier = 1;
        game.CanisterSpawned = false;
        game.RarePowerupScheduled = null;
        game.RarePowerupTimer = -1;
        game.MultiplierSpawned = false;
        game.CometSpawned = false;
        game.BlackHoleSpawned = false;
        game.BonusSpawnsDisabled = false;
        game.LevelBonusCash = 2_000;
        game.LevelBonusCountdown = 5;
        game.CometStormRemaining = 0;
        game.CometStormWave = standardWave && game.Random.NextDouble() < .075;
        bool lucky = game.LuckActive;
        double eventChance = lucky ? .8 : 1.0 / 3;
        double canisterChance = .70;

        game.CanisterTimer = standardWave && game.Random.NextDouble() < canisterChance
            ? 3 + game.Random.NextDouble() * 30
            : -1;

        game.MultiplierTimer = standardWave && game.Random.NextDouble() < eventChance
            ? 3 + game.Random.NextDouble() * 7.5
            : -1;

        game.CometTimer = standardWave &&
                          (game.CometStormWave || game.Random.NextDouble() < eventChance)
            ? 3.5 + game.Random.NextDouble() * 7.5
            : -1;

        game.BlackHoleTimer = standardWave && game.Wave > 1 && game.Random.NextDouble() < .125
            ? 3 + game.Random.NextDouble() * 8
            : -1;

        game.BonusAsteroidTotal = 0;
        game.BonusAsteroidsDodged = 0;
        game.BonusAsteroidsRemaining = 0;

        if (game.IsBonusStage)
        {
            int bonusStageNumber = game.Wave / 5;

            game.BonusStageVariant = (BonusStageKind)((bonusStageNumber -
                                                       1) % Enum.GetValues<BonusStageKind>().Length);

            game.BonusAsteroidTotal = game.BonusStageVariant switch
            {
                BonusStageKind.SlalomGates => Math.Min(54, 32 + bonusStageNumber * 4),
                BonusStageKind.SpiralSwarm => Math.Min(34, 14 + bonusStageNumber * 2),
                _ => Math.Min(40, 16 + bonusStageNumber * 2)
            };

            game.BonusAsteroidsRemaining = game.BonusAsteroidTotal;
            game.BonusPatternStep = 0;
            game.BonusAsteroidSpawnTimer = game.BonusStageVariant == BonusStageKind.SlalomGates ? 1.14 : 1.25;
            game.EventTimer = double.MaxValue;
            game.RescueTimer = -1;
            game.Player.Shielding = false;
            game.Player.SpawnShieldTime = 0;
            game.Player.Invulnerable = 0;
            game.ShieldReleaseTimer = 0;
            game.RecyclePlayerShots();
        }
        else if (game.IsBossStage)
        {
            game.EventTimer = double.MaxValue;
            game.RescueTimer = -1;
            SpawnAlienBoss(game);
            game.BossCountdown = 3;
        }
        else
        {
            int normalRocks = 3 + (game.Wave - 1) / 2;
            int rocks = normalRocks;

            if (game.Wave >= 13)
            {
                bool spawnColossal = rocks >= 6 && game.Random.NextDouble() < .22;

                if (spawnColossal)
                {
                    V2 position = game.SafeEdgePosition();

                    game.Asteroids.Add(new Asteroid(
                        position, game.RandomDirection() * game.Random.Next(18, 42), 3, false, game.Random.Next(),
                        mega: true, colossal: true));

                    rocks -= 6;
                }

                while (rocks > 0)
                {
                    V2 position = game.SafeEdgePosition();

                    game.Asteroids.Add(new Asteroid(
                        position, game.RandomDirection() * game.Random.Next(24, 52), 3, false, game.Random.Next(),
                        mega: true));

                    rocks -= Math.Min(3, rocks);
                }
            }
            else
            {
                if (game.Wave > 3 && rocks >= 3 && game.Random.Next(3) == 0)
                {
                    V2 position = game.SafeEdgePosition();

                    game.Asteroids.Add(new Asteroid(
                        position, game.RandomDirection() * game.Random.Next(24, 52), 3, false, game.Random.Next(),
                        mega: true));

                    rocks -= 3;
                }

                for (int i = 0; i < rocks; i++)
                {
                    V2 pos = game.SafeEdgePosition();
                    bool steel = game.Wave >= 4 && i == normalRocks - 1 && game.Wave % 3 == 1;

                    game.Asteroids.Add(new Asteroid(
                        pos, game.RandomDirection() * game.Random.Next(32, 78 + game.Wave * 3), 3, steel,
                        game.Random.Next()));
                }
            }

            if (game.Random.NextDouble() < .20)
            {
                game.RarePowerupScheduled = (PickupKind)(game.Random.Next(3) + (int)PickupKind.TimeFreeze);
                game.RarePowerupTimer = 5 + game.Random.NextDouble() * 9;
            }

            game.EventTimer = 6 + game.Random.NextDouble() * 4;
            double rescueChance = Math.Min(.30, .12 + game.Wave * .008);
            game.RescueTimer = game.Random.NextDouble() < rescueChance ? 5 + game.Random.NextDouble() * 10 : -1;
        }

        game.NextWaveTimer = 0;

        // Disabled boss and bonus stage slots each use a separate, energetic
        // regular-wave track rather than either special-stage soundtrack.
        bool playBossMusic = game.IsBossStage && (game.BossOnlyMode || game.BossFightsEnabled);
        bool disabledBonusStageSlot = !game.BossOnlyMode && !game.BonusStagesEnabled && game.Wave % 5 == 0;

        bool disabledBossStageSlot = !game.BonusOnlyMode &&
                                     !game.BossOnlyMode &&
                                     !game.BossFightsEnabled &&
                                     game.Wave > 1 &&
                                     game.Wave % 5 == 1;

        if (playBossMusic)
        {
            game.Audio.StartBossMusic();
        }
        else if (disabledBonusStageSlot && game.Wave is not 5 and not 10)
        {
            game.Audio.StartDisabledBonusStageMusic();
        }
        else if (disabledBossStageSlot)
        {
            game.Audio.StartDisabledBossStageMusic();
        }
        else
        {
            game.Audio.StartWaveMusic(game.Wave);
        }

        if (game.IsBossStage)
        {
            game.Announce("WARNING! BOSS DETECTED", 3.2);
            game.Audio.Play(SoundCue.BossAlarm);
        }
        else
        {
            string banner = $"WAVE {game.Wave}";
            game.ShowBanner(banner, game.IsBonusStage ? 4 : 2.2);
            game.Audio.Play(SoundCue.Wave, .8);
        }
    }

    internal void UpdateBonusAsteroidStream(GameEngine game, double dt)
    {
        if (game.BonusAsteroidsRemaining <= 0)
        {
            return;
        }

        game.BonusAsteroidSpawnTimer -= dt;

        if (game.BonusAsteroidSpawnTimer > 0)
        {
            return;
        }

        int bonusStageNumber = game.Wave / 5;
        int difficulty = Math.Min(7, 1 + (bonusStageNumber - 1) / 2);

        switch (game.BonusStageVariant)
        {
            case BonusStageKind.DiagonalStorm:
                SpawnDiagonalStorm(game, difficulty);
                break;

            case BonusStageKind.Crossfire:
                SpawnCrossfire(game, difficulty);
                break;

            case BonusStageKind.SlalomGates:
                SpawnSlalomGate(game, difficulty);
                break;

            case BonusStageKind.SpiralSwarm:
                SpawnSpiralSwarm(game, difficulty);
                break;
        }

        game.BonusPatternStep++;
    }

    internal void SpawnFighter(GameEngine game)
    {
        if (HasAlive(game.Fighters))
        {
            return;
        }

        if (game.FighterSpawnedThisWave)
        {
            return;
        }

        game.FighterSpawnedThisWave = true;
        FighterKind kind = SelectFighterKind(game);
        V2 pos = game.SafeEdgePosition();
        game.Fighters.Add(CreateFighter(game, pos, game.RandomDirection() * 80, kind));
        game.Announce("ENEMY INBOUND", 1.5);
        game.Audio.Play(SoundCue.EnemyWarning, .68);
    }

    internal void SpawnFighterAssault(GameEngine game)
    {
        if (HasAlive(game.Fighters) || game.FighterSpawnedThisWave)
        {
            return;
        }

        game.FighterSpawnedThisWave = true;

        for (int i = 0; i < 3; i++)
        {
            FighterKind kind = SelectFighterKind(game);

            game.Fighters.Add(CreateFighter(
                game, game.SafeEdgePosition(), game.RandomDirection() * game.Random.Next(70, 105), kind));
        }

        game.Announce("ENEMY ASSAULT — THREE HOSTILES", 2.2);
        game.Audio.Play(SoundCue.EnemyWarning);
        game.Audio.Play(SoundCue.BossAlarm, .9);
    }

    internal void SpawnMine(GameEngine game)
    {
        if (game.MineSpawnedThisWave)
        {
            return;
        }

        game.MineSpawnedThisWave = true;
        game.Mines.Add(new HomingMine(game.SafeEdgePosition(), game.RandomDirection() * 75));
        game.Announce("HOMING MINE DETECTED", 1.4);
    }

    internal void SpawnVortex(GameEngine game)
    {
        if (game.BlackHoleSpawned)
        {
            return;
        }

        game.BlackHoleSpawned = true;
        game.BlackHoleTimer = -1;
        game.Vortices.Add(new GravityVortex(game.SafePosition(250)));
        game.Announce("BLACK HOLE DETECTED", 1.6);
        game.Audio.Play(SoundCue.Vortex, .52);
    }

    internal void SpawnVortexAssault(GameEngine game)
    {
        game.BlackHoleSpawned = true;
        game.BlackHoleTimer = -1;

        for (int i = 0; i < 3; i++)
        {
            game.Vortices.Add(new GravityVortex(game.SafePosition(250)));
        }

        game.Announce("BLACK HOLE DETECTED", 2.2);
        game.Audio.Play(SoundCue.BossAlarm);
        game.Audio.Play(SoundCue.Vortex, .78);
    }

    internal void SpawnNova(GameEngine game)
    {
        game.Novas.Add(new Nova(game.SafePosition(300)));
        game.Announce("SUPERNOVA DETECTED", 1.8);
        game.Audio.Play(SoundCue.Nova, .42);
    }

    internal void SpawnNovaAssault(GameEngine game)
    {
        for (int i = 0; i < 3; i++)
        {
            game.Novas.Add(new Nova(game.SafePosition(300)));
        }

        game.Announce("SUPERNOVA DETECTED", 2.2);
        game.Audio.Play(SoundCue.BossAlarm);
        game.Audio.Play(SoundCue.Nova, .7);
    }

    internal void SpawnCanister(GameEngine game)
    {
        if (game.BonusSpawnsDisabled)
        {
            return;
        }

        if (game.CanisterSpawned)
        {
            return;
        }

        game.CanisterSpawned = true;
        game.CanisterTimer = -1;
        SpawnCanisterEntity(game);
        game.Announce("UPGRADE AVAILABLE", 1.25);
    }

    internal void SpawnCanisterEntity(GameEngine game)
    {
        if (game.BonusSpawnsDisabled)
        {
            return;
        }

        V2 position = game.SafeEdgePosition();

        V2 destination = new(GameEngine.Width * (.3 + game.Random.NextDouble() * .4),
            GameEngine.Height * (.28 + game.Random.NextDouble() * .44));

        V2 velocity = (destination - position).Normalized * game.Random.Next(48, 82) + game.RandomDirection() * 15;
        game.Pickups.Add(new Pickup(position, velocity, PickupKind.Canister));
    }

    internal void SpawnRarePowerup(GameEngine game)
    {
        if (game.RarePowerupScheduled is not { } kind)
        {
            return;
        }

        game.RarePowerupScheduled = null;
        game.RarePowerupTimer = -1;
        SpawnRarePowerupEntity(game, kind);
    }

    internal void SpawnComet(GameEngine game)
    {
        if (game.BonusSpawnsDisabled)
        {
            return;
        }

        if (game.CometSpawned)
        {
            return;
        }

        game.CometSpawned = true;
        game.CometTimer = -1;

        if (game.CometStormWave)
        {
            game.CometStormRemaining = game.Random.Next(5, 11);
            game.Announce("COMET STORM", 1.8);
            SpawnCometEntity(game);
            game.CometStormRemaining--;
            game.CometStormSpawnTimer = .55;
            return;
        }

        SpawnCometEntity(game);
        game.Announce("BONUS COMET", 1.25);
    }

    internal void SpawnCometEntity(GameEngine game)
    {
        if (game.BonusSpawnsDisabled)
        {
            return;
        }

        bool fromLeft = game.Random.Next(2) == 0;

        V2 position = new(fromLeft ? 1 : GameEngine.Width - 1,
            100 + game.Random.NextDouble() * (GameEngine.Height - 200));

        V2 target = new(fromLeft ? GameEngine.Width + 100 : -100,
            90 + game.Random.NextDouble() * (GameEngine.Height - 180));

        int value = GameEngine.CometValues[game.Random.Next(GameEngine.CometValues.Length)];

        uint tint = value switch
        {
            >= 5000 => 0xffff6e9e,
            >= 3000 => 0xffc977ff,
            >= 2000 => 0xff62dcff,
            >= 1000 => 0xff63f0ca,
            _ => 0xffffc65b
        };

        game.Comets.Add(new Comet(position, (target - position).Normalized * game.Random.Next(310, 430), value, tint));
        game.Audio.Play(SoundCue.CometSpawn, .96);
    }

    internal void SpawnMultiplier(GameEngine game)
    {
        if (game.BonusSpawnsDisabled)
        {
            return;
        }

        if (game.MultiplierSpawned)
        {
            return;
        }

        game.MultiplierSpawned = true;
        game.MultiplierTimer = -1;
        game.Pickups.Add(new Pickup(game.SafePosition(180), V2.Zero, PickupKind.Multiplier, game.Random.Next(2, 6)));
    }

    internal void SpawnBonusPickup(GameEngine game, V2? at = null)
    {
        if (game.BonusSpawnsDisabled)
        {
            return;
        }

        int value = game.Random.Next(1, 6) * 1000;

        game.Pickups.Add(
            new Pickup(at ?? game.SafeEdgePosition(), game.RandomDirection() * 45, PickupKind.Bonus, value));
    }

    internal void SpawnRescueShip(GameEngine game)
    {
        if (game.BonusSpawnsDisabled || game.Lives >= GameEngine.MaxLives)
        {
            return;
        }

        for (int i = 0; i < game.Pickups.Count; i++)
        {
            if (game.Pickups[i] is { Alive: true, Kind: PickupKind.RescueShip })
            {
                return;
            }
        }

        V2 position = game.Random.Next(4) switch
        {
            0 => new V2(game.Random.NextDouble() * GameEngine.Width, -38),
            1 => new V2(GameEngine.Width + 38, game.Random.NextDouble() * GameEngine.Height),
            2 => new V2(game.Random.NextDouble() * GameEngine.Width, GameEngine.Height + 38),
            _ => new V2(-38, game.Random.NextDouble() * GameEngine.Height)
        };

        V2 destination = new(GameEngine.Width * (.3 + game.Random.NextDouble() * .4),
            GameEngine.Height * (.28 + game.Random.NextDouble() * .44));

        Pickup rescue = new(position, (destination - position).Normalized * game.Random.Next(78, 108),
            PickupKind.RescueShip)
        {
            Angle = game.Random.NextDouble() * Math.PI * 2
        };

        game.Pickups.Add(rescue);
        game.ShowBanner("RESCUE SHIP", 1.7);
    }

    internal void RollDrop(GameEngine game, V2 at, double chance = .09)
    {
        if (game.TotalTime - game.WaveStartedAt >= 60)
        {
            return;
        }

        if (game.Random.NextDouble() < chance * .35)
        {
            SpawnBonusPickup(game, at);
        }
    }

    private static bool HasAlive<T>(List<T> bodies) where T : Body
    {
        for (int i = 0; i < bodies.Count; i++)
        {
            if (bodies[i].Alive)
            {
                return true;
            }
        }

        return false;
    }

    private void SpawnAlienBoss(GameEngine game)
    {
        int encounter = Math.Max(1, (game.Wave - 1) / 5);
        AlienBossKind kind = (AlienBossKind)((encounter - 1) % 6);
        V2 position = new(GameEngine.Width * .78, GameEngine.Height * (.28 + game.Random.NextDouble() * .34));
        game.Bosses.Add(new AlienBoss(position, kind, encounter));
    }

    private void SpawnDiagonalStorm(GameEngine game, int difficulty)
    {
        bool aimed = game.BonusPatternStep % 3 == 1;
        V2 origin = new(GameEngine.Width + 60 + game.Random.NextDouble() * 100, -70 + game.Random.NextDouble() * 155);

        V2 target = aimed
            ? game.Player.Position + game.Player.Velocity * .38 +
              new V2(game.Random.Next(-28, 29), game.Random.Next(-28, 29))
            : new V2(-120, 90 + game.BonusPatternStep % Math.Clamp(6 + difficulty, 7, 11) * 72);

        SpawnBonusRock(game, origin, target, 302 + difficulty * 18 + game.Random.NextDouble() * 62, 3);
        game.BonusAsteroidSpawnTimer = Math.Max(.42, .74 - difficulty * .025) + game.Random.NextDouble() * .16;
    }

    private void SpawnCrossfire(GameEngine game, int difficulty)
    {
        int side = game.BonusPatternStep % 4;
        double edgeX = 80 + game.Random.NextDouble() * (GameEngine.Width - 160);
        double edgeY = 75 + game.Random.NextDouble() * (GameEngine.Height - 150);

        V2 origin = side switch
        {
            0 => new V2(-72, edgeY),
            1 => new V2(GameEngine.Width + 72, edgeY),
            2 => new V2(edgeX, -72),
            _ => new V2(edgeX, GameEngine.Height + 72)
        };

        V2 target;

        if (game.BonusPatternStep % 3 == 0)
        {
            V2 aim = game.Player.Position + game.Player.Velocity * .3 +
                     game.RandomDirection() * game.Random.Next(8, 42);

            target = origin + (aim - origin).Normalized * 1700;
        }
        else
        {
            target = side switch
            {
                0 => new V2(GameEngine.Width + 100, GameEngine.Height - edgeY),
                1 => new V2(-100, GameEngine.Height - edgeY),
                2 => new V2(GameEngine.Width - edgeX, GameEngine.Height + 100),
                _ => new V2(GameEngine.Width - edgeX, -100)
            };
        }

        SpawnBonusRock(
            game, origin, target, 225 + difficulty * 11 + game.Random.NextDouble() * 42,
            game.BonusPatternStep % 4 == 2 ? 2 : 3);

        game.BonusAsteroidSpawnTimer = Math.Max(.48, .74 - difficulty * .018) + game.Random.NextDouble() * .17;
    }

    private void SpawnSlalomGate(GameEngine game, int difficulty)
    {
        int lanes = Math.Clamp(9 + difficulty / 2, 9, 12);
        const int gapWidth = 2;
        int gapPositions = lanes - gapWidth + 1;
        int gapCycle = Math.Max(1, gapPositions * 2 - 2);
        int gapStep = (game.BonusPatternStep + difficulty) % gapCycle;
        int gapStart = gapStep < gapPositions ? gapStep : gapCycle - gapStep;
        int spawned = 0;
        double speed = (275 + difficulty * 16) * .8;

        for (int lane = 0; lane < lanes && game.BonusAsteroidsRemaining > 0; lane++)
        {
            if (lane >= gapStart && lane < gapStart + gapWidth)
            {
                continue;
            }

            double y = 48 + lane / (double)(lanes - 1) * (GameEngine.Height - 96);
            V2 origin = new(GameEngine.Width + 78 + spawned * 5, y);
            V2 target = new(-95, y + Math.Sin(game.BonusPatternStep * .86 + lane) * (18 + difficulty * 4));
            SpawnBonusRock(game, origin, target, speed + game.Random.NextDouble() * 24, 2);
            spawned++;
        }

        game.BonusAsteroidSpawnTimer = Math.Max(.82, 1.12 - difficulty * .035);
    }

    private void SpawnSpiralSwarm(GameEngine game, int difficulty)
    {
        double angle = game.BonusPatternStep * 2.399 + difficulty * .31;
        V2 radial = V2.FromAngle(angle);
        V2 tangent = new(-radial.Y, radial.X);
        V2 center = new(GameEngine.Width / 2, GameEngine.Height / 2);
        V2 origin = center + radial * 790;
        double speed = 235 + difficulty * 10 + game.Random.NextDouble() * 32;
        V2 velocity = -radial * speed + tangent * (44 + difficulty * 2);

        Asteroid asteroid =
            new(origin, velocity, game.BonusPatternStep % 5 == 0 ? 3 : 2, true, game.Random.Next(), true)
            {
                BonusCurve = (game.BonusPatternStep % 2 == 0 ? 1 : -1) * (.1 + difficulty * .005)
            };

        game.Asteroids.Add(asteroid);
        game.BonusAsteroidsRemaining--;
        game.BonusAsteroidSpawnTimer = Math.Max(.62, .86 - difficulty * .02) + game.Random.NextDouble() * .18;

        if (game.BonusPatternStep % 5 == 4)
        {
            game.BonusAsteroidSpawnTimer += .35;
        }
    }

    private void SpawnBonusRock(GameEngine game, V2 origin, V2 target, double speed, int size)
    {
        V2 direction = (target - origin).Normalized;
        game.Asteroids.Add(new Asteroid(origin, direction * speed, size, true, game.Random.Next(), true));
        game.BonusAsteroidsRemaining--;
    }

    private static Fighter CreateFighter(GameEngine game, V2 position, V2 velocity, FighterKind kind)
    {
        // Elite variants are driven solely by wave number, not player upgrades.
        bool elite = game.Wave >= 7 && game.Random.NextDouble() < Math.Min(.65, .12 + (game.Wave - 7) * .04);
        return new Fighter(position, velocity, kind, elite);
    }

    private static FighterKind SelectFighterKind(GameEngine game)
    {
        if (game.Wave < 3)
        {
            return FighterKind.Raider;
        }

        if (game.Wave < 6)
        {
            return game.Random.NextDouble() < .42 ? FighterKind.Interceptor : FighterKind.Raider;
        }

        if (game.Wave < 9)
        {
            return game.Random.Next(4) switch
            {
                0 => FighterKind.Wisp,
                1 => FighterKind.Interceptor,
                _ => FighterKind.Raider
            };
        }

        return game.Random.Next(100) switch
        {
            < 18 => FighterKind.Wisp,
            < 34 => FighterKind.Bulwark,
            < 52 => FighterKind.Lancer,
            < 72 => FighterKind.Interceptor,
            _ => FighterKind.Raider
        };
    }

    private static void SpawnRarePowerupEntity(GameEngine game, PickupKind kind)
    {
        if (kind == PickupKind.RicochetArena && game.RicochetArenaActive)
        {
            return;
        }

        V2 position = game.SafeEdgePosition();

        V2 destination = new(GameEngine.Width * (.28 + game.Random.NextDouble() * .44),
            GameEngine.Height * (.26 + game.Random.NextDouble() * .48));

        V2 velocity = (destination - position).Normalized * game.Random.Next(42, 68);
        game.Pickups.Add(new Pickup(position, velocity, kind));
    }
}
