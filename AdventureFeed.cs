using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace AdventureGuide
{
    // Public data only. Vault requests use a separate client and never reach the wiki.
    internal sealed class AdventureFeed : IDisposable
    {
        private const string Api = "https://api.guildwars2.com/v2/";
        private readonly HttpClient _http;

        internal AdventureFeed()
        {
            _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            {
                Timeout = TimeSpan.FromSeconds(12),
                MaxResponseContentBufferSize = 1024 * 1024
            };
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("NextAdventure/1.3 (+https://github.com/fguth/next-adventure)");
        }

        private async Task<string> Read(string url, CancellationToken token, DateTime? day = null)
        {
            using var response = await _http.GetAsync(url, token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            if (day.HasValue && response.Headers.Date is DateTimeOffset served && served.UtcDateTime.Date != day.Value)
                throw new InvalidOperationException("Rotation belongs to a different UTC day.");
            return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        }

        internal async Task<AdventureRotation> Fetch(DateTime day, string festival, bool schedules, CancellationToken token)
        {
            var timers = schedules ? ReadTimers(token) : null;
            var bosses = schedules ? ReadBosses(token) : null;
            Activity[] daily = null;
            try
            {
                int[] categories;
                try
                {
                    var group = await Read(Api + DailyRotation.GroupPath, token).ConfigureAwait(false);
                    categories = DailyRotation.CategoryIds(group);
                    festival ??= Festivals.FromDailyCategories(categories);
                }
                catch (Exception) when (!token.IsCancellationRequested)
                {
                    categories = DailyRotation.Defaults;
                }
                string categoryData = await Read(Api + "achievements/categories?v=latest&lang=en&ids=" +
                    string.Join(",", categories), token, day).ConfigureAwait(false);
                var names = new Dictionary<int, string>();
                var selected = DailyRotation.Categories(categoryData, festival, names);
                var ids = selected.Values.SelectMany(a => a).Distinct().Take(200).ToArray();
                if (ids.Length > 0)
                {
                    string items = await Read(Api + "achievements?lang=en&ids=" + string.Join(",", ids),
                        token).ConfigureAwait(false);
                    daily = DailyRotation.Read(selected, items, festival, names);
                }
            }
            catch (Exception)
            {
                // A temporary outage must never install yesterday's rotation.
            }
            var roster = bosses == null ? (Array.Empty<Activity>(), 0) : await bosses.ConfigureAwait(false);
            return new AdventureRotation(day, festival, daily,
                timers == null ? null : await timers.ConfigureAwait(false), roster.Item1, roster.Item2);
        }

        private async Task<Dictionary<string, int[]>> ReadTimers(CancellationToken token)
        {
            try { return AdventureTimers.Parse(await Read(AdventureTimers.Url, token).ConfigureAwait(false)); }
            catch (Exception) { return null; }
        }

        private async Task<(Activity[], int)> ReadBosses(CancellationToken token)
        {
            try
            {
                string json = await Read(Api + "worldbosses?ids=all", token).ConfigureAwait(false);
                var bosses = AdventureRotation.DiscoverBosses(json, out var count);
                return (bosses, count);
            }
            catch (Exception) { return (Array.Empty<Activity>(), 0); }
        }

        public void Dispose() => _http.Dispose();
    }
}
