using UnityEngine;

namespace Crc3d3.Enhance
{
    /// <summary>
    /// 程序化生成 UI 纹理，不依赖任何外部资源。
    /// 圆角矩形按 9-slice 使用：纹理边长 = 2r + 3，样式 border = r + 1，中间留 1 像素拉伸区。
    /// </summary>
    internal static class TextureFactory
    {
        internal enum Round
        {
            All,
            Top,
            Bottom
        }

        internal static Texture2D Solid(Color color)
        {
            Texture2D texture = New(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>抗锯齿实心圆，用于开关滑块、滑条拇指。</summary>
        internal static Texture2D Circle(int size, Color color)
        {
            size = Mathf.Max(8, size);
            Texture2D texture = New(size, size);
            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            float radius = half - 0.5f;
            float radiusSqr = radius * radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int cover = 0;
                    for (int sy = 0; sy < 4; sy++)
                    {
                        for (int sx = 0; sx < 4; sx++)
                        {
                            float px = x + (sx + 0.5f) * 0.25f - half;
                            float py = y + (sy + 0.5f) * 0.25f - half;
                            if (px * px + py * py <= radiusSqr) cover++;
                        }
                    }
                    Color pixel = color;
                    pixel.a *= cover / 16f;
                    pixels[y * size + x] = pixel;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>
        /// 圆圈内的感叹号（关于页入口图标），白色 alpha 蒙版，使用时按 GUI.color 着色。
        /// 纯程序化绘制，不依赖字体/SVG/外部图片。
        /// </summary>
        internal static Texture2D AlertBadge(int size)
        {
            size = Mathf.Max(16, size);
            Texture2D texture = New(size, size);
            Color[] pixels = new Color[size * size];
            const int samples = 4;
            const float total = samples * samples;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int cover = 0;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float px = (x + (sx + 0.5f) / samples) / size - 0.5f;
                            float py = (y + (sy + 0.5f) / samples) / size - 0.5f;
                            if (InsideAlertBadge(px, py)) cover++;
                        }
                    }
                    pixels[y * size + x] = new Color(1f, 1f, 1f, cover / total);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static bool InsideAlertBadge(float x, float y)
        {
            float radius = Mathf.Sqrt(x * x + y * y);
            if (radius >= 0.40f && radius <= 0.47f) return true;
            if (Capsule(x, y, 0f, 0.03f, 0f, 0.27f, 0.045f)) return true;
            float dx = x;
            float dy = y + 0.23f;
            return dx * dx + dy * dy <= 0.06f * 0.06f;
        }

        private static bool Capsule(float px, float py, float ax, float ay, float bx, float by, float radius)
        {
            float vx = bx - ax;
            float vy = by - ay;
            float wx = px - ax;
            float wy = py - ay;
            float lengthSqr = vx * vx + vy * vy;
            float t = lengthSqr > 0f ? Mathf.Clamp01((wx * vx + wy * vy) / lengthSqr) : 0f;
            float dx = px - (ax + vx * t);
            float dy = py - (ay + vy * t);
            return dx * dx + dy * dy <= radius * radius;
        }

        /// <summary>圆角矩形（9-slice）。border 可指定 1 像素描边。</summary>
        internal static Texture2D Rounded(int radius, Color fill, Color border, Round round = Round.All,
            float borderWidth = 1f)
        {
            radius = Mathf.Max(1, radius);
            int size = radius * 2 + 3;
            Texture2D texture = New(size, size);
            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = x + 0.5f - half;
                    float cy = y + 0.5f - half;
                    float r = radius;
                    if (round == Round.Top && cy < 0f) r = 0f;
                    else if (round == Round.Bottom && cy > 0f) r = 0f;

                    float distance = RoundedBoxDistance(cx, cy, half, half, r);
                    float alpha = Mathf.Clamp01(0.5f - distance);
                    if (alpha <= 0f)
                    {
                        pixels[y * size + x] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }
                    float inner = Mathf.Clamp01(0.5f - (distance + borderWidth));
                    Color pixel = Color.Lerp(border, fill, inner);
                    pixel.a *= alpha;
                    pixels[y * size + x] = pixel;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>只有 1 像素描边、内部透明，用于最后覆盖一层干净的外框。</summary>
        internal static Texture2D Outline(int radius, Color color)
        {
            return Rounded(radius, new Color(0f, 0f, 0f, 0f), color);
        }

        private static float RoundedBoxDistance(float px, float py, float halfX, float halfY, float radius)
        {
            float qx = Mathf.Abs(px) - halfX + radius;
            float qy = Mathf.Abs(py) - halfY + radius;
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Min(Mathf.Max(qx, qy), 0f) + Mathf.Sqrt(ox * ox + oy * oy) - radius;
        }

        private static Texture2D New(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 0
            };
        }
    }
}
