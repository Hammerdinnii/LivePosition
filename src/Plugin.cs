using System;
using BeatSaberMarkupLanguage.MenuButtons;
using IPA;
using IPA.Config;
using IPA.Config.Stores;
using IPA.Utilities;
using LivePosition.Core;
using LivePosition.Game;
using LivePosition.UI;
using SiraUtil.Zenject;
using Zenject;
using IPAConfig = IPA.Config.Config;
using IPALogger = IPA.Logging.Logger;

namespace LivePosition
{
    [Plugin(RuntimeOptions.SingleStartInit), NoEnableDisable]
    public class Plugin
    {
        internal static IPALogger Log { get; private set; }

        [Init]
        public void Init(IPALogger logger, IPAConfig config, Zenjector zenjector)
        {
            Log = logger;
            PluginConfig.Instance = LoadSettings(config);
            zenjector.Install<MenuInstaller>(Location.Menu);
            zenjector.Install<PlayerInstaller>(Location.Player);
        }

        [OnStart]
        public void OnStart() => MenuButtons.instance.RegisterButton(
            new MenuButton("LivePosition", "Move the live leaderboard you see in songs", SettingsController.OpenPositionPage));

        private static PluginConfig LoadSettings(IPAConfig config)
        {
            var settings = GeneratedStore.Create<PluginConfig>();
            config.SetStore((IConfigStore)settings);
            try
            {
                if (OldSettings.CarryOver(UnityGame.UserDataPath, "LiveLeaderboard.json", config.Name + ".json"))
                    Log.Info("Took over your settings from LiveLeaderboard");
            }
            catch (Exception e)
            {
                Log.Warn("Could not take over the LiveLeaderboard settings: " + e.Message);
            }
            config.LoadSync();
            return settings;
        }
    }

    internal class MenuInstaller : Installer
    {
        public override void InstallBindings() => Container.BindInterfacesTo<SettingsController>().AsSingle();
    }

    internal class PlayerInstaller : Installer
    {
        public override void InstallBindings()
        {
            SettingsController.HidePreview();
            if (PluginConfig.Instance.Enabled) Container.BindInterfacesTo<LiveController>().AsSingle();
        }
    }
}
