using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

namespace LivePosition.Game
{
    internal static class PlayerIdentity
    {
        private static Task _loading;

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
                var field = typeof(PlatformLeaderboardsModel).GetField("_platformUserModel", BindingFlags.Instance | BindingFlags.NonPublic);
                var users = Resources.FindObjectsOfTypeAll<PlatformLeaderboardsModel>()
                    .Select(m => field?.GetValue(m) as IPlatformUserModel)
                    .FirstOrDefault(m => m != null);
                if (users == null) return;
                var info = await users.GetUserInfo();
                if (info == null) return;
                if (!string.IsNullOrEmpty(info.userName)) Name = info.userName;
                Id = info.platformUserId;
            }
            catch (Exception e)
            {
                Plugin.Log.Warn("Could not read your player name: " + e.Message);
            }
        }
    }
}
