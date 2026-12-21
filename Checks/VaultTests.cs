using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using static FieldUi.PackageTests;

namespace AdventureGuide
{
    internal static class VaultTests
    {
        private const string Objectives = """
            {"meta_progress_current":4,"meta_progress_complete":4,"meta_reward_claimed":true,"objectives":[
              {"id":1,"title":"Complete 3 Events","track":"PvE","acclaim":10,"progress_current":3,"progress_complete":3,"claimed":false},
              {"id":2,"title":"Catch 5 Fish","track":"PvE","acclaim":10,"progress_current":2,"progress_complete":5,"claimed":true},
              {"id":3,"title":"Defeat 10 Enemies in the Janthir Region","track":"PvE","acclaim":10,"progress_current":6,"progress_complete":10,"claimed":false},
              {"id":4,"title":"Salvage 10 Items","track":"PvE","acclaim":10,"progress_current":11,"progress_complete":10,"claimed":false},
              {"id":5,"title":"Log In","track":"PvE","acclaim":5,"progress_current":1,"progress_complete":1,"claimed":true}
            ]}
            """;

        internal static void Run()
        {
            var now = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero).AddMinutes(-10);
            var day = now.UtcDateTime.Date;
            var vault = WizardVault.Read(Objectives, day);
            var remaining = vault.Remaining.Single();
            var fish = VaultGuide.Card(77, "Catch 5 Fish", "PvE", 2, 5, 10);
            Require(fish.Title == "Catch 5 Fish" && !fish.Hint.Contains(fish.Title) && fish.Hint.Length > 0,
                "short Vault objectives are shown once, with the actual tip beneath the card");
            Require(vault.Total == 5 && remaining.Id == "vault-3" && remaining.Progress == "6/10" &&
                remaining.Detail.Contains("10 Astral Acclaim") && !remaining.Detail.Contains(remaining.Progress) &&
                remaining.Group == "Wizard's Vault" &&
                remaining.Map == "Lowland Shore" && AdventureWaypoints.For(remaining)?.Id == 3758,
                "individual targets, claims and progress are independent of the Vault chest");
            Require(remaining.Cover == AdventureCatalog.ById["ruminant"].Cover &&
                VaultGuide.Card(888, "Defeat 10 Enemies in Cantha", "PvE", 2, 10, 10).Cover ==
                    AdventureCatalog.ById["tengu"].Cover,
                "regional objectives should reuse the corresponding adventure portraits");
            var completed = WizardVault.Read(Objectives.Replace("current\":6", "current\":10"), day);
            Require(completed.Remaining.Length == 0 && completed.Status.Contains("All daily objectives complete"),
                "all complete before reward claim");
            var empty = WizardVault.Read("""{"objectives":[]}""", day);
            Require(empty.Total == 0 && !empty.Status.Contains("complete"), "missing rotation is not completion");
            foreach (string invalid in new[] { "{}", """{"objectives":[{}]}""",
                Objectives.Replace("progress_current", "unavailable"), Objectives.Replace("complete\":10", "complete\":0") })
            {
                bool rejected = false;
                try { WizardVault.Read(invalid, day); }
                catch (FormatException) { rejected = true; }
                Require(rejected, "malformed progress must not erase the last good response");
            }

            var activity = new Activity("daily-3", "Festival", Activity.Daily, 0, 0, "Tyria", null, "Tip",
                group: DailyRotation.FestivalDaily);
            var live = new AdventureRotation(day, "wintersday", [activity]);
            var merged = vault.PrependTo(live);
            var daily = AdventurePlanner.Rank(new AdventureProfile { Completed = [3] }, 0, now, AdventureType.Daily, merged);
            Require(daily.Select(a => a.Id).SequenceEqual(["vault-3", "daily-3"]) &&
                merged.Get("vault-3") == remaining && daily.First().Reason.Contains("Janthir") &&
                live.Dailies.Length == 1 && completed.PrependTo(live) == live, "private results lead without changing public data");
            Require(vault.PrependTo(new AdventureRotation(day)).Dailies.Length == 1 &&
                vault.PrependTo(new AdventureRotation(day.AddDays(1))).Dailies.Length == 0,
                "Vault works without public dailies and expires at UTC reset");

