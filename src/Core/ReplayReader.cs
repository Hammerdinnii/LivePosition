using System;

namespace LivePosition.Core
{
    public static class ReplayReader
    {
        public static bool FromBeatLeader(Type launcher, out string id, out string name, out object modifiers)
        {
            id = name = null;
            modifiers = null;
            if (launcher == null || !(Reflect.Read(launcher, null, "IsStartedAsReplay", out _) is bool running) || !running) return false;

            object value = Reflect.Read(launcher, null, "LaunchData", out var type);
            foreach (string step in new[] { "MainReplay", "ReplayData", "Player" })
            {
                if (value != null && step == "Player") modifiers = Reflect.Read(type, value, "GameplayModifiers", out _);
                value = value == null ? null : Reflect.Read(type, value, step, out type);
            }
            if (value != null)
            {
                id = (Reflect.Read(type, value, "id", out _) ?? Reflect.Read(type, value, "Id", out _)) as string;
                name = (Reflect.Read(type, value, "name", out _) ?? Reflect.Read(type, value, "Name", out _)) as string;
            }
            return true;
        }

        public static bool FromScoreSaber(Type plugin, out string name)
        {
            name = null;
            if (plugin == null) return false;
            object instance = Reflect.Read(plugin, null, "Instance", out _);
            object state = Reflect.Read(plugin, instance, "ReplayState", out var type);
            if (state == null || !(Reflect.Read(type, state, "IsPlaybackEnabled", out _) is bool running) || !running) return false;
            name = Reflect.Read(type, state, "CurrentPlayerName", out _) as string;
            return true;
        }

        public static string FromBanner(string text, string artist)
        {
            const string start = "Watching ";
            int from = text == null ? -1 : text.IndexOf(start, StringComparison.Ordinal);
            if (from < 0) return null;
            from += start.Length;
            int to = text.IndexOf(" play " + artist + " - ", from, StringComparison.Ordinal);
            if (to < 0) to = text.IndexOf(" play ", from, StringComparison.Ordinal);
            return to > from ? text.Substring(from, to - from) : null;
        }
    }
}
