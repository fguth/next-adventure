using System;
using System.Threading;
using System.Threading.Tasks;

namespace AdventureGuide
{
    internal sealed class AdventureLive : IDisposable
    {
        private readonly Func<(bool Available, string Festival)> _context;
        private readonly Func<DateTime, string, bool, CancellationToken, Task<AdventureRotation>> _fetch;
        private readonly Action<string> _log;
        private CancellationTokenSource _cancel;
        private Task<AdventureRotation> _pending;
        private DateTimeOffset _refresh, _timers, _contextCheck;
        private string _festival;
        private bool _tried, _prefetch = true;
        private DateTimeOffset _contextDeadline;
        internal AdventureRotation Snapshot { get; private set; } = AdventureRotation.Empty;

        internal AdventureLive(Func<(bool Available, string Festival)> context,
            Func<DateTime, string, bool, CancellationToken, Task<AdventureRotation>> fetch, Action<string> log)
        {
            _context = context;
            _fetch = fetch;
            _log = log;
        }

        internal string DailyStatus => Snapshot.Dailies.Length > 0
            ? "Daily achievements reset at 00:00 UTC."
            : _pending != null || !_tried ? "Loading daily achievements…" :
                "Daily achievements are unavailable. Retrying shortly.";

        internal string ScheduleStatus => Snapshot.Timers.Count == 0
            ? "Using saved event times." : "Event times from the Guild Wars 2 Wiki.";

        // Only the game thread publishes new snapshots, even during rapid tab changes.
        internal bool Tick(DateTimeOffset now)
        {
            var day = now.UtcDateTime.Date;
            bool changed = false;
            bool seasonChanged = false;
            if (_contextDeadline == default) _contextDeadline = now.AddSeconds(3);
            bool ready = false;
            if (now >= _contextCheck)
            {
                _contextCheck = now.AddSeconds(_prefetch ? .25 : 15);
                var context = _context();
                if (context.Available)
                {
                    ready = true;
                    seasonChanged = _festival != context.Festival;
                    _festival = context.Festival;
                }
            }
            if (Snapshot.Day != day || seasonChanged)
            {
                Cancel();
                Snapshot = new AdventureRotation(day, _festival, null, Snapshot.Timers, Snapshot.NewBosses, Snapshot.BossCount);
                _refresh = now;
                _tried = false;
                changed = true;
            }

            if (_pending?.IsCompleted == true)
            {
                _tried = true;
                AdventureRotation fresh;
                try { fresh = _pending.GetAwaiter().GetResult(); }
                catch (Exception) { fresh = null; }
                _pending = null;
                _cancel.Dispose();
                _cancel = null;
                if (fresh != null && fresh.Day == day)
                {
                    Snapshot = Snapshot.Merge(fresh);
                    if (fresh.BossCount > 0 && fresh.Timers.Count > 0) _timers = now.AddHours(6);
                    _refresh = now.AddMinutes(fresh.Dailies.Length == 0 ? 2 :
                        Snapshot.Timers.Count == 0 || Snapshot.BossCount == 0 ? 10 : 30);
                    _log($"Adventure data • {Snapshot.BossCount} API bosses, {Snapshot.Timers.Count} wiki schedules, " +
                        $"{Snapshot.Dailies.Length} daily cards, festival {Snapshot.Festival ?? "unconfirmed"}.");
                    changed = true;
                }
                else
                {
                    _refresh = now.AddMinutes(2);
                    changed = true;
                }
            }
            // Give Blish a moment to identify the festival on startup. Later
            // refreshes follow the clock, including while the guide is closed.
            if ((!_prefetch || ready || now >= _contextDeadline) && _pending == null && now >= _refresh)
            {
                _prefetch = false;
                _cancel = new CancellationTokenSource(TimeSpan.FromSeconds(45));
                _pending = _fetch(day, _festival, now >= _timers, _cancel.Token);
                if (Snapshot.Dailies.Length == 0) changed = true;
            }
            return changed;
        }

        private void Cancel()
        {
            _cancel?.Cancel();
            _cancel?.Dispose();
            _cancel = null;
            _pending = null;
        }

        public void Dispose() => Cancel();
    }
}
