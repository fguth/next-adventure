using System;
using static FieldUi.PackageTests;

namespace AdventureGuide
{
    internal static class CarouselTests
    {
        private static void CheckEdges()
        {
            const int w = CoverEdges.Width, h = CoverEdges.Height;
            var pixels = new byte[h * CoverEdges.Stride];
            void Paint(string id)
            {
                Array.Fill(pixels, (byte)255);
                CoverEdges.Apply(pixels, id);
            }
            Paint("covers/the_shatterer.jpg");
            var first = (byte[])pixels.Clone();
            Paint("covers/daily-fishing.jpg");
            Require(!pixels.AsSpan().SequenceEqual(first), "Identical brush marks across covers");
            Paint("covers/the_shatterer.jpg");
            Require(pixels.AsSpan().SequenceEqual(first), "Cover changed after reloading");
            int translucent = 0;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int p = (y * w + x) * 4;
                byte a = pixels[p + 3];
                int inset = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
                if (inset == 0) Require(a == 0, "Visible rectangular cutoff");
                if (inset >= 48) Require(a == 255, "Edge encroaches on the illustration");
                if (y > 100 && y < h - 100 && inset >= 28) Require(a == 255, "Edge reaches the caption");
                Require(pixels[p] == a && pixels[p + 1] == a && pixels[p + 2] == a,
                    "Stray color outside a premultiplied brush stroke");
                if (a > 0 && a < 255) translucent++;
            }
            Require(translucent > w + h, "Missing feathered edges");
        }

        internal static void Run()
        {
            CheckEdges();
            Require(AdventureMotion.Rail == 788 && AdventureMotion.Width * 3 == AdventureMotion.Height * 2 &&
                AdventureMotion.FocusWidth * 3 == AdventureMotion.FocusHeight * 2 &&
                AdventureMotion.FocusWidth > AdventureMotion.Width,
                "Keep the original rail width and both portrait aspect ratios");
            var cards = new AdventureCarousel();
            for (int count = 0; count <= AdventureCatalog.All.Length; count++)
            {
                cards.Reset();
                cards.Refresh(count, -1);
                cards.Step(-1);
                Require(cards.Count == count && cards.First == 0 && cards.Selected == (count == 0 ? -1 : 0) &&
                    !cards.CanGoBack && cards.CanGoForward == (count > 1), $"Left endpoint for {count}");
                for (int slot = 0; slot < AdventureCarousel.Capacity; slot++)
                    Require(cards.IndexAt(slot) == (slot < count ? slot : -1), $"Slot {slot} of {count}");
                for (int i = 1; i < count; i++)
                {
                    cards.Step(1);
                    Require(cards.Selected == i && cards.CanGoBack && cards.CanGoForward == (i < count - 1),
                        $"Advance to {i} of {count}");
                    if (i < count - 1) Require(cards.IndexAt(1) == i, "Center an intermediate card");
                }
                cards.Step(1);
                Require(cards.Selected == count - 1 && !cards.CanGoForward && cards.First == Math.Max(0, count - 3),
                    $"Right endpoint for {count}");
                for (int i = count - 2; i >= 0; i--)
                {
                    cards.Step(-1);
                    Require(cards.Selected == i && cards.First == Math.Max(0, i - 1), $"Back to {i} of {count}");
                }
            }

            cards.Reset();
            cards.Refresh(9, -1);
            Require(!cards.Scroll(120) && !cards.Scroll(-60) && cards.Scroll(-60) && cards.Selected == 1,
                "Accumulate small wheel deltas and respect the left edge");
            Require(!cards.Scroll(-90) && !cards.Scroll(60) && cards.Scroll(60) && cards.Selected == 0,
                "Reset accumulated wheel input on a reversal");
            cards.Scroll(-60);
            cards.ResetWheel();
            Require(!cards.Scroll(-60) && cards.Selected == 0, "Do not carry wheel input across visits");
            cards.Select(2);
            cards.Select(9);
            Require(cards.First == 1 && cards.Selected == 2, "Center an outer cover and ignore invalid clicks");
            cards.Step(1);
            Require(cards.First == 2 && cards.IndexAt(1) == cards.Selected && cards.Selected == 3,
                "One step from the right card moves the row once");
            cards.Step(-1);
            Require(cards.First == 1 && cards.Selected == 2, "Recenter on reversing direction");
            cards.Select(1);
            Require(cards.First == 0 && cards.Selected == 1, "Click left to return to the first group");
            cards.Refresh(9, 4);
            Require(cards.First == 3 && cards.Selected == 4, "Keep selection centered when re-ranked");
            cards.Step(-1);
            Require(cards.First == 2 && cards.Selected == 3, "One step back moves the row once");
            cards.Refresh(7, 6);
            Require(cards.First == 4 && cards.Selected == 6 && !cards.CanGoForward, "Clamp at the right edge");
            Require(!cards.Scroll(-120) && cards.Selected == 6, "Wheel at the right edge cannot wrap");
            cards.Refresh(7, 1);
            Require(cards.First == 0 && cards.Selected == 1, "Clamp at the left edge");
            cards.Refresh(7, 4);
            cards.Refresh(7, -1);
            Require(cards.First == 3 && cards.Selected == 3, "Keep position after removing a selection");
            cards.Refresh(5, -1);
            Require(cards.First == 2 && cards.Selected == 2, "Avoid empty slots when results shrink");
            cards.Refresh(2, 1);
            Require(cards.First == 0 && cards.Selected == 1 && cards.IndexAt(2) == -1, "Shrink to a short row");
            cards.Refresh(8, 6);
            Require(cards.First == 5 && cards.Selected == 6, "Restore the selected slot when results grow");
            cards.Reset();
            Require(cards.Count == 0 && cards.Selected == -1 && cards.First == 0 &&
                !cards.CanGoBack && !cards.CanGoForward, "Reset the carousel when the result set is empty");
            CheckMotion();
            CheckLiveGrowth();
            CheckDetails();
        }

