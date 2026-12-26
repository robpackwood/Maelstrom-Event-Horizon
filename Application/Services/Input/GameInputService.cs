using MaelstromEventHorizon.Application.Input;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;
using MaelstromEventHorizon.Domain.Scores;

namespace MaelstromEventHorizon.Application.Services.Input;

internal sealed class GameInputService(Action quit)
{
    internal bool HandleCommandKey(GameEngine game, Key key, bool isRepeat)
    {
        if (game.IsDemoMode)
        {
            ReturnToTitle(game);
            return true;
        }
        if (game.Mode == GameMode.Title)
        {
            game.TitleIdleTime = 0;
            return TitleCommand(game, key, isRepeat);
        }
        if (isRepeat) return false;

        switch (game.Mode)
        {
            case GameMode.Controls:
                ControlsCommand(game, key);
                return true;
            case GameMode.NameEntry:
                return HandleNameEntryKey(game, key);
            case GameMode.QuitConfirm:
                if (key is Key.Enter or Key.Y)
                {
                    game.Mode = game.ModeBeforeQuitConfirmation;
                    if (game.Mode != GameMode.Paused) game.Audio.ResumeAll();
                }
                else if (key is Key.Escape or Key.N || key == game.Bindings[GameAction.Quit])
                    ReturnToTitle(game);
                return true;
            case GameMode.ClearHighScoresConfirm:
                if (key is Key.Enter or Key.Y)
                {
                    game.HighScores.Clear();
                    game.HighlightedHighScore = null;
                    game.HighScoreRepository.Save(game.HighScores);
                    game.Mode = GameMode.Title;
                }
                else if (key is Key.Escape or Key.N) game.Mode = GameMode.Title;
                return true;
            case GameMode.GameOverDelay:
                return true;
        }

        if (key == game.Bindings[GameAction.Quit])
        {
            game.ModeBeforeQuitConfirmation = game.Mode;
            game.Mode = GameMode.QuitConfirm;
            game.Audio.PauseAll();
            return true;
        }
        switch (game.Mode)
        {
            case GameMode.GameOver when key == Key.Enter:
                ReturnToTitle(game);
                break;
            case GameMode.WaveSummary:
                if (game.SummaryInputReady)
                {
                    if (!game.SummaryComplete) game.CompleteWaveSummary();
                    game.BeginWaveSummaryExit();
                }
                break;
            case GameMode.Playing or GameMode.Paused when key == game.Bindings[GameAction.Pause]:
                bool pause = game.Mode == GameMode.Playing;
                game.Mode = pause ? GameMode.Paused : GameMode.Playing;
                if (pause) game.Audio.PauseAll();
                else game.Audio.ResumeAll();
                break;
            case GameMode.Playing when !game.BossCountdownActive && !game.PlayerRespawning:
                if (key == game.Bindings[GameAction.Fire] && !game.IsBonusStage && game.FireCooldown <= 0)
                    game.FirePlayer();
                else if (key == game.Bindings[GameAction.Hyperspace]) game.Hyperspace();
                break;
            default:
                return false;
        }
        return true;
    }

