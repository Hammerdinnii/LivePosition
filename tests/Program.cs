using System; using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivePosition.Core;

static class Program
{
    static int _failed, _passed;
    static void Check(bool ok, string what) { if (ok) _passed++; else { _failed++; Console.WriteLine("  FAIL " + what); } }

    sealed class FakeSource : IScoreSource
    {
        public int[] Scores; public int ReportedTotal; public Func<int, Exception> Fail;
        public string DisplayName => "Fake"; public int PageSize { get; set; } = 12; public BoardScope Scope => BoardScope.Global;
        public Task<ScorePage> GetPageAsync(MapKey m, int page, CancellationToken t)
        {
            var e = Fail?.Invoke(page); if (e != null) throw e;
            return Task.FromResult(new ScorePage { Total = ReportedTotal, Entries = Scores.Skip((page - 1) * PageSize).Take(PageSize)
                .Select((s, i) => new ScoreEntry { Score = s, Name = "P" + ((page - 1) * PageSize + i + 1), PlayerId = ((page - 1) * PageSize + i + 1).ToString() }).ToArray() });
        }
    }

    static void Pump(RankTracker t, LivePlay score, ref double now, int rows = 7, int pins = 3)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        do
        {
            now += 100;
            t.Update(score, rows, pins, now);
            while (t.Busy && sw.ElapsedMilliseconds < 5000) { int v = t.Version; t.Update(score, rows, pins, -1); if (t.Version == v) Thread.Yield(); }
            now += 100;
            t.Update(score, rows, pins, now);
        } while (t.Busy && sw.ElapsedMilliseconds < 5000);
    }

    static void Simulated()
    {
        var rng = new Random(7); int worst = 0;
        foreach (int size in new[] { 0, 1, 5, 11, 12, 13, 24, 25, 200, 1807, 20000, 116886 })
        foreach (int ps in new[] { 12, 15 })
        {
            var s = Enumerable.Range(0, size).Select(_ => (int)(450000 * Math.Pow(rng.NextDouble(), 0.4))).OrderByDescending(x => x).ToArray();
            for (int n = 0; n < 12; n++)
            {
                int score = n == 0 ? 0 : n == 1 ? 999999 : n == 2 && size > 0 ? s[rng.Next(size)] : rng.Next(450000);
                var t = new RankTracker(new FakeSource { Scores = s, ReportedTotal = size, PageSize = ps }, null, 0); double now = 0;
                Pump(t, score, ref now);
                int want = s.Count(x => x >= score) + 1; var p = t.Locate(score);
                Check(p.Exact && p.Rank == want, $"size {size} page {ps} score {score}: got {p.Rank} exact {p.Exact}, want {want}");
                worst = Math.Max(worst, t.RequestCount);
                foreach (int rows in new[] { 3, 5, 7, 15 }) foreach (int pins in new[] { 0, 1, 3, 5 })
                {
                    var o = new List<BoardRow>(); t.BuildRows(score, rows, pins, "3", o);
                    bool ordered = o.Zip(o.Skip(1), (a, b) => a.Rank < b.Rank).All(x => x);
                    bool sorted = o.Where(r => !r.IsLive).Zip(o.Where(r => !r.IsLive).Skip(1), (a, b) => a.Entry.Score >= b.Entry.Score).All(x => x);
                    bool sides = o.TakeWhile(r => !r.IsLive).All(r => r.Entry.Score >= score) && o.SkipWhile(r => !r.IsLive).Skip(1).All(r => r.Entry.Score < score);
                    bool count = o.Count <= rows && (size < rows || rows > 7 || o.Count == rows);
                    Check(ordered && sorted && sides && count && o.Count(r => r.IsLive) == 1, $"rows size {size} score {score} rows {rows} pins {pins}: {string.Join(",", o.Select(r => r.IsLive ? $"[{r.Rank}]" : r.Rank.ToString()))}");
                }
            }
        }
        Console.WriteLine($"simulated: most requests to pin down one score = {worst}");

        var big = Enumerable.Range(0, 116886).Select(_ => (int)(450000 * Math.Pow(rng.NextDouble(), 0.4))).OrderByDescending(x => x).ToArray();
        var tr = new RankTracker(new FakeSource { Scores = big, ReportedTotal = big.Length }, null, 0.7);
        var errs = new List<double>(); int last = 0;
        for (double time = 0; time < 180; time += 0.1)
        {
            last = (int)(440000 * time / 180); tr.Update(last, 7, 3, time); Thread.Sleep(1); tr.Update(last, 7, 3, time);
            if (time > 10) errs.Add(Math.Abs(tr.Locate(last).Rank - (big.Count(x => x >= last) + 1)) / (double)big.Length);
        }
        errs.Sort();
        Console.WriteLine($"climbing 116,886 scores: rank error median {errs[errs.Count / 2]:P2}, 95th percentile {errs[(int)(errs.Count * .95)]:P2} of the board, {tr.RequestCount} requests in 3 min");
        double n2 = 1000; Pump(tr, last, ref n2); Check(tr.Locate(last).Exact && tr.Locate(last).Rank == big.Count(x => x >= last) + 1, "exact at the end of the song");
        Check(errs[(int)(errs.Count * .95)] < 0.02, "live estimate stays close");
    }

    static void Edges()
    {
        var s = Enumerable.Range(0, 100).Select(i => 1000 - i).ToArray(); double now = 0;
        var t = new RankTracker(new FakeSource { Scores = s, ReportedTotal = 5000 }, null, 0); Pump(t, 5, ref now);
        Check(t.Locate(5).Exact && t.Locate(5).Rank == 101, $"total reported too high: {t.Locate(5).Rank}");
        t = new RankTracker(new FakeSource { Scores = s, ReportedTotal = 100, Fail = _ => new BoardNotFoundException() }, null, 0); now = 0; Pump(t, 5, ref now);
        Check(t.Status == BoardStatus.NotFound && t.RequestCount == 1, "missing board is asked for only once");
        int calls = 0;
        t = new RankTracker(new FakeSource { Scores = s, ReportedTotal = 100, Fail = _ => ++calls < 3 ? new Exception("offline") : null }, null, 0); now = 0; Pump(t, 5, ref now);
        Check(t.Status == BoardStatus.Ready && t.Locate(5).Rank == 101, "recovers after errors");
        t = new RankTracker(new FakeSource { Scores = s, ReportedTotal = 100, Fail = _ => new RateLimitedException { RetryAfterSeconds = 20 } }, null, 0);
        for (double x = 0; x < 19; x += .5) { t.Update(5, 7, 3, x); Thread.Sleep(2); }
        Check(t.RequestCount == 1 && t.Status == BoardStatus.Offline, $"waits as long as the server asks ({t.RequestCount})");
        var o = new List<BoardRow>(); t.BuildRows(null, 7, 3, null, o); Check(o.Count == 1 && o[0].IsLive, "no data, no crash");
        Check(LiveScore.Get(CompareMode.OnPace, 0, 0, 0, 1000, true) == null, "no score before the first note");
        Check(LiveScore.Get(CompareMode.OnPace, 50, 50, 100, 1000, true) == 500, "pace");
        Check(LiveScore.Get(CompareMode.PointsSoFar, 100, 110, 200, 1000, false) == 100, "bonus ignored where not allowed");
        Check(LiveScore.Get(CompareMode.PointsSoFar, 100, 110, 200, 1000, true) == 110, "bonus kept where allowed");
        Check(LiveScore.Get(CompareMode.PointsSoFar, 100, 50, 200, 1000, false) == 50, "no-fail penalty kept");
        const BoardChoice SS = BoardChoice.ScoreSaber, BL = BoardChoice.BeatLeader;
        Check(BoardPicker.FromSidePanel("BeatLeaderBeatLeader", true, true, SS) == BL, "BeatLeader selected");
        Check(BoardPicker.FromSidePanel(null, true, true, BL) == SS, "switching back to ScoreSaber");
        Check(BoardPicker.FromSidePanel(null, false, true, SS) == BL, "only BeatLeader installed");
        Check(BoardPicker.FromSidePanel(null, true, false, BL) == SS && BoardPicker.FromSidePanel(null, false, false, BL) == SS, "only ScoreSaber or neither installed");
        Check(BoardPicker.FromSidePanel("HitbloqHitbloq", true, true, BL) == BL && BoardPicker.FromSidePanel("HitbloqHitbloq", true, true, SS) == SS, "another mod's board keeps the previous one");
        Check(MapKey.FromLevelId("custom_level_" + new string('a', 40), 4, "Standard")?.Hash == new string('A', 40), "custom map id");
        Check(MapKey.FromLevelId("custom_level_" + new string('a', 40) + " WIP", 4, "Standard") == null && MapKey.FromLevelId("BeatSaber", 4, "Standard") == null, "WIP and built-in songs skipped");
    }

    static void GameVersions()
    {
        const string hash = "ab545725e837496295bb5c0321f63044d77a958c";
        foreach (var (key, mode) in new (object, string)[]
        {
            (new Beat139.BeatmapKey { levelId = "custom_level_" + hash, difficulty = Beat139.Difficulty.ExpertPlus, beatmapCharacteristic = new Beat139.CharacteristicSO() }, "OneSaber"),
            (new Beat142.BeatmapKey { levelId = "custom_level_" + hash, difficulty = Beat139.Difficulty.ExpertPlus, beatmapCharacteristic = new Beat139.CharacteristicSO() }, "OneSaber"),
            (new Beat146.BeatmapKey { levelId = "custom_level_" + hash, difficulty = Beat139.Difficulty.ExpertPlus, characteristic = BeatmapCharacteristic.Degree90 }, "90Degree"),
            (new Beat146.BeatmapKey { levelId = "custom_level_" + hash, difficulty = Beat139.Difficulty.ExpertPlus, characteristic = BeatmapCharacteristic.Standard }, "Standard"),
            (new Beat146Plain.BeatmapKey { levelId = "custom_level_" + hash, difficulty = Beat139.Difficulty.ExpertPlus, characteristic = Beat146Plain.Mode.Degree360 }, "360Degree")
        })
        {
            var map = GameReader.Map(new Beat139.Setup { beatmapKey = key });
            Check(map != null && map.Hash == hash.ToUpperInvariant() && map.Difficulty == 4 && map.Mode == mode, $"map from {key.GetType()}: {map?.Mode}");
        }
        Check(GameReader.Map(new Beat139.Setup { beatmapKey = new Beat139.BeatmapKey { levelId = "BeatSaber" } }) == null && GameReader.Map(new object()) == null, "built-in songs have no board");
        Check(GameReader.Artist(new Beat139.Setup()) == "Rokina" && GameReader.Artist(new object()) == null, "artist");
        Check(GameReader.PlayerAsync(new Beat139.SteamUsers()).Result is string[] a && a[0] == "7656" && a[1] == "Syn", "player before 1.42");
        Check(GameReader.PlayerAsync(new Beat142.SteamPlatform()).Result is string[] b && b[0] == "7656" && b[1] == "Syn", "player from 1.42");
        Check(GameReader.PlayerAsync(null).Result == null && GameReader.PlayerAsync(new object()).Result == null, "no player");
    }

    static void Replays()
    {
        var rng = new Random(11);
        foreach (int size in new[] { 1, 2, 13, 266, 5000 }) foreach (bool byId in new[] { true, false }) for (int n = 0; n < 40; n++)
        {
            var s = Enumerable.Range(0, size).Select(i => (size - i) * 97 + 1000).ToArray(); int who = rng.Next(size) + 1; double now = 0;
            var t = new RankTracker(new FakeSource { Scores = s, ReportedTotal = size }, null, 0);
            if (n % 2 == 0) t.ShowReplayOf(byId ? who.ToString() : null, "P" + who);
            int early = s[who - 1] / 2; Pump(t, early, ref now); Pump(t, s[who - 1], ref now);
            if (n % 2 == 1) t.ShowReplayOf(byId ? who.ToString() : null, "P" + who);
            Check(t.RankOf(t.Locate(s[who - 1])) == who, $"replay of #{who} of {size} ends on {t.RankOf(t.Locate(s[who - 1]))}");
            foreach (int pins in new[] { 0, 3 })
            {
                var o = new List<BoardRow>(); t.BuildRows(s[who - 1], 7, pins, null, o);
                Check(o.Where(r => !r.IsLive).All(r => r.Entry.Name != "P" + who && r.Entry.Name == "P" + r.Rank) && o.Single(r => r.IsLive).Rank == who && o.Count == Math.Min(7, size),
                    $"replay rows #{who} of {size}: {string.Join(",", o.Select(r => r.IsLive ? $"[{r.Rank}]" : r.Rank + "=" + r.Entry.Name))}");
            }
            var first = new List<BoardRow>(); t.BuildRows(null, 7, 3, null, first); Check(first.All(r => r.IsLive || r.Entry.Name != "P" + who), "waiting rows hide the replayed score");
        }

        var bl = typeof(FakeBeatLeader.ReplayerLauncher);
        Check(!ReplayReader.FromBeatLeader(null, out _, out _, out _) && !ReplayReader.FromBeatLeader(bl, out _, out _, out _), "BeatLeader: not a replay");
        FakeBeatLeader.ReplayerLauncher.Start(new FakeBeatLeader.Player { id = "42", name = "Syn" });
        Check(ReplayReader.FromBeatLeader(bl, out var id, out var name, out var used) && id == "42" && name == "Syn" && (string)used == "FS", $"BeatLeader replay: {id} {name}");
        FakeNewBeatLeader.ReplayerLauncher.Start("43", "Cerret");
        Check(ReplayReader.FromBeatLeader(typeof(FakeNewBeatLeader.ReplayerLauncher), out id, out name, out used) && id == "43" && name == "Cerret" && (string)used == "SF", $"BeatLeader replay, newer layout: {id} {name}");
        FakeBeatLeader.ReplayerLauncher.Start(null);
        Check(ReplayReader.FromBeatLeader(bl, out id, out name, out _) && name == null, "BeatLeader replay without player info");
        Check(!ReplayReader.FromScoreSaber(null, out _) && !ReplayReader.FromScoreSaber(typeof(OldScoreSaber), out _) && !ReplayReader.FromScoreSaber(typeof(NewScoreSaber), out _), "ScoreSaber: not a replay");
        OldScoreSaber.Start("Syn"); NewScoreSaber.Start("Syn");
        Check(ReplayReader.FromScoreSaber(typeof(OldScoreSaber), out name) && name == "Syn", "ScoreSaber replay, older layout");
        Check(ReplayReader.FromScoreSaber(typeof(NewScoreSaber), out name) && name == "Syn", "ScoreSaber replay, newer layout");
        GameVersions();
        Check(ReplayReader.FromBanner("REPLAY MODE - Watching Syn play Rokina - Icicle Stinger (Expert+)", "Rokina") == "Syn", "banner");
        Check(ReplayReader.FromBanner("REPLAY MODE - Watching I play maps play Rokina - Icicle Stinger (Expert+)", "Rokina") == "I play maps", "banner with 'play' in the name");
        Check(ReplayReader.FromBanner("Something else", "Rokina") == null && ReplayReader.FromBanner(null, "Rokina") == null, "no banner");
    }

    sealed class PpSource : IScoreSource
    {
        public ScoreEntry[] Board; public MapRatings Ratings; public bool ByPp = true;
        public string DisplayName => "Fake"; public int PageSize => 15; public BoardScope Scope => BoardScope.Global;
        public Task<ScorePage> GetPageAsync(MapKey m, int page, CancellationToken t) => Task.FromResult(new ScorePage
        { Total = Board.Length, SortedByPp = ByPp, Ratings = Ratings, Entries = Board.Skip((page - 1) * PageSize).Take(PageSize).ToArray() });
    }

    static void PpBoards()
    {
        var top = new (int score, double acc, float pp, string mods)[] { (2556201, 0.9786393, 709.28107f, ""), (2554340, 0.9779269, 698.30695f, "PM,BE"), (2529464, 0.9684031, 693.14087f, "FS"), (2552686, 0.9772936, 689.3184f, "PM"), (2550748, 0.9765516, 679.4836f, "PM"), (2549720, 0.9761581, 674.5904f, ""), (2545739, 0.9746339, 657.2246f, "PM"), (2544613, 0.9742029, 652.71655f, "PM"), (2543201, 0.9736623, 647.2837f, ""), (2542606, 0.9734345, 645.06476f, ""), (2541733, 0.9731002, 641.9237f, ""), (2541257, 0.972918, 640.2536f, ""), (2539619, 0.9722909, 634.7803f, ""), (2539026, 0.9720639, 632.8683f, ""), (2538914, 0.972021, 632.5068f, "") }
            .Select((x, i) => new ScoreEntry { Score = x.score, Accuracy = x.acc, Pp = x.pp, Modifiers = x.mods, Name = "P" + (i + 1), PlayerId = (i + 1).ToString() }).ToArray();
        for (int who = 1; who <= top.Length; who++)
        {
            var me = top[who - 1]; double now = 0; var play = new LivePlay { Score = me.Score, Accuracy = me.Score / 2611995.0, Modifiers = me.Modifiers };
            var t = new RankTracker(new PpSource { Board = top }, null, 0); t.ShowReplayOf(me.PlayerId, me.Name); Pump(t, play, ref now);
            Check(t.RankOf(t.Locate(play)) == who, $"real board: replay of #{who} ends on {t.RankOf(t.Locate(play))}");
            var o = new List<BoardRow>(); t.BuildRows(play, 7, 3, null, o);
            Check(o.All(r => r.IsLive ? r.Rank == who : r.Entry.Name == "P" + r.Rank), $"real board: rows for #{who}: {string.Join(",", o.Select(r => r.IsLive ? $"[{r.Rank}]" : r.Rank + "=" + r.Entry.Name))}");
        }

        var rng = new Random(5); double Pp(double acc, string mods) => mods.Contains("NF") ? 0 : Math.Round((90 + 420 * Math.Pow(acc, 9) + 2600 * Math.Pow(Math.Max(0, acc - .9), 1.7)) * (mods.Contains("FS") ? 1.15 : 1) * (mods.Contains("NO") ? .75 : 1), 3);
        var ratings = new MapRatings { Stars = 8 }; ratings.SpeedRatings["fsStars"] = 9.2; ratings.ModifierValues["no"] = -.2; ratings.ModifierValues["nf"] = -1; ratings.ModifierValues["pm"] = 0;
        string[] kinds = { "", "", "", "", "", "PM", "FS", "FS,PM", "NO", "NF", "NF,FS" };
        ScoreEntry Make() { double acc = Math.Round(.5 + .49 * Math.Pow(rng.NextDouble(), .5), 6); string m = kinds[rng.Next(kinds.Length)]; return new ScoreEntry { Accuracy = acc, Score = (int)(acc * 1000000), Modifiers = m, Pp = (float)Pp(acc, m), Name = "x" }; }
        foreach (int size in new[] { 1, 14, 15, 16, 400, 6000 })
        {
            var board = Enumerable.Range(0, size).Select(_ => Make()).OrderByDescending(e => Math.Round(e.Pp, 2)).ThenByDescending(e => Math.Round(e.Accuracy, 4)).ToArray(); int off = 0, most = 0;
            for (int n = 0; n < 60; n++)
            {
                var me = Make(); double now = 0; var play = new LivePlay { Accuracy = me.Accuracy, Score = me.Score, Modifiers = me.Modifiers };
                var t = new RankTracker(new PpSource { Board = board, Ratings = ratings }, null, 0); Pump(t, play, ref now); var p = t.Locate(play);
                int want = board.Count(e => Math.Round(e.Pp, 2) > Math.Round(me.Pp, 2) || Math.Round(e.Pp, 2) == Math.Round(me.Pp, 2) && Math.Round(e.Accuracy, 4) >= Math.Round(me.Accuracy, 4)) + 1;
                Check(p.Exact, "pp place is found"); most = Math.Max(most, t.RequestCount); int d = Math.Abs(p.Rank - want); if (d > 0) off++;
                bool usual = me.Modifiers == "" || me.Modifiers == "PM"; Check(size < 100 || d <= (usual ? Math.Max(1, size / 500) : Math.Max(4, size / 100)), $"pp board of {size}: {me.Accuracy} [{me.Modifiers}] on {p.Rank}, should be {want}");
            }
            Check(most <= 25, $"pp board of {size} needed {most} requests");
        }
        Check(new PpCurve(null).Estimate(.95, "FS,NF") == 0 && new PpCurve(null).Estimate(.95, null) > 0, "failed with No Fail is worth nothing");
        Check(LiveScore.Accuracy(CompareMode.PointsSoFar, 50, 100, 1000) == .05 && LiveScore.Accuracy(CompareMode.OnPace, 50, 100, 1000) == .5 && LiveScore.Accuracy(CompareMode.OnPace, 0, 0, 1000) == 0, "accuracy to compare");
    }

    static void Settings()
    {
        string dir = Path.Combine(Path.GetTempPath(), "lp-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            string a = Path.Combine(dir, "a.json"), b = Path.Combine(dir, "b.json");
            Check(!OldSettings.CarryOver(dir, "a.json", "b.json") && !File.Exists(b), "nothing to take over");
            File.WriteAllText(a, "old"); Check(OldSettings.CarryOver(dir, "a.json", "b.json") && File.ReadAllText(b) == "old" && File.Exists(a), "old settings are copied");
            File.WriteAllText(b, "new"); Check(!OldSettings.CarryOver(dir, "a.json", "b.json") && File.ReadAllText(b) == "new", "newer settings are kept");
        }
        finally { Directory.Delete(dir, true); }
    }

    static async Task Live()
    {
        var map = new MapKey { Hash = "2AA1F5192828E075C30DD015B1E132BBA912EB86", Difficulty = 3, Mode = "Standard" };
        const string pid = "76561198999385463";
        foreach (var src in new IScoreSource[] { new ScoreSaberSource(BoardScope.Global, null), new ScoreSaberSource(BoardScope.Country, pid),
            new BeatLeaderSource(BoardScope.Global, null), new BeatLeaderSource(BoardScope.Country, pid), new BeatLeaderSource(BoardScope.Friends, pid) })
        foreach (int score in new[] { 440000, 300000 })
        {
            var t = new RankTracker(src, map, 0.3); var sw = System.Diagnostics.Stopwatch.StartNew(); int idle = 0;
            while (sw.Elapsed.TotalSeconds < 14 && idle < 30) { t.Update(score, 7, 3, sw.Elapsed.TotalSeconds); await Task.Delay(30); idle = t.Busy ? 0 : idle + 1; }
            var p = t.Locate(score); var o = new List<BoardRow>(); t.BuildRows(score, 7, 3, pid, o);
            Console.WriteLine($"{src.DisplayName} {src.Scope} score {score:N0}: {t.Status} rank {(p.Exact ? "" : "~")}{p.Rank:N0} of {t.Total:N0}, {t.RequestCount} requests, positive modifiers {t.AllowsPositiveModifiers}{(t.LastError != null ? " ERROR " + t.LastError.Message : "")}");
            Console.WriteLine("    " + string.Join(" | ", o.Select(r => r.IsLive ? $"#{r.Rank} YOU" : $"#{r.Rank} {r.Entry.Score}")));
            Check(t.Status == BoardStatus.Ready && p.Exact, $"live {src.DisplayName} {src.Scope}");
        }
        var ranked = new MapKey { Hash = "AB545725E837496295BB5C0321F63044D77A958C", Difficulty = 4, Mode = "Standard" };
        var top = (await new BeatLeaderSource(BoardScope.Global, null).GetPageAsync(ranked, 1, CancellationToken.None));
        Check(top.SortedByPp && top.Ratings?.Stars > 0 && top.Ratings.SpeedRatings.ContainsKey("fsStars"), "star ratings arrive");
        Console.WriteLine("ranked map, places where fewer points rank higher: " + string.Join(",", Enumerable.Range(1, 14).Where(i => top.Entries[i - 1].Score < top.Entries[i].Score)));
        foreach (int who in new[] { 1, 3, 4, 5, 12 })
        {
            var me = top.Entries[who - 1]; var play = new LivePlay { Score = me.Score, Accuracy = me.Accuracy, Modifiers = me.Modifiers };
            var t = new RankTracker(new BeatLeaderSource(BoardScope.Global, null), ranked, 0.3); t.ShowReplayOf(me.PlayerId, me.Name); var sw = System.Diagnostics.Stopwatch.StartNew(); int idle = 0;
            while (sw.Elapsed.TotalSeconds < 10 && idle < 20) { t.Update(play, 7, 3, sw.Elapsed.TotalSeconds); await Task.Delay(30); idle = t.Busy ? 0 : idle + 1; }
            Console.WriteLine($"replay of #{who} (score {me.Score:N0}, {me.Pp:F2} pp) shows #{t.RankOf(t.Locate(play))}, {t.RequestCount} requests");
            Check(t.RankOf(t.Locate(play)) == who, $"live replay of #{who}");
        }
        foreach (var src in new IScoreSource[] { new ScoreSaberSource(BoardScope.Global, null), new BeatLeaderSource(BoardScope.Global, null) })
        {
            var t = new RankTracker(src, new MapKey { Hash = new string('0', 40), Difficulty = 4, Mode = "Standard" }, 0.3); double x = 0;
            for (int i = 0; i < 60 && t.Version == 0; i++) { t.Update(1, 7, 3, x += .1); await Task.Delay(100); }
            Console.WriteLine($"{src.DisplayName} unknown map: {t.Status}, total {t.Total}");
            Check(t.Status == BoardStatus.NotFound || (t.Status == BoardStatus.Ready && t.Total == 0), "unknown map handled");
        }
    }

    static async Task<int> Main(string[] a)
    {
        if (!a.Contains("live")) { Edges(); Settings(); Replays(); PpBoards(); Simulated(); } else await Live();
        Console.WriteLine($"{_passed} passed, {_failed} failed"); return _failed == 0 ? 0 : 1;
    }
}
