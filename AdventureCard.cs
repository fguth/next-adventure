using System;
using System.Collections.Generic;
using Blish_HUD;
using Blish_HUD.Modules.Managers;
using FieldUi;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Quoxdoo.UI;
using MonoGame.Extended.BitmapFonts;

namespace AdventureGuide
{
    // Reusable cards share textures, including the next cover on either side.
    internal sealed class AdventureArt : IDisposable
    {
        private readonly ContentsManager _content;
        internal AdventureRotation Rotation { get; set; } = AdventureRotation.Empty;
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();

        internal AdventureArt(ContentsManager content) => _content = content;

        internal Texture2D Get(string path)
        {
            if (_textures.TryGetValue(path, out var texture)) return texture;
            if (path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
            {
                // The packaged JPEGs are opaque. Avoid a GPU readback and
                // premultiplication of every pixel when entering a new page.
                using var stream = _content.GetFileStream(path);
                using var context = GameService.Graphics.LendGraphicsDeviceContext();
                if (stream != null) texture = Texture2D.FromStream(context.GraphicsDevice, stream);
            }
            else texture = _content.GetTexture(path);
            if (texture == null || texture == ContentService.Textures.Error)
            {
                Logger.GetLogger<AdventureArt>().Warn("Could not load a packaged adventure illustration.");
                texture = null;
            }
            _textures.Add(path, texture);
            return texture;
        }

        public void Dispose()
        {
            foreach (var texture in _textures.Values) texture?.Dispose();
            _textures.Clear();
        }
    }

    internal sealed class AdventureCard
    {
        // Lay out the entire cover once, using the largest native title
        // face. One uniform transform moves every layer, including the glyphs.
        private const float CanvasWidth = 336, CanvasHeight = 504;
        private const int CaptionWidth = 300;
        private static readonly string[] Digits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        private float _focus, _width, _hover;
        private Vector2 _inset;
        private readonly AdventureArt _art;
        private readonly Texture2D _shade;
        private Texture2D _cover;
        private Rectangle _crop;
        private Entry _item;
        private string _category, _timing, _countdown, _line1, _line2;
        private BitmapFont _titleFace;
        private long _lastSecond;
        private bool _daily;

        internal AdventureCard(AdventureArt art)
        {
            _art = art;
            _shade = art.Get("card.png");
        }

        internal void Present(Entry entry, AdventureMotion motion, int index)
        {
            if (entry.Id != _item?.Id) _hover = 0;
            if (entry != _item) Bind(entry);
            _focus = motion.Weight(index);
            float halfW = motion.HalfWidth(index), halfH = motion.HalfHeight(index);
            _inset = new Vector2(motion.CenterX(index) - halfW, AdventureMotion.FocusHeight / 2f - halfH);
            _width = halfW * 2;
        }

        internal void Hover(bool over, float milliseconds)
        {
            float step = milliseconds / 110;
            _hover = over ? Math.Min(1, _hover + step) : Math.Max(0, _hover - step);
        }

        private void Bind(Entry item)
        {
            _item = item;
            var activity = _art.Rotation.Get(item.Id);
            _cover = _art.Get(activity.Cover);
            if (_cover != null)
            {
                int w = _cover.Height * AdventureMotion.Width / AdventureMotion.Height;
                int center = _cover.Width * activity.FocusPercent / 100;
                int left = Math.Max(0, Math.Min(center - w / 2, _cover.Width - w));
                _crop = new Rectangle(left, 0, w, _cover.Height);
            }
            _category = (activity.Group ?? activity.Category).ToUpperInvariant();
            if (activity.Progress != null) _category += "  •  " + activity.Progress;
            _daily = activity.Category == Activity.Daily;
            _timing = item.Metric ?? (activity.Category == AdventureCatalog.Meta ? activity.UnscheduledStart : null);
            _countdown = null;
            _lastSecond = -1;
            FitTitle();
        }

        // Prefer a balanced two-line title to squeezing the whole name into a single line.
        private void FitTitle()
        {
            const int width = CaptionWidth;
            _titleFace = PixelText.Font(36, 1);
            _line1 = _item.Title;
            _line2 = null;
            if (_titleFace.MeasureString(_item.Title).Width <= width) return;

            float best = float.MaxValue;
            for (int i = 0; i < _item.Title.Length; i++)
            {
                if (_item.Title[i] != ' ') continue;
                string a = _item.Title.Substring(0, i), b = _item.Title.Substring(i + 1);
                float longest = Math.Max(_titleFace.MeasureString(a).Width, _titleFace.MeasureString(b).Width);
                if (longest >= best) continue;
                best = longest;
                _line1 = a;
                _line2 = b;
            }
            _titleFace = PixelText.Fit(_line1, _titleFace, width);
            if (_line2 != null) _titleFace = PixelText.Fit(_line2, _titleFace, width);
        }

