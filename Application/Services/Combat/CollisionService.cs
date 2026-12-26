using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;

namespace MaelstromEventHorizon.Application.Services.Combat;

internal sealed partial class CollisionService
{
    private readonly CollisionSpatialHash spatialHash = new();

    internal void HandleCollisions(GameEngine game)
    {
        int shotCount = game.Shots.Count;

        if (shotCount > 0)
        {
            spatialHash.Build(game);
        }

        for (int shotIndex = 0; shotIndex < shotCount; shotIndex++)
        {
            Shot shot = game.Shots[shotIndex];

            if (!shot.Alive || shot.Enemy)
            {
                continue;
            }

            Body? target = FindPlayerShotTarget(game, shot, spatialHash);

            switch (target)
            {
                case Asteroid asteroid:
                    V2 hitPosition = shot.Position;
                    shot.Alive = shot.Laser;
                    shot.LastPiercedAsteroid = asteroid;
                    game.AwardImmediateScore(100, hitPosition);
                    HitAsteroid(game, asteroid, shot.Damage);
                    break;

                case Fighter fighter:
                    shot.Alive = false;
                    game.Audio.Play(SoundCue.EnemyHit, .48);

                    if ((fighter.HitPoints -= shot.Damage) <= 0)
                    {
                        DestroyFighter(game, fighter);
                    }
                    else
                    {
                        game.Spark(fighter.Position, 0xfff0a060, 4 + shot.Damage * 2);
                    }

                    break;

                case AlienBoss boss:
                    shot.Alive = false;
                    DamageBoss(game, boss, shot.Damage, shot.Position, true);
                    break;

                case HomingMine mine:
                    shot.Alive = false;
                    game.Audio.Play(SoundCue.MineHit, .5);

                    if ((mine.HitPoints -= shot.Damage) <= 0)
                    {
                        DestroyMine(game, mine);
                    }

                    break;

                case GravityVortex vortex:
                    shot.Alive = false;
                    DestroyVortex(game, vortex);
                    break;

                case Nova nova:
                    shot.Alive = false;
                    game.NeutralizeNova(nova);
                    break;

                case Comet comet:
                    V2 cometHitPosition = shot.Position;
                    shot.Alive = false;
                    comet.Alive = false;
                    game.AddCometCash(comet.Value);
                    game.Explosion(cometHitPosition, 28, comet.Tint);
                    game.SpawnShockwave(cometHitPosition, .55, comet.Tint, 125);
                    game.SpawnFloatingText(cometHitPosition, $"+${comet.Value:N0}", comet.Tint);
                    game.Audio.Play(SoundCue.CometCelebration);
                    game.Audio.Play(SoundCue.ShipBlast, .78);
                    break;

                case Pickup prize:
                    shot.Alive = false;
                    prize.Alive = false;

                    if (prize.Kind == PickupKind.Multiplier)
                    {
                        game.Multiplier = Math.Max(game.Multiplier, prize.Value);
                        game.ShowBanner($"{prize.Value}X MULTIPLIER", 1.8);
                        game.Audio.Play(SoundCue.MultiplierWoohoo, .78);
                    }
                    else
                    {
                        game.AddScore(prize.Value);
                        game.Audio.Play(SoundCue.Coin, .82);

                        if (prize.Kind == PickupKind.Bonus)
                        {
                            game.Audio.Play(SoundCue.ShipBlast, .82);
                        }
                    }

                    break;
            }
        }

        int enemyShotCount = game.Shots.Count;

        for (int shotIndex = 0; shotIndex < enemyShotCount; shotIndex++)
        {
            Shot shot = game.Shots[shotIndex];

            if (!shot.Alive || !shot.Enemy)
            {
                continue;
            }

            Asteroid? asteroid = FindHitAsteroid(game, shot, spatialHash);

            if (asteroid is not null)
            {
                shot.Alive = false;
                HitAsteroid(game, asteroid, shot.Damage);
                continue;
            }

            if (game.PlayerRespawning || !game.Touching(shot, game.Player))
            {
                continue;
            }

            bool regularShielding = game.Player is { Shielding: true, Shield: > 0 };

            if (game.ReflectionShieldActive && !regularShielding)
            {
                V2 direction = (game.Player.Position - shot.Position).Normalized;

                if (direction.Length <= 0)
                {
                    direction = V2.FromAngle(game.Player.Angle);
                }

                double speed = Math.Max(420, shot.Velocity.Length * 1.2);
                shot.Enemy = false;
                shot.BossShot = false;
                shot.Damage = Math.Max(2, shot.Damage);
                shot.Position = game.Wrap(game.Player.Position + direction * (game.Player.Radius + 10));
                shot.Velocity = direction * speed + game.Player.Velocity * .25;
                BreakReflectionShield(game, shot.Position);
                continue;
            }

            shot.Alive = false;
            DamagePlayer(game, false, shot.Position);
        }

        if (!game.PlayerRespawning)
        {
            int pickupCount = game.Pickups.Count;

            for (int pickupIndex = 0; pickupIndex < pickupCount; pickupIndex++)
            {
                Pickup pickup = game.Pickups[pickupIndex];

                if (!pickup.Alive || pickup.Kind is not
                    (PickupKind.Canister or PickupKind.RescueShip
                        or PickupKind.TimeFreeze or PickupKind.SmartBomb or PickupKind.RicochetArena) ||
                    !game.TouchingPickup(pickup))
                {
                    continue;
                }

                pickup.Alive = false;

                switch (pickup.Kind)
                {
                    case PickupKind.RescueShip:
                    {
                        if (game.Lives < GameEngine.MaxLives)
                        {
                            game.Lives++;
                            game.ShowBanner("RESCUE +1 SHIP", 2);
                            game.Audio.Play(SoundCue.Life, .9);
                            game.RescueThankYouTimer = 1.05;
                        }

                        break;
                    }
                    case PickupKind.Canister:
                    {
                        game.AwardCanister();

                        if (game.IsDemoMode)
                        {
                            game.DemoPowerupCollected = true;
                        }

                        break;
                    }
                    case PickupKind.Multiplier:
                    case PickupKind.Bonus:
                    case PickupKind.TimeFreeze:
                    case PickupKind.SmartBomb:
                    case PickupKind.RicochetArena:
                    default:
                        game.AwardRarePowerup(pickup.Kind);
                        break;
                }
            }
        }

        Asteroid? bonusImpact = FindBonusImpact(game);

        if (bonusImpact is not null)
        {
            FailBonusStage(game, bonusImpact);
            return;
        }

        if (game is not { PlayerRespawning: false, Player.Invulnerable: <= 0 })
        {
            return;
        }
        {
            Body? danger = FindPlayerDanger(game);

            if (danger is null)
            {
                return;
            }

            bool regularShielding = game.Player is { Shielding: true, Shield: > 0 };

            if (game.ReflectionShieldActive && !regularShielding)
            {
                BreakReflectionShield(game, danger.Position);
                game.Player.Invulnerable = Math.Max(game.Player.Invulnerable, .22);
                return;
            }

            switch (danger)
            {
                case GravityVortex blackHole:
                    CollapseVortex(game, blackHole, false);
                    DamagePlayer(game, true);
                    break;
                case Asteroid asteroid when regularShielding:
                    RamAsteroid(game, asteroid);
                    break;
                case AlienBoss boss:
                {
                    V2 away = game.ArenaDelta(boss.Position, game.Player.Position).Normalized;
                    game.Player.Velocity += away * 150;
                    boss.Velocity -= away * 95;
                    DamagePlayer(game, false, boss.Position);
                    game.Player.Invulnerable = Math.Max(game.Player.Invulnerable, .45);
                    break;
                }
                default:
                {
                    switch (danger)
                    {
                        case Asteroid { ExitsArena: true } bonusAsteroid:
                            bonusAsteroid.Alive = false;
                            break;
                        case HomingMine mine:
                            DestroyMine(game, mine);
                            break;
                    }

                    DamagePlayer(game);
                    break;
                }
            }
        }
    }

