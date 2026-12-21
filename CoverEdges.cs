using System;

namespace AdventureGuide
{
    // The portrait JPEGs are opaque. Feather just the outer strokes once when
    // uploading a cover so the silhouette scales with the same linear sampler.
    internal static class CoverEdges
    {
        internal const int Width = 512, Height = 768, Stride = Width * 4;

        internal static void Apply(byte[] pixels, string path)
        {
            // A repeatable outline for each painting, independent of carousel order.
            int seed = 0;
            foreach (char c in path) seed = unchecked(seed * 31 + c);
            var brush = new Random(seed);
            Stroke(pixels, brush, Width, 0, 4, Stride);
            Stroke(pixels, brush, Width, (Height - 1) * Stride, 4, -Stride);
            Stroke(pixels, brush, Height, 0, Stride, 4);
            Stroke(pixels, brush, Height, Stride - 4, Stride, -4);
        }

        private static void Stroke(byte[] pixels, Random brush, int length, int start, int along, int inward)
        {
            // Broad, uneven passes with finer breaks in the paint along the rim.
            var edge = new float[length];
            Variation(97, 3.7f);
            Variation(45, 4f);
            Variation(14, 1.9f);
            Variation(3, 1.3f);
            float left = brush.Next(8, 25), right = brush.Next(8, 25);
            // Enough for the longest edge's slant plus the deepest corner.
            var streaks = new float[128];
            for (int k = 0; k < streaks.Length; k++) streaks[k] = (float)brush.NextDouble() - .5f;
            for (int i = 0; i < length; i++)
            {
                float corner = Math.Max(0, Math.Max(left - i * .46f, right - (length - 1 - i) * .46f));
                float depth = Math.Max(4, 8.5f + edge[i] + corner);
                // Drag narrow streaks along the direction of the stroke.
                float slant = 4 + i / 19f + edge[i] * .20f;
                int tip = (int)slant;
                float mix = slant - tip;
                int p = start + i * along;
                for (int d = 0; d < depth + 8; d++, p += inward)
                {
                    float grain = streaks[tip + d] * (1 - mix) + streaks[tip + d + 1] * mix;
                    float coverage = (d - depth) / 6 + .5f + grain * 1.18f;
                    if (coverage > -.15f) coverage += (float)brush.NextDouble() * .46f - .23f;
                    if (coverage >= 1) continue;
                    // Premultiply all channels, including any overlap at a corner.
                    int alpha = d == 0 ? 0 : Math.Max(0, (int)(coverage * 255));
                    for (int k = p; k < p + 4; k++)
                        pixels[k] = (byte)((pixels[k] * alpha + 127) / 255);
                }
            }

            void Variation(int span, float amplitude)
            {
                float a = Offset();
                for (int pos = 0; pos < length; pos += span)
                {
                    float b = Offset();
                    for (int j = 0; j < span && pos + j < length; j++)
                        edge[pos + j] += a + (b - a) * j / span;
                    a = b;
                }
                float Offset() => amplitude * (float)(2 * brush.NextDouble() - 1);
            }
        }
    }
}
