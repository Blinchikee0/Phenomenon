using System.Collections.Generic;
using UnityEngine;

namespace Phenomenon
{
    /// <summary>Процедурные текстуры: бумага, окна, ковровая дорожка, карта Казахстана, сепия.</summary>
    public static class Tex
    {
        public static Texture2D Make(int w, int h, Color[] px, TextureWrapMode wrap = TextureWrapMode.Repeat)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = wrap, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        static Texture2D softDot;
        /// <summary>Мягкая круглая точка для частиц.</summary>
        public static Texture2D SoftDot()
        {
            if (softDot) return softDot;
            int n = 64;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                px[y * n + x] = new Color(1, 1, 1, a);
            }
            softDot = Make(n, n, px, TextureWrapMode.Clamp);
            return softDot;
        }

        public static Texture2D Paper(int w, int h, Color c, float noise = 0.08f, int seed = 1)
        {
            var px = new Color[w * h];
            float o = seed * 17.3f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float n = Mathf.PerlinNoise(o + x * 0.04f, y * 0.04f) * 0.6f + Mathf.PerlinNoise(x * 0.35f, o + y * 0.35f) * 0.4f;
                px[y * w + x] = Shade(c, 1f - noise + n * noise * 2f);
            }
            return Make(w, h, px);
        }

        /// <summary>Одна ячейка фасада с окном (тайлится материалом).</summary>
        public static Texture2D Window(Color wall, Color glass, Color frame, bool lit = false)
        {
            int w = 64, h = 64;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = Shade(wall, 0.95f + Mathf.PerlinNoise(x * 0.2f, y * 0.2f) * 0.1f);
                bool inWin = x >= 18 && x < 46 && y >= 12 && y < 50;
                bool inFrame = x >= 16 && x < 48 && y >= 10 && y < 52;
                if (inFrame) c = frame;
                if (inWin)
                {
                    c = lit ? Color.Lerp(glass, Pal.LightWarm, 0.6f) : Color.Lerp(glass, Color.white, (y - 12) / 120f);
                    if (x == 31 || x == 32 || y == 36 || y == 37) c = frame;
                }
                if (y >= 6 && y < 10 && x >= 14 && x < 50) c = Shade(wall, 0.75f);
                px[y * w + x] = c;
            }
            return Make(w, h, px);
        }

        /// <summary>Фасад целиком: cols×rows окон, часть горит тёплым светом (карта свечения — в emission).</summary>
        public static Texture2D Facade(Color wall, Color glass, Color frame, int cols, int rows, int seed, float litFrac, out Texture2D emission)
        {
            const int C = 48;
            int w = cols * C, h = rows * C;
            var px = new Color[w * h];
            var em = new Color[w * h];
            var rnd = new System.Random(seed);
            var lit = new bool[cols * rows];
            var tint = new float[cols * rows];
            var curtain = new int[cols * rows];
            for (int i = 0; i < lit.Length; i++)
            {
                lit[i] = rnd.NextDouble() < litFrac;
                tint[i] = 0.75f + (float)rnd.NextDouble() * 0.5f;
                curtain[i] = rnd.Next(4); // 0 — нет, 1 — тюль, 2 — шторы по бокам, 3 — задёрнуто наполовину
            }
            Color warm = new Color(1f, 0.78f, 0.45f), warmDeep = new Color(0.9f, 0.55f, 0.28f);
            Color tulle = Color.Lerp(glass, new Color(0.86f, 0.86f, 0.82f), 0.55f);
            float o = seed * 3.1f;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int cx = x % C, cy = y % C, id = (y / C) * cols + x / C;
                Color c = Shade(wall, 0.93f + Mathf.PerlinNoise(o + x * 0.08f, y * 0.08f) * 0.1f + Mathf.PerlinNoise(x * 0.6f, o + y * 0.6f) * 0.04f);
                // потёки и копоть под карнизами
                c = Shade(c, 1f - Mathf.Clamp01(Mathf.PerlinNoise(x * 0.05f + o, 3f) - 0.55f) * 0.25f * (cy / (float)C));
                Color e = Color.black;
                bool inFrame = cx >= 11 && cx < 37 && cy >= 7 && cy < 42;
                bool inWin = cx >= 13 && cx < 35 && cy >= 9 && cy < 40;
                if (cy >= 4 && cy < 7 && cx >= 9 && cx < 39) c = Shade(wall, 0.72f);
                if (cy >= 42 && cy < 45 && cx >= 10 && cx < 38) c = Color.Lerp(wall, frame, 0.6f);
                if (inFrame) c = frame;
                if (inWin)
                {
                    float v = (cy - 9) / 31f, u = (cx - 13) / 22f;
                    bool side = u < 0.22f || u > 0.78f;
                    if (lit[id])
                    {
                        Color g = Color.Lerp(warmDeep, warm, v * 0.6f + 0.3f) * tint[id];
                        float k = 1f;
                        if (curtain[id] == 2 && side) k = 0.45f;
                        else if (curtain[id] == 1) k = 0.8f;
                        else if (curtain[id] == 3 && v > 0.55f) k = 0.35f;
                        c = Shade(g, 0.6f + k * 0.4f);
                        e = g * k;
                    }
                    else
                    {
                        // отражение пасмурного неба + тюль у части окон
                        c = Color.Lerp(glass, Color.white, v * 0.22f + Mathf.PerlinNoise(x * 0.15f, y * 0.4f) * 0.06f);
                        if (curtain[id] == 1) c = Color.Lerp(c, tulle, 0.6f);
                        else if (curtain[id] == 2 && side) c = Color.Lerp(c, new Color(0.45f, 0.18f, 0.16f), 0.55f);
                    }
                    if (cx == 23 || cx == 24 || cy == 29 || cy == 30) { c = frame; e = Color.black; }
                }
                px[y * w + x] = c;
                em[y * w + x] = e;
            }
            emission = Make(w, h, em, TextureWrapMode.Clamp);
            return Make(w, h, px, TextureWrapMode.Clamp);
        }

        /// <summary>Ковровая дорожка: красная с зелёными каймами (тайлится по V).</summary>
        public static Texture2D Carpet(Color main, Color border)
        {
            int w = 64, h = 64;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                Color c = main;
                if (u < 0.12f || u > 0.88f) c = border;
                else if ((u > 0.15f && u < 0.18f) || (u > 0.82f && u < 0.85f)) c = Pal.Cream;
                else if (((y / 8) % 2 == 0) && Mathf.Abs(u - 0.5f) < 0.04f) c = Shade(main, 0.75f);
                px[y * w + x] = Shade(c, 0.92f + Mathf.PerlinNoise(x * 0.5f, y * 0.5f) * 0.16f);
            }
            return Make(w, h, px);
        }

        /// <summary>Страница с машинописными строками.</summary>
        public static Texture2D Page(int seed, bool torn = true)
        {
            int w = 96, h = 128;
            var px = new Color[w * h];
            var rnd = new System.Random(seed);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = Shade(Pal.Cream, 0.92f + Mathf.PerlinNoise(x * 0.1f + seed, y * 0.1f) * 0.12f);
                int line = (h - 1 - y - 14) / 7;
                bool lineRow = y < h - 14 && y > 12 && (h - 1 - y - 14) % 7 < 2;
                if (lineRow && x > 10 && x < 86 - (line * 13 % 23)) c = Shade(Pal.Ink, 1.3f);
                if (torn && (x + rnd.Next(0, 3) > w - 6 - (int)(Mathf.PerlinNoise(y * 0.15f, seed) * 8))) c = Shade(Pal.PaperDark, 0.7f);
                px[y * w + x] = c;
            }
            return Make(w, h, px, TextureWrapMode.Clamp);
        }

        /// <summary>Плакат: фон, диагональ, звезда.</summary>
        public static Texture2D Poster(Color bg, Color band, Color star, int seed)
        {
            int w = 96, h = 128;
            var px = new Color[w * h];
            var starPts = new List<Vector2>();
            for (int i = 0; i < 10; i++)
            {
                float r = i % 2 == 0 ? 22 : 9;
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                starPts.Add(new Vector2(48 + Mathf.Cos(a) * r, 82 + Mathf.Sin(a) * r));
            }
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = bg;
                float d = (x - y * 0.6f) + seed * 7 % 20;
                if (d > -10 && d < 16) c = band;
                if (Inside(starPts, new Vector2(x, y))) c = star;
                if (y < 30 && y > 14 && x > 10 && x < 86 && (x / 4) % 2 == 0 && y % 6 < 3) c = Pal.Cream;
                if (x < 3 || x >= w - 3 || y < 3 || y >= h - 3) c = Pal.Cream;
                px[y * w + x] = Shade(c, 0.94f + Mathf.PerlinNoise(x * 0.3f, y * 0.3f + seed) * 0.1f);
            }
            return Make(w, h, px, TextureWrapMode.Clamp);
        }

        // ---------- Карта ----------
        public const float LonMin = 45f, LonMax = 88f, LatMin = 39f, LatMax = 56f;

        public static readonly Vector2[] KZ =
        {
            new Vector2(46.6f, 48.5f), new Vector2(47.0f, 50.0f), new Vector2(48.7f, 50.6f), new Vector2(50.8f, 51.6f),
            new Vector2(54.5f, 51.0f), new Vector2(58.0f, 51.1f), new Vector2(61.0f, 50.8f), new Vector2(61.6f, 52.0f),
            new Vector2(60.8f, 53.0f), new Vector2(62.0f, 54.0f), new Vector2(65.5f, 54.6f), new Vector2(69.0f, 55.4f),
            new Vector2(71.0f, 54.2f), new Vector2(73.5f, 54.0f), new Vector2(76.8f, 54.4f), new Vector2(77.8f, 53.3f),
            new Vector2(80.0f, 50.9f), new Vector2(83.0f, 51.0f), new Vector2(85.0f, 49.8f), new Vector2(87.3f, 49.1f),
            new Vector2(85.5f, 47.2f), new Vector2(83.0f, 47.2f), new Vector2(82.2f, 45.3f), new Vector2(80.0f, 45.0f),
            new Vector2(80.2f, 42.8f), new Vector2(78.0f, 42.8f), new Vector2(74.5f, 43.2f), new Vector2(71.0f, 42.4f),
            new Vector2(69.0f, 41.0f), new Vector2(68.0f, 41.0f), new Vector2(66.0f, 42.9f), new Vector2(64.0f, 43.6f),
            new Vector2(62.0f, 43.5f), new Vector2(58.5f, 45.5f), new Vector2(56.0f, 45.0f), new Vector2(55.9f, 41.3f),
            new Vector2(53.0f, 42.2f), new Vector2(52.5f, 41.8f), new Vector2(52.8f, 42.8f), new Vector2(51.3f, 43.2f),
            new Vector2(50.3f, 44.5f), new Vector2(51.3f, 45.3f), new Vector2(53.0f, 45.3f), new Vector2(53.2f, 46.6f),
            new Vector2(51.0f, 47.0f), new Vector2(49.0f, 46.4f)
        };

        static readonly Vector2[] Caspian =
        {
            new Vector2(49.0f, 46.4f), new Vector2(51.0f, 47.0f), new Vector2(53.2f, 46.6f), new Vector2(53.0f, 45.3f),
            new Vector2(51.3f, 45.3f), new Vector2(50.3f, 44.5f), new Vector2(51.3f, 43.2f), new Vector2(52.8f, 42.8f),
            new Vector2(52.5f, 41.8f), new Vector2(53.0f, 40.5f), new Vector2(53.5f, 38.0f), new Vector2(49.0f, 38.0f),
            new Vector2(48.5f, 41.0f), new Vector2(47.5f, 43.0f), new Vector2(47.2f, 44.5f), new Vector2(47.5f, 45.6f)
        };

        static readonly Vector2[] Aral =
        {
            new Vector2(58.3f, 45.5f), new Vector2(59.5f, 46.6f), new Vector2(61.0f, 46.7f), new Vector2(61.7f, 45.5f),
            new Vector2(61.0f, 44.2f), new Vector2(59.8f, 43.6f), new Vector2(58.5f, 44.0f)
        };

        static readonly Vector2[] Balkhash =
        {
            new Vector2(73.5f, 46.2f), new Vector2(75.0f, 46.7f), new Vector2(77.0f, 46.9f), new Vector2(79.0f, 46.6f),
            new Vector2(79.2f, 46.3f), new Vector2(77.0f, 46.45f), new Vector2(75.0f, 46.25f), new Vector2(74.0f, 45.7f)
        };

        public static Vector2 GeoToUV(float lon, float lat) =>
            new Vector2((lon - LonMin) / (LonMax - LonMin), (lat - LatMin) / (LatMax - LatMin));

        public static bool Inside(IList<Vector2> poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                    c = !c;
            }
            return c;
        }

        static readonly Dictionary<bool, Texture2D> mapCache = new Dictionary<bool, Texture2D>();

        /// <summary>Карта КазССР (modern=false) или современного Казахстана (modern=true).</summary>
        public static Texture2D Map(bool modern)
        {
            if (mapCache.TryGetValue(modern, out var cached) && cached) return cached;
            int w = 860, h = 500;
            var px = new Color[w * h];
            Color paper = modern ? Pal.Hex("F1F0EA") : Pal.Hex("E4D3A6");
            Color land = modern ? Pal.Hex("F3D98B") : Pal.Hex("D7BE84");
            Color water = modern ? Pal.Hex("8EC3DA") : Pal.Hex("8FA79A");
            Color grid = modern ? Pal.Hex("C9D6DE") : Pal.Hex("B79C66");
            float lonSpan = LonMax - LonMin, latSpan = LatMax - LatMin;
            for (int y = 0; y < h; y++)
            {
                float lat = LatMin + (y + 0.5f) / h * latSpan;
                for (int x = 0; x < w; x++)
                {
                    float lon = LonMin + (x + 0.5f) / w * lonSpan;
                    var g = new Vector2(lon, lat);
                    Color c = paper;
                    if (Inside(Caspian, g) || Inside(Aral, g) || Inside(Balkhash, g)) c = water;
                    else if (Inside(KZ, g))
                    {
                        c = land;
                        if (!modern)
                        {
                            float relief = Mathf.PerlinNoise(lon * 0.6f, lat * 0.6f);
                            c = Color.Lerp(land, Pal.Hex("B89A5E"), Mathf.Clamp01(relief - 0.45f) * 1.6f);
                        }
                    }
                    if (Mathf.Abs(lon / 5f - Mathf.Round(lon / 5f)) < 0.012f || Mathf.Abs(lat / 5f - Mathf.Round(lat / 5f)) < 0.02f)
                        c = Color.Lerp(c, grid, 0.6f);
                    float n = Mathf.PerlinNoise(x * 0.03f, y * 0.03f) * 0.08f + Mathf.PerlinNoise(x * 0.4f, y * 0.4f) * 0.04f;
                    px[y * w + x] = Shade(c, (modern ? 0.98f : 0.92f) + n);
                }
            }
            Color border = modern ? Pal.Hex("2E6E8E") : Pal.Hex("5A3A22");
            DrawPoly(px, w, h, KZ, modern ? 2.2f : 2.6f, border);
            // Озёра чуть контуром
            DrawPoly(px, w, h, Aral, 1.2f, Shade(water, 0.7f));
            DrawPoly(px, w, h, Balkhash, 1.2f, Shade(water, 0.7f));
            if (!modern)
            {
                // Состарим края
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float ex = Mathf.Min(x, w - 1 - x) / (float)w, ey = Mathf.Min(y, h - 1 - y) / (float)h;
                    float e = Mathf.Clamp01(Mathf.Min(ex, ey) * 12f);
                    px[y * w + x] = Color.Lerp(Shade(px[y * w + x], 0.7f), px[y * w + x], e);
                }
            }
            var t = Make(w, h, px, TextureWrapMode.Clamp);
            mapCache[modern] = t;
            return t;
        }

        static void DrawPoly(Color[] px, int w, int h, IList<Vector2> poly, float thick, Color c)
        {
            for (int i = 0; i < poly.Count; i++)
            {
                var a = GeoToUV(poly[i].x, poly[i].y);
                var b = GeoToUV(poly[(i + 1) % poly.Count].x, poly[(i + 1) % poly.Count].y);
                Line(px, w, h, new Vector2(a.x * w, a.y * h), new Vector2(b.x * w, b.y * h), thick, c);
            }
        }

        public static void Line(Color[] px, int w, int h, Vector2 a, Vector2 b, float thick, Color c)
        {
            float len = Vector2.Distance(a, b);
            int steps = Mathf.CeilToInt(len * 2f) + 1;
            int r = Mathf.CeilToInt(thick);
            for (int s = 0; s <= steps; s++)
            {
                var p = Vector2.Lerp(a, b, s / (float)steps);
                for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > thick * thick) continue;
                    int x = (int)p.x + dx, y = (int)p.y + dy;
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    px[y * w + x] = c;
                }
            }
        }

        /// <summary>Перевод снимка экрана в «архивное фото»: сепия, зерно, виньетка.</summary>
        public static Texture2D Sepia(Texture2D src, int w = 640, int h = 400)
        {
            var px = new Color[w * h];
            var rnd = new System.Random(src.width + src.height);
            float srcAspect = src.width / (float)src.height, dstAspect = w / (float)h;
            float sx = 1f, sy = 1f;
            if (srcAspect > dstAspect) sx = dstAspect / srcAspect; else sy = srcAspect / dstAspect;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = 0.5f + ((x + 0.5f) / w - 0.5f) * sx, v = 0.5f + ((y + 0.5f) / h - 0.5f) * sy;
                var c = src.GetPixelBilinear(u, v);
                float g = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
                g = Mathf.Clamp01((g - 0.5f) * 1.15f + 0.52f);
                g += ((float)rnd.NextDouble() - 0.5f) * 0.08f;
                float dx = (x / (float)w - 0.5f) * 2f, dy = (y / (float)h - 0.5f) * 2f;
                float vig = 1f - Mathf.Clamp01((dx * dx + dy * dy) * 0.35f);
                g *= vig;
                px[y * w + x] = new Color(g * 1.07f + 0.04f, g * 0.86f + 0.02f, g * 0.62f, 1f);
            }
            return Make(w, h, px, TextureWrapMode.Clamp);
        }
    }
}
