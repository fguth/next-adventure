using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Modules.Managers;
using Gw2Sharp.WebApi.V2.Models;

namespace AdventureGuide
{
    internal sealed class AdventureAccount : IDisposable
    {
        [Flags]
        private enum Access { None = 0, Account = 1, Unlocks = 2, Progression = 4 }

        private const string Local = "Connect your account in Blish HUD to see your progress.";
        private const string VaultPath = "/v2/account/wizardsvault/daily";
        private static readonly Logger Log = Logger.GetLogger<AdventureAccount>();
        private readonly VaultSync _vault;
        private readonly HttpClient _vaultClient = new HttpClient(
            new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        {
            MaxResponseContentBufferSize = 128 * 1024,
            Timeout = TimeSpan.FromSeconds(12)
        };
        private readonly Gw2ApiManager _api;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private TimeSpan _nextRead;
        private Access _access;
        private int _tokenChanged;
        private bool _disposed;
        private CancellationTokenSource _cancel;
        private Task<AdventureProfile> _pending;
        private AdventureProfile _current = new AdventureProfile();

        public AdventureProfile Profile => Volatile.Read(ref _tokenChanged) == 0 ? _current : new AdventureProfile();
        internal WizardVault Vault => Volatile.Read(ref _tokenChanged) == 0 ? _vault.Current : null;
        internal string VaultStatus => (_access & Access.Progression) != 0 && Volatile.Read(ref _tokenChanged) == 0
            ? _vault.Status : "Enable Account and Progression in Blish HUD to see your Wizard's Vault objectives.";
        public string Status { get; private set; } = Local;
        public int Revision { get; private set; }

        public AdventureAccount(Gw2ApiManager api)
        {
            _api = api;
            _vault = new VaultSync(ReadVaultAsync);
            _api.SubtokenUpdated += TokenChanged;
        }

        // Subtokens can change on a worker thread. Only Tick publishes snapshots.
        private void TokenChanged(object sender, EventArgs e) => Interlocked.Exchange(ref _tokenChanged, 1);

        private Access Permissions()
        {
            if (!_api.HasSubtoken || !_api.HasPermission(TokenPermission.Account)) return Access.None;
            var access = Access.Account;
            if (_api.HasPermission(TokenPermission.Unlocks)) access |= Access.Unlocks;
            if (_api.HasPermission(TokenPermission.Progression)) access |= Access.Progression;
            return access;
        }

        public void Tick(bool visible, DateTimeOffset now)
        {
            if (_disposed) return;
            var access = Permissions();
            // Revocation can clear a subtoken without firing SubtokenUpdated.
            if (Interlocked.Exchange(ref _tokenChanged, 0) != 0 || access != _access)
            {
                Reset();
                _access = access;
                Status = access == Access.None ? Local : "Loading account progress…";
            }
            if (access == Access.None) return;
            if ((access & Access.Progression) != 0)
            {
                bool ready = _vault.Current != null && !_vault.Failed;
                bool failed = _vault.Failed;
                if (_vault.Tick(visible, now))
                {
                    if (!ready && !_vault.Failed && _vault.Current != null)
                        Log.Info("Wizard's Vault daily progress loaded and completion filter applied.");
                    if (!failed && _vault.Failed)
                        Log.Info("Wizard's Vault daily progress unavailable. Will retry while the guide is open.");
                    Revision++;
                }
            }

            if (_pending != null)
            {
                if (!_pending.IsCompleted || Volatile.Read(ref _tokenChanged) != 0) return;
                var snapshot = _pending.GetAwaiter().GetResult();
                _pending = null;
                _cancel.Dispose();
                _cancel = null;
                var missing = snapshot.Access == null ||
                              (access.HasFlag(Access.Unlocks) && snapshot.Mounts == null) ||
                              (access.HasFlag(Access.Progression) && snapshot.Completed == null);
                // Keep confirmed entries through a transient read failure. Reset() drops
                // all in-memory data on token or permission changes.
                if (snapshot.AccountId != Guid.Empty && snapshot.AccountId == _current.AccountId)
                {
                    snapshot.Mounts ??= _current.Mounts;
                    snapshot.Completed ??= _current.Completed;
                    snapshot.Progress ??= _current.Progress;
                }
                _current = snapshot;
                Status = Describe(_current);
                Revision++;
                _nextRead = _clock.Elapsed + TimeSpan.FromMinutes(missing ? 1 : 3);
            }
            if (!visible || _clock.Elapsed < _nextRead) return;
            _cancel = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            _pending = ReadAsync(access, _cancel.Token);
        }

        // Blish's Gw2Sharp version predates Wizard's Vault. Delegate only this endpoint
        // through the module's managed client. The account key stays with Blish.
        private async Task<WizardVault> ReadVaultAsync(DateTime day, CancellationToken cancel)
        {
            if ((Permissions() & Access.Progression) == 0 || Volatile.Read(ref _tokenChanged) != 0) return null;
            var access = await _api.Gw2ApiClient.V2.CreateSubtoken
                .WithPermissions(new[] { TokenPermission.Account, TokenPermission.Progression })
                .WithUrls(new[] { VaultPath })
                .Expires(DateTimeOffset.UtcNow.AddMinutes(2))
                .GetAsync(cancel).ConfigureAwait(false);
            cancel.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(access?.Subtoken) || Volatile.Read(ref _tokenChanged) != 0) return null;

            using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.guildwars2.com" + VaultPath + "?lang=en");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access.Subtoken);
            request.Headers.UserAgent.ParseAdd("NextAdventure/1.3 (+https://github.com/fguth/next-adventure)");
            using var response = await _vaultClient.SendAsync(request, cancel).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                Log.Debug($"Wizard's Vault daily request returned HTTP {(int)response.StatusCode}.");
                return null;
            }
            if (response.Headers.Date is DateTimeOffset served && served.UtcDateTime.Date != day) return null;
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            cancel.ThrowIfCancellationRequested();
            return WizardVault.Read(body, day);
        }

