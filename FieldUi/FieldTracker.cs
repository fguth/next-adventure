using System;
using Blish_HUD;
using Blish_HUD.Controls;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.BitmapFonts;
using Quoxdoo.UI;

namespace FieldUi
{
    // A pin stays out of the mouse's way. Its arrow is relative to the camera
    // and is drawn only when the target and the player share a known map.
    internal sealed class FieldTracker : Control
    {
        private readonly int _top;
        private string _title, _detail, _wrapped;
        private BitmapFont _detailFont;
        private Point _wrapSize;
        private float _wrapScale;
        private float? _angle;

        public FieldTracker(int top)
        {
            _top = top;
            SpriteBatchParameters = new SpriteBatchParameters(transformMatrix: Matrix.Identity);
            Visible = false;
            Size = new Point(480, 76);
            Parent = GameService.Graphics.SpriteScreen;
        }

        protected override CaptureType CapturesInput() => CaptureType.None;

        internal void Set(string title, string detail, float? angle)
        {
            _title = title;
            if (detail != _detail) _wrapped = null;
            _detail = detail;
            _angle = angle;
            Location = new Point((GameService.Graphics.SpriteScreen.Width - Width) / 2, _top);
            Visible = true;
        }

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            float scale = GameService.Graphics.UIScaleMultiplier;
            bounds = PixelText.Bounds(this, scale);
            var pixel = ContentService.Textures.Pixel;
            batch.DrawOnCtrl(this, pixel, bounds, new Color(8, 16, 17, 208));
            batch.DrawOnCtrl(this, pixel, PixelText.Rect(this, new Rectangle(0, 0, 2, Height), scale), FieldWindow.Gold);
            int left = 12;
            if (_angle.HasValue)
            {
                // Two strokes form a chevron pointing along the bearing.
                float a = _angle.Value;
                int x = bounds.X + (int)Math.Round((26 + Math.Sin(a) * 9) * scale);
                int y = bounds.Y + (int)Math.Round((Height / 2f - Math.Cos(a) * 9) * scale);
                var stroke = new Rectangle(x, y, (int)Math.Round(4 * scale), (int)Math.Round(20 * scale));
                for (int side = -1; side <= 1; side += 2)
                    batch.DrawOnCtrl(this, pixel, stroke, null, FieldWindow.Gold, a + side * .55f, new Vector2(.5f, 0));
                left = 51;
            }
            var top = PixelText.Rect(this, new Rectangle(left, 2, Width - left - 9, 23), scale);
            var font = PixelText.Fit(_title, PixelText.Font(16, scale), top.Width);
            PixelText.Draw(batch, this, _title, font, top, FieldWindow.Gold);
            var area = PixelText.Rect(this, new Rectangle(left, 24, Width - left - 9, Height - 26), scale);
            // A changed HUD scale or a newly visible arrow changes the available pixels.
            if (_wrapped == null || _wrapScale != scale || _wrapSize != area.Size)
            {
                _wrapScale = scale;
                _wrapSize = area.Size;
                _detailFont = PixelText.Font(14, scale);
                _wrapped = PixelText.Wrap(_detail, ref _detailFont, area.Width, area.Height);
            }
            PixelText.Draw(batch, this, _wrapped, _detailFont, area, Color.White);
        }
    }
}
