using System.Windows.Input;
using MaelstromEventHorizon.Application.Input;
using MaelstromEventHorizon.Domain.Entities;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;
using MaelstromEventHorizon.Domain.Scores;

namespace MaelstromEventHorizon.Application.Services.Input;

internal sealed class GameInputService
{

    internal void StartDemo(GameEngine game)
    {
        StartGame(game);
        game.IsDemoMode = true;
        game.DemoElapsed = 0;
        game.DemoFireCooldown = 0;
        game.DemoStage = 0;
        game.DemoPowerupCollected = false;
        game.DemoEnemyDestroyed = false;
        game.DemoBlackHoleDestroyed = false;
        game.EventTimer = double.MaxValue;
        game.CanisterTimer = -1;
        game.MultiplierTimer = -1;
        game.CometTimer = -1;
        game.BlackHoleTimer = -1;
        game.RescueTimer = -1;
        game.CometStormRemaining = 0;
        game.Pickups.Add(new Pickup(new V2(900, GameEngine.Height / 2), V2.Zero, PickupKind.Canister));
        game.ShowBanner("AUTOPILOT DEMONSTRATION", 2.2);
    }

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
        }

        switch (game.Mode)
        {
            case GameMode.Title when key == Key.Escape:
                System.Windows.Application.Current.Shutdown();
                return true;
            case GameMode.Title:
                break;
            case GameMode.GameOverDelay:
                return true;
            case GameMode.Controls when game.WaitingForBinding:
            {
                if (key == Key.Escape && ControlBindings.Actions[game.ControlSelection] != GameAction.Quit)
                {
                }
                else
                {
                    game.Bindings.Assign(ControlBindings.Actions[game.ControlSelection], key);
                }

                game.WaitingForBinding = false;

                return true;
            }
            case GameMode.Controls when isRepeat:
                return true;
            case GameMode.Controls:
            {
                switch (key)
                {
                    case Key.Up:
                        game.ControlSelection =
                            (game.ControlSelection + ControlBindings.Actions.Length - 1) % ControlBindings.Actions.Length;

                        game.Audio.Play(SoundCue.MenuMove, .72);
                        break;
                    case Key.Down:
                        game.ControlSelection = (game.ControlSelection + 1) % ControlBindings.Actions.Length;
                        game.Audio.Play(SoundCue.MenuMove, .72);
                        break;
                    case Key.Enter:
                        game.WaitingForBinding = true;
                        break;
                    case Key.R:
                        game.Bindings.Reset();
                        break;
                    case Key.Escape:
                        game.Mode = GameMode.Title;
                        break;
                    case Key.None:
                    case Key.Cancel:
                    case Key.Back:
                    case Key.Tab:
                    case Key.LineFeed:
                    case Key.Clear:
                    case Key.Pause:
                    case Key.Capital:
                    case Key.HangulMode:
                    case Key.JunjaMode:
                    case Key.FinalMode:
                    case Key.HanjaMode:
                    case Key.ImeConvert:
                    case Key.ImeNonConvert:
                    case Key.ImeAccept:
                    case Key.ImeModeChange:
                    case Key.Space:
                    case Key.PageUp:
                    case Key.Next:
                    case Key.End:
                    case Key.Home:
                    case Key.Left:
                    case Key.Right:
                    case Key.Select:
                    case Key.Print:
                    case Key.Execute:
                    case Key.PrintScreen:
                    case Key.Insert:
                    case Key.Delete:
                    case Key.Help:
                    case Key.D0:
                    case Key.D1:
                    case Key.D2:
                    case Key.D3:
                    case Key.D4:
                    case Key.D5:
                    case Key.D6:
                    case Key.D7:
                    case Key.D8:
                    case Key.D9:
                    case Key.A:
                    case Key.B:
                    case Key.C:
                    case Key.D:
                    case Key.E:
                    case Key.F:
                    case Key.G:
                    case Key.H:
                    case Key.I:
                    case Key.J:
                    case Key.K:
                    case Key.L:
                    case Key.M:
                    case Key.N:
                    case Key.O:
                    case Key.P:
                    case Key.Q:
                    case Key.S:
                    case Key.T:
                    case Key.U:
                    case Key.V:
                    case Key.W:
                    case Key.X:
                    case Key.Y:
                    case Key.Z:
                    case Key.LWin:
                    case Key.RWin:
                    case Key.Apps:
                    case Key.Sleep:
                    case Key.NumPad0:
                    case Key.NumPad1:
                    case Key.NumPad2:
                    case Key.NumPad3:
                    case Key.NumPad4:
                    case Key.NumPad5:
                    case Key.NumPad6:
                    case Key.NumPad7:
                    case Key.NumPad8:
                    case Key.NumPad9:
                    case Key.Multiply:
                    case Key.Add:
                    case Key.Separator:
                    case Key.Subtract:
                    case Key.Decimal:
                    case Key.Divide:
                    case Key.F1:
                    case Key.F2:
                    case Key.F3:
                    case Key.F4:
                    case Key.F5:
                    case Key.F6:
                    case Key.F7:
                    case Key.F8:
                    case Key.F9:
                    case Key.F10:
                    case Key.F11:
                    case Key.F12:
                    case Key.F13:
                    case Key.F14:
                    case Key.F15:
                    case Key.F16:
                    case Key.F17:
                    case Key.F18:
                    case Key.F19:
                    case Key.F20:
                    case Key.F21:
                    case Key.F22:
                    case Key.F23:
                    case Key.F24:
                    case Key.NumLock:
                    case Key.Scroll:
                    case Key.LeftShift:
                    case Key.RightShift:
                    case Key.LeftCtrl:
                    case Key.RightCtrl:
                    case Key.LeftAlt:
                    case Key.RightAlt:
                    case Key.BrowserBack:
                    case Key.BrowserForward:
                    case Key.BrowserRefresh:
                    case Key.BrowserStop:
                    case Key.BrowserSearch:
                    case Key.BrowserFavorites:
                    case Key.BrowserHome:
                    case Key.VolumeMute:
                    case Key.VolumeDown:
                    case Key.VolumeUp:
                    case Key.MediaNextTrack:
                    case Key.MediaPreviousTrack:
                    case Key.MediaStop:
                    case Key.MediaPlayPause:
                    case Key.LaunchMail:
                    case Key.SelectMedia:
                    case Key.LaunchApplication1:
                    case Key.LaunchApplication2:
                    case Key.Oem1:
                    case Key.OemPlus:
                    case Key.OemComma:
                    case Key.OemMinus:
                    case Key.OemPeriod:
                    case Key.Oem2:
                    case Key.Oem3:
                    case Key.AbntC1:
                    case Key.AbntC2:
                    case Key.Oem4:
                    case Key.Oem5:
                    case Key.Oem6:
                    case Key.Oem7:
                    case Key.Oem8:
                    case Key.Oem102:
                    case Key.ImeProcessed:
                    case Key.System:
                    case Key.DbeAlphanumeric:
                    case Key.DbeKatakana:
                    case Key.DbeHiragana:
                    case Key.DbeSbcsChar:
                    case Key.DbeDbcsChar:
                    case Key.DbeRoman:
                    case Key.Attn:
                    case Key.CrSel:
                    case Key.DbeEnterImeConfigureMode:
                    case Key.DbeFlushString:
                    case Key.DbeCodeInput:
                    case Key.DbeNoCodeInput:
                    case Key.DbeDetermineString:
                    case Key.DbeEnterDialogConversionMode:
                    case Key.OemClear:
                    case Key.DeadCharProcessed:
                    default:
                        return false;
                }

                return true;
            }
            case GameMode.QuitConfirm when isRepeat:
                return true;
            case GameMode.QuitConfirm:
            {
                if (key is Key.Enter or Key.Y)
                {
                    CancelQuitConfirmation(game);
                }
                else if (key is Key.Escape or Key.N || key == game.Bindings[GameAction.Quit])
                {
                    ReturnToTitle(game);
                }

                return true;
            }
            case GameMode.ClearHighScoresConfirm when isRepeat:
                return true;
            case GameMode.ClearHighScoresConfirm:
            {
                switch (key)
                {
                    case Key.Enter or Key.Y:
                        game.HighScores.Clear();
                        game.HighlightedHighScore = null;
                        game.HighScoreRepository.Save(game.HighScores);
                        game.Mode = GameMode.Title;
                        break;
                    case Key.Escape or Key.N:
                        game.Mode = GameMode.Title;
                        break;
                }

                return true;
            }
            case GameMode.Playing:
            case GameMode.Paused:
            case GameMode.WaveOutro:
            case GameMode.WaveSummary:
            case GameMode.WaveSummaryExit:
            case GameMode.WaveIntro:
            case GameMode.NameEntry:
            case GameMode.GameOver:
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        if (game.Mode is not GameMode.NameEntry and not GameMode.Controls && key == game.Bindings[GameAction.Quit])
        {
            if (game.Mode is GameMode.Playing or GameMode.Paused or GameMode.WaveOutro or GameMode.WaveSummary
                or GameMode.WaveSummaryExit or GameMode.WaveIntro or GameMode.GameOver)
            {
                BeginQuitConfirmation(game);
            }

            return true;
        }

        if (game.Mode == GameMode.Title)
        {
            switch (key)
            {
                case Key.Up when !isRepeat:
                {
                    int previousSelection = game.TitleMenuSelection;

                    game.TitleMenuSelection =
                        (game.TitleMenuSelection + GameEngine.TitleMenuItemCount - 1) % GameEngine.TitleMenuItemCount;

                    UpdateWaveMusicPreview(game, previousSelection);
                    game.Audio.Play(SoundCue.MenuMove, .78);
                    break;
                }
                case Key.Down when !isRepeat:
                {
                    int previousSelection = game.TitleMenuSelection;
                    game.TitleMenuSelection = (game.TitleMenuSelection + 1) % GameEngine.TitleMenuItemCount;
                    UpdateWaveMusicPreview(game, previousSelection);
                    game.Audio.Play(SoundCue.MenuMove, .78);
                    break;
                }
                case Key.None:
                case Key.Cancel:
                case Key.Back:
                case Key.Tab:
                case Key.LineFeed:
                case Key.Clear:
                case Key.Enter:
                case Key.Pause:
                case Key.Capital:
                case Key.HangulMode:
                case Key.JunjaMode:
                case Key.FinalMode:
                case Key.HanjaMode:
                case Key.Escape:
                case Key.ImeConvert:
                case Key.ImeNonConvert:
                case Key.ImeAccept:
                case Key.ImeModeChange:
                case Key.Space:
                case Key.PageUp:
                case Key.Next:
                case Key.End:
                case Key.Home:
                case Key.Left:
                case Key.Right:
                case Key.Select:
                case Key.Print:
                case Key.Execute:
                case Key.PrintScreen:
                case Key.Insert:
                case Key.Delete:
                case Key.Help:
                case Key.D0:
                case Key.D1:
                case Key.D2:
                case Key.D3:
                case Key.D4:
                case Key.D5:
                case Key.D6:
                case Key.D7:
                case Key.D8:
                case Key.D9:
                case Key.A:
                case Key.B:
                case Key.C:
                case Key.D:
                case Key.E:
                case Key.F:
                case Key.G:
                case Key.H:
                case Key.I:
                case Key.J:
                case Key.K:
                case Key.L:
                case Key.M:
                case Key.N:
                case Key.O:
                case Key.P:
                case Key.Q:
                case Key.R:
                case Key.S:
                case Key.T:
                case Key.U:
                case Key.V:
                case Key.W:
                case Key.X:
                case Key.Y:
                case Key.Z:
                case Key.LWin:
                case Key.RWin:
                case Key.Apps:
                case Key.Sleep:
                case Key.NumPad0:
                case Key.NumPad1:
                case Key.NumPad2:
                case Key.NumPad3:
                case Key.NumPad4:
                case Key.NumPad5:
                case Key.NumPad6:
                case Key.NumPad7:
                case Key.NumPad8:
                case Key.NumPad9:
                case Key.Multiply:
                case Key.Add:
                case Key.Separator:
                case Key.Subtract:
                case Key.Decimal:
                case Key.Divide:
                case Key.F1:
                case Key.F2:
                case Key.F3:
                case Key.F4:
                case Key.F5:
                case Key.F6:
                case Key.F7:
                case Key.F8:
                case Key.F9:
                case Key.F10:
                case Key.F11:
                case Key.F12:
                case Key.F13:
                case Key.F14:
                case Key.F15:
                case Key.F16:
                case Key.F17:
                case Key.F18:
                case Key.F19:
                case Key.F20:
                case Key.F21:
                case Key.F22:
                case Key.F23:
                case Key.F24:
                case Key.NumLock:
                case Key.Scroll:
                case Key.LeftShift:
                case Key.RightShift:
                case Key.LeftCtrl:
                case Key.RightCtrl:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.BrowserBack:
                case Key.BrowserForward:
                case Key.BrowserRefresh:
                case Key.BrowserStop:
                case Key.BrowserSearch:
                case Key.BrowserFavorites:
                case Key.BrowserHome:
                case Key.VolumeMute:
                case Key.VolumeDown:
                case Key.VolumeUp:
                case Key.MediaNextTrack:
                case Key.MediaPreviousTrack:
                case Key.MediaStop:
                case Key.MediaPlayPause:
                case Key.LaunchMail:
                case Key.SelectMedia:
                case Key.LaunchApplication1:
                case Key.LaunchApplication2:
                case Key.Oem1:
                case Key.OemPlus:
                case Key.OemComma:
                case Key.OemMinus:
                case Key.OemPeriod:
                case Key.Oem2:
                case Key.Oem3:
                case Key.AbntC1:
                case Key.AbntC2:
                case Key.Oem4:
                case Key.Oem5:
                case Key.Oem6:
                case Key.Oem7:
                case Key.Oem8:
                case Key.Oem102:
                case Key.ImeProcessed:
                case Key.System:
                case Key.DbeAlphanumeric:
                case Key.DbeKatakana:
                case Key.DbeHiragana:
                case Key.DbeSbcsChar:
                case Key.DbeDbcsChar:
                case Key.DbeRoman:
                case Key.Attn:
                case Key.CrSel:
                case Key.DbeEnterImeConfigureMode:
                case Key.DbeFlushString:
                case Key.DbeCodeInput:
                case Key.DbeNoCodeInput:
                case Key.DbeDetermineString:
                case Key.DbeEnterDialogConversionMode:
                case Key.OemClear:
                case Key.DeadCharProcessed:
                default:
                    switch (game.TitleMenuSelection)
                    {
                        case 2 or 3 when key is Key.Left or Key.Right:
                            AdjustTitleVolume(
                                game, game.TitleMenuSelection, key == Key.Right ? GameEngine.VolumeStep : -GameEngine.VolumeStep);
                            break;
                        case 4 when !isRepeat && key is Key.Left or Key.Right:
                            PreviewWaveMusic(game, key == Key.Right ? 1 : -1);
                            break;
                        case 5 when !isRepeat && key is Key.Left or Key.Right:
                            game.AdjustVisualQuality(key == Key.Right ? 1 : -1);
                            SavePreferences(game);
                            game.Audio.Play(SoundCue.MenuMove, .72);
                            break;
                        case 6 when !isRepeat && key is Key.Space or Key.Left or Key.Right:
                            ToggleFullScreen(game);
                            break;
                        case 7 or 8 when !isRepeat && key is Key.Space or Key.Left or Key.Right:
                            ToggleTitleEvent(game, game.TitleMenuSelection);
                            break;
                        default:
                        {
                            if (key == Key.Enter && !isRepeat)
                            {
                                switch (game.TitleMenuSelection)
                                {
                                    case 0:
                                        StartGame(game);
                                        break;
                                    case 1:
                                        game.Mode = GameMode.Controls;
                                        break;
                                    case 6:
                                        ToggleFullScreen(game);
                                        break;
                                    case 7:
                                    case 8:
                                        ToggleTitleEvent(game, game.TitleMenuSelection);
                                        break;
                                    case 9:
                                        game.Mode = GameMode.ClearHighScoresConfirm;
                                        break;
                                    case 10:
                                        System.Windows.Application.Current.Shutdown();
                                        break;
                                }
                            }
                            else
                            {
                                return false;
                            }

                            break;
                        }
                    }

                    break;
            }

            return true;
        }

        if (isRepeat)
        {
            return false;
        }

        switch (game.Mode)
        {
            case GameMode.GameOver when key == Key.Enter:
                ReturnToTitle(game);
                return true;
            case GameMode.Playing when !game.BossCountdownActive && key == game.Bindings[GameAction.Fire]:
            {
                if (game is { IsBonusStage: false, PlayerRespawning: false } && game.FireCooldown <= 0)
                {
                    game.FirePlayer();
                }

                return true;
            }
            case GameMode.WaveSummary when !game.SummaryInputReady:
                return true;
            case GameMode.WaveSummary:
            {
                if (!game.SummaryComplete)
                {
                    game.CompleteWaveSummary();
                }

                game.BeginWaveSummaryExit();
                return true;
            }
            case GameMode.WaveOutro or GameMode.WaveSummaryExit or GameMode.WaveIntro:
                return true;
            case GameMode.Playing or GameMode.Paused when key == game.Bindings[GameAction.Pause]:
            {
                if (game.Mode == GameMode.Playing)
                {
                    game.Mode = GameMode.Paused;
                    game.Audio.PauseAll();
                }
                else
                {
                    game.Mode = GameMode.Playing;
                    game.Audio.ResumeAll();
                }

                return true;
            }
            case GameMode.Playing when !game.BossCountdownActive && key == game.Bindings[GameAction.Hyperspace]:
                game.Hyperspace();
                return true;
            default:
                return false;
        }
    }

    internal void ReturnToTitle(GameEngine game)
    {
        game.Audio.StopMusic();
        game.IsDemoMode = false;
        game.BonusOnlyMode = false;
        game.BossOnlyMode = false;
        game.TitleSecretBuffer = "";
        game.TitleIdleTime = 0;
        game.DemoElapsed = 0;
        game.ClearWorld();
        game.Player = new Ship(new V2(GameEngine.Width / 2, GameEngine.Height / 2));
        game.TurnVelocity = 0;
        game.ThrustRamp = 0;
        game.TitleMenuSelection = 0;
        game.WaitingForBinding = false;
        game.TransitionAlpha = 0;
        game.Mode = GameMode.Title;
        game.Audio.StartTitleMusic();
    }

    internal void HandleTextInput(GameEngine game, string text)
    {
        if (game.Mode == GameMode.Title)
        {
            foreach (char c in text.ToUpperInvariant())
            {
                if (!char.IsLetter(c))
                {
                    game.TitleSecretBuffer = "";
                    continue;
                }

                game.TitleSecretBuffer += c;

                if (game.TitleSecretBuffer.Length > 5)
                {
                    game.TitleSecretBuffer = game.TitleSecretBuffer[^5..];
                }

                if (game.TitleSecretBuffer.EndsWith("BONUS", StringComparison.Ordinal))
                {
                    StartGame(game, true);
                }
                else if (game.TitleSecretBuffer.EndsWith("BOSS", StringComparison.Ordinal))
                {
                    StartGame(game, bossOnly: true);
                }
                else
                {
                    continue;
                }

                break;
            }

            return;
        }

        if (game.Mode != GameMode.NameEntry || game.PendingName.Length >= 12)
        {
            return;
        }

        foreach (char c in text.ToUpperInvariant()
                     .TakeWhile(_ => game.PendingName.Length < 12)
                     .Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_'))
        {
            game.PendingName += c;
        }
    }

    internal bool HandleNameEntryKey(GameEngine game, Key key)
    {
        if (game.Mode != GameMode.NameEntry || game.BonusOnlyMode || game.BossOnlyMode)
        {
            return false;
        }

        switch (key)
        {
            case Key.Back:
            {
                if (game.PendingName.Length > 0)
                {
                    game.PendingName = game.PendingName[..^1];
                }

                return true;
            }
            case Key.Enter:
            {
                string name = string.IsNullOrWhiteSpace(game.PendingName) ? "PLAYER" : game.PendingName.Trim();
                HighScoreEntry playerEntry = new(name, game.Score, game.Wave, DateTime.Now);
                game.HighScores.Add(playerEntry);

                List<HighScoreEntry> ordered =
                [
                    .. game.HighScores
                        .OrderByDescending(entry => entry.Score)
                        .ThenBy(entry => entry.AchievedAt)
                        .Take(10)
                ];

                game.HighScores.Clear();
                game.HighScores.AddRange(ordered);
                game.HighlightedHighScore = game.HighScores.Contains(playerEntry) ? playerEntry : null;
                game.HighScoreRepository.Save(game.HighScores);
                game.Mode = GameMode.GameOver;
                return true;
            }
            case Key.None:
            case Key.Cancel:
            case Key.Tab:
            case Key.LineFeed:
            case Key.Clear:
            case Key.Pause:
            case Key.Capital:
            case Key.HangulMode:
            case Key.JunjaMode:
            case Key.FinalMode:
            case Key.HanjaMode:
            case Key.Escape:
            case Key.ImeConvert:
            case Key.ImeNonConvert:
            case Key.ImeAccept:
            case Key.ImeModeChange:
            case Key.Space:
            case Key.PageUp:
            case Key.Next:
            case Key.End:
            case Key.Home:
            case Key.Left:
            case Key.Up:
            case Key.Right:
            case Key.Down:
            case Key.Select:
            case Key.Print:
            case Key.Execute:
            case Key.PrintScreen:
            case Key.Insert:
            case Key.Delete:
            case Key.Help:
            case Key.D0:
            case Key.D1:
            case Key.D2:
            case Key.D3:
            case Key.D4:
            case Key.D5:
            case Key.D6:
            case Key.D7:
            case Key.D8:
            case Key.D9:
            case Key.A:
            case Key.B:
            case Key.C:
            case Key.D:
            case Key.E:
            case Key.F:
            case Key.G:
            case Key.H:
            case Key.I:
            case Key.J:
            case Key.K:
            case Key.L:
            case Key.M:
            case Key.N:
            case Key.O:
            case Key.P:
            case Key.Q:
            case Key.R:
            case Key.S:
            case Key.T:
            case Key.U:
            case Key.V:
            case Key.W:
            case Key.X:
            case Key.Y:
            case Key.Z:
            case Key.LWin:
            case Key.RWin:
            case Key.Apps:
            case Key.Sleep:
            case Key.NumPad0:
            case Key.NumPad1:
            case Key.NumPad2:
            case Key.NumPad3:
            case Key.NumPad4:
            case Key.NumPad5:
            case Key.NumPad6:
            case Key.NumPad7:
            case Key.NumPad8:
            case Key.NumPad9:
            case Key.Multiply:
            case Key.Add:
            case Key.Separator:
            case Key.Subtract:
            case Key.Decimal:
            case Key.Divide:
            case Key.F1:
            case Key.F2:
            case Key.F3:
            case Key.F4:
            case Key.F5:
            case Key.F6:
            case Key.F7:
            case Key.F8:
            case Key.F9:
            case Key.F10:
            case Key.F11:
            case Key.F12:
            case Key.F13:
            case Key.F14:
            case Key.F15:
            case Key.F16:
            case Key.F17:
            case Key.F18:
            case Key.F19:
            case Key.F20:
            case Key.F21:
            case Key.F22:
            case Key.F23:
            case Key.F24:
            case Key.NumLock:
            case Key.Scroll:
            case Key.LeftShift:
            case Key.RightShift:
            case Key.LeftCtrl:
            case Key.RightCtrl:
            case Key.LeftAlt:
            case Key.RightAlt:
            case Key.BrowserBack:
            case Key.BrowserForward:
            case Key.BrowserRefresh:
            case Key.BrowserStop:
            case Key.BrowserSearch:
            case Key.BrowserFavorites:
            case Key.BrowserHome:
            case Key.VolumeMute:
            case Key.VolumeDown:
            case Key.VolumeUp:
            case Key.MediaNextTrack:
            case Key.MediaPreviousTrack:
            case Key.MediaStop:
            case Key.MediaPlayPause:
            case Key.LaunchMail:
            case Key.SelectMedia:
            case Key.LaunchApplication1:
            case Key.LaunchApplication2:
            case Key.Oem1:
            case Key.OemPlus:
            case Key.OemComma:
            case Key.OemMinus:
            case Key.OemPeriod:
            case Key.Oem2:
            case Key.Oem3:
            case Key.AbntC1:
            case Key.AbntC2:
            case Key.Oem4:
            case Key.Oem5:
            case Key.Oem6:
            case Key.Oem7:
            case Key.Oem8:
            case Key.Oem102:
            case Key.ImeProcessed:
            case Key.System:
            case Key.DbeAlphanumeric:
            case Key.DbeKatakana:
            case Key.DbeHiragana:
            case Key.DbeSbcsChar:
            case Key.DbeDbcsChar:
            case Key.DbeRoman:
            case Key.Attn:
            case Key.CrSel:
            case Key.DbeEnterImeConfigureMode:
            case Key.DbeFlushString:
            case Key.DbeCodeInput:
            case Key.DbeNoCodeInput:
            case Key.DbeDetermineString:
            case Key.DbeEnterDialogConversionMode:
            case Key.OemClear:
            case Key.DeadCharProcessed:
            default:
                return false;
        }
    }

    private static void StartGame(GameEngine game, bool bonusOnly = false, bool bossOnly = false)
    {
        game.IsDemoMode = false;
        game.BonusOnlyMode = bonusOnly;
        game.BossOnlyMode = bossOnly;
        game.HighlightedHighScore = null;
        game.TitleSecretBuffer = "";
        game.TitleIdleTime = 0;
        game.ClearWorld();
        game.Score = 0;
        game.Wave = 0;
        game.Lives = 3;
        game.Multiplier = 1;
        game.RescueThankYouTimer = -1;
        game.Player = new Ship(new V2(GameEngine.Width / 2, GameEngine.Height / 2));
        game.TurnVelocity = 0;
        game.ThrustRamp = 0;
        game.BeginNextWave();
        game.Mode = GameMode.WaveIntro;
        game.TransitionElapsed = 0;
        game.TransitionAlpha = 1;
    }

    private static void ToggleFullScreen(GameEngine game)
    {
        game.FullScreenEnabled = !game.FullScreenEnabled;
        SavePreferences(game);
        game.RaiseFullScreenChanged(game.FullScreenEnabled);
    }

    private static void AdjustTitleVolume(GameEngine game, int selection, double amount)
    {
        switch (selection)
        {
            case 2:
                game.MusicVolume = Math.Round(Math.Clamp(game.MusicVolume + amount, 0, 1), 2);
                break;
            case 3:
                game.EffectsVolume = Math.Round(Math.Clamp(game.EffectsVolume + amount, 0, 1), 2);
                break;
        }

        game.Audio.SetVolumes(game.MusicVolume, game.EffectsVolume);
        SavePreferences(game);

        if (selection == 3)
        {
            game.Audio.Play(SoundCue.Pickup, .55);
        }
    }

    private static void PreviewWaveMusic(GameEngine game, int direction)
    {
        game.WaveMusicPreviewWave =
            (game.WaveMusicPreviewWave - 1 + direction + GameEngine.WaveMusicPreviewCount) %
            GameEngine.WaveMusicPreviewCount + 1;

        StartWaveMusicPreview(game);
    }

    private static void UpdateWaveMusicPreview(GameEngine game, int previousSelection)
    {
        if (game.TitleMenuSelection == 4)
        {
            StartWaveMusicPreview(game);
        }
        else if (previousSelection == 4)
        {
            game.Audio.StartTitleMusic();
        }
    }

    private static void StartWaveMusicPreview(GameEngine game)
    {
        game.Audio.StartWaveMusic(game.WaveMusicPreviewWave);
    }

    private static void SavePreferences(GameEngine game)
    {
        game.DisplaySettingsStore.Save(
            new DisplayPreferences
            {
                FullScreen = game.FullScreenEnabled,
                MusicVolume = game.MusicVolume,
                EffectsVolume = game.EffectsVolume,
                GraphicsQuality = game.VisualQuality,
                BonusStagesEnabled = game.BonusStagesEnabled,
                BossFightsEnabled = game.BossFightsEnabled,
                FrameRateLimit = game.FrameRateLimit
            });
    }

    private static void ToggleTitleEvent(GameEngine game, int selection)
    {
        if (selection == 7)
        {
            game.BonusStagesEnabled = !game.BonusStagesEnabled;
        }
        else
        {
            game.BossFightsEnabled = !game.BossFightsEnabled;
        }

        SavePreferences(game);
        game.Audio.Play(SoundCue.MenuMove, .72);
    }

    private static void BeginQuitConfirmation(GameEngine game)
    {
        game.ModeBeforeQuitConfirmation = game.Mode;
        game.Mode = GameMode.QuitConfirm;
        game.Audio.PauseAll();
    }

    private static void CancelQuitConfirmation(GameEngine game)
    {
        game.Mode = game.ModeBeforeQuitConfirmation;

        if (game.Mode != GameMode.Paused)
        {
            game.Audio.ResumeAll();
        }
    }
}
