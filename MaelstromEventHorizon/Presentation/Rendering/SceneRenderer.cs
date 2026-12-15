using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Domain.Math;
using MaelstromEventHorizon.Presentation.Drawing;

namespace MaelstromEventHorizon.Presentation.Rendering;

internal sealed class SceneRenderer
{
    private static readonly RectangleGeometry PlayfieldClip = CreatePlayfieldClip();

    // Atlas tiles 0–7 and full-size scenes 8–11, ordered to contrast adjacent palettes.
    private static readonly int[] WaveSequence = [8, 9, 10, 3, 4, 5, 11, 1, 2, 6, 0, 7];

    private static readonly V2[] BackgroundPanDirections =
    [
        new(1, 0),
        new(.707, .707),
        new(0, 1),
        new(-.707, .707),
        new(-1, 0),
        new(-.707, -.707),
        new(0, -1),
        new(.707, -.707)
    ];

    internal void DrawGameCanvas(GameView view, DrawingContext dc)
    {
        view.TransparentEffects.Reset(view.Game.VisualQuality);
        dc.PushClip(PlayfieldClip);
        int waveIndex = Math.Max(0, view.Game.Wave - 1);
        int backgroundIndex = WaveSequence[waveIndex % WaveSequence.Length];
        double drift = Math.Sin(view.Game.TotalTime * .098 + waveIndex * 2.4) * 28;
        V2 pan = BackgroundPanDirections[waveIndex % BackgroundPanDirections.Length] * drift;
        bool menu = view.Game.Mode is GameMode.Title or GameMode.Controls or GameMode.ClearHighScoresConfirm;
        DrawBackdrop(view, dc, backgroundIndex, waveIndex / WaveSequence.Length, pan, menu);

        if (menu)
        {
            StarField.DrawAccretionDust(view, dc);
            view.DrawOverlay(dc);
            dc.Pop();
            view.DrawTransitionCurtain(dc);
            return;
        }

        Rect camera = PushWaveTransitionCamera(view, dc);
        view.Renderers.PlayerAsteroidRenderer.CameraZoom = camera.IsEmpty ? 1 : GameEngine.Width / camera.Width;
        V2 shake = view.Game.ScreenShakeOffset;
        bool shaking = shake.X != 0 || shake.Y != 0;

        if (shaking)
        {
            dc.PushTransform(new TranslateTransform(shake.X, shake.Y));
        }

        StarField.Draw(view, dc, pan, camera);
        DrawBonusStageEnvironment(view, dc);
        view.DrawVortices(dc);
        view.DrawNovas(dc);
        view.DrawComets(dc);
        view.DrawPickups(dc);
        view.DrawAsteroids(dc);
        view.DrawFighters(dc);
        view.DrawBosses(dc);
        view.DrawMines(dc);
        view.DrawShots(dc);
        view.DrawShip(dc);
        view.DrawShipDebris(dc);
        view.DrawParticles(dc);
        view.DrawShockwaves(dc);
        view.DrawFloatingTexts(dc);

        if (shaking)
        {
            dc.Pop();
        }

        if (!camera.IsEmpty)
        {
            dc.Pop();
        }

        view.DrawHud(dc);
        view.DrawOverlay(dc);
        dc.Pop();

        if (view.Game.RicochetArenaActive)
        {
            view.DrawArenaFrame(dc);
        }

        view.DrawTransitionCurtain(dc);
    }

    internal double PositiveModulo(double value, double modulus)
    {
        return (value % modulus + modulus) % modulus;
    }

    private static RectangleGeometry CreatePlayfieldClip()
    {
        RectangleGeometry clip = new(new Rect(0, 0, GameEngine.Width, GameEngine.Height));
        clip.Freeze();
        return clip;
    }

    private static Rect PushWaveTransitionCamera(GameView view, DrawingContext dc)
    {
        if (view.Game.Mode is not (GameMode.WaveIntro or GameMode.WaveOutro))
        {
            return Rect.Empty;
        }

        bool outro = view.Game.Mode == GameMode.WaveOutro;
        double duration = outro ? 2.1 : GameEngine.WaveFadeInDuration;
        double elapsed = outro ? view.Game.TransitionElapsed - GameEngine.WaveExitDelay : view.Game.TransitionElapsed;
        double progress = Math.Clamp(elapsed / duration, 0, 1);
        double easedProgress = progress * progress * (3 - 2 * progress);
        double zoom = outro ? 1 + 2.5 * easedProgress : 3.1 - 2.1 * easedProgress;
        V2 ship = view.Game.Player.Position;
        double focusX = ship.X;
        double focusY = ship.Y;

        if (outro && view.Game.TransitionElapsed < GameEngine.WaveExitDelay)
        {
            double panProgress = Math.Clamp(view.Game.TransitionElapsed / GameEngine.WaveExitDelay, 0, 1);
            double easedPan = panProgress * panProgress * (3 - 2 * panProgress);
            focusX = GameEngine.Width * .5 + (ship.X - GameEngine.Width * .5) * easedPan;
            focusY = GameEngine.Height * .5 + (ship.Y - GameEngine.Height * .5) * easedPan;
        }

        dc.PushTransform(new MatrixTransform(new Matrix(
            zoom, 0, 0, zoom, GameEngine.Width * .5 - focusX * zoom, GameEngine.Height * .5 - focusY * zoom)));

        double width = GameEngine.Width / zoom;
        double height = GameEngine.Height / zoom;
        return new Rect(focusX - width / 2, focusY - height / 2, width, height);
    }

