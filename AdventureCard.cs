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
        // Slots 0–8 match AdventureType. Controls follow them in the same atlas.
        internal static Rectangle Symbol(int slot) => new Rectangle(8 + 42 * slot, 718, 36, 36);
        internal static readonly Rectangle Clock = Symbol(9), Hourglass = Symbol(10), Copy = Symbol(11);
        internal static readonly Color Parchment = new Color(255, 246, 223);
        internal static readonly Color Brass = new Color(223, 197, 151);
        internal static readonly Color Aqua = new Color(159, 237, 227);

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
        private const int Inset = 23, CaptionWidth = (int)CanvasWidth - 2 * Inset;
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
        private string _progress;
        private float _titleScale, _typeScale, _progressWidth;
        private Rectangle _symbol;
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
            _symbol = AdventureArt.Symbol((int)AdventurePlanner.TypeFor(activity));
            _progress = activity.Progress;
            _progressWidth = _progress == null ? 0 : PixelText.Font(20, 1, true).MeasureString(_progress).Width;
            // Leave the long form of the Vault name in search and details for large PvP goals.
            if (_progressWidth > 100 && _category == "WIZARD'S VAULT") _category = "VAULT";
            float room = CaptionWidth - 30 - (_progress == null ? 0 : _progressWidth + 10);
            _typeScale = Math.Min(1, room / Math.Max(1, PixelText.Font(18, 1, true).MeasureString(_category).Width));
            _daily = activity.Category == Activity.Daily;
            _timing = item.Metric ?? (activity.Category == AdventureCatalog.Meta ? activity.UnscheduledStart : null);
            _countdown = null;
            _lastSecond = -1;
            FitTitle();
        }

        // Prefer a balanced two-line title to squeezing the whole name into a single line.
        private void FitTitle()
        {
            const float preferredScale = 1.10f;
            _titleFace = PixelText.Font(36, 1, true);
            _line1 = _item.Title;
            _line2 = null;
            float best = _titleFace.MeasureString(_item.Title).Width;
            _titleScale = preferredScale;
            if (best * preferredScale <= CaptionWidth) return;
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
            _titleScale = Math.Min(preferredScale, CaptionWidth / best);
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
            float light = _focus + (1 - _focus) * .72f * _hover;
            void Layer(Texture2D texture, Rectangle crop, Color tint) =>
                batch.Draw(texture, origin, crop, tint * opacity, 0, Vector2.Zero,
                    new Vector2(CanvasWidth / crop.Width, CanvasHeight / crop.Height) * zoom, SpriteEffects.None, 0);

            if (_cover == null)
                Layer(ContentService.Textures.Pixel, new Rectangle(0, 0, 1, 1), new Color(34, 39, 38));
            else
                Layer(_cover, _crop, Color.Lerp(new Color(169, 177, 186), Color.White, light));
            if (_shade != null) Layer(_shade, new Rectangle(0, 0, 368, 552), Color.White);

            void Symbol(Rectangle crop, float x, float y, float size, Color color)
            {
                if (_shade == null) return;
                var point = origin + new Vector2(x, y - size / 2) * zoom;
                batch.Draw(_shade, point, crop, color * opacity, 0, Vector2.Zero,
                    size * zoom / crop.Width, SpriteEffects.None, 0);
            }

            void Text(string text, BitmapFont face, float x, float y, Color color, float factor = 1)
            {
                float size = factor * zoom;
                var point = origin + new Vector2(x, y - face.MeasureString(text).Height * factor / 2) * zoom;
                batch.DrawString(face, text, point + Vector2.One * zoom * 1.5f, Color.Black * opacity,
                    0, Vector2.Zero, size, SpriteEffects.None, 0);
                batch.DrawString(face, text, point, color * opacity, 0, Vector2.Zero, size, SpriteEffects.None, 0);
            }

            var warm = Color.Lerp(AdventureArt.Brass, FieldWindow.Gold, light);
            var paper = new Color(214, 221, 217);
            var headline = Color.Lerp(paper, AdventureArt.Parchment, light);
            float last = _timing == null ? 452 : 406;
            float first = _line2 == null ? last : last - 40 * _titleScale;
            float category = first - 20 * _titleScale - 19;
            Symbol(_symbol, Inset, category, 22, warm);
            Text(_category, PixelText.Font(18, 1, true), Inset + 30, category, warm, _typeScale);
            if (_progress != null)
                Text(_progress, PixelText.Font(20, 1, true), CanvasWidth - Inset - _progressWidth, category,
                    Color.Lerp(paper, AdventureArt.Aqua, light));
            Text(_line1, _titleFace, Inset, first, headline, _titleScale);
            if (_line2 != null) Text(_line2, _titleFace, Inset, last, headline, _titleScale);

            if (_timing == null) return;
            var prefix = PixelText.Font(22, 1);
            var digits = PixelText.Font(24, 1, true);
            var emphasis = Color.Lerp(paper, FieldWindow.Gold, light);
            var secondary = Color.Lerp(new Color(173, 187, 191), paper, light);
            if (_countdown == null)
            {
                Text(_timing, prefix, Inset, 459, _item.Scheduled.HasValue || _timing == "In season" ? emphasis : secondary);
                return;
            }

            Symbol(AdventureArt.Clock, Inset, 459, 20, Color.Lerp(new Color(186, 196, 197), FieldWindow.Gold, light));
            Text(_countdown, prefix, Inset + 29, 459, secondary);
            // Give every digit the same advance. Narrow glyphs sit in the middle of their slot.
            float cursor = Inset + 29 + prefix.MeasureString(_countdown).Width + 8;
            float digitWidth = digits.MeasureString("0").Width;
            for (int i = _countdown.Length + 1; i < _timing.Length; i++)
            {
                char digit = _timing[i];
                string glyph = digit == ':' ? ":" : Digits[digit - '0'];
                float actual = digits.MeasureString(glyph).Width;
                float slot = digit == ':' ? actual : digitWidth;
                Text(glyph, digits, cursor + (slot - actual) / 2, 459, emphasis);
                cursor += slot;
            }
        }
    }
}