        private static void CheckLiveGrowth()
        {
            var cards = new AdventureCarousel();
            var motion = new AdventureMotion();
            int bundled = AdventureCatalog.All.Length, expanded = bundled + 200;
            cards.Refresh(bundled, bundled - 3);
            motion.Target(cards, false);
            cards.Step(1);
            motion.Target(cards, true);
            Require(motion.Advance(50), "Start a slide near the end of the bundled row");
            int first = cards.First;
            float focus = motion.Weight(cards.Selected);
            double left = motion.Left;

            cards.Refresh(expanded, cards.Selected);
            Require(cards.First == first && !motion.Targets(cards),
                "Refresh the layout for new cards even when the target stays put");
            motion.Target(cards, true);
            int last = expanded - 1;
            Require(motion.Left == left && motion.Weight(cards.Selected) == focus &&
                motion.CenterX(last) > AdventureMotion.Rail && motion.Weight(last) == 0,
                "Preserve the painted slide and lay out appended cards before the next frame");
            cards.Select(last);
            motion.Target(cards, true);
            motion.Advance(400);
            motion.VisibleRange(expanded, out int start, out int end);
            Require(start == expanded - AdventureCarousel.Capacity && end == expanded &&
                motion.Hit(expanded, motion.CenterX(last), AdventureMotion.FocusHeight / 2) == last &&
                motion.Weight(last) == 1, "Reach and select the last live card");

            cards.Refresh(bundled, 0);
            motion.Target(cards, false);
            cards.Refresh(expanded, 0);
            motion.Target(cards, true);
            Require(motion.Weight(last) == 0 && motion.Weight(0) == 1,
                "A returning row must not inherit focus from removed cards");
        }

        private static void CheckDetails()
        {
            foreach (int frame in new[] { 4, 8, 16, 33, 40 })
            {
                var details = new AdventureDetails();
                details.Select("first");
                Require(details.Ready && details.Opacity == 1 && !details.Moving, "First footer must be visible");
                details.PressMap();
                Require(details.ReleaseMap() && !details.ReleaseMap(), "One map request per button click");
                details.PressMap();
                details.Select("second");
                Require(!details.Ready, "Old link still actionable");
                int swaps = 0;
                for (int elapsed = 0; elapsed < AdventureMotion.DurationMs; elapsed += frame)
                {
                    var before = details.Opacity;
                    if (details.Advance(frame))
                    {
                        swaps++;
                        Require(!details.Ready && details.Opacity < .3f, "Footer changed while visible");
                    }
                    else Require(details.Displayed == "first" ? details.Opacity <= before : details.Opacity >= before,
                        "Footer brightness reversed");
                    Require(!details.Ready || details.Displayed == "second", "Stale waypoint");
                }
                Require(swaps == 1 && details.Ready && !details.Moving && details.Opacity == 1, "Incomplete fade");
                Require(!details.ReleaseMap(), "Releasing a held button must not open the next card's waypoint");
                details.Select("third");
                details.Advance(38);
                details.PressMap();
                float level = details.Opacity;
                details.Select("second");
                Require(details.Opacity == level && !details.Advance(20) && details.Opacity > level, "Reversal jumped");
                Require(!details.ReleaseMap(), "A press during a transition cannot target the restored card");
                details.Select("third");
                details.Advance(10);
                details.Select("fourth");
                Require(details.Advance(70) && details.Displayed == "fourth", "Rendered an intermediate waypoint");
                details.Select(null);
                Require(!details.Ready && !details.Moving && details.Displayed == null, "Empty filter kept a waypoint");
            }
        }

