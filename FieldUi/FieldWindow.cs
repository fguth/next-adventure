using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using Blish_HUD.Input;
using Blish_HUD.Modules.Managers;
using Blish_HUD.Settings;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Quoxdoo.UI;

namespace FieldUi
{
    // Shared source, compiled into each independent package. No cross-module service or storage.
    internal abstract class FieldWindow : PixelWindow
    {
        internal const int InnerWidth = 600;
        internal static readonly Color Gold = new Color(255, 217, 135);
        internal static readonly Color Muted = new Color(196, 211, 205);
        internal static readonly Color Mint = new Color(137, 234, 190);
        private readonly ToolbarIcon _corner;
        private readonly SettingEntry<KeyBinding> _key;
        private readonly SettingEntry<string> _saved;
        private readonly FieldLog _log;
        private readonly FieldTracker _tracker;
        protected TextBox Search { get; }
        private bool _done, _manualSelection, _dirty = true, _reportedFrame;
        protected Entry[] Results { get; private set; } = Array.Empty<Entry>();
        protected Entry Selected { get; private set; }
        protected bool CanCopy => _copying == null && !string.IsNullOrEmpty(Selected?.Waypoint);
        private Task<bool> _copying;
        private string _message;
        private DateTimeOffset _until, _nextTracker;
        protected int CurrentMap { get; private set; }
        protected Entry Tracked { get; private set; }
        protected bool ShowingDone => _done;
        protected abstract IEnumerable<Entry> Choices();
        protected abstract bool TickSource(DateTimeOffset now);
        protected virtual string EmptyMessage => "No matches. Try another filter or clear your search.";
        protected virtual void OnOpening() { }
        protected abstract void ResetPosition();
        protected abstract Entry RestoreChoice(int index);
        protected abstract void Render();
        protected abstract void UpdateStatus(string message);

        protected FieldWindow(string name, string id, ContentsManager content, SettingEntry<KeyBinding> key,
            Point size, SettingEntry<string> saved = null, int trackerTop = 0, bool showSearch = true)
            : base(AsyncTexture2D.FromAssetId(155985), new Rectangle(40, 26, 913, 691),
                new Rectangle(70, 71, 839, 605), size)
        {
            WindowTitle = name;
            Id = id + ".main";
            SavesPosition = true;
            Location = new Point(48, 80);
            Parent = GameService.Graphics.SpriteScreen;

            _corner = new ToolbarIcon(content.GetTexture("corner.png"), content.GetTexture("hover.png"), name,
                secondaryClick: saved != null);
            if (saved != null)
            {
                _saved = saved;
                _log = new FieldLog(saved.Value, DateTimeOffset.UtcNow);
                _tracker = new FieldTracker(trackerTop);
                _corner.RightMouseButtonReleased += ClearPin;
            }
            _corner.Click += Toggle;
            _corner.MouseEntered += ShowTooltip;
            _key = key;
            _key.Value.Enabled = true;
            _key.Value.Activated += Toggle;

            if (showSearch)
            {
                Search = new PixelTextBox { PlaceholderText = "Map or activity", Parent = this };
                Search.TextChanged += (s, e) => ResetPage();
            }
        }

        protected void ToggleHistory()
        {
            _done = !_done;
            ResetPage();
        }

        protected void CopyWaypoint()
        {
            if (CanCopy) _copying = CopyAsync(Selected.Waypoint);
        }

        protected StandardButton Button(string text, int x, int y, int width, Action action)
        {
            var button = new PixelButton { Text = text, Location = new Point(x, y), Width = width, Parent = this };
            button.Click += (s, e) => { if (button.Enabled) action(); };
            return button;
        }

        protected Label Line(int x, int y, int width, int height, Color color, int fontSize = 14) =>
            new PixelLabel(fontSize) { Parent = this, Location = new Point(x, y), Size = new Point(width, height),
                TextColor = color, ShowShadow = true };

        // Do not auto-open a window on a map change or after combat.
        public override void Show() { }

        // The transparent overlay is separate from the game's framebuffer.
        // Report a real populated frame once per load without logging account or location data.
        public override void PaintAfterChildren(SpriteBatch spriteBatch, Rectangle bounds)
        {
            base.PaintAfterChildren(spriteBatch, bounds);
            if (_reportedFrame || _dirty || Selected == null || CurrentMap == 0) return;
            _reportedFrame = true;
            Logger.GetLogger<FieldWindow>().Info($"{WindowTitle} rendered with a live map and a selected destination.");
        }