    internal void HitAsteroid(GameEngine game, Asteroid asteroid, int damage = 1)
    {
        if (asteroid.ExitsArena)
        {
            game.Spark(asteroid.Position, 0xffd9f7ff, 8);
            game.Audio.Play(SoundCue.SteelHit, .55);
            return;
        }

        if (asteroid.Mega)
        {
            asteroid.HitPoints -= Math.Max(1, damage);
            game.Spark(asteroid.Position, 0xffffb866, 14 + damage * 6);
            game.Audio.Play(SoundCue.AsteroidExplosion, .72);

            if (asteroid.HitPoints > 0)
            {
                return;
            }

            asteroid.Alive = false;
            game.AddScore(asteroid.Colossal ? 120 : 60);
            game.AsteroidBreakup(asteroid.Position, asteroid.Colossal ? 72 : 44, 0xffff9b4a);
            int fragments = asteroid.Colossal ? 6 : 3;

            for (int i = 0; i < fragments; i++)
            {
                V2 velocity = asteroid.Velocity * .32 + game.RandomDirection() * game.Random.Next(95, 205);

                game.Asteroids.Add(new Asteroid(
                    asteroid.Position + game.RandomDirection() * game.Random.Next(18, 45), velocity, 3, false,
                    game.Random.Next()));
            }

            game.RollDrop(asteroid.Position);
            game.Audio.Play(SoundCue.AsteroidExplosion);
            return;
        }

        if (asteroid.Steel)
        {
            asteroid.HitPoints -= Math.Max(1, damage);
            game.Spark(asteroid.Position, 0xffd9f7ff, 7 + damage * 3);
            game.Audio.Play(SoundCue.SteelHit, .55);

            if (asteroid.HitPoints > 0)
            {
                return;
            }

            if (game.Random.Next(10) == 0)
            {
                asteroid.Steel = false;
                asteroid.HitPoints = 1;
                game.ShowBanner("STEEL CORE FRACTURED", 1.4);
            }
            else if (game.Random.Next(5) == 0 && !game.MineSpawnedThisWave)
            {
                asteroid.Alive = false;
                game.MineSpawnedThisWave = true;
                game.Mines.Add(new HomingMine(asteroid.Position, asteroid.Velocity));
                game.Audio.Play(SoundCue.Mine);
            }
            else
            {
                asteroid.HitPoints = 5;
            }

            return;
        }

        asteroid.Alive = false;
        game.AddScore(asteroid.Size switch { 3 => 20, 2 => 50, _ => 100 });
        game.AsteroidBreakup(asteroid.Position, asteroid.Size == 3 ? 26 : 15, 0xffff9b4a);

        if (asteroid.Size > 1)
        {
            int fragments = RollAsteroidFragmentCount(game);

            for (int i = 0; i < fragments; i++)
            {
                V2 velocity = asteroid.Velocity * .4 + game.RandomDirection() * game.Random.Next(75, 175);

                game.Asteroids.Add(new Asteroid(
                    asteroid.Position + game.RandomDirection() * 8, velocity, asteroid.Size - 1, false,
                    game.Random.Next()));
            }
        }

        game.RollDrop(asteroid.Position);

        game.Audio.Play(SoundCue.AsteroidExplosion, asteroid.Size switch
        {
            3 => 1,
            2 => .9,
            _ => .82
        });
    }

