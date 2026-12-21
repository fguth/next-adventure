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
        internal static readonly Rectangle Clock = new Rectangle(160, 574, 36, 36);
        internal static readonly Rectangle Copy = new Rectangle(208, 574, 36, 36);
        internal static readonly Color Parchment = new Color(255, 249, 235);
        internal static readonly Color Secondary = new Color(196, 209, 212);
        internal static readonly Color Aqua = new Color(159, 237, 227);

        private static readonly string[] Digits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        internal static string ClockGlyph(char c) => c == ':' ? ":" : Digits[c - '0'];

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
        private const int CanvasWidth = 336, CanvasHeight = 504, CaptionWidth = CanvasWidth - 46;
        private const int LineAdvance = 38, ClockSize = 18, ClockGap = 7, TimeGap = 18, SeparatorWidth = 30;
        private static readonly Rectangle Shadow = new Rectangle(612, 564, 400, 130);
        private static readonly Color Lettering = new Color(255, 253, 246);
        private static readonly Color Highlight = new Color(255, 225, 162);
        private static readonly Color Ink = new Color(4, 7, 10);
        private float _focus, _width, _hover;
        private Vector2 _inset;
        private readonly AdventureArt _art;
        private readonly Texture2D _atlas;
        private Texture2D _cover;
        private Rectangle _crop;
        private Entry _item;
        private string _category, _value, _line1, _line2;
        private BitmapFont _titleFace, _body;
        private float _titleScale, _firstWidth, _secondWidth, _firstY, _metadataY;
        private float _categoryWidth, _metadataWidth, _valueScale, _digitWidth, _colonWidth;
        private long _lastSecond;
        private bool _countdown, _emphasize;

        internal AdventureCard(AdventureArt art)
        {
            _art = art;
            _atlas = art.Get("card.png");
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
                // Keep the subject of each full-height portrait in frame.
                int h = Math.Min(_cover.Height, _cover.Width * CanvasHeight / CanvasWidth);
                int w = h * CanvasWidth / CanvasHeight;
                int center = _cover.Width * activity.FocusPercent / 100;
                int left = Math.Max(0, Math.Min(center - w / 2, _cover.Width - w));
                _crop = new Rectangle(left, (_cover.Height - h) * 3 / 10, w, h);
            }
            _body = PixelText.Font(20, 1);
            _digitWidth = _body.MeasureString("0").Width;
            _colonWidth = _body.MeasureString(":").Width;
            _category = activity.Group ?? activity.Category;
            _value = activity.Progress ?? item.Metric ??
                (activity.Category == AdventureCatalog.Meta ? activity.UnscheduledStart : null);
            _emphasize = activity.Progress != null || item.Scheduled.HasValue || _value == "In season";
            if (activity.Progress != null && _category == "Wizard's Vault" &&
                _body.MeasureString(_category).Width + SeparatorWidth + _body.MeasureString(_value).Width > CaptionWidth)
                _category = "Vault";
            _categoryWidth = _body.MeasureString(_category).Width;
            _countdown = false;
            _lastSecond = -1;
            FitTitle();
            LayoutMetadata();
        }

        // Prefer a balanced two-line title to squeezing the whole name into a single line.
        private void FitTitle()
        {
            _titleFace = PixelText.Font(36, 1, true);
            _line1 = _item.Title;
            _line2 = null;
            float best = _titleFace.MeasureString(_item.Title).Width;
            if (best > CaptionWidth)
            {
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
            }
            // Menomonia bold has no sizes between 24 and 36. Fit the two lines
            // together instead of shrinking a slightly long title by a third.
            _titleScale = Math.Min(1, CaptionWidth / best);
            _firstWidth = _titleFace.MeasureString(_line1).Width * _titleScale;
            _secondWidth = _line2 == null ? 0 : _titleFace.MeasureString(_line2).Width * _titleScale;

            // Center the title and its smaller caption together. The two rows
            // of a wrapped title keep their own horizontal centers.
            float titleHeight = (40 + (_line2 == null ? 0 : LineAdvance)) * _titleScale;
            const int gap = 10, bodyHeight = 25;
            float top = (CanvasHeight - titleHeight - gap - bodyHeight) / 2;
            _firstY = top + 20 * _titleScale;
            _metadataY = top + titleHeight + gap + bodyHeight / 2f;
        }

        private void LayoutMetadata()
        {
            _metadataWidth = _categoryWidth;
            if (_value == null) return;
            if (_countdown)
            {
                // Reserve the same space for every digit, even when the text
                // changes from 00:20 to 00:19. Only a format change moves the row.
                _metadataWidth += TimeGap + ClockSize + ClockGap;
                foreach (char c in _value) _metadataWidth += c == ':' ? _colonWidth : _digitWidth;
                return;
            }
            float width = _body.MeasureString(_value).Width;
            float room = CaptionWidth - _categoryWidth - SeparatorWidth;
            _valueScale = Math.Min(1, room / Math.Max(1, width));
            _metadataWidth += SeparatorWidth + width * _valueScale;
        }

        internal void Paint(SpriteBatch batch, Vector2 strip, float ui, float opacity, DateTimeOffset now)
        {
            long second = now.ToUnixTimeSeconds();
            if (_item.Scheduled.HasValue && _lastSecond != second)
            {
                _lastSecond = second;
                var start = _item.Scheduled.Value;
                _value = AdventurePlanner.StartLabel(start, now);
                _countdown = start.ToUnixTimeSeconds() > second;
                LayoutMetadata();
            }

            var origin = (strip + _inset) * ui;
            float zoom = _width * ui / CanvasWidth;
            float light = _focus + (1 - _focus) * .72f * _hover;

            if (_cover == null)
                batch.Draw(ContentService.Textures.Pixel, origin, new Rectangle(0, 0, 1, 1), new Color(37, 52, 62) * opacity,
                    0, Vector2.Zero, new Vector2(CanvasWidth, CanvasHeight) * zoom, SpriteEffects.None, 0);
            else
            {
                var tint = Color.Lerp(new Color(224, 224, 224), Color.White, light);
                batch.Draw(_cover, origin, _crop, tint * opacity, 0, Vector2.Zero,
                    new Vector2((float)CanvasWidth / _crop.Width, (float)CanvasHeight / _crop.Height) * zoom, SpriteEffects.None, 0);
            }
            if (_atlas != null)
                batch.Draw(_atlas, origin, new Rectangle(0, 0, CanvasWidth, CanvasHeight), Color.White * opacity,
                    0, Vector2.Zero, zoom, SpriteEffects.None, 0);

            void SoftShadow(float width, float center, float height)
            {
                if (_atlas == null) return;
                float span = Math.Min(CanvasWidth, width + 82);
                var point = origin + new Vector2((CanvasWidth - span) / 2, center + 2 - height / 2) * zoom;
                batch.Draw(_atlas, point, Shadow, Color.White * opacity, 0, Vector2.Zero,
                    new Vector2(span / Shadow.Width, height / Shadow.Height) * zoom, SpriteEffects.None, 0);
            }

            void Text(string text, BitmapFont face, float x, float y, Color color, float factor = 1)
            {
                var point = origin + new Vector2(x, y - face.MeasureString(text).Height * factor / 2) * zoom;
                float size = factor * zoom;
                // A small contact shadow keeps the strokes readable against snow
                // and sky. The larger, softer shadow only spans the line of text.
                void Shade(float dx, float dy, float alpha) =>
                    batch.DrawString(face, text, point + new Vector2(dx, dy) * zoom, Ink * (opacity * alpha),
                        0, Vector2.Zero, size, SpriteEffects.None, 0);
                Shade(0, 2, .85f);
                Shade(-1.2f, 0, .4f);
                Shade(1.2f, 0, .4f);
                Shade(0, -1.2f, .32f);
                batch.DrawString(face, text, point, color * opacity, 0, Vector2.Zero, size, SpriteEffects.None, 0);
            }

            float secondY = _firstY + LineAdvance * _titleScale;
            SoftShadow(_firstWidth, _firstY, 112);
            if (_line2 != null) SoftShadow(_secondWidth, secondY, 112);
            SoftShadow(_metadataWidth, _metadataY, 90);
            Text(_line1, _titleFace, (CanvasWidth - _firstWidth) / 2, _firstY, Lettering, _titleScale);
            if (_line2 != null)
                Text(_line2, _titleFace, (CanvasWidth - _secondWidth) / 2, secondY, Lettering, _titleScale);

            float cursor = (CanvasWidth - _metadataWidth) / 2;
            Text(_category, _body, cursor, _metadataY, Lettering);
            if (_value == null) return;
            cursor += _categoryWidth;
            var accent = _emphasize ? Color.Lerp(Lettering, Highlight, light) : Lettering;
            if (!_countdown)
            {
                float gap = (SeparatorWidth - _body.MeasureString("•").Width) / 2;
                Text("•", _body, cursor + gap, _metadataY, Lettering);
                Text(_value, _body, cursor + SeparatorWidth, _metadataY, accent, _valueScale);
                return;
            }

            cursor += TimeGap;
            if (_atlas != null)
            {
                var point = origin + new Vector2(cursor, _metadataY - ClockSize / 2f) * zoom;
                float size = ClockSize * zoom / AdventureArt.Clock.Width;
                batch.Draw(_atlas, point + new Vector2(1, 2) * zoom, AdventureArt.Clock, Ink * opacity,
                    0, Vector2.Zero, size, SpriteEffects.None, 0);
                batch.Draw(_atlas, point, AdventureArt.Clock, accent * opacity, 0, Vector2.Zero, size, SpriteEffects.None, 0);
            }
            cursor += ClockSize + ClockGap;
            foreach (char digit in _value)
            {
                string glyph = AdventureArt.ClockGlyph(digit);
                float slot = digit == ':' ? _colonWidth : _digitWidth;
                float padding = (slot - _body.MeasureString(glyph).Width) / 2;
                Text(glyph, _body, cursor + padding, _metadataY, accent);
                cursor += slot;
            }
        }
    }
}
