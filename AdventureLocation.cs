using System;
using Blish_HUD;
using Blish_HUD.Controls;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.BitmapFonts;
using Quoxdoo.UI;

namespace AdventureGuide
{
    internal sealed class AdventureLocation : Control
    {
        private Activity _activity;
        private readonly Texture2D _atlas;
        private string _duration;
        private string _reset;
        private long _lastSecond = -1;

        internal Activity Activity
        {
            set
            {
                _activity = value;
                _duration = value?.Minutes > 0 ? value.Duration.Substring(1) : value?.Detail ?? value?.Duration;
            }
        }

        internal AdventureLocation(Texture2D atlas)
        {
            _atlas = atlas;
            SpriteBatchParameters = new SpriteBatchParameters(transformMatrix: Matrix.Identity);
        }

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            if (_activity == null) return;
            float scale = GameService.Graphics.UIScaleMultiplier;
            var area = PixelText.Bounds(this, scale);
            var font = PixelText.Font(16, scale);
            int end = area.Right;
            if (_activity.Category == Activity.Daily)
                end = DrawReset(batch, area, font, scale) - (int)(18 * scale);

            if (_atlas != null)
            {
                int side = (int)Math.Round(17 * scale);
                var pin = new Rectangle(area.X, area.Y + (area.Height - side) / 2, side, side);
                batch.DrawOnCtrl(this, _atlas, pin, AdventureArt.Pin, Color.White);
                area.X += (int)Math.Round(24 * scale);
            }
            var title = PixelText.Fit(_activity.Map, font, end - area.X - (int)(160 * scale));
            PixelText.Draw(batch, this, _activity.Map, title, area, Color.White);
            area.X += (int)(title.MeasureString(_activity.Map).Width + 16 * scale);
            PixelText.Draw(batch, this, "•", font, area, AdventureArt.Secondary);
            area.X += (int)(font.MeasureString("•").Width + 13 * scale);
            if (_activity.Minutes == 0)
            {
                var detail = PixelText.Fit(_duration, font, end - area.X);
                PixelText.Draw(batch, this, _duration, detail, area, AdventureArt.Secondary);
                return;
            }

            // Menomonia's tilde sits high. Center its ink on the first digit.
            var tilde = font.GetCharacterRegion('~');
            var number = font.GetCharacterRegion(_duration[0]);
            int offset = number.YOffset - tilde.YOffset + (number.Height - tilde.Height) / 2;
            var mark = area;
            mark.Y += offset;
            PixelText.Draw(batch, this, "~", font, mark, AdventureArt.Secondary);
            area.X += (int)font.MeasureString("~").Width + (int)Math.Round(2 * scale);
            PixelText.Draw(batch, this, _duration, font, area, AdventureArt.Secondary);
        }

        // Every daily shares the same deadline. Reserve one fixed set of digit
        // slots at the right of the location row, including on the Festivals tab.
        private int DrawReset(SpriteBatch batch, Rectangle area, BitmapFont font, float scale)
        {
            var now = DateTimeOffset.UtcNow;
            if (now.ToUnixTimeSeconds() != _lastSecond)
            {
                _lastSecond = now.ToUnixTimeSeconds();
                _reset = AdventurePlanner.ResetClock(now);
            }
            const string label = "Resets in";
            int right = area.Right;
            int width = (int)font.MeasureString("0").Width;
            for (int i = _reset.Length - 1; i >= 0; i--)
            {
                string glyph = AdventureArt.ClockGlyph(_reset[i]);
                area.Width = glyph == ":" ? (int)font.MeasureString(glyph).Width : width;
                right -= area.Width;
                area.X = right;
                PixelText.Draw(batch, this, glyph, font, area, AdventureArt.Secondary, HorizontalAlignment.Center);
            }
            area.Width = (int)font.MeasureString(label).Width;
            area.X = right - area.Width - (int)(6 * scale);
            PixelText.Draw(batch, this, label, font, area, AdventureArt.Secondary);
            return area.X;
        }
    }
}