    internal int RollAsteroidFragmentCount(GameEngine game)
    {
        if (game.Random.Next(3) != 0)
        {
            return 3;
        }

        return game.Random.Next(2) + 1;
    }

    internal void DestroyFighter(GameEngine game, Fighter fighter)
    {
        fighter.Alive = false;

        if (game.IsDemoMode)
        {
            game.DemoEnemyDestroyed = true;
        }

        int score = fighter.Kind switch
        {
            FighterKind.Wisp => 1_100,
            FighterKind.Bulwark => 1_500,
            FighterKind.Lancer => 1_250,
            FighterKind.Interceptor => 1_000,
            _ => 500
        };

        uint tint = fighter.Kind switch
        {
            FighterKind.Wisp => 0xffa97cff,
            FighterKind.Bulwark => 0xffffaa4a,
            FighterKind.Lancer => 0xffff5ab8,
            FighterKind.Interceptor => 0xff58e9ff,
            _ => 0xffff4f83
        };

        game.AwardImmediateScore(score, fighter.Position);
        game.Explosion(fighter.Position, 24, tint);
        game.SpawnShipDestructionCloud(fighter.Position, fighter.Velocity, fighter.Elite ? .9 : .72);
        game.RollDrop(fighter.Position, .24);
        game.Audio.Play(SoundCue.ShipCrash, .72);
    }

    internal void DamageBoss(GameEngine game, AlienBoss boss, int damage, V2 hitPosition, bool playerBulletHit = false)
    {
        if (!boss.Alive || game.BossInvulnerability > 0)
        {
            return;
        }

        bool playHitReaction = boss.HurtFlash <= 0;
        boss.HitPoints -= damage;
        boss.HurtFlash = .14;
        game.Spark(hitPosition, game.BossTint(boss.Kind), 7 + damage * 2);

        if (boss.HitPoints <= 0)
        {
            DestroyBoss(game, boss);
        }
        else
        {
            if (playerBulletHit && playHitReaction)
            {
                game.Audio.Play(BossHitCue(boss.Kind), .9);
            }
        }
    }

