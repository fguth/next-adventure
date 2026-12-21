using System;
using System.Collections.Generic;
using System.Linq;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Input;
using Blish_HUD.Modules.Managers;
using Blish_HUD.Settings;
using FieldUi;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Quoxdoo.UI;

namespace AdventureGuide
{
    internal sealed class AdventureWindow : FieldWindow
    {
        private const int Side = 40, RailTop = 52;
        private const int Rail = AdventureMotion.Rail;
        private const int Footer = RailTop + AdventureMotion.FocusHeight + 16;
        private const int Actions = Footer + 120;
        private const int ActionHeight = 41;
        private readonly AdventureArt _art;
        private readonly Texture2D _ink;
        private readonly AdventureAccount _account;
        private readonly AdventureLive _live = new AdventureLive();
        private readonly AdventureCarousel _carousel = new AdventureCarousel();
        private readonly AdventureStrip _strip;
        private readonly AdventureDetails _details = new AdventureDetails();
        private readonly AdventureLink[] _types;
        private AdventureType _type;
        private readonly AdventureLink _back, _forward;
        private readonly AdventureLink _waypoint, _copy;
        private readonly WaypointLocator _locator;
        private string _copiedLink;
        private float _copyScale;
        private readonly AdventureLocation _place;
        private readonly Label _empty, _feedback;
        private readonly Label[] _steps = new Label[3];
        private bool _animate;
        private int _preload;
        private int _revision;
        private long _minute;

        internal AdventureWindow(string name, ContentsManager content, SettingEntry<KeyBinding> toggle,
            AdventureAccount account, SettingEntry<KeyBinding> mapKey, SettingEntry<bool> centerMap)
            : base(name, "fguth.adventureguide", content, toggle,
                new Point(Rail + 2 * Side + 74, 768), showSearch: false)
        {
            // Reclaim the empty gap under Blish's title bar, retaining the same outer frame.
            ContentRegion = new Rectangle(ContentRegion.X, 64, Rail + 2 * Side, Height - 64 - 41);
            _art = new AdventureArt(content);
            _account = account;
            _locator = new WaypointLocator(mapKey, _art, centerMap);
            _ink = _art.Get("card.png");
            int[] widths = { 34, 112, 64, 52, 76, 132, 58, 128, 68 };
            int gap = (Rail - widths.Sum()) / (widths.Length - 1);
            int x = Side;
            _types = new AdventureLink[widths.Length];
            for (int i = 0; i < widths.Length; i++)
            {
                var type = (AdventureType)i;
                var title = type switch
                {
                    AdventureType.Bosses => "World Bosses",
                    AdventureType.Puzzles => "Jumping Puzzles",
                    AdventureType.Mastery => "Mastery Insights",
                    _ => type.ToString()
                };
                _types[i] = new AdventureLink(this, new Rectangle(x, 0, widths[i], 34),
                    title, () => SelectType(type), _ink) { IsTab = true };
                x += widths[i] + gap;
            }

            _strip = new AdventureStrip(this, new Point(Side, RailTop), _art, Choose);
            _strip.MouseWheelScrolled += (s, e) =>
            {
                if (_carousel.Scroll(GameService.Input.Mouse.State.ScrollWheelValue)) AnimateSelection();
            };
            _strip.MouseLeft += (s, e) => _carousel.ResetWheel();
            _back = new AdventureLink(this, new Rectangle(0, RailTop, Side, AdventureMotion.FocusHeight),
                "<", () => Step(-1), _ink, new Rectangle(0, 552, 60, 80));
            _forward = new AdventureLink(this, new Rectangle(Side + Rail, RailTop, Side, AdventureMotion.FocusHeight),
                ">", () => Step(1), _ink, new Rectangle(60, 552, 60, 80));
            _empty = Line(Side, RailTop, Rail, AdventureMotion.FocusHeight, Muted, 16);
            _empty.HorizontalAlignment = HorizontalAlignment.Center;

            _place = new AdventureLocation(_ink) { Parent = this, Location = new Point(Side, Footer), Size = new Point(Rail, 26) };
            for (int i = 0; i < _steps.Length; i++)
            {
                int y = _place.Bottom + 3 + 24 * i;
                _steps[i] = Line(Side + 24, y, Rail - 24, 24, new Color(218, 226, 223), 16);
            }
            _waypoint = new AdventureLink(this, new Rectangle(Side, Actions, 202, ActionHeight),
                "Show on Map", OpenWaypoint, _ink);
            _copy = new AdventureLink(this, new Rectangle(Side + 220, Actions, 1, ActionHeight), "", () =>
            {
                if (!CanCopy || !_details.Ready) return;
                _copiedLink = Selected.Waypoint;
                CopyWaypoint();
            }, _ink) { IsTextLink = true, BasicTooltipText = "Copy waypoint link to the clipboard." };
            _feedback = Line(_copy.Left, _copy.Top, 1, _copy.Height, Muted, 16);
        }

