using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Contexts;

namespace AdventureGuide
{
    internal sealed class AdventureLive : IDisposable
    {
        private static readonly Logger Log = Logger.GetLogger<AdventureLive>();
        private readonly AdventureFeed _feed = new AdventureFeed();
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private Task<AdventureRotation> _pending;
        private DateTimeOffset _refresh, _timers, _contextCheck;
        private string _festival, _requestedFestival;
        private bool _tried, _prefetch = true;
        private DateTimeOffset _contextDeadline;
        internal AdventureRotation Snapshot { get; private set; } = AdventureRotation.Empty;

        internal string DailyStatus => Snapshot.Dailies.Length > 0
            ? "Today's public achievements • Resets at 00:00 UTC"
            : _pending != null || !_tried ? "Checking today's adventures…" :
                "Daily achievements are unavailable. The guide will retry shortly.";

        internal string ScheduleStatus => Snapshot.Timers.Count == 0
            ? "Built-in schedules" : "GW2 Wiki schedules with local fallback";

        // Only the game thread publishes new snapshots, even during rapid tab changes.
        internal bool Tick(bool visible, DateTimeOffset now)
        {
            var day = now.UtcDateTime.Date;
            bool changed = false;
            bool seasonChanged = false;
            if (_contextDeadline == default) _contextDeadline = now.AddSeconds(3);
            bool ready = false;
            if ((_prefetch || visible) && now >= _contextCheck)
            {
                _contextCheck = now.AddSeconds(_prefetch ? .25 : 15);
                var context = GameService.Contexts.GetContext<FestivalContext>();
                if (context != null && context.TryGetActiveFestivals(out var result) == ContextAvailability.Available)
                {
                    ready = true;
                    var previous = _festival;
                    _festival = Festivals.FromNames(result.Value.Select(f => f.Name));
                    seasonChanged = previous != _festival;
                }
            }
            if (Snapshot.Day != day || seasonChanged)
            {
                Snapshot = new AdventureRotation(day, _festival, null, Snapshot.Timers, Snapshot.NewBosses, Snapshot.BossCount);
                _refresh = now;
                _tried = false;
                changed = true;
            }

            if (_pending?.IsCompleted == true)
            {
                _tried = true;
                var fresh = _pending.Status == TaskStatus.RanToCompletion ? _pending.Result : null;
                _pending = null;
                if (fresh != null && fresh.Day == day && _festival == _requestedFestival)
                {
                    Snapshot = Snapshot.Merge(fresh);
                    if (fresh.BossCount > 0 && fresh.Timers.Count > 0) _timers = now.AddHours(6);
                    _refresh = now.AddMinutes(fresh.Dailies.Length == 0 ? 2 :
                        Snapshot.Timers.Count == 0 || Snapshot.BossCount == 0 ? 10 : 30);
                    Log.Info($"Adventure data • {Snapshot.BossCount} API bosses, {Snapshot.Timers.Count} wiki schedules, " +
                        $"{Snapshot.Dailies.Length} daily cards, festival {Snapshot.Festival ?? "unconfirmed"}.");
                    changed = true;
                }
                else _refresh = fresh == null ? now.AddMinutes(2) : now;
            }
            // Warm the public catalog once on load. Further requests require an open window.
            if ((visible || (_prefetch && (ready || now >= _contextDeadline))) && _pending == null && now >= _refresh)
            {
                _prefetch = false;
                _requestedFestival = _festival;
                bool schedules = now >= _timers;
                var token = _stop.Token;
                var festival = _requestedFestival;
                _pending = Task.Run(() => _feed.Fetch(day, festival, schedules, token), token);
                if (Snapshot.Dailies.Length == 0) changed = true;
            }
            return changed;
        }

        public void Dispose()
        {
            _stop.Cancel();
            _feed.Dispose();
            _stop.Dispose();
        }
    }
}