    private static void DrawBackdrop(
        GameView view, DrawingContext dc, int index, int cycle, V2 pan, bool menu)
    {
        Rect screen = PlayfieldClip.Rect;
        if (menu && view.Background is { } title)
        {
            dc.DrawImage(title, screen);
            return;
        }

        BitmapSource? background = view.WaveBackgrounds[index] ?? view.WaveBackgrounds[index % 8];
        dc.DrawRectangle(view.Brush(Color.FromRgb(2, 5, 14)), null, screen);
        if (background is not null)
        {
            bool mirrored = cycle % 4 != 0;
            if (mirrored)
            {
                dc.PushTransform(new ScaleTransform(
                    cycle % 2 == 1 ? -1 : 1, cycle % 4 >= 2 ? -1 : 1, GameEngine.Width / 2, GameEngine.Height / 2));
            }

            // Use uniform overscan so planets stay round even at the extremes of the drift.
            const double scale = 1.082;
            dc.DrawImage(background, new Rect(
                pan.X - screen.Width * (scale - 1) / 2, pan.Y - screen.Height * (scale - 1) / 2,
                screen.Width * scale, screen.Height * scale));

            if (mirrored)
            {
                dc.Pop();
            }

            Color grade = GameView.WaveGrades[index];
            dc.DrawRectangle(view.Brush(Color.FromArgb(34, grade.R, grade.G, grade.B)), null, screen);
            dc.DrawRectangle(view.Brush(Color.FromArgb(51, 0, 2, 8)), null, screen);
        }

        dc.DrawRectangle(GameView.VignetteBrush, null, screen);

        if (view.Game.Mode != GameMode.WaveOutro)
        {
            return;
        }

        double progress = Math.Clamp((view.Game.TransitionElapsed - GameEngine.WaveExitDelay) / 2.1, 0, 1);
        byte alpha = (byte)(148 * progress * progress);

        dc.DrawRectangle(
            view.Brush(Color.FromArgb(alpha, 0, 2, 8)), null, new Rect(0, 0, GameEngine.Width, GameEngine.Height));
    }

    private void DrawBonusStageEnvironment(GameView view, DrawingContext dc)
    {
        if (!view.Game.IsBonusStage)
        {
            return;
        }

        Color guide = view.Game.BonusStageVariant switch
        {
            BonusStageKind.Crossfire => Color.FromRgb(255, 104, 116),
            BonusStageKind.SlalomGates => Color.FromRgb(97, 243, 188),
            BonusStageKind.SpiralSwarm => Color.FromRgb(210, 126, 255),
            _ => Color.FromRgb(105, 219, 255)
        };

        switch (view.Game.BonusStageVariant)
        {
            case BonusStageKind.SlalomGates:
            {
                for (int i = 1; i < 9; i++)
                {
                    dc.DrawLine(
                        view.Pen(Color.FromArgb(23, guide.R, guide.G, guide.B), 1),
                        new Point(0, i * GameEngine.Height / 9), new Point(GameEngine.Width, i * GameEngine.Height / 9));
                }

                break;
            }
            case BonusStageKind.SpiralSwarm:
            {
                for (int i = 0; i < 5; i++)
                {
                    dc.DrawArc(
                        view.Pen(Color.FromArgb((byte)(25 + i * 7), guide.R, guide.G, guide.B), 1.2),
                        new Point(GameEngine.Width / 2, GameEngine.Height / 2), 130 + i * 105,
                        view.Game.BonusTravelTime * (12 + i * 2) + i * 43, 215);
                }

                break;
            }
            case BonusStageKind.DiagonalStorm:
            case BonusStageKind.Crossfire:
            default:
            {
                double slope = view.Game.BonusStageVariant == BonusStageKind.Crossfire ? 0 : .56;

                for (int i = -3; i < 10; i++)
                {
                    double y = PositiveModulo(i * 105 + view.Game.BonusTravelTime * 95, GameEngine.Height + 210) - 105;

                    dc.DrawLine(
                        view.Pen(Color.FromArgb(25, guide.R, guide.G, guide.B), 1.2), new Point(0, y),
                        new Point(GameEngine.Width, y + GameEngine.Width * slope));
                }

                break;
            }
        }
    }
}