        internal void Paint(SpriteBatch batch, Vector2 strip, float ui, float opacity, DateTimeOffset now)
        {
            if (_daily && _lastSecond != now.ToUnixTimeSeconds())
            {
                _lastSecond = now.ToUnixTimeSeconds();
                long left = 86400 - _lastSecond % 86400;
                _timing = $"Resets in {left / 3600:D2}:{left / 60 % 60:D2}:{left % 60:D2}";
                _countdown = "Resets in";
            }
            else if (_item.Scheduled.HasValue && _lastSecond != now.ToUnixTimeSeconds())
            {
                _lastSecond = now.ToUnixTimeSeconds();
                _timing = AdventurePlanner.StartLabel(_item.Scheduled.Value, now);
                _countdown = _timing.StartsWith("Starts in ", StringComparison.Ordinal) ? "Starts in" :
                    _timing.StartsWith("In ", StringComparison.Ordinal) ? "In" : null;
            }

            var origin = (strip + _inset) * ui;
            float zoom = _width * ui / CanvasWidth;
            void Layer(Texture2D texture, Rectangle crop, Color tint) =>
                batch.Draw(texture, origin, crop, tint * opacity, 0, Vector2.Zero,
                    new Vector2(CanvasWidth / crop.Width, CanvasHeight / crop.Height) * zoom, SpriteEffects.None, 0);

            if (_cover == null)
                Layer(ContentService.Textures.Pixel, new Rectangle(0, 0, 1, 1), new Color(34, 39, 38));
            else
            {
                float light = _focus + (1 - _focus) * .78f * _hover;
                Layer(_cover, _crop, Color.Lerp(new Color(223, 223, 223), Color.White, light));
            }
            if (_shade != null) Layer(_shade, new Rectangle(0, 0, 368, 552), Color.White);

            void Ornament(Rectangle crop, float x, float y, float w, float h, bool flip = false)
            {
                if (_shade == null) return;
                var point = origin + new Vector2(x - w / 2, y - h / 2) * zoom;
                batch.Draw(_shade, point, crop, Color.White * opacity, 0, Vector2.Zero,
                    new Vector2(w / crop.Width, h / crop.Height) * zoom,
                    flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
            }

            void Text(string text, BitmapFont face, float x, float y, Color color)
            {
                var size = face.MeasureString(text);
                var point = origin + new Vector2(x - size.Width / 2f, y - size.Height / 2f) * zoom;
                batch.DrawString(face, text, point + Vector2.One * zoom * 1.5f, Color.Black * opacity,
                    0, Vector2.Zero, zoom, SpriteEffects.None, 0);
                batch.DrawString(face, text, point, color * opacity, 0, Vector2.Zero, zoom, SpriteEffects.None, 0);
            }

            const float center = CanvasWidth / 2;
            float last = _timing == null ? 453 : 404;
            float first = _line2 == null ? last : last - 42;
            var ivory = new Color(255, 249, 232);
            var categoryFace = PixelText.Fit(_category, PixelText.Font(20, 1, true), 218);
            float offsetX = categoryFace.MeasureString(_category).Width / 2 + 29;
            var flourish = new Rectangle(124, 560, 60, 16);
            Ornament(flourish, center - offsetX, first - 42, 34, 16);
            Ornament(flourish, center + offsetX, first - 42, 34, 16, flip: true);
            Text(_category, categoryFace, center, first - 42, FieldWindow.Gold);
            Text(_line1, _titleFace, center, first, ivory);
            if (_line2 != null) Text(_line2, _titleFace, center, last, ivory);

            if (_timing == null) return;
            var font = PixelText.Font(24, 1);
            if (_countdown == null)
            {
                Text(_timing, font, center, 459, _item.Scheduled.HasValue || _timing == "In season" ? FieldWindow.Gold : FieldWindow.Muted);
                return;
            }

            // Reserve fixed digit widths to keep the countdown centered as it ticks.
            float labelWidth = font.MeasureString(_countdown).Width;
            float digitWidth = font.MeasureString("0").Width;
            float colonWidth = font.MeasureString(":").Width;
            float total = labelWidth + 6;
            int start = _countdown.Length + 1;
            for (int i = start; i < _timing.Length; i++)
                total += _timing[i] == ':' ? colonWidth : digitWidth;
            float cursor = center - total / 2;
            Text(_countdown, font, cursor + labelWidth / 2, 459, FieldWindow.Gold);
            cursor += labelWidth + 6;
            for (int i = start; i < _timing.Length; i++)
            {
                char digit = _timing[i];
                float width = digit == ':' ? colonWidth : digitWidth;
                Text(digit == ':' ? ":" : Digits[digit - '0'], font, cursor + width / 2, 459, FieldWindow.Gold);
                cursor += width;
            }
        }
    }
}
