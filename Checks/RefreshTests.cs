using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static FieldUi.PackageTests;

namespace AdventureGuide
{
    internal static class RefreshTests
    {
        internal static void Run()
        {
            var now = new DateTimeOffset(2026, 12, 31, 8, 0, 0, TimeSpan.Zero);
            Profile(now);
            Public(now);
            Opening(now);
            Console.WriteLine("Passed background profile, Vault, public refresh and opening cover checks.");
        }

        private static void Profile(DateTimeOffset now)
        {
            var first = new AdventureProfile
            {
                AccountId = Guid.NewGuid(), Access = ["GuildWars2"], Mounts = ["skyscale"],
                Completed = [1], Progress = new() { [1] = 2 }
            };
            var other = new AdventureProfile { AccountId = Guid.NewGuid(), Access = ["GuildWars2"] };
            var delayed = new TaskCompletionSource<AdventureProfile>();
            CancellationToken pending = default;
            int reads = 0;
            var profile = new ProfileSync((access, token) =>
            {
                switch (++reads)
                {
                    case 1: return Task.FromResult(first);
                    case 2: return Task.FromException<AdventureProfile>(new TimeoutException());
                    case 3: return Task.FromResult(new AdventureProfile { AccountId = first.AccountId });
                    case 4:
                        pending = token;
                        return delayed.Task;
                    default: return Task.FromResult(other);
                }
            });
            var scopes = Access.Account | Access.Unlocks | Access.Progression;
            profile.Tick(Access.None, now);
            Require(reads == 0, "no profile request without consent");
            profile.Tick(scopes, now);
            profile.Tick(scopes, now);
            profile.Tick(scopes, now.AddSeconds(179));
            Require(reads == 1 && profile.Current == first, "background profile stays ready for three minutes");
            profile.Tick(scopes, now.AddMinutes(3));
            profile.Tick(scopes, now.AddMinutes(3));
            profile.Tick(scopes, now.AddSeconds(239));
            Require(reads == 2 && profile.Current == first, "retain a verified profile on timeout");
            profile.Tick(scopes, now.AddMinutes(4));
            profile.Tick(scopes, now.AddMinutes(4));
            Require(reads == 3 && profile.Current.Done(1) && profile.Current.Count(1) == 2 &&
                profile.Current.Mounts.Contains("skyscale"), "retain missing sections on the same account");
            profile.Tick(scopes, now.AddMinutes(5));
            profile.Tick(scopes, now.AddMinutes(6));
            Require(reads == 4 && profile.Current.Done(1), "only one in-flight profile read");
            profile.Reset();
            Require(pending.IsCancellationRequested && profile.Current.AccountId == Guid.Empty, "revoke access immediately");
            profile.Tick(Access.Account, now.AddMinutes(6));
            delayed.SetResult(first);
            profile.Tick(Access.Account, now.AddMinutes(6));
            Require(profile.Current == other && profile.Current.Mounts == null && !profile.Current.Done(1),
                "late responses from a previous authorization are ignored");
        }

        private static void Public(DateTimeOffset now)
        {
            int reads = 0, schedules = 0;
            bool available = false;
            string festival = null;
            var day = now.UtcDateTime.Date;
            var daily = new Activity("daily-42", "Test objective", Activity.Daily, 0, 0, "Tyria", null, "Tip");
            var delayed = new TaskCompletionSource<AdventureRotation>();
            CancellationToken previous = default;
            using var live = new AdventureLive(() => (available, festival), (date, active, full, token) =>
            {
                if (full) schedules++;
                switch (++reads)
                {
                    case 2: return Task.FromResult(new AdventureRotation(date, active));
                    case 5:
                        previous = token;
                        return delayed.Task;
                    default:
                        return Task.FromResult(new AdventureRotation(date, active, [daily],
                            full ? new Dictionary<string, int[]> { ["test"] = [0] } : null, bossCount: full ? 15 : 0));
                }
            }, _ => { });
            live.Tick(now.AddSeconds(-3));
            live.Tick(now.AddSeconds(-1));
            Require(reads == 0, "allow the Blish festival context a short startup window");
            live.Tick(now);
            live.Tick(now);
            live.Tick(now.AddMinutes(30).AddSeconds(-1));
            Require(reads == 1 && schedules == 1 && live.Snapshot.Dailies.Single() == daily,
                "load public data even if the festival context never arrives");
            live.Tick(now.AddMinutes(30));
            live.Tick(now.AddMinutes(30));
            live.Tick(now.AddMinutes(31));
            Require(reads == 2 && schedules == 1 && live.Snapshot.Dailies.Single() == daily,
                "failed half-hour refresh preserves today's public cards");
            live.Tick(now.AddMinutes(32));
            live.Tick(now.AddMinutes(32));
            Require(reads == 3 && schedules == 1, "retry only daily cards after two minutes");
            live.Tick(now.AddHours(6));
            live.Tick(now.AddHours(6));
            Require(reads == 4 && schedules == 2, "refresh schedules after six hours");
            available = true;
            festival = "wintersday";
            live.Tick(now.AddHours(6).AddSeconds(20));
            live.Tick(now.AddHours(6).AddSeconds(21));
            Require(reads == 5 && live.Snapshot.Dailies.Length == 0, "season change expires old daily cards");
            var tomorrow = new DateTimeOffset(day.AddDays(1)).ToOffset(TimeSpan.FromHours(-5));
            live.Tick(tomorrow);
            Require(previous.IsCancellationRequested && reads == 6 && live.Snapshot.Day == day.AddDays(1),
                "reset cancels the old public request and immediately starts today's");
            delayed.SetResult(new AdventureRotation(day));
            live.Tick(tomorrow);
            Require(live.Snapshot.Day == day.AddDays(1) && live.Snapshot.Festival == festival &&
                live.Snapshot.Dailies.Single() == daily, "ignore a late pre-reset response");
        }

        private static void Opening(DateTimeOffset now)
        {
            var profile = new AdventureProfile();
            var live = new AdventureRotation(now.UtcDateTime.Date);
            var pages = new AdventurePages();
            var vault = WizardVault.Read("""
                {"objectives":[{"id":3,"title":"Catch 5 Fish","track":"PvE","acclaim":10,
                    "progress_current":2,"progress_complete":5,"claimed":false}]}
                """, live.Day);
            Require(pages.Prepare(profile, 50, now, live, vault), "opening rows available before showing the window");
            var opening = pages.Opening;
            var covers = opening.Take(AdventureCarousel.Capacity).Select(t => live.Get(t.Id).Cover)
                .Append(vault.Remaining.Single().Cover).Distinct();
            Require(pages.Covers.SequenceEqual(covers) && pages.Objectives.Single().Id == "vault-3",
                "warm only first-visible covers in opening order");
            Require(!pages.Prepare(profile, 50, now.AddSeconds(59), live, vault) && opening == pages.Opening,
                "an ordinary reopen reuses the prepared row");
            Require(pages.Prepare(profile, 50, now, live, null) && pages.Opening == opening &&
                pages.Objectives.Count == 0, "clearing Vault data leaves the opening row intact");
            Require(pages.Prepare(profile, 50, now.AddMinutes(1), live, null) &&
                pages.Prepare(profile, 51, now.AddMinutes(1), live, null) &&
                pages.Prepare(new AdventureProfile(), 51, now.AddMinutes(1), live, null),
                "time, map and account changes invalidate prepared cards");
        }
    }
}