    private bool TitleCommand(GameEngine game, Key key, bool repeat)
    {
        if (key is Key.Up or Key.Down)
        {
            SelectRow(game, (game.TitleMenuSelection + (key == Key.Up ? -1 : 1)
                + GameEngine.TitleMenuItemCount) % GameEngine.TitleMenuItemCount);
            return true;
        }
        int row = game.TitleMenuSelection;
        if (repeat && row is not (2 or 3)) return false;
        if (key == Key.Escape && !repeat)
        {
            quit();
            return true;
        }
        if (key is Key.Left or Key.Right)
        {
            int direction = key == Key.Left ? -1 : 1;
            if (row is 2 or 3)
            {
                double level = row == 2 ? game.MusicVolume : game.EffectsVolume;
                SetVolume(game, row, level + direction * GameEngine.VolumeStep);
                return true;
            }
            if (row == 4)
            {
                game.WaveMusicPreviewWave = (game.WaveMusicPreviewWave - 1 + direction +
                    GameEngine.WaveMusicPreviewCount) % GameEngine.WaveMusicPreviewCount + 1;
                game.Audio.StartWaveMusic(game.WaveMusicPreviewWave);
                return true;
            }
            if (row == 5)
            {
                game.AdjustVisualQuality(direction);
                SaveSettings(game);
                return true;
            }
        }
        if (repeat || (key != Key.Enter && !(row is 6 or 7 or 8 && key is Key.Left or Key.Right or Key.Space)))
            return false;
        switch (row)
        {
            case 0: StartGame(game); break;
            case 1: game.Mode = GameMode.Controls; break;
            case 6: ToggleFullScreen(game); break;
            case 7: game.BonusStagesEnabled = !game.BonusStagesEnabled; SaveSettings(game); break;
            case 8: game.BossFightsEnabled = !game.BossFightsEnabled; SaveSettings(game); break;
            case 9: game.Mode = GameMode.ClearHighScoresConfirm; break;
            case 10: quit(); break;
        }
        return true;
    }

    internal static void SelectRow(GameEngine game, int row)
    {
        game.TitleIdleTime = 0;
        int previous = game.TitleMenuSelection;
        if (row == previous) return;
        game.TitleMenuSelection = row;
        if (row == 4) game.Audio.StartWaveMusic(game.WaveMusicPreviewWave);
        else if (previous == 4) game.Audio.StartTitleMusic();
        game.Audio.Play(SoundCue.MenuMove, .78);
    }

    internal static void SetVolume(GameEngine game, int row, double amount)
    {
        double level = Math.Round(Math.Clamp(amount, 0, 1), 2);
        if (row == 2) game.MusicVolume = level;
        else game.EffectsVolume = level;
        game.Audio.SetVolumes(game.MusicVolume, game.EffectsVolume);
        SaveSettings(game, false);
        if (row == 3) game.Audio.Play(SoundCue.Pickup, .55);
    }

    internal static void ToggleFullScreen(GameEngine game)
    {
        game.FullScreenEnabled = !game.FullScreenEnabled;
        game.RaiseFullScreenChanged(game.FullScreenEnabled);
        SaveSettings(game, false);
    }

    private static void SaveSettings(GameEngine game, bool feedback = true)
    {
        game.DisplaySettingsStore.Save(new DisplayPreferences
        {
            FullScreen = game.FullScreenEnabled,
            MusicVolume = game.MusicVolume,
            EffectsVolume = game.EffectsVolume,
            GraphicsQuality = game.VisualQuality,
            BonusStagesEnabled = game.BonusStagesEnabled,
            BossFightsEnabled = game.BossFightsEnabled,
            FrameRateLimit = game.FrameRateLimit
        });
        if (feedback) game.Audio.Play(SoundCue.MenuMove, .72);
    }

    private static void ControlsCommand(GameEngine game, Key key)
    {
        if (game.WaitingForBinding)
        {
            var action = ControlBindings.Actions[game.ControlSelection];
            if (key != Key.Escape || action == GameAction.Quit) game.Bindings.Assign(action, key);
            game.WaitingForBinding = false;
            return;
        }
        switch (key)
        {
            case Key.Up or Key.Down:
                int count = ControlBindings.Actions.Length;
                game.ControlSelection = (game.ControlSelection + (key == Key.Up ? -1 : 1) + count) % count;
                game.Audio.Play(SoundCue.MenuMove, .72);
                break;
            case Key.Enter: game.WaitingForBinding = true; break;
            case Key.R: game.Bindings.Reset(); break;
            case Key.Escape: game.Mode = GameMode.Title; break;
        }
    }

