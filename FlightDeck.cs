using Godot;
using MaelstromEventHorizon.Application;
using MaelstromEventHorizon.Application.Services.Composition;
using MaelstromEventHorizon.Application.Services.Input;
using MaelstromEventHorizon.Domain.Enums;
using MaelstromEventHorizon.Infrastructure.Randomness;

namespace EventHorizon;

public partial class FlightDeck : Node2D
{
    private readonly GameAssets assets = new();
    private readonly GameInputService commands;
    private PilotProfile profile = null!;
    private GameEngine game = null!;
    private GameAudio audio = null!;
    private PlayfieldRenderer playfield = null!;
    private GameScreens screens = null!;
    private Credits? credits;
    private bool muted;
#if TOOLS
    private TrailerDirector? trailer;
#endif

    public FlightDeck() => commands = new(() => GetTree().Quit());

    public override void _Ready()
    {
        string[] args = OS.GetCmdlineUserArgs();
        bool check = args.Contains("--check-wave") || args.Contains("--check-game");
        bool temporary = check;
#if TOOLS
        temporary |= args.Contains("--trailer");
#endif
        profile = new PilotProfile(temporary);
        audio = new GameAudio(this, GameAssets.Read);
        playfield = new PlayfieldRenderer(this, assets.Sprite);
        screens = new GameScreens(this, assets);
        GameEngineServices services = new(commands, new(), new(), new(), new(), new(), new(), new(), new());
        game = new GameEngine(audio, profile.Scores, profile.Settings, new(profile.Controls),
            profile.Settings.Load(), new SeededRandomSource(), services);
        GetWindow().MinSize = new Vector2I(640, 360);
        GetWindow().FocusExited += PauseOnFocusLoss;
        game.FullScreenChanged += ApplyFullScreen;
        if (game.FullScreenEnabled) ApplyFullScreen(true);
        Engine.MaxFps = game.FrameRateLimit;
#if TOOLS
        if (args.Contains("--trailer"))
        {
            SetPhysicsProcess(false);
            SetProcessInput(false);
            trailer = new TrailerDirector(game, args.Contains("--preview-cuts"));
            return;
        }
#endif
        if (check) _ = WaveCheck.Run(this, game, profile, audio, args.Contains("--check-game"));
    }

    private void ApplyFullScreen(bool enabled)
    {
        GetWindow().Mode = enabled ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
    }

    private void PauseOnFocusLoss()
    {
        // The diagnostic drives its own clock and can run in a hidden window.
        if (!IsPhysicsProcessing() || game.IsDemoMode) return;
        if (game.Mode is GameMode.Playing or GameMode.WaveIntro)
        {
            game.Mode = GameMode.Paused;
            game.TransitionAlpha = 0;
            audio.PauseAll();
        }
    }

    public override void _Input(InputEvent input)
    {
        if (game is null) return;
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
        {
            if (credits != null) credits = null;
            else if (game.IsDemoMode) commands.ReturnToTitle(game);
            else if (game.Mode == GameMode.Title) ClickTitle(click.Position);
            return;
        }
        if (input is not InputEventKey { Pressed: true } press) return;
        Key key = press.Keycode == Key.KpEnter ? Key.Enter : press.Keycode;
        if (credits != null)
        {
            if (key is Key.Escape or Key.F1 or Key.Enter) credits = null;
            else credits.Page(key);
            return;
        }
        if (game.Mode == GameMode.NameEntry)
        {
            if (!game.HandleNameEntryKey(key)) TypeCharacter(press);
            return;
        }
        if (game.IsDemoMode || game.Mode == GameMode.Controls && game.WaitingForBinding)
        {
            game.HandleCommandKey(key, press.Echo);
            return;
        }
        if (game.Mode == GameMode.Title && key == Key.F1 && !press.Echo)
        {
            game.TitleIdleTime = 0;
            credits = new Credits(this);
            return;
        }
        bool inMenu = game.Mode is GameMode.Title or GameMode.Controls;
        if ((key is Key.F11 or Key.M) && (inMenu || !game.Bindings.Uses(key)))
        {
            if (press.Echo) return;
            if (key == Key.F11) GameInputService.ToggleFullScreen(game);
            else
            {
                muted = !muted;
                AudioServer.SetBusMute(0, muted);
            }
            return;
        }
        bool title = game.Mode == GameMode.Title;
        game.HandleCommandKey(key, press.Echo);
        if (title && game.Mode == GameMode.Title && !press.Echo) TypeCharacter(press);
    }

    private void TypeCharacter(InputEventKey press)
    {
        if (press.Unicode is >= 32 and <= char.MaxValue && !press.MetaPressed && !press.CtrlPressed)
            game.HandleTextInput(((char)press.Unicode).ToString());
    }

    private void ClickTitle(Vector2 position)
    {
        int row = screens.MenuRowAt(position);
        if (row < 0) return;
        GameInputService.SelectRow(game, row);
        if (row is 2 or 3)
        {
            if (position.X >= 220) GameInputService.SetVolume(game, row, (position.X - 225) / 108);
        }
        else if (row is 4 or 5)
        {
            if (position.X >= 220) game.HandleCommandKey(position.X < 304 ? Key.Left : Key.Right, false);
        }
        else game.HandleCommandKey(Key.Enter, false);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (credits != null || game.Mode is GameMode.Paused or GameMode.QuitConfirm) return;
        game.Update(delta);
    }

    public override void _Process(double delta)
    {
#if TOOLS
        if (trailer != null && !trailer.Advance()) GetTree().Quit();
#endif
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (game is null) return;
#if TOOLS
        if (trailer != null)
        {
            trailer.Draw(screens, playfield);
            return;
        }
#endif
        Vector2 pan = screens.DrawBackground(game);
        if (credits != null)
        {
            credits.Draw(audio.CurrentTrackCredit);
            return;
        }
        if (game.Mode is not (GameMode.Title or GameMode.Controls or GameMode.ClearHighScoresConfirm))
            playfield.Draw(game, pan);
        screens.DrawInterface(game, muted);
    }

    public override void _ExitTree()
    {
#if TOOLS
        TrailerPilot.Release();
#endif
        GetWindow().FocusExited -= PauseOnFocusLoss;
        if (game != null) game.FullScreenChanged -= ApplyFullScreen;
        assets.Dispose();
        profile?.Dispose();
    }
}