        private static void CheckMotion()
        {
            var cards = new AdventureCarousel();
            var motion = new AdventureMotion();
            const int duration = AdventureMotion.DurationMs;
            cards.Refresh(5, -1);
            motion.Target(cards, false);
            float left = motion.CenterX(0), middle = AdventureMotion.Rail / 2f;
            Require(left == motion.HalfWidth(0) && 2 * motion.HalfHeight(0) == AdventureMotion.FocusHeight &&
                2 * motion.HalfWidth(1) == AdventureMotion.Width, "Open with the first cover enlarged and flush left");

            cards.Select(1);
            motion.Target(cards, true);
            Require(motion.Advance(0) && motion.Weight(0) == 1 && motion.Weight(1) == 0, "Start at the painted sizes");
            float previous = motion.HalfWidth(1);
            for (int ms = 1; ms < duration / 2; ms++)
            {
                motion.Advance(ms);
                var size = motion.HalfWidth(1);
                Require(size > previous && motion.CenterX(1) > middle && motion.HalfHeight(1) == 1.5f * size,
                    "Continuous movement with a single scale for both axes");
                CheckSpacing();
                previous = size;
            }
            Require(!motion.Advance(duration) && motion.CenterX(0) == motion.HalfWidth(0) && motion.CenterX(1) == middle &&
                2 * motion.HalfWidth(1) == AdventureMotion.FocusWidth && 2 * motion.HalfHeight(0) == AdventureMotion.Height,
                "Finish resizing with both edges flush");

            cards.Step(1);
            motion.Target(cards, true);
            Require(motion.Advance(16) && motion.Left > .025 && motion.Left < .05,
                "Respond on the first frame with a gentle lead-in");
            motion.Advance(duration / 2d);
            double interrupted = motion.Left;
            float focus = motion.Weight(2);
            CheckSpacing();
            cards.Step(-1);
            motion.Target(cards, true);
            Require(motion.Advance(0) && motion.Left == interrupted && motion.Weight(2) == focus,
                "Reverse from the current position and sizes");
            Require(motion.Advance(duration / 2d) && motion.Left > 0 && motion.Left < interrupted / 2 &&
                motion.Weight(2) < focus / 2,
                "Reverse smoothly toward the previous cover");
            Require(!motion.Advance(duration + 1) && motion.Left == 0 && motion.CenterX(1) == middle &&
                motion.Weight(1) == 1 && motion.Weight(2) == 0, "Settle exactly even on a late frame");

            foreach (int index in new[] { 2, 3, 4, 3, 2, 1, 0, 1, 2, 0 })
            {
                var x = motion.CenterX(index);
                cards.Select(index);
                motion.Target(cards, true);
                motion.Advance(0);
                Require(x == motion.CenterX(index), "Jump on rapid retarget");
                double start = motion.Left;
                for (int ms = 1; ms <= 46; ms++)
                {
                    motion.Advance(ms);
                    Require(motion.Left >= Math.Min(start, cards.First) - .0001 &&
                        motion.Left <= Math.Max(start, cards.First) + .0001, "Slide overshoot");
                    CheckSpacing();
                }
            }
            Require(!motion.Advance(400) && motion.Left == 0 && motion.Weight(0) == 1,
                "Returning to a moving cover keeps its selection");

            cards.Refresh(AdventureCatalog.All.Length, 1);
            motion.Target(cards, false);
            cards.Step(1);
            motion.Target(cards, true);
            double last = 0;
            for (int ms = 16; ms <= duration + 16; ms += 16)
            {
                motion.Advance(ms);
                Require(motion.Left >= last && motion.Left - last < .105, "Uneven 60 fps pan");
                last = motion.Left;
            }
            for (int i = 0; i < 18; i++)
            {
                cards.Step(i < 9 ? 1 : -1);
                motion.Target(cards, true);
                for (int ms = 0; ms <= 20; ms += 2)
                {
                    motion.Advance(ms);
                    CheckSpacing();
                }
            }

            void CheckSpacing()
            {
                motion.VisibleRange(cards.Count, out int first, out int end);
                Require(end - first <= AdventureMotion.MaxVisible, "Not enough poster slots");
                float total = 0;
                for (int i = 0; i < cards.Count; i++)
                {
                    total += motion.Weight(i);
                    float x = motion.CenterX(i), half = motion.HalfWidth(i);
                    bool visible = x + half > 0 && x - half < AdventureMotion.Rail;
                    Require(visible == (i >= first && i < end), "Partially visible cover dropped");
                    if (x > 0 && x < AdventureMotion.Rail)
                        Require(motion.Hit(cards.Count, x, AdventureMotion.FocusHeight / 2) == i,
                            "Moving hit box lost its center");
                    Require(motion.Hit(cards.Count, x + half + 4, AdventureMotion.FocusHeight / 2) < 0,
                        "Gap picked an unrelated cover");
                    if (i == 0) continue;
                    float gap = motion.CenterX(i) - motion.HalfWidth(i) -
                        motion.CenterX(i - 1) - motion.HalfWidth(i - 1);
                    Require(Math.Abs(gap - AdventureMotion.Gap) < .001, "Uneven gap while sliding");
                }
                Require(Math.Abs(total - 1) < .0001, "Lost focus width during a slide");
            }
        }
    }
}
