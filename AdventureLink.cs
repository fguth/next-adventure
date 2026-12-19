using System;
using Blish_HUD;
using Blish_HUD.Controls;
using FieldUi;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Quoxdoo.UI;

namespace AdventureGuide
{
    // Text tabs, arrow icons and the illustrated waypoint action share hover and click behavior.
    internal sealed class AdventureLink : Control
    {
        internal string Caption { get; set; }
        internal bool Highlighted { get; set; }
        internal bool IsTextLink { get; set; }
        internal string Destination { get; set; }
        private string _pressedDestination;
        private readonly Texture2D _atlas;
        private readonly Rectangle _icon;
        private float _hover;

        internal AdventureLink(Container parent, Rectangle bounds, string caption, Action action,
            Texture2D atlas = null, Rectangle icon = default)
        {
            SpriteBatchParameters = new SpriteBatchParameters(transformMatrix: Matrix.Identity);
            Parent = parent;
            Location = bounds.Location;
            Size = bounds.Size;
            Caption = caption;
            _atlas = atlas;
            _icon = icon;
            LeftMouseButtonPressed += (s, e) => _pressedDestination = Destination;
            Click += (s, e) =>
            {
                // A press held across a change must never act on the next waypoint.
                if (Enabled && _pressedDestination == Destination) action();
                _pressedDestination = null;
            };
        }

        public override void DoUpdate(GameTime gameTime)
        {
            base.DoUpdate(gameTime);
            float step = (float)gameTime.ElapsedGameTime.TotalMilliseconds / 95;
            _hover = !Enabled ? 0 : MouseOver ? Math.Min(1, _hover + step) : Math.Max(0, _hover - step);
        }

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            float scale = GameService.Graphics.UIScaleMultiplier;
            var ivory = new Color(255, 249, 232);
            var idle = Highlighted ? FieldWindow.Gold : new Color(223, 224, 211);
            var color = !Enabled ? FieldWindow.Muted * .3f :
                Color.Lerp(idle, _icon == Rectangle.Empty ? Color.White : FieldWindow.Gold, _hover);
            if (_atlas != null && _icon != Rectangle.Empty)
            {
                int width = _icon.Width / 2, height = _icon.Height / 2;
                var rect = new Rectangle((Width - width) / 2, (Height - height) / 2, width, height);
                batch.DrawOnCtrl(this, _atlas, PixelText.Rect(this, rect, scale), _icon, color);
            }
            else
            {
                var area = PixelText.Bounds(this, scale);
                if (_atlas != null)
                {
                    var tint = !Enabled ? Color.White * .5f : Color.Lerp(new Color(217, 225, 223), Color.White, _hover);
                    batch.DrawOnCtrl(this, _atlas, area, new Rectangle(0, 632, 368, 72), tint);
                    area = PixelText.Rect(this, new Rectangle(36, 0, Width - 46, Height), scale);
                    if (Enabled) color = Color.Lerp(ivory, FieldWindow.Gold, _hover);
                }
                var font = PixelText.Fit(Caption, PixelText.Font(16, scale), area.Width - 4);
                if (IsTextLink)
                {
                    if (Enabled) color = Color.Lerp(new Color(152, 233, 220), ivory, _hover);
                    var size = font.MeasureString(Caption);
                    int y = Math.Min(area.Bottom - 1, area.Y + (area.Height + (int)size.Height) / 2);
                    batch.DrawOnCtrl(this, ContentService.Textures.Pixel,
                        new Rectangle(area.X, y, (int)size.Width, 1), color * (.65f + .35f * _hover));
                }
                PixelText.Draw(batch, this, Caption, font, area, color,
                    IsTextLink ? HorizontalAlignment.Left : HorizontalAlignment.Center);
            }

            if (Highlighted)
                batch.DrawOnCtrl(this, ContentService.Textures.Pixel,
                    PixelText.Rect(this, new Rectangle(7, Height - 2, Width - 14, 2), scale), FieldWindow.Gold);
        }
    }
}
