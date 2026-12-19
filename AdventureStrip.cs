using System;
using Blish_HUD;
using Blish_HUD.Controls;
using FieldUi;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AdventureGuide
{
    // Keep one stationary clip rectangle and sprite batch. Moving a Blish
    // control for every poster forces layout and rounds each edge separately.
    internal sealed class AdventureStrip : Control
    {
        private readonly AdventureMotion _layout = new AdventureMotion();
        private readonly AdventureCard[] _cards = new AdventureCard[AdventureMotion.MaxVisible];
        private Entry[] _items = Array.Empty<Entry>();
        private int _first, _end;
        private double _elapsed;
        private string _pressed;
        internal bool Moving { get; private set; }

        internal AdventureStrip(Container parent, Point position, AdventureArt art, Action<Entry> choose)
        {
            SpriteBatchParameters = new SpriteBatchParameters(samplerState: SamplerState.LinearClamp,
                transformMatrix: Matrix.Identity);
            Location = position;
            Size = new Point(AdventureMotion.Rail, AdventureMotion.FocusHeight);
            for (int i = 0; i < _cards.Length; i++) _cards[i] = new AdventureCard(art);
            Parent = parent;
            LeftMouseButtonPressed += (s, e) => _pressed = AtPointer()?.Id;
            MouseLeft += (s, e) => _pressed = null;
            Click += (s, e) =>
            {
                var entry = AtPointer();
                if (entry != null && entry.Id == _pressed) choose(entry);
                _pressed = null;
            };
        }

        protected override CaptureType CapturesInput() => CaptureType.Mouse | CaptureType.MouseWheel;

        private Entry AtPointer()
        {
            var p = RelativeMousePosition;
            int index = _layout.Hit(_items.Length, p.X, p.Y);
            return index >= 0 ? _items[index] : null;
        }

        internal void ShowCards(Entry[] items, AdventureCarousel carousel, bool animate)
        {
            // Keep the slide across a clock refresh, but never reuse a
            // moving viewport after a tab, search or roster change.
            if (Moving && _items != items)
            {
                Moving = _items.Length == items.Length;
                for (int i = 0; Moving && i < items.Length; i++)
                    Moving = items[i].Id == _items[i].Id;
            }
            _items = items;
            if (animate || !Moving || !_layout.Targets(carousel))
            {
                _layout.Target(carousel, animate);
                Moving = animate;
                _elapsed = 0;
            }
            Arrange();
        }

        private void Arrange()
        {
            _layout.VisibleRange(_items.Length, out _first, out _end);
            for (int i = _first; i < _end; i++)
                _cards[i % _cards.Length].Present(_items[i], _layout, i);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            base.DoUpdate(gameTime);
            // Advance once per Blish update. A slow frame shouldn't consume
            // the entire transition or skip across several covers.
            double dt = Math.Min(40, gameTime.ElapsedGameTime.TotalMilliseconds);
            if (Moving)
            {
                _elapsed += dt;
                Moving = _layout.Advance(_elapsed);
                Arrange();
            }
            var over = MouseOver ? AtPointer() : null;
            for (int i = _first; i < _end; i++)
                _cards[i % _cards.Length].Hover(_items[i] == over, (float)dt);
        }

        protected override void Paint(SpriteBatch batch, Rectangle bounds)
        {
            var now = DateTimeOffset.UtcNow;
            var topLeft = AbsoluteBounds.Location;
            var origin = new Vector2(topLeft.X, topLeft.Y);
            float ui = GameService.Graphics.UIScaleMultiplier;
            float opacity = AbsoluteOpacity();
            for (int i = _first; i < _end; i++)
                _cards[i % _cards.Length].Paint(batch, origin, ui, opacity, now);
        }
    }
}