        public override void PaintBeforeChildren(SpriteBatch batch, Rectangle bounds)
        {
            base.PaintBeforeChildren(batch, bounds);
            if (_ink == null) return;
            batch.DrawOnCtrl(this, _ink, new Rectangle(0, 40, Width, Height - 40),
                new Rectangle(384, 0, 640, 552), Color.White);
            if (!_steps[1].Visible) return;
            float ui = GameService.Graphics.UIScaleMultiplier;
            var font = PixelText.Font(16, ui);
            for (int i = 0; i < _steps.Length && _steps[i].Visible; i++)
            {
                var rect = new Rectangle(ContentRegion.X + Side, ContentRegion.Y + _steps[i].Top, 22, 24);
                PixelText.Draw(batch, this, StepNumbers[i], font, PixelText.Rect(this, rect, ui),
                    AdventureArt.Secondary * _steps[i].Opacity, batchScale: ui);
            }
        }

        private static readonly string[] StepNumbers = { "1.", "2.", "3." };

        private void OpenWaypoint()
        {
            if (Selected == null || !_details.Ready) return;
            if (_locator.Locate(_art.Rotation.Get(Selected.Id))) Hide();
            else ScreenNotification.ShowNotification("Can't show this waypoint here. Select its name to copy the chat link.",
                ScreenNotification.NotificationType.Info, duration: 4);
        }

        private void LayoutCopyLink()
        {
            _copyScale = GameService.Graphics.UIScaleMultiplier;
            var size = PixelText.Font(16, _copyScale).MeasureString(_copy.Caption);
            _copy.Width = (int)Math.Ceiling(size.Width / _copyScale) + 26;
            _feedback.Left = _copy.Right + 8;
            _feedback.Width = Side + Rail - _feedback.Left;
        }

        protected override void OnOpening()
        {
            _locator.Cancel();
            _details.Select(null);
            SelectType(AdventureType.All);
        }

        protected override void ResetPosition() => _carousel.Reset();

        protected override Entry RestoreChoice(int index)
        {
            // Stay in this slot when an objective disappears or a selected encounter
            // ends. Following its ID would jump to the next run, often hours away.
            bool expired = index >= 0 && Selected?.Metric == AdventurePlanner.HappeningNow &&
                Selected.Scheduled.HasValue && Results[index].Metric != AdventurePlanner.HappeningNow;
            if (expired || (index < 0 && Selected?.Id.StartsWith("vault-", StringComparison.Ordinal) == true))
                index = Math.Min(_carousel.Selected, Results.Length - 1);
            _carousel.Refresh(Results.Length, index);
            return _carousel.Selected < 0 ? null : Results[_carousel.Selected];
        }

        private void Choose(Entry entry)
        {
            int index = Array.IndexOf(Results, entry);
            if (index < 0 || index == _carousel.Selected) return;
            _carousel.Select(index);
            AnimateSelection();
        }

        private void Step(int direction)
        {
            if (direction < 0 ? !_carousel.CanGoBack : !_carousel.CanGoForward) return;
            _carousel.Step(direction);
            AnimateSelection();
        }

        private void AnimateSelection()
        {
            _animate = true;
            try { SelectChoice(Results[_carousel.Selected]); }
            finally { _animate = false; }
        }

        protected override void Render()
        {
            _strip.ShowCards(Results, _carousel, _animate);
            _preload = 0;
            _back.Enabled = _carousel.CanGoBack;
            _forward.Enabled = _carousel.CanGoForward;
            _empty.Visible = Selected == null;
            _empty.Text = _type == AdventureType.Daily && _art.Rotation.Dailies.Length == 0
                ? _live.DailyStatus : "No adventures are available here. Choose another category.";
            _details.Select(Selected?.Id);
            if (_details.Displayed == Selected?.Id) BindDetails();
            PaintDetails();
        }

        public override void UpdateContainer(GameTime gameTime)
        {
            base.UpdateContainer(gameTime);
            if (!_details.Moving) return;
            if (_details.Advance(Math.Min(40, gameTime.ElapsedGameTime.TotalMilliseconds))) BindDetails();
            PaintDetails();
        }

