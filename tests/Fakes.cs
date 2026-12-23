namespace FakeBeatLeader
{
    public class Player { public string id; public string name; }
    public interface IReplayData { Player Player { get; } string GameplayModifiers { get; } }
    public interface IReplay { IReplayData ReplayData { get; } }
    class Data : IReplayData { public Player P; Player IReplayData.Player => P; string IReplayData.GameplayModifiers => "FS"; }
    class Replay : IReplay { public Data D; IReplayData IReplay.ReplayData => D; }
    public class ReplayLaunchData { public IReplay[] Replays { get; protected set; } public IReplay MainReplay => Replays[0]; public ReplayLaunchData(IReplay r) { Replays = new[] { r }; } }
    public class ReplayerLauncher
    {
        public static ReplayLaunchData LaunchData { get; private set; }
        public static bool IsStartedAsReplay { get; private set; }
        public static void Start(Player p) { LaunchData = new ReplayLaunchData(new Replay { D = new Data { P = p } }); IsStartedAsReplay = true; }
    }
}
class OldState { internal string CurrentPlayerName; internal bool IsPlaybackEnabled; }
class OldScoreSaber
{
    internal static OldState ReplayState { get; set; } = new OldState();
    internal static OldScoreSaber Instance { get; private set; }
    public static void Start(string name) { Instance = new OldScoreSaber(); ReplayState.CurrentPlayerName = name; ReplayState.IsPlaybackEnabled = true; }
}
class NewState { internal string CurrentPlayerName; internal int Playback { get; set; } internal bool IsPlaybackEnabled => Playback != 0; }
class NewScoreSaber
{
    internal static NewScoreSaber Instance { get; private set; } = new NewScoreSaber();
    internal NewState ReplayState { get; private set; } = new NewState();
    public static void Start(string name) { Instance.ReplayState.CurrentPlayerName = name; Instance.ReplayState.Playback = 2; }
}

public enum BeatmapCharacteristic : byte { Standard, OneSaber, NoArrows, Degree360, Degree90 }
public static class BeatmapCharacteristicExtensions
{
    public static string SerializedName(this BeatmapCharacteristic mode) => mode == BeatmapCharacteristic.Degree90 ? "90Degree" : mode.ToString();
}
namespace Beat139
{
    using System.Threading;
    using System.Threading.Tasks;
    public enum Difficulty { Easy, Normal, Hard, Expert, ExpertPlus }
    public class CharacteristicSO { string _serializedName = "OneSaber"; public string serializedName => _serializedName; }
    public struct BeatmapKey { public CharacteristicSO beatmapCharacteristic; public Difficulty difficulty; public string levelId; }
    public class Level { public readonly string songAuthorName = "Rokina"; }
    public class Setup { public object beatmapKey; public readonly Level beatmapLevel = new Level(); }
    public class UserInfo { public readonly string platformUserId = "7656"; public readonly string userName = "Syn"; }
    public interface IUsers { Task<UserInfo> GetUserInfo(CancellationToken ctx); }
    public class SteamUsers : IUsers { async Task<UserInfo> IUsers.GetUserInfo(CancellationToken ctx) { await Task.Delay(5, ctx); return new UserInfo(); } }
}
namespace Beat142
{
    public struct BeatmapKey { public Beat139.CharacteristicSO beatmapCharacteristic; public Beat139.Difficulty difficulty; public string levelId; string characteristic => "wrong"; }
    public interface IUser { ulong userId { get; } string displayName { get; } }
    public interface IPlatform { IUser user { get; } }
    class User : IUser { ulong IUser.userId => 7656; string IUser.displayName => "Syn"; }
    public class SteamPlatform : IPlatform { readonly User _user = new User(); IUser IPlatform.user => _user; }
}
namespace Beat146
{
    public struct BeatmapKey { public BeatmapCharacteristic characteristic; public Beat139.Difficulty difficulty; public string levelId; }
}
namespace Beat146Plain
{
    public enum Mode { Standard, Degree360 }
    public struct BeatmapKey { public Mode characteristic; public Beat139.Difficulty difficulty; public string levelId; }
}
namespace FakeNewBeatLeader
{
    public interface IPlayer { string Id { get; } string Name { get; } }
    public interface IReplayData { IPlayer Player { get; } string GameplayModifiers { get; } }
    public interface IReplay { IReplayData ReplayData { get; } }
    class ApiPlayer : IPlayer { public string I, N; string IPlayer.Id => I; string IPlayer.Name => N; }
    class Data : IReplayData { public IPlayer P; public IPlayer Player => P; public string GameplayModifiers => "SF"; }
    class Replay : IReplay { public Data D; public IReplayData ReplayData => D; }
    public class ReplayLaunchData { public IReplay[] Replays { get; } public IReplay MainReplay => Replays[0]; public ReplayLaunchData(IReplay r) { Replays = new[] { r }; } }
    public class ReplayerLauncher
    {
        public static ReplayLaunchData LaunchData { get; private set; }
        public static bool IsStartedAsReplay { get; private set; }
        public static void Start(string id, string name) { LaunchData = new ReplayLaunchData(new Replay { D = new Data { P = new ApiPlayer { I = id, N = name } } }); IsStartedAsReplay = true; }
    }
}