        private static string Describe(AdventureProfile profile)
        {
            var parts = new List<string>();
            if (profile.Access != null) parts.Add("expansions");
            if (profile.Mounts != null) parts.Add("mounts");
            if (profile.Completed != null) parts.Add("achievements");
            return parts.Count == 0 ? "Account progress is unavailable. Retrying shortly."
                : "Account filters • " + string.Join(", ", parts);
        }

        private async Task<AdventureProfile> ReadAsync(Access access, CancellationToken cancel)
        {
            var snapshot = new AdventureProfile();
            var reads = new List<Task>();
            // RawValue preserves expansions released after Gw2Sharp's GameAccess enum.
            reads.Add(ReadSection(() => _api.Gw2ApiClient.V2.Account.GetAsync(cancel), account =>
            {
                snapshot.AccountId = account.Id;
                snapshot.Access = Names(account.Access.List.Select(flag => flag.RawValue));
            }));
            if (access.HasFlag(Access.Unlocks))
                reads.Add(ReadSection(() => _api.Gw2ApiClient.V2.Account.Mounts.Types.GetAsync(cancel),
                    mounts => snapshot.Mounts = Names(mounts)));
            if (access.HasFlag(Access.Progression))
            {
                reads.Add(ReadSection(() => _api.Gw2ApiClient.V2.Account.Achievements.GetAsync(cancel), items =>
                {
                    var completed = new HashSet<int>();
                    var progress = new Dictionary<int, int>();
                    foreach (var item in items)
                    {
                        if (item.Done) completed.Add(item.Id);
                        progress[item.Id] = item.Current;
                    }
                    snapshot.Completed = completed;
                    snapshot.Progress = progress;
                }));
            }
            await Task.WhenAll(reads).ConfigureAwait(false);
            return snapshot;
        }

        private static HashSet<string> Names(IEnumerable<string> names) =>
            new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);

        private static async Task ReadSection<T>(Func<Task<T>> read, Action<T> apply)
        {
            try { apply(await read().ConfigureAwait(false)); }
            catch (Exception)
            {
                // Keep just this section unknown. An empty set would imply a valid response.
            }
        }

        private void Reset()
        {
            _vault.Reset();
            _cancel?.Cancel();
            _cancel?.Dispose();
            _cancel = null;
            _pending = null;
            _nextRead = TimeSpan.Zero;
            _current = new AdventureProfile();
            Revision++;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _api.SubtokenUpdated -= TokenChanged;
            Reset();
            _vaultClient.Dispose();
        }
    }
}
