using System;
using System.Collections.Generic;
using IPA.Loader;
using LivePosition.Core;
using TMPro;
using UnityEngine;

namespace LivePosition.Game
{
    internal static class ReplayWatcher
    {
        public static bool TryGetPlayer(out string id, out string name, out GameplayModifiers modifiers)
        {
            id = name = null;
            modifiers = null;
            try
            {
                bool found = ReplayReader.FromBeatLeader(FindType("BeatLeader", "BeatLeader.Replayer.ReplayerLauncher"), out id, out name, out var used);
                modifiers = used as GameplayModifiers;
                return found || ReplayReader.FromScoreSaber(FindType("ScoreSaber", "ScoreSaber.Plugin"), out name);
            }
            catch (Exception e)
            {
                Plugin.Log.Warn("Could not check for a replay: " + e.Message);
                return false;
            }
        }

        public static string ReadBanner(string artist)
        {
            var banner = GameObject.Find("InGameReplayUI");
            var text = banner == null ? null : banner.GetComponentInChildren<TMP_Text>();
            return text == null ? null : ReplayReader.FromBanner(text.text, artist);
        }

        public static string ShortNames(GameplayModifiers m)
        {
            if (m == null) return "";
            var names = new List<string>();
            if (m.disappearingArrows) names.Add("DA");
            if (m.songSpeed == GameplayModifiers.SongSpeed.Faster) names.Add("FS");
            if (m.songSpeed == GameplayModifiers.SongSpeed.Slower) names.Add("SS");
            if (m.songSpeed == GameplayModifiers.SongSpeed.SuperFast) names.Add("SF");
            if (m.ghostNotes) names.Add("GN");
            if (m.noArrows) names.Add("NA");
            if (m.noBombs) names.Add("NB");
            if (m.enabledObstacleType == GameplayModifiers.EnabledObstacleType.NoObstacles) names.Add("NO");
            if (m.strictAngles) names.Add("SA");
            if (m.smallCubes) names.Add("SC");
            if (m.proMode) names.Add("PM");
            return string.Join(",", names);
        }

        private static Type FindType(string plugin, string type) => PluginManager.GetPluginFromId(plugin)?.Assembly?.GetType(type);
    }
}
