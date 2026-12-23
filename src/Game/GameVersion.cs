using System;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.FloatingScreen;
using BeatSaberMarkupLanguage.GameplaySetup;
using BeatSaberMarkupLanguage.MenuButtons;
using LivePosition.Core;
using LivePosition.UI;

namespace LivePosition.Game
{
    internal static class GameVersion
    {
        private static MenuButton CreateButton() =>
            new MenuButton("LivePosition", "Move the live leaderboard you see in songs", SettingsController.OpenPositionPage);

#if BEAT_SABER_1_29
        public static BSMLParser Parser => BSMLParser.instance;
        public static GameplaySetup Tabs => GameplaySetup.instance;

        public static void GameStarted() => MenuButtons.instance.RegisterButton(CreateButton());
        public static void MenuStarted() { }

        public static void RemoveTab(string name)
        {
            if (GameplaySetup.IsSingletonAvailable) GameplaySetup.instance.RemoveTab(name);
        }

        public static void StopDragging(FloatingScreen screen)
        {
            if (screen.screenMover != null) UnityEngine.Object.Destroy(screen.screenMover);
        }

        public static MapKey Map(GameplayCoreSceneSetupData setup)
        {
            var map = setup.difficultyBeatmap;
            return MapKey.FromLevelId(map.level.levelID, (int)map.difficulty, map.parentDifficultyBeatmapSet.beatmapCharacteristic.serializedName);
        }

        public static string Artist(GameplayCoreSceneSetupData setup) => setup.difficultyBeatmap.level.songAuthorName;
#else
        public static BSMLParser Parser => BSMLParser.Instance;
        public static GameplaySetup Tabs => GameplaySetup.Instance;

        public static void GameStarted() { }

        public static void MenuStarted()
        {
            try { MenuButtons.Instance.RegisterButton(CreateButton()); }
            catch (Exception e) { Plugin.Log.Error("Could not add the button to the main menu: " + e); }
        }

        public static void RemoveTab(string name) { }
        public static void StopDragging(FloatingScreen screen) { }
        public static MapKey Map(GameplayCoreSceneSetupData setup) => GameReader.Map(setup);
        public static string Artist(GameplayCoreSceneSetupData setup) => GameReader.Artist(setup);
#endif
    }
}
