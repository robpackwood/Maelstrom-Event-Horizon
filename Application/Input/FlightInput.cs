global using Key = Godot.Key;
global using Keyboard = EventHorizon.FlightKeyboard;
using Godot;
using MaelstromEventHorizon.Application.Services.Contracts;
using MaelstromEventHorizon.Domain.Enums;

namespace EventHorizon
{
    // PlayerSimulationService polls these actions every physics tick. Firing and
    // menu commands use the separate, non-repeating event path in FlightDeck.
    internal static class FlightKeyboard
    {
        internal static bool IsKeyDown(Key key)
        {
#if TOOLS
            if (TrailerPilot.IsKeyDown(key) is bool held) return held;
#endif
            return Godot.Input.IsKeyPressed(key);
        }
    }
}

namespace MaelstromEventHorizon.Application.Input
{
    internal sealed class ControlBindings
    {
        public static readonly GameAction[] Actions = Enum.GetValues<GameAction>();
        private static readonly Dictionary<GameAction, Key> Defaults = new()
        {
            [GameAction.TurnLeft] = Key.Left,
            [GameAction.TurnRight] = Key.Right,
            [GameAction.Thrust] = Key.Space,
            [GameAction.Fire] = Key.Up,
            [GameAction.Shield] = Key.Down,
            [GameAction.Hyperspace] = Key.H,
            [GameAction.Pause] = Key.P,
            [GameAction.Quit] = Key.Escape
        };

        private readonly IControlBindingStore store;
        private readonly Dictionary<GameAction, Key> keys = new(Defaults);

        public ControlBindings(IControlBindingStore store)
        {
            this.store = store;
            foreach (var (action, key) in store.Load()) Set(action, key);
        }

        internal Key this[GameAction action] => keys[action];
        internal bool Uses(Key key) => keys.ContainsValue(key);

        internal void Assign(GameAction action, Key key)
        {
            Set(action, key);
            store.Save(keys);
        }

        private void Set(GameAction action, Key key)
        {
            if (!keys.TryGetValue(action, out Key old) || key is Key.None or Key.Unknown || !Enum.IsDefined(key)
                || key == Key.Escape && action != GameAction.Quit) return;
            foreach (var other in Actions)
            {
                if (keys[other] != key) continue;
                keys[other] = old;
                break;
            }
            keys[action] = key;
        }

        internal void Reset()
        {
            foreach (var (action, key) in Defaults) keys[action] = key;
            store.Save(keys);
        }

        internal static string KeyName(Key key) => OS.GetKeycodeString(key).ToUpperInvariant();
        internal static string ActionName(GameAction action) => action switch
        {
            GameAction.TurnLeft => "TURN LEFT",
            GameAction.TurnRight => "TURN RIGHT",
            _ => action.ToString().ToUpperInvariant()
        };
    }
}