        private void Toggle(object sender, EventArgs e)
        {
            if (Visible) { Hide(); return; }
            if (sender != _corner && GameService.Input.Keyboard.TextFieldIsActive()) return;
            OnOpening();
            _dirty = true;
            base.Show();
            var screen = GameService.Graphics.SpriteScreen;
            Location = new Point(Math.Max(0, Math.Min(Location.X, screen.Width - Width)),
                Math.Max(0, Math.Min(Location.Y, screen.Height - Height)));
        }

        private void ShowTooltip(object sender, EventArgs e)
        {
            string key = _key.Value.GetBindingDisplayText();
            _corner.SetTooltip(key, Tracked == null ? null : $"Tracking {Tracked.Title}\nRight-click to stop tracking.");
        }

        protected void ResetPage()
        {
            ResetPosition();
            Selected = null;
            _manualSelection = false;
            _dirty = true;
        }

        protected void Mark()
        {
            if (_log == null || Selected == null) return;
            _log.ResetIfNeeded(DateTimeOffset.UtcNow);
            _log.Toggle(Selected.Id);
            _saved.Value = _log.ToString();
            if (Tracked?.Id == Selected.Id) Tracked = null;
            _manualSelection = false;
            _dirty = true;
        }

        protected void Pin()
        {
            if (_tracker == null || Selected == null) return;
            if (Tracked?.Id == Selected.Id) { ClearPin(this, EventArgs.Empty); return; }
            Tracked = Selected;
            _manualSelection = true;
            Render();
            Hide();
        }

        private void ClearPin(object sender, EventArgs e)
        {
            Tracked = null;
            _tracker.Visible = false;
            _dirty = true;
        }

        private static async Task<bool> CopyAsync(string link)
        {
            try { return await ClipboardUtil.WindowsClipboardService.SetTextAsync(link).ConfigureAwait(false); }
            catch { return false; }
        }

        private void RefreshList()
        {
            string query = (Search?.Text ?? "").Trim();
            Results = Choices().Where(row => (_log == null || _log.Contains(row.Id) == _done) &&
                (query.Length == 0 || $"{row.Title} {row.Map} {row.Note} {row.Hint}"
                    .IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
            int index = _manualSelection ? Array.FindIndex(Results, row => row.Id == Selected?.Id) : -1;
            Selected = RestoreChoice(index);
            _dirty = false;
            Render();
        }

        protected void SelectChoice(Entry item)
        {
            _manualSelection = true;
            Selected = item;
            Render();
        }

        protected virtual void TrackerText(out string title, out float? angle)
        {
            title = Tracked.Title + "   /   " + Tracked.Map;
            angle = null;
        }

        internal void Tick()
        {
            var now = DateTimeOffset.UtcNow;
            var link = GameService.Gw2Mumble;
            bool fresh = GameService.GameIntegration.Gw2Instance.IsInGame && link.IsAvailable && link.TimeSinceTick.TotalSeconds < 1;
            int map = fresh ? link.CurrentMap.Id : 0;
            if (CurrentMap != map)
            {
                CurrentMap = map;
                ResetPage();
            }
            if (_log?.ResetIfNeeded(now) == true)
            {
                _done = false;
                ResetPage();
            }
            if (TickSource(now)) _dirty = true;
            if (Visible && _dirty) RefreshList();
            if (_copying != null && _copying.IsCompleted)
            {
                _message = _copying.GetAwaiter().GetResult() ? "Waypoint copied. Paste into GW2 chat with Ctrl+V."
                    : "Clipboard busy. Try again.";
                _until = now.AddSeconds(3);
                _copying = null;
            }
            if (Visible) UpdateStatus(now < _until ? _message : null);
            if (_tracker == null) return;
            if (Tracked == null || Visible || !fresh || !link.Info.IsGameFocused || link.UI.IsMapOpen ||
                GameService.Overlay.InterfaceHidden || link.PlayerCharacter.IsInCombat)
            {
                _tracker.Visible = false;
                return;
            }
            if (_tracker.Visible && now < _nextTracker) return;
            _nextTracker = now.AddMilliseconds(50);
            TrackerText(out string title, out float? angle);
            _tracker.Set(title, Tracked.Hint, angle);
        }

        protected override void DisposeControl()
        {
            _key.Value.Activated -= Toggle;
            _key.Value.Enabled = false;
            if (_tracker != null)
            {
                _corner.RightMouseButtonReleased -= ClearPin;
                _tracker.Dispose();
            }
            _corner.Click -= Toggle;
            _corner.MouseEntered -= ShowTooltip;
            _corner.Dispose();
            if (_corner.Icon.Texture != ContentService.Textures.Error) _corner.Icon.Dispose();
            if (_corner.HoverIcon.Texture != ContentService.Textures.Error) _corner.HoverIcon.Dispose();
            base.DisposeControl();
        }
    }
}
