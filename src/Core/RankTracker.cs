using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LivePosition.Core
{
    public sealed class RankTracker : IDisposable
    {
        private const int ComparableReach = 4;

        private struct Reply { public int Page; public ScorePage Data; public Exception Error; }

        private readonly IScoreSource _source;
        private readonly MapKey _map;
        private readonly double _interval;
        private readonly CancellationTokenSource _cancel = new CancellationTokenSource();
        private readonly ConcurrentQueue<Reply> _replies = new ConcurrentQueue<Reply>();
        private readonly System.Collections.Generic.SortedList<int, ScoreEntry[]> _pages = new System.Collections.Generic.SortedList<int, ScoreEntry[]>();
        private readonly List<int> _above = new List<int>();
        private readonly List<int> _below = new List<int>();
        private PpCurve _pp;
        private bool _busy;
        private bool _bisect;
        private string _replayId, _replayName;
        private int _replaced = -1;
        private int _failures;
        private double _nextRequest;

        public RankTracker(IScoreSource source, MapKey map, double secondsBetweenRequests = 0.7)
        {
            _source = source;
            _map = map;
            _interval = secondsBetweenRequests;
        }

        public IScoreSource Source => _source;
        public BoardStatus Status { get; private set; } = BoardStatus.Loading;
        public int Total { get; private set; }
        public bool AllowsPositiveModifiers { get; private set; }
        public int Version { get; private set; }
        public int RequestCount { get; private set; }
        public bool Busy => _busy;
        public Exception LastError { get; private set; }

        public void Update(LivePlay play, int rows, int pinned, double now)
        {
            while (_replies.TryDequeue(out var reply)) Apply(reply, now);
            if (_busy || Status == BoardStatus.NotFound || now < _nextRequest) return;

            int page = NextPage(play, rows, pinned);
            if (page > 0) Request(page, now);
        }

        private double KeyOf(ScoreEntry entry) => _pp == null ? entry.Score : PpKey(entry.Pp, entry.Accuracy);
        private double KeyOf(LivePlay play) => _pp == null ? play.Score : PpKey(_pp.Estimate(play.Accuracy, play.Modifiers), play.Accuracy);
        private static double PpKey(double pp, double accuracy) => Math.Round(pp, 2) + Math.Round(accuracy, 4) * 0.009;

        public Placement Locate(LivePlay play)
        {
            double key = KeyOf(play);
            int low = 0, high = Total;
            double lowKey = -1, highKey = 0;
            for (int p = 0; p < _pages.Count; p++)
            {
                var entries = _pages.Values[p];
                if (entries.Length == 0) continue;
                int start = (_pages.Keys[p] - 1) * _source.PageSize;

                if (KeyOf(entries[entries.Length - 1]) >= key)
                {
                    low = start + entries.Length;
                    lowKey = KeyOf(entries[entries.Length - 1]);
                    continue;
                }
                if (KeyOf(entries[0]) < key)
                {
                    high = start;
                    highKey = KeyOf(entries[0]);
                    break;
                }
                int i = 0;
                while (KeyOf(entries[i]) >= key) i++;
                low = high = start + i;
                break;
            }
            if (high < low) high = low;

            int estimate = low;
            if (high > low)
            {
                double top = lowKey >= 0 ? lowKey : Math.Max(key * 2, 1);
                double span = top - highKey;
                double part = span > 0 ? (top - key) / span : 0.5;
                estimate = low + (int)Math.Round((high - low) * Math.Max(0, Math.Min(1, part)));
            }
            return new Placement { Low = low, High = high, Estimate = estimate };
        }

        public void ShowReplayOf(string id, string name)
        {
            _replayId = id;
            _replayName = name;
            _replaced = -1;
            for (int p = 0; p < _pages.Count; p++) FindReplaced(_pages.Keys[p], _pages.Values[p]);
            Version++;
        }

        private void FindReplaced(int page, ScoreEntry[] entries)
        {
            if (string.IsNullOrEmpty(_replayId) && string.IsNullOrEmpty(_replayName)) return;
            for (int i = 0; i < entries.Length; i++)
                if (string.IsNullOrEmpty(_replayId) ? entries[i].Name == _replayName : entries[i].PlayerId == _replayId)
                    _replaced = (page - 1) * _source.PageSize + i;
        }

        public int RankOf(Placement place) => place.Rank - (_replaced >= 0 && _replaced < place.Estimate ? 1 : 0);

        public void BuildRows(LivePlay? play, int rows, int pinned, string myId, List<BoardRow> output)
        {
            output.Clear();
            int others = rows - 1;
            var place = play != null ? Locate(play.Value) : new Placement { Low = Total, High = Total, Estimate = Total };

            int pins = 0, next = 0;
            int wanted = play != null ? Math.Min(pinned, others) : others;
            for (; pins < wanted && next < place.Low && TryGet(next, out var e); next++)
            {
                if (next == _replaced) continue;
                output.Add(Row(next, e, 0, myId));
                pins++;
            }
            if (play == null)
            {
                output.Add(new BoardRow { IsLive = true });
                return;
            }

            _above.Clear();
            _below.Clear();
            CollectAbove(place.Low, next, others, _above);
            CollectBelow(place.High, others, _below);

            int free = others - pins;
            int below = Math.Min(_below.Count, free / 2);
            int above = Math.Min(_above.Count, free - below);
            below = Math.Min(_below.Count, free - above);

            for (int i = above - 1; i >= 0; i--) { TryGet(_above[i], out var e); output.Add(Row(_above[i], e, 0, myId)); }
            output.Add(new BoardRow { IsLive = true, Rank = RankOf(place) });
            for (int i = 0; i < below; i++) { TryGet(_below[i], out var e); output.Add(Row(_below[i], e, 1, myId)); }
        }

        private BoardRow Row(int index, ScoreEntry entry, int shift, string myId) => new BoardRow
        {
            Rank = index + 1 + shift - (_replaced >= 0 && _replaced < index ? 1 : 0),
            Entry = entry,
            IsMyBest = !string.IsNullOrEmpty(myId) && entry.PlayerId == myId
        };

        private bool TryGet(int index, out ScoreEntry entry)
        {
            entry = null;
            if (index < 0 || !_pages.TryGetValue(index / _source.PageSize + 1, out var entries)) return false;
            int i = index % _source.PageSize;
            if (i >= entries.Length) return false;
            entry = entries[i];
            return true;
        }

        private void CollectAbove(int end, int stop, int max, List<int> output)
        {
            for (int p = _pages.Count - 1; p >= 0; p--)
            {
                int start = (_pages.Keys[p] - 1) * _source.PageSize;
                for (int i = Math.Min(end, start + _pages.Values[p].Length) - 1; i >= start; i--)
                {
                    if (i < stop || output.Count >= max) return;
                    if (i != _replaced) output.Add(i);
                }
            }
        }

        private void CollectBelow(int begin, int max, List<int> output)
        {
            for (int p = 0; p < _pages.Count; p++)
            {
                int start = (_pages.Keys[p] - 1) * _source.PageSize;
                for (int i = Math.Max(begin, start); i < start + _pages.Values[p].Length; i++)
                {
                    if (output.Count >= max) return;
                    if (i != _replaced) output.Add(i);
                }
            }
        }

        private int NextPage(LivePlay play, int rows, int pinned)
        {
            if (!_pages.ContainsKey(1)) return 1;
            if (Total == 0) return 0;

            var place = Locate(play);
            if (!place.Exact)
            {
                int gap = place.High - place.Low;
                int target = _bisect || gap <= _source.PageSize ? place.Low + (gap - 1) / 2 : Math.Min(place.Estimate, place.High - 1);
                _bisect = !_bisect;
                int page = FirstMissing(target, place.High - 1);
                if (page == 0) page = FirstMissing(place.Low, place.High - 1);
                if (page > 0) return page;
            }

            int reach = Math.Max(1, (rows - 1 - pinned + 1) / 2);
            int up = FirstMissing(Math.Max(0, place.Low - reach), place.Low - 1);
            if (up == 0) up = FirstMissing(place.High, Math.Min(Total, place.High + reach) - 1);
            return up > 0 || _pp == null ? up : ComparablePage(place.Low, _pp.Group(play.Modifiers));
        }

        private int ComparablePage(int place, string group)
        {
            int home = place / _source.PageSize + 1;
            for (int step = -1; step <= 1; step += 2)
            {
                for (int i = step < 0 ? place - 1 : place; i >= 0 && i < Total; i += step)
                {
                    int page = i / _source.PageSize + 1;
                    if (Math.Abs(page - home) > ComparableReach) break;
                    if (!_pages.ContainsKey(page)) return page;
                    if (!TryGet(i, out var entry) || (entry.Pp <= 0 && step > 0)) break;
                    if (entry.Pp > 0 && _pp.Group(entry.Modifiers) == group) break;
                }
            }
            return 0;
        }

        private int FirstMissing(int from, int to)
        {
            for (int page = from / _source.PageSize + 1; from <= to && page <= to / _source.PageSize + 1; page++)
                if (!_pages.ContainsKey(page)) return page;
            return 0;
        }

        private void Request(int page, double now)
        {
            _busy = true;
            RequestCount++;
            _nextRequest = now + _interval;
            var token = _cancel.Token;
            Task.Run(async () =>
            {
                var reply = new Reply { Page = page };
                try { reply.Data = await _source.GetPageAsync(_map, page, token).ConfigureAwait(false); }
                catch (Exception e) { reply.Error = e; }
                _replies.Enqueue(reply);
            });
        }

        private void Apply(Reply reply, double now)
        {
            _busy = false;
            Version++;
            if (reply.Error != null)
            {
                LastError = reply.Error;
                if (reply.Error is BoardNotFoundException)
                {
                    Status = BoardStatus.NotFound;
                    return;
                }
                _failures++;
                double wait = Math.Min(30, Math.Pow(2, _failures));
                if (reply.Error is RateLimitedException limited) wait = Math.Max(wait, Math.Min(60, limited.RetryAfterSeconds));
                _nextRequest = now + wait;
                if (_pages.Count == 0) Status = BoardStatus.Offline;
                return;
            }

            _failures = 0;
            var entries = reply.Data.Entries;
            _pages[reply.Page] = entries;
            FindReplaced(reply.Page, entries);
            if (reply.Page == 1)
            {
                Total = Math.Max(reply.Data.Total, entries.Length);
                AllowsPositiveModifiers = reply.Data.AllowsPositiveModifiers ?? false;
                if (reply.Data.SortedByPp) _pp = new PpCurve(reply.Data.Ratings);
            }
            _pp?.Learn(entries);
            if (entries.Length < _source.PageSize)
                Total = Math.Min(Total, (reply.Page - 1) * _source.PageSize + entries.Length);
            Status = BoardStatus.Ready;
        }

        public void Dispose() => _cancel.Cancel();
    }
}
