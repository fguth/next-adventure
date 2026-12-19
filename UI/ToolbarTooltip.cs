using System;
using Blish_HUD;
using Blish_HUD.Controls;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.BitmapFonts;

namespace Quoxdoo.UI
{
    // Blish provides the tooltip texture, pointer offset, edge placement and fade.
    // Its frame already adds 4 logical units above and to the left of this child.
    internal sealed class ToolbarTooltip : Control
    {
        private string _title, _details, _heading, _body;
        private BitmapFont _headingFont, _bodyFont;
        private float _scale;
        private int _maxWidth, _inset, _headingHeight, _bodyTop, _bodyHeight;

        internal ToolbarTooltip()
        {
            SpriteBatchParameters = new SpriteBatchParameters(transformMatrix: Matrix.Identity);
        }

        internal void SetText(string title, string details)
        {
            if (_title != title || _details != details)
            {
                _title = title;
                _details = details;
                _scale = 0;
            }
            Measure();
        }

        public override void DoUpdate(GameTime gameTime) => Measure();

        private void Measure()
        {
            float scale = GameService.Graphics.UIScaleMultiplier;
            int maxWidth = Math.Max(1, (int)(Math.Min(500, GameService.Graphics.SpriteScreen.Width - 16) * scale));
            if (_scale == scale && _maxWidth == maxWidth) return;
            _scale = scale;
            _maxWidth = maxWidth;
            _inset = (int)Math.Round(3 * scale);

            // Match the native menu's 15 px capital height at 1.215x.
            _headingFont = PixelText.Font(16, scale);
            _heading = PixelText.Wrap(_title, ref _headingFont, maxWidth, int.MaxValue);
            var heading = _headingFont.MeasureString(_heading);
            _headingHeight = (int)Math.Ceiling(heading.Height);
            _bodyTop = _headingHeight;
            _bodyHeight = 0;
            float width = heading.Width;
            if (!string.IsNullOrEmpty(_details))
            {
                _bodyFont = PixelText.Font(14, scale);
                _body = PixelText.Wrap(_details, ref _bodyFont, maxWidth, int.MaxValue);
                var body = _bodyFont.MeasureString(_body);
                width = Math.Max(width, body.Width);
                _bodyTop += (int)Math.Round(2 * scale);
                _bodyHeight = (int)Math.Ceiling(body.Height);
            }

            Size = new Point((int)Math.Ceiling((width + 2 * _inset) / scale),
                (int)Math.Ceiling((_inset + _bodyTop + _bodyHeight + 1) / scale));
        }

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            var area = PixelText.Bounds(this, _scale);
            // Menomonia includes space above its capitals. Leave more room
            // below the baseline for descenders and the one-pixel shadow.
            area.Offset(_inset, (int)Math.Round(1.5f * _scale));
            area.Height = _headingHeight;
            PixelText.Draw(batch, this, _heading, _headingFont, area, Color.White);
            if (_bodyHeight == 0) return;
            area.Y += _bodyTop;
            area.Height = _bodyHeight;
            PixelText.Draw(batch, this, _body, _bodyFont, area, new Color(222, 226, 229));
        }
    }
}