    internal void HandleTextInput(GameEngine game, string text)
    {
        foreach (char c in text.ToUpperInvariant())
        {
            if (game.Mode == GameMode.NameEntry)
            {
                if (game.PendingName.Length < 12 && (char.IsLetterOrDigit(c) || c is ' ' or '-' or '_'))
                    game.PendingName += c;
            }
            else if (game.Mode == GameMode.Title)
            {
                game.TitleSecretBuffer = char.IsLetter(c) ? game.TitleSecretBuffer + c : "";
                if (game.TitleSecretBuffer.Length > 5) game.TitleSecretBuffer = game.TitleSecretBuffer[^5..];
                if (game.TitleSecretBuffer == "BONUS") StartGame(game, bonusOnly: true);
                else if (game.TitleSecretBuffer.EndsWith("BOSS", StringComparison.Ordinal))
                    StartGame(game, bossOnly: true);
            }
        }
    }

    internal bool HandleNameEntryKey(GameEngine game, Key key)
    {
        if (game.Mode != GameMode.NameEntry || game.BonusOnlyMode || game.BossOnlyMode) return false;
        if (key == Key.Backspace)
        {
            if (game.PendingName.Length > 0) game.PendingName = game.PendingName[..^1];
            return true;
        }
        if (key != Key.Enter) return false;
        string name = string.IsNullOrWhiteSpace(game.PendingName) ? "PLAYER" : game.PendingName.Trim();
        var entry = new HighScoreEntry(name, game.Score, game.Wave, DateTime.Now);
        var top = game.HighScores.Append(entry).OrderByDescending(e => e.Score)
            .ThenBy(e => e.AchievedAt).Take(10).ToArray();
        game.HighScores.Clear();
        game.HighScores.AddRange(top);
        game.HighlightedHighScore = game.HighScores.Contains(entry) ? entry : null;
        game.HighScoreRepository.Save(game.HighScores);
        game.Mode = GameMode.GameOver;
        return true;
    }

    internal void ReturnToTitle(GameEngine game)
    {
        game.Audio.StopMusic();
        game.IsDemoMode = game.BonusOnlyMode = game.BossOnlyMode = false;
        game.TitleSecretBuffer = "";
        game.TitleIdleTime = game.DemoElapsed = 0;
        game.ClearWorld();
        game.TitleMenuSelection = 0;
        game.WaitingForBinding = false;
        game.TransitionAlpha = 0;
        game.Mode = GameMode.Title;
        game.Audio.StartTitleMusic();
    }

    private static void StartGame(GameEngine game, bool bonusOnly = false, bool bossOnly = false)
    {
        game.ClearWorld();
        game.IsDemoMode = false;
        game.BonusOnlyMode = bonusOnly;
        game.BossOnlyMode = bossOnly;
        game.RestoreGiantShipAfterBonus = false;
        game.HighlightedHighScore = null;
        game.TitleSecretBuffer = game.PendingName = "";
        game.TitleIdleTime = game.TurnVelocity = game.ThrustRamp = game.FireCooldown = 0;
        game.Score = game.Wave = 0;
        game.Lives = 3;
        game.RescueThankYouTimer = -1;
        game.Player = new Ship(new V2(GameEngine.Width / 2, GameEngine.Height / 2));
        game.BeginNextWave();
        game.Mode = GameMode.WaveIntro;
        game.TransitionElapsed = 0;
        game.TransitionAlpha = 1;
    }

    internal void StartDemo(GameEngine game)
    {
        StartGame(game);
        game.IsDemoMode = true;
        game.DemoElapsed = game.DemoFireCooldown = 0;
        game.DemoStage = 0;
        game.DemoPowerupCollected = game.DemoEnemyDestroyed = game.DemoBlackHoleDestroyed = false;
        game.EventTimer = double.MaxValue;
        game.CanisterTimer = game.MultiplierTimer = game.CometTimer = game.BlackHoleTimer = game.RescueTimer = -1;
        game.CometStormRemaining = 0;
        game.Pickups.Add(new Pickup(new V2(900, GameEngine.Height / 2), V2.Zero, PickupKind.Canister));
        game.ShowBanner("AUTOPILOT DEMONSTRATION", 2.2);
    }
}
