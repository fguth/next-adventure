using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AdventureGuide
{
    // Vault objective IDs and achievement IDs belong to separate namespaces.
    // A completed daily chest can still leave individual objectives to play.
    internal sealed class WizardVault
    {
        internal readonly DateTime Day;
        internal readonly Activity[] Remaining;
        internal readonly int Total;

        private WizardVault(DateTime day, Activity[] remaining, int total)
        {
            Day = day;
            Remaining = remaining;
            Total = total;
        }

        internal string Status => Total == 0 ? "No daily objectives are available in the Wizard's Vault." :
            Remaining.Length == 0 ? "Wizard's Vault • All daily objectives complete" :
            $"Wizard's Vault • {Total - Remaining.Length}/{Total} daily objectives complete";

        internal static WizardVault Read(string json, DateTime day)
        {
            if (!(JObject.Parse(json)["objectives"] is JArray rows) || rows.Count > 100)
                throw new FormatException("Missing or invalid Vault objectives.");

            int Number(JObject row, string field)
            {
                if (row[field]?.Type != JTokenType.Integer || (int)row[field] < 0)
                    throw new FormatException("Invalid Vault objective number.");
                return (int)row[field];
            }

            var ids = new HashSet<int>();
            var cards = new List<Activity>();
            foreach (var entry in rows)
            {
                if (!(entry is JObject row) || row["claimed"]?.Type != JTokenType.Boolean)
                    throw new FormatException("Invalid Vault objective.");
                int id = Number(row, "id");
                if (id == 0 || !ids.Add(id)) throw new FormatException("Invalid Vault objective ID.");
                if ((bool)row["claimed"]) continue;
                int current = Number(row, "progress_current"), goal = Number(row, "progress_complete");
                if (goal == 0) throw new FormatException("Invalid Vault target.");
                if (current >= goal) continue;
                string title = DailyRotation.Clean(row["title"]);
                string track = DailyRotation.Clean(row["track"]);
                if (title.Length < 2 || track.Length == 0 || track.Length > 16)
                    throw new FormatException("Invalid Vault objective text.");
                cards.Add(VaultGuide.Card(id, title, track, current, goal, Number(row, "acclaim")));
            }
            return new WizardVault(day, cards.ToArray(), ids.Count);
        }

        // Build a view only for Daily. Never mix account data into the cached public feed.
        internal AdventureRotation PrependTo(AdventureRotation live) =>
            Day != live.Day || Remaining.Length == 0 ? live : new AdventureRotation(live.Day, live.Festival,
                Remaining.Concat(live.Dailies).ToArray(),
                live.Timers, live.NewBosses, live.BossCount);
    }

    // Independent of the much larger account/achievements response. A failed refresh can
    // keep this day's results, but a successful response with no remaining cards replaces them.
    internal sealed class VaultSync
    {
        private readonly Func<DateTime, CancellationToken, Task<WizardVault>> _read;
        private CancellationTokenSource _cancel;
        private Task<WizardVault> _pending;
        private DateTime _day;
        private DateTimeOffset _next;
        internal WizardVault Current { get; private set; }
        internal bool Failed { get; private set; }
        internal string Status => Failed
            ? (Current == null ? "Wizard's Vault unavailable" : Current.Status + " (last known progress)") + " • Retrying soon"
            : Current?.Status ?? "Loading Wizard's Vault objectives…";

        internal VaultSync(Func<DateTime, CancellationToken, Task<WizardVault>> read) => _read = read;

        internal bool Tick(bool visible, DateTimeOffset now)
        {
            var day = now.UtcDateTime.Date;
            bool changed = _day != day;
            if (changed)
            {
                Reset();
                _day = day;
            }
            if (_pending?.IsCompleted == true)
            {
                var result = _pending.GetAwaiter().GetResult();
                _pending = null;
                _cancel.Dispose();
                _cancel = null;
                Failed = result == null || result.Day != day;
                if (!Failed) Current = result;
                _next = now.AddMinutes(Failed ? 2 : 1);
                changed = true;
            }
            if (_pending == null && (visible || _next == default) && now >= _next)
            {
                _cancel = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                _pending = ReadAsync(day, _cancel.Token);
            }
            return changed;
        }

        private async Task<WizardVault> ReadAsync(DateTime day, CancellationToken cancel)
        {
            try { return await _read(day, cancel).ConfigureAwait(false); }
            catch (Exception) { return null; } // No response bodies, request headers or credentials in logs.
        }

        internal void Reset()
        {
            _cancel?.Cancel();
            _cancel?.Dispose();
            _cancel = null;
            _pending = null;
            Current = null;
            Failed = false;
            _day = default;
            _next = default;
        }
    }
}
