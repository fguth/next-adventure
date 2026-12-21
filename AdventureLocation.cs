using System;
using Blish_HUD;
using Blish_HUD.Controls;
using FieldUi;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Quoxdoo.UI;

namespace AdventureGuide
{
    internal sealed class AdventureLocation : Control
    {
        private Activity _activity;
        private string _duration;
        private readonly Texture2D _ink;

        internal Activity Activity
        {
            set
            {
                _activity = value;
                _duration = value?.Minutes > 0 ? value.Duration.Substring(1) : value?.Detail ?? value?.Duration;
            }
        }

        internal AdventureLocation(Texture2D ink)
        {
            _ink = ink;
            SpriteBatchParameters = new SpriteBatchParameters(transformMatrix: Matrix.Identity);
        }

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            if (_activity == null) return;
            float scale = GameService.Graphics.UIScaleMultiplier;
            var area = PixelText.Bounds(this, scale);
            var title = PixelText.Font(24, scale, true);
            var font = PixelText.Font(16, scale);
            PixelText.Draw(batch, this, _activity.Map, title, area, AdventureArt.Parchment);
            int end = area.Right;
            area.X += (int)(title.MeasureString(_activity.Map).Width + 16 * scale);
            if (_activity.Detail != null)
            {
                PixelText.Draw(batch, this, "•", font, area, FieldWindow.Muted);
                area.X += (int)(font.MeasureString("•").Width + 13 * scale);
                PixelText.Draw(batch, this, _duration, PixelText.Fit(_duration, font, end - area.X), area, AdventureArt.Aqua);
                return;
            }
            if (_ink != null)
            {
                int side = (int)Math.Round(16 * scale);
                batch.DrawOnCtrl(this, _ink, new Rectangle(area.X, area.Y + (area.Height - side) / 2, side, side),
                    AdventureArt.Hourglass, AdventureArt.Brass);
                area.X += (int)Math.Round(22 * scale);
            }
            if (_activity.Minutes == 0)
            {
                PixelText.Draw(batch, this, _duration, font, area, FieldWindow.Muted);
                return;
            }

            // Menomonia's tilde sits high. Center its ink on the first digit.
            var tilde = font.GetCharacterRegion('~');
            var number = font.GetCharacterRegion(_duration[0]);
            int offset = number.YOffset - tilde.YOffset + (number.Height - tilde.Height) / 2;
            var mark = area;
            mark.Y += offset;
            PixelText.Draw(batch, this, "~", font, mark, FieldWindow.Muted);
            area.X += (int)font.MeasureString("~").Width + (int)Math.Round(2 * scale);
            PixelText.Draw(batch, this, _duration, font, area, FieldWindow.Muted);
        }
    }
}
