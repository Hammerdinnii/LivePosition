using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace LivePosition.Core
{
    public static class GameReader
    {
        public static MapKey Map(object setup)
        {
            var key = Reflect.Read(setup, "beatmapKey");
            var difficulty = Reflect.Read(key, "difficulty");
            if (difficulty == null) return null;
            return MapKey.FromLevelId(Reflect.Read(key, "levelId") as string, Convert.ToInt32(difficulty), Mode(key));
        }

        public static string Artist(object setup) => Reflect.Read(Reflect.Read(setup, "beatmapLevel"), "songAuthorName") as string;

        public static async Task<string[]> PlayerAsync(object service)
        {
            var method = service?.GetType().GetInterfaces().Select(i => i.GetMethod("GetUserInfo")).FirstOrDefault(m => m != null);
            if (method == null)
            {
                var user = Reflect.Read(service, "user");
                return user == null ? null : new[] { Reflect.Read(user, "userId")?.ToString(), Reflect.Read(user, "displayName") as string };
            }
            var arguments = method.GetParameters().Select(p => p.ParameterType == typeof(CancellationToken) ? (object)CancellationToken.None : null).ToArray();
            var task = (Task)method.Invoke(service, arguments);
            await task;
            var info = Reflect.Read(task, "Result");
            return info == null ? null : new[] { Reflect.Read(info, "platformUserId") as string, Reflect.Read(info, "userName") as string };
        }

        private static string Mode(object key)
        {
            if (Reflect.Read(key, "beatmapCharacteristic") is object old) return Reflect.Read(old, "serializedName") as string;
            var mode = Reflect.Read(key, "characteristic");
            if (mode == null || mode is string) return mode as string;
            var type = mode.GetType();
            var name = type.Assembly.GetType("BeatmapCharacteristicExtensions")?.GetMethod("SerializedName", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { type }, null);
            if (name != null) return name.Invoke(null, new[] { mode }) as string;
            string plain = mode.ToString();
            return plain.StartsWith("Degree", StringComparison.Ordinal) ? plain.Substring(6) + "Degree" : plain;
        }
    }
}
