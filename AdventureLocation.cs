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

        internal Activity Activity
        {
            set
            {
                _activity = value;
                _duration = value?.Minutes > 0 ? value.Duration.Substring(1) : value?.Detail ?? value?.Duration;
            }
        }

        internal AdventureLocation() =>
            SpriteBatchParameters = new SpriteBatchParameters(transformMatrix: Matrix.Identity);

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            if (_activity == null) return;
            float scale = GameService.Graphics.UIScaleMultiplier;
            var area = PixelText.Bounds(this, scale);
            var title = PixelText.Font(18, scale);
            var font = PixelText.Font(16, scale);
            PixelText.Draw(batch, this, _activity.Map, title, area, FieldWindow.Gold);
            int gap = (int)Math.Round(10 * scale);
            area.X += (int)title.MeasureString(_activity.Map).Width + gap;
            PixelText.Draw(batch, this, "•", font, area, FieldWindow.Muted * .65f);
            area.X += (int)font.MeasureString("•").Width + gap;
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