    internal void DestroyMine(GameEngine game, HomingMine mine)
    {
        mine.Alive = false;
        game.AddScore(500);
        game.Explosion(mine.Position, 28, 0xffffdf4d);
        game.SpawnShockwave(mine.Position, .48, 0xffffdf4d, 105);
        game.Audio.Play(SoundCue.MineHit);
        game.Audio.Play(SoundCue.Explosion, .82);
    }

    internal void DamagePlayer(GameEngine game, bool bypassShield = false, V2? impactPosition = null)
    {
        if (game.PlayerRespawning || game.Player.Invulnerable > 0)
        {
            return;
        }

        if (game.IsDemoMode)
        {
            if (!bypassShield && game.Player is { Shielding: true, Shield: > 0 })
            {
                game.Player.Shield = Math.Max(0, game.Player.Shield - 10);
                RegisterShieldImpact(game, impactPosition ?? game.Player.Position, .82);
                ShowShieldSave(game);
            }

            game.Player.Invulnerable = .35;
            return;
        }

        switch (bypassShield)
        {
            case false when game.Player is { Shielding: true, Shield: > 0 }:
                game.Player.Shield = Math.Max(0, game.Player.Shield - 18);
                RegisterShieldImpact(game, impactPosition ?? game.Player.Position, .92);
                ShowShieldSave(game);
                return;
            case false when game.Player.Giant:
                game.ShrinkGiantShip(impactPosition ?? game.Player.Position);
                return;
        }

        bool noShipsRemaining = game.Lives <= 0;

        if (!noShipsRemaining)
        {
            game.Lives--;
        }

        game.ClearEquippedPowerups();
        game.LastPowerupTime = 0;
        game.Audio.SetThrustIntensity(0);
        game.SpawnShipDestructionCloud();
        game.Audio.Play(SoundCue.ShipCrash, 1.05);

        if (noShipsRemaining)
        {
            game.Audio.StartGameOverMusic();

            game.PendingGameOverHighScore =
                game is { BonusOnlyMode: false, BossOnlyMode: false } &&
                (game.HighScores.Count < 10 || game.Score > game.HighScores[^1].Score);

            game.HighlightedHighScore = null;
            game.PendingName = "";
            game.GameOverDelayTimer = GameEngine.GameOverDelayDuration;
            game.GameOverFadeElapsed = 0;
            game.Mode = GameMode.GameOverDelay;
            game.ShowBanner("SIGNAL LOST", 99);
            return;
        }

        game.Player.Thrusting = false;
        game.Player.Shielding = false;
        game.ShieldReleaseTimer = 0;
        game.RespawnTimer = GameEngine.RespawnDelay;
        game.ShowBanner("SHIP DESTROYED", GameEngine.RespawnDelay);
    }

    private static void FailBonusStage(GameEngine game, Asteroid impact)
    {
        if (game.Mode != GameMode.Playing || !game.IsBonusStage || game.BonusStageFailed)
        {
            return;
        }

        game.BonusStageFailed = true;
        game.BonusAsteroidsRemaining = 0;

        foreach (Asteroid asteroid in game.Asteroids.Where(asteroid => asteroid.ExitsArena))
        {
            asteroid.Alive = false;
        }

        game.WaveBaseCash = 0;
        game.WaveCometCash = 0;
        game.LevelBonusCash = 0;
        game.Multiplier = 1;
        game.Explosion(impact.Position, 30, 0xffff6b64);
        game.SpawnShockwave(impact.Position, .65, 0xffff745f, 155);
        game.SpawnFloatingText(impact.Position, "BONUS FAILED  $0", 0xffff8175);
        game.Player.Velocity *= .35;
        game.ShowBanner("BONUS STAGE FAILED - $0", 2.2);
        game.Audio.Play(SoundCue.BonusFailed, .9);
        game.BeginWaveOutro();
    }

