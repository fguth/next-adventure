using System;
using Blish_HUD;
using Blish_HUD.Controls;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Quoxdoo.UI;

namespace FieldUi
{
    internal sealed class Entry
    {
        public string Id, Title, Map, Waypoint, Note, Hint;
        public string Metric { get; set; }
        public DateTimeOffset? Scheduled { get; set; }
    }

    internal abstract class FieldChoice : Control
    {
        protected Entry Item { get; private set; }
        protected bool Active { get; private set; }
        protected bool Tracked { get; private set; }
        protected bool Done { get; private set; }
        private string _pressed;

        protected FieldChoice(Container parent, Rectangle bounds, Action<Entry> select)
        {
            SpriteBatchParameters = new SpriteBatchParameters(transformMatrix: Matrix.Identity);
            Parent = parent;
            Location = bounds.Location;
            Size = bounds.Size;
            Visible = false;
            LeftMouseButtonPressed += (s, e) => _pressed = Item?.Id;
            MouseLeft += (s, e) => _pressed = null;
            Click += (s, e) =>
            {
                if (Item != null && _pressed == Item.Id) select(Item);
                _pressed = null;
            };
        }

        internal void Bind(Entry item, bool active, bool tracked, bool done)
        {
            if (Item?.Id != item?.Id) _pressed = null;
            Item = item;
            Tracked = tracked;
            Active = active;
            Done = done;
            Visible = item != null;
            BasicTooltipText = item == null ? null : TooltipFor(item);
            if (item != null) OnBound(item);
        }

        protected virtual string TooltipFor(Entry item) => $"{item.Title} • {item.Map}\n{item.Note}\n" +
            DrawUtil.WrapText(GameService.Content.DefaultFont16, item.Hint, 440);
        protected abstract void OnBound(Entry item);
    }

    internal sealed class FieldRow : FieldChoice
    {
        internal const int Stride = 55;
        private string _metric, _note;

        internal FieldRow(Container parent, int y, Action<Entry> select)
            : base(parent, new Rectangle(0, y, FieldWindow.InnerWidth, Stride - 2), select) { }

        protected override void OnBound(Entry item)
        {
            _metric = !Tracked ? item.Metric ?? "" : string.IsNullOrEmpty(item.Metric)
                ? "Tracking" : "Tracking  •  " + item.Metric;
            _note = item.Map + "   /   " + item.Note;
        }

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            if (Item == null) return;
            float scale = GameService.Graphics.UIScaleMultiplier;
            var pixel = ContentService.Textures.Pixel;
            var gold = FieldWindow.Gold;
            var tint = Active ? new Color(65, 64, 38, 226) : MouseOver
                ? new Color(36, 68, 62, 222) : new Color(9, 19, 19, 165);
            batch.DrawOnCtrl(this, pixel, PixelText.Bounds(this, scale), tint);
            if (Active || MouseOver || Tracked)
                batch.DrawOnCtrl(this, pixel, PixelText.Rect(this, new Rectangle(0, 0, 3, Height), scale),
                    Tracked ? FieldWindow.Mint : gold);

            var small = PixelText.Font(14, scale);
            var title = PixelText.Rect(this, new Rectangle(13, 1, Width - 35, 26), scale);
            var metric = PixelText.Rect(this, new Rectangle(13, 2, Width - 24, 24), scale);
            var footer = PixelText.Rect(this, new Rectangle(13, 26, Width - 24, 22), scale);
            // The time or distance is measured in the same pixels as the title.
            title.Width -= (int)Math.Ceiling(small.MeasureString(_metric).Width);
            var font = PixelText.Fit(Item.Title, PixelText.Font(18, scale), title.Width);
            PixelText.Draw(batch, this, Item.Title, font, title, Active || MouseOver ? gold : Color.White);
            PixelText.Draw(batch, this, _metric, small, metric, Tracked ? FieldWindow.Mint : gold, HorizontalAlignment.Right);
            PixelText.Draw(batch, this, _note, PixelText.Fit(_note, small, footer.Width), footer, FieldWindow.Muted);
        }
    }
}
