using System;
using System.Collections.Generic;
using Blish_HUD;
using Blish_HUD.Modules.Managers;
using FieldUi;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Quoxdoo.UI;
using MonoGame.Extended.BitmapFonts;
using WIC = SharpDX.WIC;

namespace AdventureGuide
{
    // Reusable cards share textures, including the next cover on either side.
    internal sealed class AdventureArt : IDisposable
    {
        internal static readonly Rectangle Clock = new Rectangle(160, 574, 36, 36);
        internal static readonly Rectangle Copy = new Rectangle(208, 574, 36, 36);
        internal static readonly Rectangle Pin = new Rectangle(256, 574, 36, 36);
        internal static readonly Color Secondary = new Color(196, 209, 212);
        internal static readonly Color Aqua = new Color(159, 237, 227);

        private static readonly string[] Digits = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        internal static string ClockGlyph(char c) => c == ':' ? ":" : Digits[c - '0'];

        private readonly ContentsManager _content;
        internal AdventureRotation Rotation { get; set; } = AdventureRotation.Empty;
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly HashSet<string> _unused = new HashSet<string>();
        private string[] _opening = Array.Empty<string>();
        private int _next;
        private byte[] _pixels;

        internal AdventureArt(ContentsManager content) => _content = content;

        internal Texture2D Get(string path)
        {
            _unused.Remove(path);
            if (_textures.TryGetValue(path, out var texture)) return texture;
            if (path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
            {
                using var stream = _content.GetFileStream(path);
                if (stream != null) texture = LoadPortrait(path, stream);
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

        // Limit speculative textures to the first visible row of All and Daily.
        // A bound texture leaves _unused and stays in the normal shared cache.
        internal void Prepare(string[] covers)
        {
            foreach (string path in _unused)
            {
                if (Array.IndexOf(covers, path) >= 0) continue;
                _textures[path]?.Dispose();
                _textures.Remove(path);
            }
            _unused.IntersectWith(covers);
            _opening = covers;
            _next = 0;
        }

        internal void WarmNext()
        {
            while (_next < _opening.Length)
            {
                string path = _opening[_next++];
                if (_textures.ContainsKey(path)) continue;
                Get(path);
                _unused.Add(path);
                break;
            }
        }

        private Texture2D LoadPortrait(string path, System.IO.Stream stream)
        {
            // Decode straight into a reusable RGBA buffer. Only the outer
            // strokes need premultiplication, and no GPU readback is needed.
            using var factory = new WIC.ImagingFactory();
            using var decoder = new WIC.BitmapDecoder(factory, stream, WIC.DecodeOptions.CacheOnDemand);
            using var frame = decoder.GetFrame(0);
            if (frame.Size.Width != CoverEdges.Width || frame.Size.Height != CoverEdges.Height) return null;
            using var rgba = new WIC.FormatConverter(factory);
            rgba.Initialize(frame, WIC.PixelFormat.Format32bppRGBA);
            _pixels ??= new byte[CoverEdges.Stride * CoverEdges.Height];
            rgba.CopyPixels(_pixels, CoverEdges.Stride);
            CoverEdges.Apply(_pixels, path);

            using var context = GameService.Graphics.LendGraphicsDeviceContext();
            var portrait = new Texture2D(context.GraphicsDevice, CoverEdges.Width, CoverEdges.Height);
            try
            {
                portrait.SetData(_pixels);
                return portrait;
            }
            catch
            {
                portrait.Dispose();
                throw;
            }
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
        private const int LineAdvance = 38, ClockSize = 18, ClockGap = 7;
        private static readonly Rectangle Shadow = new Rectangle(612, 564, 400, 130);
        private static readonly Color Lettering = new Color(255, 253, 246);
        private static readonly Color Highlight = new Color(255, 225, 162);
        private static readonly Color Ink = new Color(4, 7, 10);
        private float _focus, _width, _hover;
        private Vector2 _inset;
        private readonly AdventureArt _art;
        private readonly Texture2D _atlas;
        private Texture2D _cover;
        private Entry _item;
        private string _category, _value, _line1, _line2;
        private BitmapFont _titleFace, _body;
        private float _titleScale, _firstWidth, _secondWidth, _firstY, _categoryY, _valueY;
        private float _categoryWidth, _valueWidth, _valueScale, _digitWidth, _colonWidth;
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
            _body = PixelText.Font(20, 1);
            _digitWidth = _body.MeasureString("0").Width;
            _colonWidth = _body.MeasureString(":").Width;
            _category = AdventurePlanner.CardType(activity);
            _value = activity.Progress ?? item.Metric ??
                (activity.Category == AdventureCatalog.Meta ? activity.UnscheduledStart : null);
            _emphasize = activity.Progress != null || item.Scheduled.HasValue ||
                item.Metric == AdventurePlanner.HappeningNow;
            _categoryWidth = _body.MeasureString(_category).Width;
            _countdown = false;
            _lastSecond = -1;
            FitTitle(item.Scheduled.HasValue || _value != null);
            LayoutMetadata();
        }

        // Prefer a balanced two-line title to squeezing the whole name into a single line.
        private void FitTitle(bool hasValue)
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

            // Keep the title on the centerline when the type and timer flank it.
            // Untimed activities center the shorter two-part group as a whole.
            const float bodyHeight = 25, gap = 10;
            float halfTitle = (40 + (_line2 == null ? 0 : LineAdvance)) * _titleScale / 2;
            float center = CanvasHeight / 2f + (hasValue ? 0 : (bodyHeight + gap) / 2);
            float offset = halfTitle + gap + bodyHeight / 2;
            _categoryY = center - offset;
            _firstY = center - halfTitle + 20 * _titleScale;
            _valueY = center + offset;
        }

        private void LayoutMetadata()
        {
            if (_value == null) return;
            if (_countdown)
            {
                // Center the clock and digits together using fixed digit advances.
                _valueWidth = ClockSize + ClockGap;
                foreach (char c in _value) _valueWidth += c == ':' ? _colonWidth : _digitWidth;
                return;
            }
            float width = _body.MeasureString(_value).Width;
            _valueScale = Math.Min(1, CaptionWidth / Math.Max(1, width));
            _valueWidth = width * _valueScale;
        }

        internal void Paint(SpriteBatch batch, Vector2 strip, float ui, float opacity, DateTimeOffset now)
        {
            long second = now.ToUnixTimeSeconds();
            if (_item.Scheduled.HasValue && _item.Metric == null && _lastSecond != second)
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
                // Every illustration shares the card's 2:3 aspect ratio.
                batch.Draw(_cover, origin, null, tint * opacity, 0, Vector2.Zero,
                    zoom * CanvasWidth / _cover.Width, SpriteEffects.None, 0);
            }
            float secondY = _firstY + LineAdvance * _titleScale;
            if (_atlas != null)
            {
                // One soft fade follows the whole caption. Wrapped titles and
                // countdown digits never stack or resize individual shadows.
                const float feather = 106;
                float lastLine = _line2 == null ? _firstY : secondY;
                float bottom = _value == null ? lastLine + 8 : _valueY;
                float height = bottom - _categoryY + 2 * feather;
                var point = origin + new Vector2(0, _categoryY - feather + 2) * zoom;
                batch.Draw(_atlas, point, Shadow, Color.White * opacity, 0, Vector2.Zero,
                    new Vector2((float)CanvasWidth / Shadow.Width, height / Shadow.Height) * zoom, SpriteEffects.None, 0);
            }

            void Text(string text, BitmapFont face, float x, float y, Color color, float factor = 1)
            {
                var point = origin + new Vector2(x, y - face.MeasureString(text).Height * factor / 2) * zoom;
                float size = factor * zoom;
                // Keep a fine edge on the letters over bright details.
                void Shade(float dx, float dy, float alpha) =>
                    batch.DrawString(face, text, point + new Vector2(dx, dy) * zoom, Ink * (opacity * alpha),
                        0, Vector2.Zero, size, SpriteEffects.None, 0);
                Shade(0, 1.75f, .76f);
                Shade(-1.1f, 0, .38f);
                Shade(1.1f, 0, .38f);
                Shade(0, -1, .30f);
                batch.DrawString(face, text, point, color * opacity, 0, Vector2.Zero, size, SpriteEffects.None, 0);
            }

            Text(_category, _body, (CanvasWidth - _categoryWidth) / 2, _categoryY, Lettering);
            Text(_line1, _titleFace, (CanvasWidth - _firstWidth) / 2, _firstY, Lettering, _titleScale);
            if (_line2 != null)
                Text(_line2, _titleFace, (CanvasWidth - _secondWidth) / 2, secondY, Lettering, _titleScale);

            if (_value == null) return;
            float cursor = (CanvasWidth - _valueWidth) / 2;
            var accent = _emphasize ? Color.Lerp(Lettering, Highlight, light) : Lettering;
            if (!_countdown)
            {
                Text(_value, _body, cursor, _valueY, accent, _valueScale);
                return;
            }

            if (_atlas != null)
            {
                var point = origin + new Vector2(cursor, _valueY - ClockSize / 2f) * zoom;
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
                Text(glyph, _body, cursor + padding, _valueY, accent);
                cursor += slot;
            }
        }
    }
}