        private void PaintDetails()
        {
            float opacity = _details.Opacity;
            _place.Opacity = _copy.Opacity = _feedback.Opacity = opacity;
            for (int i = 0; i < _steps.Length; i++)
                _steps[i].Opacity = opacity;
            // Leave the fixed action in place while its destination changes.
            _waypoint.Opacity = .72f + .28f * opacity;
            _waypoint.Destination = _copy.Destination = _details.Ready ? _details.Displayed : null;
        }

        private void BindDetails()
        {
            _place.Visible = Selected != null;
            var activity = Selected == null ? null : _art.Rotation.Get(Selected.Id);
            var destination = activity == null ? null : AdventureWaypoints.For(activity);
            _waypoint.Visible = _copy.Visible = destination != null;
            _waypoint.Enabled = destination != null;
            _waypoint.BasicTooltipText = activity?.Category == Activity.Daily
                ? "Show a suggested starting waypoint for this objective."
                : "Show the starting waypoint on the world map.";
            _copy.Caption = destination?.Name ?? "Copy Waypoint Link";
            if (Selected?.Waypoint != _copiedLink) _copiedLink = null;
            LayoutCopyLink();
            _place.Activity = activity;
            _place.BasicTooltipText = Selected?.Note;
            var steps = Selected?.Hint.Split('\n') ?? Array.Empty<string>();
            for (int i = 0; i < _steps.Length; i++)
            {
                _steps[i].Visible = i < steps.Length;
                _steps[i].Left = Side + (steps.Length > 1 ? 24 : 0);
                _steps[i].Text = i < steps.Length ? steps[i] : "";
            }
        }

        protected override void UpdateStatus(string message)
        {
            if (!_strip.Moving && _preload < 2)
            {
                // Decode one neighboring illustration per idle update so
                // the first frame of a slide can reuse an existing texture.
                int index = _carousel.First + (_preload++ == 0 ? AdventureCarousel.Capacity : -1);
                if (index >= 0 && index < Results.Length)
                    _art.Get(_art.Rotation.Get(Results[index].Id).Cover);
            }
            if (_copyScale != GameService.Graphics.UIScaleMultiplier) LayoutCopyLink();
            _copy.Enabled = CanCopy;
            _feedback.Text = _details.Ready && CanCopy && _copiedLink == Selected.Waypoint ? message ?? "" : "";
        }

        private void SelectType(AdventureType type)
        {
            _type = type;
            ResetPage();
        }

        protected override bool TickSource(DateTimeOffset now)
        {
            _locator.Tick();
            _account.Tick(Visible, now);
            var changed = _live.Tick(Visible, now);
            long minute = now.ToUnixTimeSeconds() / 60;
            if (!changed && _revision == _account.Revision && _minute == minute) return false;
            _revision = _account.Revision;
            _minute = minute;
            return true;
        }

        protected override IEnumerable<Entry> Choices()
        {
            for (int i = 0; i < _types.Length; i++)
                _types[i].Highlighted = _type == (AdventureType)i;
            var live = _live.Snapshot;
            _art.Rotation = _type == AdventureType.Daily ? _account.Vault?.PrependTo(live) ?? live : live;
            _types[0].BasicTooltipText = "Ongoing events appear first, followed by upcoming events.\n" +
                "Happening Now uses estimated event durations.\n" + _live.ScheduleStatus + "\n" + _account.Status;
            _types[(int)AdventureType.Bosses].BasicTooltipText =
                "Timers include any events leading up to the world boss.";
            _types[(int)AdventureType.Events].BasicTooltipText =
                "Meta-events, group events and public instances.\nSome events begin as players complete objectives on the map.";
            _types[(int)AdventureType.Daily].BasicTooltipText = _account.VaultStatus + "\n" + _live.DailyStatus;
            _types[(int)AdventureType.Festivals].BasicTooltipText = _live.Snapshot.Festival is string active
                ? AdventurePlanner.HappeningNow + " • " + AdventureCatalog.ById[active].Title
                : "Explore Tyria's festivals throughout the year.";
            return AdventurePlanner.Rank(_account.Profile, CurrentMap, DateTimeOffset.UtcNow, _type, _art.Rotation)
                .Select(trip => new Entry
                {
                    Id = trip.Id, Title = trip.Title, Map = trip.Map, Waypoint = trip.Waypoint,
                    Hint = trip.Hint, Note = trip.Reason, Scheduled = trip.Scheduled, Metric = trip.Badge
                });
        }

        protected override void DisposeControl()
        {
            _live.Dispose();
            _locator.Dispose();
            _art.Dispose();
            base.DisposeControl();
        }
    }
}
