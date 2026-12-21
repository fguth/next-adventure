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
        private const int CanvasWidth = 336, CanvasHeight = 504, ArtHeight = 346;
        private const int MetadataY = 466;
        private const int Inset = 23, CaptionWidth = CanvasWidth - 2 * Inset;
        private float _focus, _width, _hover;
        private Vector2 _inset;
        private readonly AdventureArt _art;
        private readonly Texture2D _atlas;
        private Texture2D _cover;
        private Rectangle _crop;
        private Entry _item;
        private string _category, _value, _line1, _line2;
        private BitmapFont _titleFace, _body;
        private float _titleScale;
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
                // Fill just the image area, accounting for both wide and tall covers.
                int h = Math.Min(_cover.Height, _cover.Width * ArtHeight / CanvasWidth);
                int w = h * CanvasWidth / ArtHeight;
                int center = _cover.Width * activity.FocusPercent / 100;
                int left = Math.Max(0, Math.Min(center - w / 2, _cover.Width - w));
                _crop = new Rectangle(left, (_cover.Height - h) * 3 / 10, w, h);
            }
            _body = PixelText.Font(22, 1);
            _category = activity.Group ?? activity.Category;
            _value = activity.Progress ?? item.Metric ??
                (activity.Category == AdventureCatalog.Meta ? activity.UnscheduledStart : null);
            _emphasize = activity.Progress != null || item.Scheduled.HasValue || _value == "In season";
            if (activity.Progress != null && _category == "Wizard's Vault" &&
                _body.MeasureString(_category).Width + 14 + _body.MeasureString(_value).Width > CaptionWidth)
                _category = "Vault";
            _countdown = false;
            _lastSecond = -1;
            FitTitle();
        }

        // Prefer a balanced two-line title to squeezing the whole name into a single line.
        private void FitTitle()
        {
            _titleFace = PixelText.Font(36, 1, true);
            _line1 = _item.Title;
            _line2 = null;
            float best = _titleFace.MeasureString(_item.Title).Width;
            _titleScale = 1;
            if (best <= CaptionWidth) return;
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
            // Menomonia bold has no sizes between 24 and 36. Fit the two lines
            // together instead of shrinking a slightly long title by a third.
            _titleScale = Math.Min(1, CaptionWidth / best);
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
            }

            var origin = (strip + _inset) * ui;
            float zoom = _width * ui / CanvasWidth;
            float light = _focus + (1 - _focus) * .72f * _hover;

            // A continuous base prevents a seam at fractional scales. No gradient
            // crosses the illustration, and every card has the same outside edge.
            var slate = Color.Lerp(new Color(37, 52, 62), new Color(48, 65, 75), light);
            batch.Draw(ContentService.Textures.Pixel, origin, new Rectangle(0, 0, 1, 1), slate * opacity, 0, Vector2.Zero,
                new Vector2(CanvasWidth, CanvasHeight) * zoom, SpriteEffects.None, 0);
            if (_cover != null)
            {
                var tint = Color.Lerp(new Color(224, 224, 224), Color.White, light);
                batch.Draw(_cover, origin, _crop, tint * opacity, 0, Vector2.Zero,
                    new Vector2((float)CanvasWidth / _crop.Width, (float)ArtHeight / _crop.Height) * zoom, SpriteEffects.None, 0);
            }
            if (_atlas != null)
                batch.Draw(_atlas, origin, new Rectangle(0, 0, CanvasWidth, CanvasHeight), Color.White * opacity,
                    0, Vector2.Zero, zoom, SpriteEffects.None, 0);

            void Text(string text, BitmapFont face, float x, float y, Color color, float factor = 1)
            {
                var point = origin + new Vector2(x, y - face.MeasureString(text).Height * factor / 2) * zoom;
                batch.DrawString(face, text, point, color * opacity, 0, Vector2.Zero, factor * zoom, SpriteEffects.None, 0);
            }

            float first = _line2 == null ? 410 : 402 - 19 * _titleScale;
            Text(_line1, _titleFace, Inset, first, AdventureArt.Parchment, _titleScale);
            if (_line2 != null)
                Text(_line2, _titleFace, Inset, first + 38 * _titleScale, AdventureArt.Parchment, _titleScale);
            Text(_category, _body, Inset, MetadataY, AdventureArt.Secondary);
            if (_value == null) return;
            var accent = _emphasize ? Color.Lerp(AdventureArt.Secondary, FieldWindow.Gold, light) : AdventureArt.Secondary;
            float cursor = CanvasWidth - Inset;
            if (_countdown)
            {
                // Work from the right so changing hour and minute widths leave the
                // seconds fixed. Only numeric countdowns use tabular advances.
                float digitWidth = _body.MeasureString("0").Width;
                for (int i = _value.Length - 1; i >= 0; i--)
                {
                    char digit = _value[i];
                    string glyph = AdventureArt.ClockGlyph(digit);
                    float actual = _body.MeasureString(glyph).Width;
                    float slot = digit == ':' ? actual : digitWidth;
                    cursor -= slot;
                    Text(glyph, _body, cursor + (slot - actual) / 2, MetadataY, accent);
                }
                if (_atlas != null)
                {
                    cursor -= 28;
                    var point = origin + new Vector2(cursor, MetadataY - 10) * zoom;
                    batch.Draw(_atlas, point, AdventureArt.Clock, accent * opacity, 0, Vector2.Zero,
                        20 * zoom / AdventureArt.Clock.Width, SpriteEffects.None, 0);
                }
            }
            else
            {
                float width = _body.MeasureString(_value).Width;
                float room = CaptionWidth - _body.MeasureString(_category).Width - 14;
                float factor = Math.Min(1, room / Math.Max(1, width));
                cursor -= width * factor;
                Text(_value, _body, cursor, MetadataY, accent, factor);
            }
        }
    }
}
