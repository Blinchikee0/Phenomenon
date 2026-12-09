using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Phenomenon
{
    /// <summary>Тип растительности для эпизода.</summary>
    public enum Flora { Steppe, DrySteppe, Spring }

    /// <summary>
    /// Процедурная степь: ковыль, типчак, полынь, сухостой, цветы, камешки и пёстрая земля.
    /// Всё собирается в крупные чанки-меши (по 30 м) с шейдером Phenomenon/Foliage (ветер, волны ковыля).
    /// </summary>
    public static class Foliage
    {
        static Material _grass, _ground, _plain;

        static Material Load()
        {
            var m = Resources.Load<Material>("LP_Foliage");
            if (m) return new Material(m);
            var sh = Shader.Find("Phenomenon/Foliage");
            return new Material(sh ? sh : Shader.Find("Universal Render Pipeline/Unlit"));
        }

        public static Material GrassMat
        {
            get
            {
                if (_grass) return _grass;
                _grass = Load();
                _grass.name = "Foliage";
                return _grass;
            }
        }

        public static Material GroundMat
        {
            get
            {
                if (_ground) return _ground;
                _ground = Load();
                _ground.name = "FoliageGround";
                _ground.SetFloat("_Wind", 0f);
                _ground.SetFloat("_Translucency", 0f);
                _ground.SetFloat("_Sheen", 0f);
                _ground.SetFloat("_UpBlend", 0f);
                _ground.SetFloat("_RootAO", 1f);
                _ground.SetFloat("_Wrap", 0.08f);
                _ground.SetTexture("_DetailTex", DetailTex);
                _ground.SetFloat("_DetailScale", 0.45f);
                _ground.SetFloat("_DetailStrength", 0.55f);
                return _ground;
            }
        }

        /// <summary>Двусторонний материал с цветом из вершин, без ветра и фактуры (ткань флагов).</summary>
        public static Material PlainMat
        {
            get
            {
                if (_plain) return _plain;
                _plain = new Material(GroundMat) { name = "FoliagePlain" };
                _plain.SetFloat("_DetailStrength", 0f);
                _plain.SetFloat("_Wrap", 0.3f);
                return _plain;
            }
        }

        static Texture2D _detail;

        /// <summary>Бесшовная фактура земли: травяные крапинки, комочки почвы, мелкие камешки. Среднее ≈ 0.5.</summary>
        static Texture2D DetailTex
        {
            get
            {
                if (_detail) return _detail;
                const int N = 256;
                var px = new Color[N * N];
                var rnd = new System.Random(77);
                // периодический value-noise
                float Lattice(int x, int y, int period, int salt)
                {
                    x = ((x % period) + period) % period; y = ((y % period) + period) % period;
                    unchecked
                    {
                        int h = x * 374761393 + y * 668265263 + salt * 2147483647;
                        h = (h ^ (h >> 13)) * 1274126177;
                        return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
                    }
                }
                float Noise(float u, float v, int period, int salt)
                {
                    float x = u * period, y = v * period;
                    int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
                    float fx = x - x0, fy = y - y0;
                    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                    float a = Lattice(x0, y0, period, salt), b = Lattice(x0 + 1, y0, period, salt);
                    float c = Lattice(x0, y0 + 1, period, salt), d = Lattice(x0 + 1, y0 + 1, period, salt);
                    return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
                }
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float n = Noise(u, v, 8, 1) * 0.5f + Noise(u, v, 32, 2) * 0.3f + Noise(u, v, 96, 3) * 0.2f;
                    float g = 0.42f + n * 0.16f;
                    px[y * N + x] = new Color(g, g, g * 0.98f, 1);
                }
                // травяные крапинки (зеленовато-тёмные) и светлые комочки
                for (int i = 0; i < 2600; i++)
                {
                    int cx = rnd.Next(N), cy = rnd.Next(N);
                    bool dark = rnd.NextDouble() < 0.65;
                    int len = 1 + rnd.Next(3);
                    var c = dark ? new Color(0.34f, 0.36f, 0.3f) : new Color(0.62f, 0.6f, 0.55f);
                    for (int k = 0; k < len; k++)
                    {
                        int xx = (cx + (dark ? 0 : k)) % N, yy = (cy + (dark ? k : 0)) % N;
                        px[yy * N + xx] = Color.Lerp(px[yy * N + xx], c, 0.75f);
                    }
                }
                _detail = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
                _detail.SetPixels(px);
                _detail.Apply(true);
                return _detail;
            }
        }

        /// <summary>Ветер для всей растительности эпизода.</summary>
        public static void Wind(float strength, float speed, Vector2 dir)
        {
            GrassMat.SetFloat("_Wind", strength);
            GrassMat.SetFloat("_WindSpeed", speed);
            GrassMat.SetVector("_WindDir", new Vector4(dir.x, 0, dir.y, 0));
            Fx.Wind = new Vector3(dir.x, 0, dir.y).normalized;
        }

        // ---------- Буфер меша ----------
        class Buf
        {
            public readonly List<Vector3> V = new List<Vector3>(4096);
            public readonly List<Vector3> N = new List<Vector3>(4096);
            public readonly List<Color> C = new List<Color>(4096);
            public readonly List<int> T = new List<int>(8192);

            public int Add(Vector3 p, Vector3 n, Color c)
            {
                V.Add(p); N.Add(n); C.Add(c);
                return V.Count - 1;
            }

            public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (V.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(V);
                m.SetNormals(N);
                m.SetColors(C);
                m.SetTriangles(T, 0);
                m.RecalculateBounds();
                var b = m.bounds;
                b.Expand(new Vector3(1.5f, 0.5f, 1.5f)); // запас на раскачку ветром
                m.bounds = b;
                return m;
            }
        }

        class Chunks
        {
            readonly Dictionary<Vector2Int, Buf> map = new Dictionary<Vector2Int, Buf>();
            readonly float size;
            public Chunks(float size) { this.size = size; }

            public Buf At(Vector3 p)
            {
                var k = new Vector2Int(Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size));
                if (!map.TryGetValue(k, out var b)) map[k] = b = new Buf();
                return b;
            }

            public void Emit(Transform parent, Material mat, string name, bool shadows)
            {
                foreach (var kv in map)
                {
                    if (kv.Value.V.Count == 0) continue;
                    var go = new GameObject(name + "_" + kv.Key.x + "_" + kv.Key.y);
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = kv.Value.Build(go.name);
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    r.receiveShadows = true;
                    r.lightProbeUsage = LightProbeUsage.Off;
                    r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
            }
        }

        static Color Lin(Color c) => QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
        static Color WithA(Color c, float a) { c = Lin(c); c.a = a; return c; }
        static Color Hex(string h) => Pal.Hex(h);

        static float R(System.Random r) => (float)r.NextDouble();
        static float R(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        // ---------- Земля ----------
        /// <summary>Рельеф с пёстрой раскраской: пятна сухой травы, проплешины, солончаки; плоское затенение.</summary>
        public static GameObject Ground(Transform p, float size, int cells, Color c, Func<float, float, float> h, Flora style, int seed = 1, string name = "Ground")
        {
            var b = new Buf();
            float s = size / cells, o = -size / 2f;
            var rnd = new System.Random(seed);
            Color dark, light, bare, salt;
            switch (style)
            {
                case Flora.Spring:
                    dark = Hex("5E7E3A"); light = Hex("9AAE5A"); bare = Hex("8A7A55"); salt = Hex("B8B48A"); break;
                case Flora.DrySteppe:
                    dark = Hex("7E6A4E"); light = Hex("BEA27A"); bare = Hex("946C52"); salt = Hex("CFC4AA"); break;
                default:
                    dark = Hex("6E6E44"); light = Hex("D2BE8A"); bare = Hex("A0845E"); salt = Hex("DED6BE"); break;
            }
            for (int x = 0; x < cells; x++)
            for (int z = 0; z < cells; z++)
            {
                float x0 = o + x * s, x1 = x0 + s, z0 = o + z * s, z1 = z0 + s;
                var p00 = new Vector3(x0, h(x0, z0), z0);
                var p10 = new Vector3(x1, h(x1, z0), z0);
                var p11 = new Vector3(x1, h(x1, z1), z1);
                var p01 = new Vector3(x0, h(x0, z1), z1);
                if ((x + z) % 2 == 0) { Face(p00, p01, p11); Face(p00, p11, p10); }
                else { Face(p00, p01, p10); Face(p10, p01, p11); }
            }
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            var mesh = b.Build("FoliageGround");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = GroundMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;

            void Face(Vector3 a, Vector3 bb, Vector3 cc)
            {
                var n = Vector3.Cross(bb - a, cc - a).normalized;
                if (n.y < 0) { n = -n; var t = bb; bb = cc; cc = t; }
                var m = (a + bb + cc) / 3f;
                float big = Mathf.PerlinNoise(m.x * 0.022f + seed, m.z * 0.022f + 3.1f);
                float mid = Mathf.PerlinNoise(m.x * 0.075f + 11.3f, m.z * 0.075f + seed * 0.7f);
                float fine = Mathf.PerlinNoise(m.x * 0.31f + 5.5f, m.z * 0.31f + 9.2f);
                var col = Color.Lerp(c, dark, Mathf.SmoothStep(0, 1, (big - 0.45f) * 2.2f) * 0.75f);
                col = Color.Lerp(col, light, Mathf.Clamp01((mid - 0.55f) * 2.4f) * 0.7f);
                col = Color.Lerp(col, bare, Mathf.Clamp01((fine - 0.62f) * 3f) * 0.6f);
                // солончаковые пятна в низинах
                if (style != Flora.Spring && m.y < -0.25f) col = Color.Lerp(col, salt, Mathf.Clamp01((-0.25f - m.y) * 1.6f) * 0.55f);
                // склоны темнее и рыжее
                col = Color.Lerp(col, dark * 0.9f, Mathf.Clamp01((1f - n.y) * 3f) * 0.5f);
                float j = 1f + R(rnd, -0.035f, 0.035f);
                col = new Color(col.r * j, col.g * j, col.b * j, 1f);
                var lc = WithA(col, 0f);
                int i0 = b.Add(a, n, lc), i1 = b.Add(bb, n, lc), i2 = b.Add(cc, n, lc);
                b.Tri(i0, i1, i2);
            }
        }

        // ---------- Растения ----------
        static readonly Vector3 Up = Vector3.up;

        /// <summary>Травинка: изогнутая полоска. plume — широкая в середине (метёлка ковыля).</summary>
        static void Blade(Buf b, Vector3 root, Vector3 dir, float height, float width, float bend, Color c0, Color c1, float flex, bool plume = false, int levels = 3)
        {
            var side = Vector3.Cross(Up, dir).normalized;
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            int prevL = -1, prevR = -1;
            for (int k = 0; k <= levels; k++)
            {
                float t = k / (float)levels;
                var center = root + Up * (height * t * (1f - 0.25f * bend * t)) + dir * (bend * height * t * t);
                var tangent = (Up * (1f - 0.5f * bend * t) + dir * (2f * bend * t)).normalized;
                var n = Vector3.Cross(side, tangent).normalized;
                var col = Color.Lerp(c0, c1, plume ? Mathf.SmoothStep(0, 1, t * 1.4f) : t);
                var lc = WithA(col, Mathf.Clamp01(t * flex));
                if (k == levels)
                {
                    int tip = b.Add(center, n, lc);
                    if (prevL >= 0) b.Tri(prevL, prevR, tip);
                    break;
                }
                float w = plume ? width * (0.2f + 0.8f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.15f, 1f, t))) : width * Mathf.Pow(1f - t, 0.8f);
                int l = b.Add(center - side * w * 0.5f, n, lc);
                int r = b.Add(center + side * w * 0.5f, n, lc);
                if (prevL >= 0) { b.Tri(prevL, prevR, l); b.Tri(prevR, r, l); }
                prevL = l; prevR = r;
            }
        }

        static Vector3 RandDir(System.Random r)
        {
            float a = R(r) * 6.2832f;
            return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        }

        /// <summary>Типчак: плотный пучок узких листьев.</summary>
        static void Tuft(Buf b, Vector3 p, System.Random r, float scale, Color baseC, Color tipC)
        {
            int n = 9 + r.Next(8);
            float flex = Mathf.Clamp01(scale * 1.6f);
            // каждый пучок чуть своего оттенка: от зеленовато-сизого до соломенного
            var tint = Color.Lerp(tipC, baseC, R(r, 0f, 0.35f));
            for (int i = 0; i < n; i++)
            {
                var d = RandDir(r);
                float hgt = R(r, 0.18f, 0.44f) * scale;
                Blade(b, p + d * R(r, 0f, 0.07f), d, hgt, R(r, 0.018f, 0.03f), R(r, 0.08f, 0.45f),
                    baseC, Color.Lerp(tint, tipC, R(r, 0f, 0.5f)), flex, false, 2);
            }
        }

        /// <summary>Низкий травяной покров: мелкие пучки, заполняют землю вокруг игрока.</summary>
        static void Sward(Buf b, Vector3 p, System.Random r, Color baseC, Color tipC)
        {
            int n = 4 + r.Next(3);
            var tint = Color.Lerp(tipC, baseC, R(r, 0f, 0.4f));
            for (int i = 0; i < n; i++)
            {
                var d = RandDir(r);
                Blade(b, p + d * R(r, 0f, 0.1f), d, R(r, 0.12f, 0.3f), R(r, 0.035f, 0.055f), R(r, 0.15f, 0.6f), baseC, tint, 0.55f, false, 1);
            }
        }

        /// <summary>Ковыль: пучок + длинные серебристые перистые ости.</summary>
        static void FeatherGrass(Buf b, Vector3 p, System.Random r, float scale)
        {
            Tuft(b, p, r, scale * 0.8f, Hex("6E6A3C"), Hex("A39A62"));
            int n = 3 + r.Next(5);
            var lean = RandDir(r);
            for (int i = 0; i < n; i++)
            {
                var d = (lean + RandDir(r) * 0.6f).normalized;
                float hgt = R(r, 0.65f, 1.05f) * scale;
                Blade(b, p + d * 0.03f, d, hgt, R(r, 0.05f, 0.08f), R(r, 0.35f, 0.75f),
                    Hex("B9AE80"), Color.Lerp(Hex("EEEADC"), Hex("D8D0B0"), R(r)), 1f, true, 5);
            }
        }

        /// <summary>Полынь (жусан): низкий серебристо-сизый мягкий кустик.</summary>
        static void Wormwood(Buf b, Vector3 p, System.Random r, float scale)
        {
            int n = 14 + r.Next(8);
            var c0 = Hex("6A705A");
            var c1 = Color.Lerp(Hex("B4BCA6"), Hex("98A492"), R(r));
            float rad = R(r, 0.08f, 0.16f) * scale;
            for (int i = 0; i < n; i++)
            {
                var d = RandDir(r);
                Blade(b, p + d * R(r, 0f, rad), d, R(r, 0.16f, 0.34f) * scale, R(r, 0.035f, 0.06f) * scale, R(r, 0.15f, 0.55f), c0, c1, 0.4f, true, 2);
            }
        }

        /// <summary>Сухой стебель с метёлкой.</summary>
        static void Stalk(Buf b, Vector3 p, System.Random r, float scale)
        {
            int n = 2 + r.Next(3);
            var c0 = Hex("6A5A3A");
            var c1 = Hex("B89A64");
            for (int i = 0; i < n; i++)
            {
                var d = RandDir(r);
                float hgt = R(r, 0.6f, 1.0f) * scale;
                Blade(b, p + d * 0.04f, d, hgt, 0.03f, R(r, 0.05f, 0.2f), c0, c1, 0.8f);
                // метёлка
                var top = p + d * (0.04f + 0.1f * hgt) + Up * hgt * 0.92f;
                Blade(b, top - Up * 0.14f, d, 0.22f * scale, 0.09f, 0.1f, Hex("8A6A40"), Hex("C8A870"), 1f, true, 3);
            }
        }

        /// <summary>Цветок: стебель + головка из лепестков.</summary>
        static void Flower(Buf b, Vector3 p, System.Random r, Color petal, float scale, bool tulip = false)
        {
            var d = RandDir(r);
            float hgt = (tulip ? R(r, 0.25f, 0.38f) : R(r, 0.25f, 0.5f)) * scale;
            var stem = Hex("4E6A30");
            Blade(b, p, d, hgt, 0.025f, 0.08f, stem, stem, 0.9f, false, 2);
            // пара листьев
            Blade(b, p, -d, hgt * 0.45f, 0.06f, 0.6f, stem, Hex("6A8A40"), 0.5f);
            var head = p + Up * hgt * 0.97f + d * (0.08f * hgt);
            int petals = tulip ? 3 : 5;
            float ps = tulip ? 0.07f : 0.06f;
            for (int i = 0; i < petals; i++)
            {
                float a = i / (float)petals * 6.2832f + R(r);
                var pd = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var pc = Color.Lerp(petal, Color.white, R(r, 0f, 0.15f));
                if (tulip)
                    Blade(b, head - Up * 0.02f, pd, ps * 1.4f, ps, -0.15f, petal * 0.8f, pc, 1f, true, 2);
                else
                {
                    var n = Up;
                    var lc = WithA(pc, 1f);
                    var side = Vector3.Cross(Up, pd);
                    int c0 = b.Add(head, n, lc);
                    int c1 = b.Add(head + pd * ps + side * ps * 0.4f + Up * 0.01f, n, lc);
                    int c2 = b.Add(head + pd * ps * 1.2f + Up * 0.015f, n, lc);
                    int c3 = b.Add(head + pd * ps - side * ps * 0.4f + Up * 0.01f, n, lc);
                    b.Tri(c0, c1, c2); b.Tri(c0, c2, c3);
                }
            }
            if (!tulip)
            {
                var cc = WithA(Hex("E8B030"), 1f);
                int a0 = b.Add(head + Up * 0.02f, Up, cc);
                int a1 = b.Add(head + new Vector3(0.015f, 0.01f, 0), Up, cc);
                int a2 = b.Add(head + new Vector3(-0.01f, 0.01f, 0.013f), Up, cc);
                int a3 = b.Add(head + new Vector3(-0.01f, 0.01f, -0.013f), Up, cc);
                b.Tri(a0, a1, a2); b.Tri(a0, a2, a3); b.Tri(a0, a3, a1);
            }
        }

        /// <summary>Камешек: приплюснутая пирамидка.</summary>
        static void Pebble(Buf b, Vector3 p, System.Random r, Color c)
        {
            float s = R(r, 0.035f, 0.12f);
            int k = 5;
            var col = Color.Lerp(c, c * 0.75f, R(r));
            col.a = 1;
            var top = p + Up * s * R(r, 0.2f, 0.4f) + new Vector3(R(r, -0.3f, 0.3f), 0, R(r, -0.3f, 0.3f)) * s;
            var ring = new Vector3[k];
            float a0 = R(r) * 6.28f;
            for (int i = 0; i < k; i++)
            {
                float a = a0 + i / (float)k * 6.2832f;
                ring[i] = p + new Vector3(Mathf.Cos(a) * s * R(r, 0.7f, 1.2f), -0.02f, Mathf.Sin(a) * s * R(r, 0.7f, 1.2f));
            }
            for (int i = 0; i < k; i++)
            {
                var a = ring[i]; var bb = ring[(i + 1) % k];
                var n = Vector3.Cross(bb - a, top - a).normalized;
                if (n.y < 0) n = -n;
                var lc = WithA(col * (0.9f + 0.2f * n.y), 0f);
                int i0 = b.Add(a, n, lc), i1 = b.Add(top, n, lc), i2 = b.Add(bb, n, lc);
                b.Tri(i0, i1, i2);
            }
        }

        /// <summary>Кустик караганы: густой шар из тонких веточек с мелкой листвой.</summary>
        static void Shrub(Buf b, Vector3 p, System.Random r, float scale, Color c0, Color c1)
        {
            int n = 26 + r.Next(12);
            float rad = R(r, 0.25f, 0.4f) * scale;
            for (int i = 0; i < n; i++)
            {
                var d = RandDir(r);
                float up = R(r, 0.15f, 0.55f) * scale;
                var root = p + d * R(r, 0f, rad * 0.5f) + Up * R(r, 0f, 0.15f) * scale;
                var c = Color.Lerp(c0, c1, R(r, 0.2f, 1f));
                Blade(b, root, d, up, R(r, 0.06f, 0.09f) * scale, R(r, 0.9f, 1.6f), c0, c, 0.3f, true, 2);
            }
        }

        // ---------- Исключения: не сажать траву внутри построек ----------
        class Blocker
        {
            const float Cell = 4f;
            readonly Dictionary<Vector2Int, List<Bounds>> grid = new Dictionary<Vector2Int, List<Bounds>>();

            public Blocker(Transform root, GameObject ignore, Func<float, float, float> h)
            {
                foreach (var mr in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (ignore && mr.gameObject == ignore) continue;
                    if (mr.GetComponentInParent<Interactable>() == null && mr.name == "Tuft") continue;
                    var bd = mr.bounds;
                    if (bd.size.x * bd.size.z > 1200f) continue; // далёкие горы и прочее огромное
                    if (bd.size.x < 0.25f && bd.size.z < 0.25f) continue; // тонкие столбы
                    var c = root.InverseTransformPoint(bd.center);
                    float gy = h(c.x, c.z);
                    if (bd.min.y > root.TransformPoint(new Vector3(c.x, gy, c.z)).y + 0.6f) continue; // висит в воздухе
                    // переводим в локальные координаты корня (корень эпизода без поворота)
                    var lb = new Bounds(c, bd.size + new Vector3(0.4f, 0, 0.4f));
                    int x0 = Mathf.FloorToInt(lb.min.x / Cell), x1 = Mathf.FloorToInt(lb.max.x / Cell);
                    int z0 = Mathf.FloorToInt(lb.min.z / Cell), z1 = Mathf.FloorToInt(lb.max.z / Cell);
                    for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        var k = new Vector2Int(x, z);
                        if (!grid.TryGetValue(k, out var l)) grid[k] = l = new List<Bounds>();
                        l.Add(lb);
                    }
                }
            }

            public bool Blocked(float x, float z)
            {
                if (!grid.TryGetValue(new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell)), out var l)) return false;
                foreach (var bd in l)
                    if (x > bd.min.x && x < bd.max.x && z > bd.min.z && z < bd.max.z) return true;
                return false;
            }
        }

        /// <summary>
        /// Засеять степь вокруг центра. Вызывать в конце Build(), когда постройки уже стоят:
        /// трава обходит их сама. exclude — дополнительные запреты (дороги, площадки).
        /// </summary>
        public static Transform Grow(Transform root, Vector3 center, float radius, int count, Func<float, float, float> h, Flora style, int seed,
            GameObject ground = null, Func<float, float, bool> exclude = null, float clearRadius = 0f,
            int carpet = 0, Vector3? carpetCenter = null, float carpetRadius = 0f)
        {
            var t = LP.Group("Flora", root, Vector3.zero);
            t.gameObject.AddComponent<FoliageTracker>();
            var blocker = new Blocker(root, ground, h);
            var grass = new Chunks(30f);
            var rnd = new System.Random(seed);
            Color tuftBase, tuftTip;
            float wFeather, wTuft, wWorm, wStalk, wFlower, wShrub;
            Color[] flowers;
            switch (style)
            {
                case Flora.Spring:
                    tuftBase = Hex("3E6A2A"); tuftTip = Hex("8AB04E");
                    wFeather = 0.04f; wTuft = 0.62f; wWorm = 0.06f; wStalk = 0.02f; wFlower = 0.22f; wShrub = 0.04f;
                    flowers = new[] { Hex("D02A22"), Hex("E8C02A"), Hex("F2EEE0"), Hex("B04A8A"), Hex("D8402A") };
                    break;
                case Flora.DrySteppe:
                    tuftBase = Hex("6A5034"); tuftTip = Hex("C0A070");
                    wFeather = 0.12f; wTuft = 0.4f; wWorm = 0.28f; wStalk = 0.16f; wFlower = 0.02f; wShrub = 0.02f;
                    flowers = new[] { Hex("C8A040"), Hex("9A6AA0") };
                    break;
                default:
                    tuftBase = Hex("6E6A40"); tuftTip = Hex("D2C28C");
                    wFeather = 0.3f; wTuft = 0.33f; wWorm = 0.2f; wStalk = 0.08f; wFlower = 0.06f; wShrub = 0.03f;
                    flowers = new[] { Hex("E8C030"), Hex("8A5AA8"), Hex("F0ECE0"), Hex("C8402A") };
                    break;
            }
            float total = wFeather + wTuft + wWorm + wStalk + wFlower + wShrub;

            int placed = 0;
            for (int i = 0; i < count * 3 && placed < count; i++)
            {
                float a = R(rnd) * 6.2832f, rr = Mathf.Sqrt(R(rnd)) * radius;
                float x = center.x + Mathf.Cos(a) * rr, z = center.z + Mathf.Sin(a) * rr;
                if (rr < clearRadius) continue;
                // плотность: густо рядом, реже вдали; пятна-проплешины
                float dens = rr < radius * 0.45f ? 1f : Mathf.Lerp(1f, 0.3f, (rr - radius * 0.45f) / (radius * 0.55f));
                float patch = Mathf.PerlinNoise(x * 0.06f + seed, z * 0.06f - seed);
                dens *= Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0.15f, 1f, patch * 1.3f));
                if (R(rnd) > dens) continue;
                if (blocker.Blocked(x, z)) continue;
                if (exclude != null && exclude(x, z)) continue;
                var p = new Vector3(x, h(x, z) - 0.03f, z);
                var b = grass.At(p);
                float scale = R(rnd, 0.75f, 1.25f) * Mathf.Lerp(0.8f, 1.2f, patch);
                float pick = R(rnd) * total;
                // ковыль растёт куртинами
                float featherBias = Mathf.PerlinNoise(x * 0.04f + 40, z * 0.04f) * 2f;
                if ((pick -= wFeather * featherBias) < 0) FeatherGrass(b, p, rnd, scale);
                else if ((pick -= wTuft) < 0) Tuft(b, p, rnd, scale, tuftBase, tuftTip);
                else if ((pick -= wWorm) < 0) Wormwood(b, p, rnd, scale);
                else if ((pick -= wStalk) < 0) Stalk(b, p, rnd, scale);
                else if ((pick -= wFlower) < 0)
                {
                    // цветы растут маленькими группами
                    var fc = flowers[rnd.Next(flowers.Length)];
                    bool tulip = style == Flora.Spring && (fc.r > 0.7f && fc.g < 0.4f || rnd.Next(4) == 0);
                    int k = 1 + rnd.Next(4);
                    for (int j = 0; j < k; j++)
                    {
                        var q = p + new Vector3(R(rnd, -0.4f, 0.4f), 0, R(rnd, -0.4f, 0.4f));
                        q.y = h(q.x, q.z) - 0.02f;
                        Flower(b, q, rnd, fc, scale, tulip);
                    }
                }
                else Shrub(b, p, rnd, scale, style == Flora.Spring ? Hex("2E4A22") : Hex("4A4E34"), style == Flora.Spring ? Hex("6A9A44") : Hex("8A9468"));
                placed++;
            }

            // низкий покров — густо вокруг игровой зоны
            if (carpet > 0)
            {
                float cr = carpetRadius > 0 ? carpetRadius : radius * 0.45f;
                var cc = carpetCenter ?? center;
                for (int i = 0; i < carpet; i++)
                {
                    float a = R(rnd) * 6.2832f, rr = Mathf.Sqrt(R(rnd)) * cr;
                    float x = cc.x + Mathf.Cos(a) * rr, z = cc.z + Mathf.Sin(a) * rr;
                    float patch = Mathf.PerlinNoise(x * 0.09f + 17, z * 0.09f - 4);
                    if (R(rnd) > Mathf.SmoothStep(0.1f, 0.8f, patch)) continue;
                    if (blocker.Blocked(x, z) || (exclude != null && exclude(x, z))) continue;
                    var p = new Vector3(x, h(x, z) - 0.02f, z);
                    Sward(grass.At(p), p, rnd, tuftBase, Color.Lerp(tuftTip, tuftBase, 0.15f));
                }
            }

            // камешки
            var stones = new Chunks(30f);
            Color pc = style == Flora.DrySteppe ? Hex("7A5A48") : style == Flora.Spring ? Hex("7A7468") : Hex("8A7E6A");
            int pebbles = count / 3;
            for (int i = 0; i < pebbles; i++)
            {
                float a = R(rnd) * 6.2832f, rr = Mathf.Sqrt(R(rnd)) * radius * 0.8f;
                float x = center.x + Mathf.Cos(a) * rr, z = center.z + Mathf.Sin(a) * rr;
                if (blocker.Blocked(x, z) || (exclude != null && exclude(x, z))) continue;
                int k = 1 + rnd.Next(4);
                for (int j = 0; j < k; j++)
                {
                    float qx = x + R(rnd, -0.6f, 0.6f), qz = z + R(rnd, -0.6f, 0.6f);
                    var q = new Vector3(qx, h(qx, qz), qz);
                    Pebble(stones.At(q), q, rnd, pc);
                }
            }

            grass.Emit(t, GrassMat, "Grass", false);
            stones.Emit(t, GroundMat, "Pebbles", false);
            return t;
        }
    }

    /// <summary>Передаёт шейдеру травы позицию игрока, чтобы трава расступалась.</summary>
    public class FoliageTracker : MonoBehaviour
    {
        static readonly int Id = Shader.PropertyToID("_PlayerPos");

        void LateUpdate()
        {
            var pl = PlayerController.I;
            if (pl) Shader.SetGlobalVector(Id, new Vector4(pl.transform.position.x, pl.transform.position.y, pl.transform.position.z, 0.9f));
            else Shader.SetGlobalVector(Id, new Vector4(0, -9999, 0, 0.01f));
        }
    }
}
