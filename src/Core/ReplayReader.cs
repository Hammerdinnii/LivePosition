using System;
using System.Reflection;

namespace LivePosition.Core
{
    public static class ReplayReader
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        public static bool FromBeatLeader(Type launcher, out string id, out string name, out object modifiers)
        {
            id = name = null;
            modifiers = null;
            if (launcher == null || !(Read(launcher, null, "IsStartedAsReplay", out _) is bool running) || !running) return false;

            object value = Read(launcher, null, "LaunchData", out var type);
            foreach (string step in new[] { "MainReplay", "ReplayData", "Player" })
            {
                if (value != null && step == "Player") modifiers = Read(type, value, "GameplayModifiers", out _);
                value = value == null ? null : Read(type, value, step, out type);
            }
            if (value != null)
            {
                id = Read(type, value, "id", out _) as string;
                name = Read(type, value, "name", out _) as string;
            }
            return true;
        }

        public static bool FromScoreSaber(Type plugin, out string name)
        {
            name = null;
            if (plugin == null) return false;
            object instance = Read(plugin, null, "Instance", out _);
            object state = Read(plugin, instance, "ReplayState", out var type);
            if (state == null || !(Read(type, state, "IsPlaybackEnabled", out _) is bool running) || !running) return false;
            name = Read(type, state, "CurrentPlayerName", out _) as string;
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

        private static object Read(Type type, object target, string member, out Type memberType)
        {
            memberType = null;
            for (var t = type; t != null; t = t.BaseType)
            {
                var property = t.GetProperty(member, Any | BindingFlags.DeclaredOnly);
                if (property != null)
                {
                    memberType = property.PropertyType;
                    return target == null && !property.GetGetMethod(true).IsStatic ? null : property.GetValue(target);
                }
                var field = t.GetField(member, Any | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    memberType = field.FieldType;
                    return target == null && !field.IsStatic ? null : field.GetValue(target);
                }
            }
            return null;
        }
    }
}