    private void RamAsteroid(GameEngine game, Asteroid asteroid)
    {
        double shieldCost = asteroid.Colossal
            ? 48
            : asteroid.Mega
                ? 34
                : asteroid.Size switch { 3 => 24, 2 => 17, _ => 10 };

        game.Player.Shield = Math.Max(0, game.Player.Shield - shieldCost);

        V2 deflection = (asteroid.ExitsArena
            ? game.Player.Position - asteroid.Position
            : game.ArenaDelta(asteroid.Position, game.Player.Position)).Normalized;

        if (deflection.LengthSquared < .001)
        {
            deflection = -game.Player.Velocity.Normalized;
        }

        game.Player.Velocity += deflection * (65 + asteroid.Size * 22);
        game.Player.Invulnerable = .65;
        game.SpawnShockwave(game.Player.Position, .34, 0xff65e7ff, 72 + asteroid.Size * 10);
        ShowShieldSave(game);

        if (asteroid.ExitsArena)
        {
            asteroid.Alive = false;
            game.Explosion(asteroid.Position, 20, 0xffbdefff);
            RegisterShieldImpact(game, asteroid.Position, 1);
            return;
        }

        if (asteroid.Steel)
        {
            asteroid.Steel = false;
            asteroid.HitPoints = 1;
            game.ShowBanner("STEEL CORE RAMMED", 1.2);
        }

        HitAsteroid(game, asteroid);
        RegisterShieldImpact(game, asteroid.Position, 1);
    }

    private static void RegisterShieldImpact(GameEngine game, V2 position, double strength)
    {
        game.ShieldImpactPoint = position;
        game.ShieldImpactTime = .42;
        game.SpawnShockwave(game.Player.Position, .48, 0xff73efff, 118);
        game.SpawnShockwave(position, .32, 0xffe8ffff, 62);
        game.Spark(position, 0xffd9ffff, 18);
        game.Spark(game.Player.Position, 0xff55dfff, 10);
        game.Audio.Play(SoundCue.ShieldImpact, Math.Clamp(strength, 0, 1));
    }

    private static void ShowShieldSave(GameEngine game)
    {
        game.Audio.Play(SoundCue.ShieldSave, .9);
    }

    private static void BreakReflectionShield(GameEngine game, V2 position)
    {
        game.ReflectionShieldActive = false;
        game.ShieldImpactPoint = position;
        game.ShieldImpactTime = .5;
        game.SpawnShockwave(game.Player.Position, .6, 0xffffc95b, 148);
        game.Spark(position, 0xffffea9c, 22);
        game.ShowBanner("REFLECTION SHIELD BROKEN", 1.35);
        game.Audio.Play(SoundCue.ReflectionBreak, .92);
    }

    private static SoundCue BossHitCue(AlienBossKind kind)
    {
        return kind switch
        {
            AlienBossKind.SludgeMaw => SoundCue.SludgeMawHit,
            AlienBossKind.EyeTyrant => SoundCue.EyeTyrantHit,
            AlienBossKind.BoneBroodmother => SoundCue.BoneBroodmotherHit,
            AlienBossKind.DreadHarvester => SoundCue.DreadHarvesterHit,
            AlienBossKind.SolarWarden => SoundCue.SolarWardenHit,
            _ => SoundCue.VoidLeechHit
        };
    }

    private static void DestroyBoss(GameEngine game, AlienBoss boss)
    {
        boss.Alive = false;
        int reward = 5_000 + boss.Encounter * 1_500;
        game.AddScore(reward);

        foreach (Shot shot in game.Shots)
        {
            if (shot is { Alive: true, BossShot: true })
            {
                shot.Alive = false;
            }
        }

        game.Explosion(boss.Position, 92, game.BossTint(boss.Kind));

        for (int i = 0; i < 3; i++)
        {
            V2 burst = boss.Position + game.RandomDirection() * game.Random.Next(20, 68);
            game.Explosion(burst, 24, i == 1 ? 0xffffbd62 : game.BossTint(boss.Kind));
        }

        game.SpawnShockwave(boss.Position, 1.05, game.BossTint(boss.Kind), 330);
        game.SpawnFloatingText(boss.Position, $"BOSS BOUNTY  +${reward:N0}", 0xffffdc78);
        game.Announce("BOSS DESTROYED", 2.8);
        game.Audio.Play(SoundCue.ShipBlast);
        game.Audio.Play(SoundCue.Explosion, .92);
    }

    private static void DestroyVortex(GameEngine game, GravityVortex vortex)
    {
        CollapseVortex(game, vortex, true);
    }

    private static void CollapseVortex(GameEngine game, GravityVortex vortex, bool awardScore)
    {
        vortex.Alive = false;

        if (game.IsDemoMode && awardScore)
        {
            game.DemoBlackHoleDestroyed = true;
        }

        if (awardScore)
        {
            game.AddScore(500);
        }

        game.SpawnShockwave(vortex.Position, 1.05, 0xffb069ff, 310);
        game.Explosion(vortex.Position, 58, 0xff6ad7ff);
        game.Audio.Play(SoundCue.VortexHit);
        game.Audio.Play(SoundCue.Explosion, .92);
    }
}
