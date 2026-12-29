using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AdventureGuide
{
    [Flags]
    internal enum Access { None = 0, Account = 1, Unlocks = 2, Progression = 4 }

    // One account read at a time. AdventureAccount resets this state on every
    // subtoken or permission change, including a silent revocation.
    internal sealed class ProfileSync
    {
        private readonly Func<Access, CancellationToken, Task<AdventureProfile>> _read;
        private CancellationTokenSource _cancel;
        private Task<AdventureProfile> _pending;
        private DateTimeOffset _next;
        internal AdventureProfile Current { get; private set; } = new AdventureProfile();

        internal ProfileSync(Func<Access, CancellationToken, Task<AdventureProfile>> read) => _read = read;

        internal bool Tick(Access access, DateTimeOffset now)
        {
            if (_pending == null)
            {
                if (now >= _next && access != Access.None)
                {
                    _cancel = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                    _pending = _read(access, _cancel.Token);
                }
                return false;
            }
            if (!_pending.IsCompleted) return false;
            AdventureProfile fresh;
            try { fresh = _pending.GetAwaiter().GetResult(); }
            catch (Exception) { fresh = null; }
            _pending = null;
            _cancel.Dispose();
            _cancel = null;

            // Ignore an unidentifiable partial response. Keep the last good
            // profile for this authorization until a retry can verify it.
            _next = now.AddMinutes(1);
            if (fresh == null || fresh.AccountId == Guid.Empty) return true;
            if (fresh.Access != null && (!access.HasFlag(Access.Unlocks) || fresh.Mounts != null) &&
                (!access.HasFlag(Access.Progression) || fresh.Completed != null))
                _next = now.AddMinutes(3);
            if (fresh.AccountId == Current.AccountId)
            {
                fresh.Access ??= Current.Access;
                fresh.Mounts ??= Current.Mounts;
                fresh.Completed ??= Current.Completed;
                fresh.Progress ??= Current.Progress;
            }
            Current = fresh;
            return true;
        }

        internal void Reset()
        {
            _cancel?.Cancel();
            _cancel?.Dispose();
            _cancel = null;
            _pending = null;
            _next = default;
            Current = new AdventureProfile();
        }
    }

    // Prepare the two time-sensitive rows independently of window visibility.
    // These lists are immutable between changes to their ranking inputs.
    internal sealed class AdventurePages
    {
        private AdventureProfile _profile;
        private AdventureRotation _live;
        private WizardVault _vault;
        private int _map;
        private long _minute;
        internal AdventureRotation Daily { get; private set; }
        internal IReadOnlyList<Recommendation> Opening { get; private set; }
        internal IReadOnlyList<Recommendation> Objectives { get; private set; }
        internal string[] Covers { get; private set; } = Array.Empty<string>();

        internal bool Prepare(AdventureProfile profile, int map, DateTimeOffset now,
            AdventureRotation live, WizardVault vault)
        {
            long minute = now.ToUnixTimeSeconds() / 60;
            bool rerank = _profile != profile || _map != map || _minute != minute || _live != live;
            if (!rerank && _vault == vault) return false;
            if (rerank) Opening = AdventurePlanner.Rank(profile, map, now, AdventureType.All, live);
            Daily = vault?.PrependTo(live) ?? live;
            Objectives = AdventurePlanner.Rank(profile, map, now, AdventureType.Daily, Daily);
            Covers = Opening.Take(AdventureCarousel.Capacity).Select(t => live.Get(t.Id).Cover)
                .Concat(Objectives.Take(AdventureCarousel.Capacity).Select(t => Daily.Get(t.Id).Cover))
                .Distinct().ToArray();
            _profile = profile;
            _map = map;
            _minute = minute;
            _live = live;
            _vault = vault;
            return true;
        }
    }
}