            var art = AdventureCatalog.All.Select(a => a.Cover).Concat(AdventureRotation.ExtraCovers).ToHashSet();
            foreach (var (track, title) in new[] {
                ("PvE", "Identify 10 Pieces of Unidentified Gear"), ("PvP", "Defeat 3 Enemy Players in a Structured PvP Match"),
                ("WvW", "Capture 1 Camp Objective in World vs. World"), ("PvE", "Try an unknown new activity with a very long title for testing") })
            {
                var card = VaultGuide.Card(4321, title, track, 0, 10, 10);
                Require(card.Waypoint == null && card.More.Contains(title) && card.Title.Length <= 36 &&
                    card.Hint.Split('\n').Length <= 3 && art.Contains(card.Cover), "route-free card " + title);
            }
            CheckRefresh(now, vault, completed);
            Console.WriteLine("Passed Wizard's Vault progress, claims, personal rotation, account switch and reset checks.");
        }

        // The public definitions do not specify rotation. Exercise all text with synthetic progress.
        internal static async Task CheckPublicDefinitions()
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            var rows = JArray.Parse(await http.GetStringAsync(
                "https://api.guildwars2.com/v2/wizardsvault/objectives?ids=all&lang=en"));
            var art = AdventureCatalog.All.Select(a => a.Cover).Concat(AdventureRotation.ExtraCovers).ToHashSet();
            Require(rows.Count > 0, "no public Vault definitions");
            foreach (var row in rows)
            {
                int id = (int)row["id"];
                string track = DailyRotation.Clean(row["track"]);
                var card = VaultGuide.Card(id, DailyRotation.Clean(row["title"]), track, 0, 1, (int)row["acclaim"]);
                Require(art.Contains(card.Cover) && card.Title.Length is > 0 and <= 36 &&
                    card.Hint.Split('\n').Length <= 3 && card.Hint.Split('\n').All(line => line.Length <= 72) &&
                    (card.Waypoint == null || track == "PvE" && AdventureWaypoints.For(card) != null),
                    "invalid Vault illustration, caption or waypoint for objective " + id);
            }
            Console.WriteLine($"Checked {rows.Count} public Wizard's Vault definitions with synthetic progress.");
        }

        private static void CheckRefresh(DateTimeOffset now, WizardVault partial, WizardVault completed)
        {
            int reads = 0;
            var sync = new VaultSync((day, token) => ++reads switch
            {
                1 => Task.FromResult(partial),
                2 => Task.FromException<WizardVault>(new TimeoutException()),
                _ => Task.FromResult(completed)
            });
            sync.Tick(false, now);
            sync.Tick(false, now);
            sync.Tick(true, now.AddSeconds(59));
            sync.Tick(false, now.AddMinutes(1));
            Require(reads == 1 && sync.Current == partial, "only warm once and do not poll a closed window");
            sync.Tick(true, now.AddMinutes(2));
            sync.Tick(true, now.AddMinutes(2));
            Require(sync.Failed && sync.Current == partial, "temporary outage keeps same-day progress");
            sync.Tick(true, now.AddMinutes(4));
            sync.Tick(true, now.AddMinutes(4));
            Require(!sync.Failed && sync.Current == completed && sync.Current.Remaining.Length == 0,
                "authoritative completion clears the last card");
            sync.Tick(true, now.AddMinutes(10).ToOffset(TimeSpan.FromHours(-5)));
            sync.Tick(true, now.AddMinutes(10));
            Require(sync.Current == null, "reject previous UTC day");

            var first = new TaskCompletionSource<WizardVault>();
            CancellationToken oldRequest = default;
            var delayed = new VaultSync((day, token) =>
            {
                if (oldRequest.CanBeCanceled) return Task.FromResult(completed);
                oldRequest = token;
                return first.Task;
            });
            delayed.Tick(true, now);
            delayed.Reset();
            Require(oldRequest.IsCancellationRequested && delayed.Current == null, "cancel on permission change");
            delayed.Tick(true, now);
            first.SetResult(partial);
            delayed.Tick(true, now);
            Require(delayed.Current == completed, "late response from another account ignored");
            delayed.Reset();
            Require(delayed.Current == null, "revocation removes loaded objectives");
        }
    }
}
