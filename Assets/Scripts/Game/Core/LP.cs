using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Phenomenon
{
    /// <summary>Собирает плоско-затенённые (flat shaded) low-poly меши.</summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<int> T = new List<int>();
        public readonly List<Vector2> UV = new List<Vector2>();

        /// <summary>Треугольник; порядок вершин сам разворачивается наружу по подсказке outward.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) { var tmp = b; b = c; c = tmp; }
            int i = V.Count;
            V.Add(a); V.Add(b); V.Add(c);
            UV.Add(new Vector2(a.x + a.z, a.y));
            UV.Add(new Vector2(b.x + b.z, b.y));
            UV.Add(new Vector2(c.x + c.z, c.y));
            T.Add(i); T.Add(i + 1); T.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Tri(a, b, c, outward);
            Tri(a, c, d, outward);
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            if (V.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(V);
            m.SetTriangles(T, 0);
            m.SetUVs(0, UV);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }

    /// <summary>Low-poly инструменты: материалы, меши, быстрые детали.</summary>
    public static class LP
    {
        // ---------- Материалы ----------
        static Material _base, _unlit, _particle, _clear, _glow, _sky;

        static Material LoadOr(string res, string shader)
        {
            var m = Resources.Load<Material>(res);
            if (m == null)
            {
                var sh = Shader.Find(shader);
                m = new Material(sh != null ? sh : Shader.Find("Universal Render Pipeline/Lit"));
            }
            return m;
        }

        public static Material BaseMat => _base ? _base : (_base = LoadOr("LP_Base", "Universal Render Pipeline/Lit"));
        public static Material UnlitMat => _unlit ? _unlit : (_unlit = LoadOr("LP_Unlit", "Universal Render Pipeline/Unlit"));
        public static Material ParticleMat => _particle ? _particle : (_particle = LoadOr("LP_Particle", "Universal Render Pipeline/Particles/Unlit"));
        public static Material ClearMat => _clear ? _clear : (_clear = LoadOr("LP_Clear", "Universal Render Pipeline/Lit"));
        public static Material GlowMat => _glow ? _glow : (_glow = LoadOr("LP_Glow", "Universal Render Pipeline/Lit"));
        public static Material SkyMat => _sky ? _sky : (_sky = LoadOr("LP_Sky", "Phenomenon/GradientSky"));

        static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();
        static Material _soft, _outline;

        /// <summary>Мягкие круглые частицы (снег, пыль, искры).</summary>
        public static Material SoftParticle
        {
            get
            {
                if (_soft) return _soft;
                _soft = new Material(ParticleMat) { name = "SoftParticle" };
                _soft.SetTexture("_BaseMap", global::Phenomenon.Tex.SoftDot());
                _soft.SetTexture("_MainTex", global::Phenomenon.Tex.SoftDot());
                return _soft;
            }
        }

        /// <summary>Материал контура для подсветки при взаимодействии.</summary>
        public static Material OutlineMat => _outline ? _outline : (_outline = new Material(LoadOr("LP_Outline", "Phenomenon/Outline")));

        public static Material Mat(Color c, float smooth = 0.08f, float metal = 0f)
        {
            string key = "L" + ColorUtility.ToHtmlStringRGBA(c) + smooth.ToString("0.00") + metal.ToString("0.00");
            if (matCache.TryGetValue(key, out var m) && m) return m;
            m = new Material(BaseMat) { name = key };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            matCache[key] = m;
            return m;
        }

        public static Material Glow(Color c, float intensity = 2f)
        {
            string key = "G" + ColorUtility.ToHtmlStringRGBA(c) + intensity.ToString("0.0");
            if (matCache.TryGetValue(key, out var m) && m) return m;
            m = new Material(GlowMat) { name = key };
            m.SetColor("_BaseColor", c);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            matCache[key] = m;
            return m;
        }

        /// <summary>Полупрозрачный материал (новый экземпляр — можно анимировать альфу).</summary>
        public static Material Clear(Color c)
        {
            var m = new Material(ClearMat);
            m.SetColor("_BaseColor", c);
            return m;
        }

        public static Material Unlit(Color c)
        {
            var m = new Material(UnlitMat);
            m.SetColor("_BaseColor", c);
            return m;
        }

        public static Material Tex(Texture tex, Color tint, Vector2 tiling, bool unlit = false)
        {
            var m = new Material(unlit ? UnlitMat : BaseMat);
            m.SetTexture("_BaseMap", tex);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetColor("_BaseColor", tint);
            if (!unlit) m.SetFloat("_Smoothness", 0.05f);
            return m;
        }

        public static Material ClearTex(Texture tex, Color tint)
        {
            var m = new Material(ClearMat);
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            return m;
        }

        // ---------- Меши ----------
        static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

        static Mesh Get(string k, System.Func<Mesh> f)
        {
            if (!meshCache.TryGetValue(k, out var m) || m == null) { m = f(); meshCache[k] = m; }
            return m;
        }

        public static Mesh BoxMesh => Get("box", BuildBox);
        public static Mesh WedgeMesh => Get("wedge", BuildWedge);
        public static Mesh IcoMesh => Get("ico1", () => BuildIco(1, 0f, 0));
        public static Mesh Ico0Mesh => Get("ico0", () => BuildIco(0, 0f, 0));
        public static Mesh StarMesh => Get("star", BuildStar);
        public static Mesh QuadMesh => Get("quad", BuildQuad);
        public static Mesh PrismMesh(int n, float taper = 1f) => Get("prism" + n + "_" + taper.ToString("0.00"), () => BuildPrism(n, taper));
        public static Mesh RockMesh(int seed) => Get("rock" + (Mathf.Abs(seed) % 10), () => BuildIco(Mathf.Abs(seed) % 3 == 0 ? 1 : 0, 0.22f, Mathf.Abs(seed) % 10 + 1));

        static Mesh BuildBox()
        {
            var mb = new MeshBuilder();
            float h = 0.5f;
            Vector3[] c =
            {
                new Vector3(-h, -h, -h), new Vector3(h, -h, -h), new Vector3(h, -h, h), new Vector3(-h, -h, h),
                new Vector3(-h, h, -h), new Vector3(h, h, -h), new Vector3(h, h, h), new Vector3(-h, h, h)
            };
            mb.Quad(c[0], c[1], c[2], c[3], Vector3.down);
            mb.Quad(c[4], c[5], c[6], c[7], Vector3.up);
            mb.Quad(c[0], c[1], c[5], c[4], Vector3.back);
            mb.Quad(c[3], c[2], c[6], c[7], Vector3.forward);
            mb.Quad(c[0], c[3], c[7], c[4], Vector3.left);
            mb.Quad(c[1], c[2], c[6], c[5], Vector3.right);
            return mb.Build("LP_Box");
        }

        // Треугольная призма: двускатная крыша / палатка. Конёк вдоль Z.
        static Mesh BuildWedge()
        {
            var mb = new MeshBuilder();
            Vector3 a0 = new Vector3(-0.5f, -0.5f, -0.5f), b0 = new Vector3(0.5f, -0.5f, -0.5f), t0 = new Vector3(0, 0.5f, -0.5f);
            Vector3 a1 = new Vector3(-0.5f, -0.5f, 0.5f), b1 = new Vector3(0.5f, -0.5f, 0.5f), t1 = new Vector3(0, 0.5f, 0.5f);
            mb.Tri(a0, b0, t0, Vector3.back);
            mb.Tri(a1, b1, t1, Vector3.forward);
            mb.Quad(a0, b0, b1, a1, Vector3.down);
            mb.Quad(a0, t0, t1, a1, new Vector3(-1, 0.5f, 0));
            mb.Quad(b0, t0, t1, b1, new Vector3(1, 0.5f, 0));
            return mb.Build("LP_Wedge");
        }

        // Призма с n гранями, высота 1, «диаметр» 1, taper — масштаб верхнего основания.
        static Mesh BuildPrism(int n, float taper)
        {
            var mb = new MeshBuilder();
            float R = 0.5f / Mathf.Cos(Mathf.PI / n);
            float off = Mathf.PI / n;
            Vector3 bc = new Vector3(0, -0.5f, 0), tc = new Vector3(0, 0.5f, 0);
            for (int i = 0; i < n; i++)
            {
                float a0 = off + i * 2f * Mathf.PI / n, a1 = off + (i + 1) * 2f * Mathf.PI / n;
                var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0));
                var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
                Vector3 b0 = bc + d0 * R, b1 = bc + d1 * R, t0 = tc + d0 * R * taper, t1 = tc + d1 * R * taper;
                var mid = (d0 + d1).normalized;
                if (taper > 0.001f) mb.Quad(b0, b1, t1, t0, mid); else mb.Tri(b0, b1, tc, mid);
                mb.Tri(bc, b0, b1, Vector3.down);
                if (taper > 0.001f) mb.Tri(tc, t0, t1, Vector3.up);
            }
            return mb.Build("LP_Prism" + n);
        }

        static Mesh BuildIco(int detail, float jitter, int seed)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized * 0.5f;
            var faces = new List<int[]>
            {
                new[] {0, 11, 5}, new[] {0, 5, 1}, new[] {0, 1, 7}, new[] {0, 7, 10}, new[] {0, 10, 11},
                new[] {1, 5, 9}, new[] {5, 11, 4}, new[] {11, 10, 2}, new[] {10, 7, 6}, new[] {7, 1, 8},
                new[] {3, 9, 4}, new[] {3, 4, 2}, new[] {3, 2, 6}, new[] {3, 6, 8}, new[] {3, 8, 9},
                new[] {4, 9, 5}, new[] {2, 4, 11}, new[] {6, 2, 10}, new[] {8, 6, 7}, new[] {9, 8, 1}
            };
            for (int d = 0; d < detail; d++)
            {
                var cache = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long k = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                    if (cache.TryGetValue(k, out int idx)) return idx;
                    verts.Add(((verts[a] + verts[b]) * 0.5f).normalized * 0.5f);
                    cache[k] = verts.Count - 1;
                    return verts.Count - 1;
                }
                var nf = new List<int[]>();
                foreach (var f in faces)
                {
                    int a = Mid(f[0], f[1]), b = Mid(f[1], f[2]), c = Mid(f[2], f[0]);
                    nf.Add(new[] {f[0], a, c});
                    nf.Add(new[] {f[1], b, a});
                    nf.Add(new[] {f[2], c, b});
                    nf.Add(new[] {a, b, c});
                }
                faces = nf;
            }
            if (jitter > 0f)
            {
                var rnd = new System.Random(seed * 7919);
                for (int i = 0; i < verts.Count; i++)
                    verts[i] *= 1f + ((float)rnd.NextDouble() * 2f - 1f) * jitter;
            }
            var mb = new MeshBuilder();
            foreach (var f in faces)
            {
                Vector3 a = verts[f[0]], b = verts[f[1]], c = verts[f[2]];
                mb.Tri(a, b, c, a + b + c);
            }
            return mb.Build("LP_Ico");
        }

        static Mesh BuildStar()
        {
            var mb = new MeshBuilder();
            var pts = new Vector3[10];
            for (int i = 0; i < 10; i++)
            {
                float r = i % 2 == 0 ? 0.5f : 0.2f;
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                pts[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
            }
            Vector3 f = new Vector3(0, 0, -0.12f), b = new Vector3(0, 0, 0.12f);
            for (int i = 0; i < 10; i++)
            {
                var p0 = pts[i];
                var p1 = pts[(i + 1) % 10];
                mb.Tri(f, p0, p1, Vector3.back);
                mb.Tri(b, p0, p1, Vector3.forward);
            }
            return mb.Build("LP_Star");
        }

        // Плоский квад в плоскости XY, лицевая сторона смотрит в -Z (как у Unity Quad).
        static Mesh BuildQuad()
        {
            var m = new Mesh { name = "LP_Quad" };
            m.vertices = new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 3, 2, 1, 3, 1, 0 };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.tangents = new[] { new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1) };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Рельеф: сетка с высотами h(x,z), плоское затенение.</summary>
        public static Mesh Ground(float size, int cells, System.Func<float, float, float> h)
        {
            var mb = new MeshBuilder();
            float s = size / cells, o = -size / 2f;
            for (int x = 0; x < cells; x++)
            for (int z = 0; z < cells; z++)
            {
                float x0 = o + x * s, x1 = x0 + s, z0 = o + z * s, z1 = z0 + s;
                var p00 = new Vector3(x0, h(x0, z0), z0);
                var p10 = new Vector3(x1, h(x1, z0), z0);
                var p11 = new Vector3(x1, h(x1, z1), z1);
                var p01 = new Vector3(x0, h(x0, z1), z1);
                if ((x + z) % 2 == 0) mb.Quad(p00, p10, p11, p01, Vector3.up);
                else { mb.Tri(p00, p10, p01, Vector3.up); mb.Tri(p10, p11, p01, Vector3.up); }
            }
            return mb.Build("LP_Ground");
        }

        // ---------- Детали ----------
        public static GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Vector3 euler = default, string name = null)
        {
            var go = new GameObject(name ?? mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        public static GameObject Box(Transform p, Color c, Vector3 pos, Vector3 size, Vector3 euler = default)
            => Part(p, BoxMesh, Mat(c), pos, size, euler, "Box");

        public static GameObject Wedge(Transform p, Color c, Vector3 pos, Vector3 size, Vector3 euler = default)
            => Part(p, WedgeMesh, Mat(c), pos, size, euler, "Wedge");

        public static GameObject Cyl(Transform p, Color c, Vector3 pos, Vector3 size, int sides = 8, float taper = 1f, Vector3 euler = default)
            => Part(p, PrismMesh(sides, taper), Mat(c), pos, size, euler, "Cyl");

        public static GameObject Ball(Transform p, Color c, Vector3 pos, Vector3 size, bool coarse = false)
            => Part(p, coarse ? Ico0Mesh : IcoMesh, Mat(c), pos, size, default, "Ball");

        public static GameObject Rock(Transform p, Color c, Vector3 pos, Vector3 size, int seed, Vector3 euler = default)
            => Part(p, RockMesh(seed), Mat(c), pos, size, euler, "Rock");

        public static GameObject Beam(Transform p, Color c, Vector3 a, Vector3 b, float thick)
        {
            var dir = b - a;
            var go = Part(p, BoxMesh, Mat(c), (a + b) * 0.5f, new Vector3(thick, dir.magnitude, thick), default, "Beam");
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            return go;
        }

        public static GameObject Solid(GameObject go)
        {
            go.AddComponent<BoxCollider>();
            return go;
        }

        public static Transform Group(string name, Transform parent, Vector3 pos, float yaw = 0f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(0, yaw, 0);
            return t;
        }
    }
}
