using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using LivePosition.Core;
using UnityEngine;
using Zenject;

namespace LivePosition.Game
{
    internal static class PlayerIdentity
    {
        private static Task _loading;
        private static object _service;

        public static string Id { get; private set; }
        public static string Name { get; private set; } = "You";

        public static Task LoadAsync()
        {
            if (Id == null && (_loading == null || _loading.IsCompleted)) _loading = Load();
            return _loading ?? Task.CompletedTask;
        }

        private static async Task Load()
        {
            try
            {
                var player = await ReadAsync();
                if (player == null) return;
                if (!string.IsNullOrEmpty(player[1])) Name = player[1];
                Id = player[0];
            }
            catch (Exception e)
            {
                Plugin.Log.Warn("Could not read your player name: " + e.Message);
            }
        }

#if BEAT_SABER_1_29
        public static void Connect(DiContainer menu) { }

        private static async Task<string[]> ReadAsync()
        {
            var field = typeof(PlatformLeaderboardsModel).GetField("_platformUserModel", BindingFlags.Instance | BindingFlags.NonPublic);
            _service = Resources.FindObjectsOfTypeAll<PlatformLeaderboardsModel>()
                .Select(m => field?.GetValue(m))
                .FirstOrDefault(m => m != null);
            var info = _service is IPlatformUserModel users ? await users.GetUserInfo() : null;
            return info == null ? null : new[] { info.platformUserId, info.userName };
        }
#else
        public static void Connect(DiContainer menu)
        {
            try
            {
                var type = FindType("OculusStudios.Platform.Core", "OculusStudios.Platform.Core.IPlatform") ?? FindType("PlatformUserModel", "IPlatformUserModel");
                _service = type == null ? null : menu.TryResolve(type);
                if (_service == null) Plugin.Log.Warn("The game does not say who is playing");
            }
            catch (Exception e)
            {
                Plugin.Log.Warn("Could not find your player name: " + e.Message);
            }
        }

        private static Task<string[]> ReadAsync() => GameReader.PlayerAsync(_service);

        private static Type FindType(string assembly, string name) =>
            AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == assembly)?.GetType(name);
#endif
    }
}
