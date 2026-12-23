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
