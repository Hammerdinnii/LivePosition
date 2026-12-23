using System;
using System.Reflection;
using IPA.Loader;
using LivePosition.Core;
using Zenject;

namespace LivePosition.Game
{
    internal static class SidePanel
    {
        private static object _state;
        private static PropertyInfo _selected;
        private static BoardChoice _previous = BoardChoice.ScoreSaber;

        public static void Connect(DiContainer menu)
        {
            _state = null;
            try
            {
                var type = PluginManager.GetPluginFromId("LeaderboardCore")?.Assembly?.GetType("LeaderboardCore.Configuration.PluginConfig");
                _selected = type?.GetProperty("LastLeaderboard", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (_selected != null) _state = menu.TryResolve(type);
                Plugin.Log.Info(_state != null ? "Following the side panel's leaderboard." : "No side panel switcher found, using the installed leaderboard mod.");
            }
            catch (Exception e)
            {
                Plugin.Log.Warn("Could not follow the side panel: " + e);
            }
        }

        public static BoardChoice Resolve(BoardChoice choice)
        {
            if (choice != BoardChoice.MatchSidePanel) return choice;
            var selected = _state == null ? null : _selected.GetValue(_state) as string;
            _previous = BoardPicker.FromSidePanel(selected, IsInstalled("ScoreSaber"), IsInstalled("BeatLeader"), _previous);
            return _previous;
        }

        private static bool IsInstalled(string id) => PluginManager.GetPluginFromId(id) != null;
    }
}
