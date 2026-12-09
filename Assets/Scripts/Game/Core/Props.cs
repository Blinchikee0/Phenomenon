using System.Collections.Generic;
using UnityEngine;

namespace Phenomenon
{
    /// <summary>Low-poly реквизит эпохи: степь, Москва, рудник, Алма-Ата, кабинеты.</summary>
    public static class Props
    {
        static Transform G(string n, Transform p, Vector3 pos, float yaw = 0f) => LP.Group(n, p, pos, yaw);

        // ================= ОБЩЕЕ =================
        public static GameObject Ground(Transform p, float size, int cells, Color c, System.Func<float, float, float> h, string name = "Ground")
        {
            var go = LP.Part(p, LP.Ground(size, cells, h), LP.Mat(c, 0.02f), Vector3.zero, Vector3.one, default, name);
            go.AddComponent<MeshCollider>();
            return go;
        }

        public static GameObject Floor(Transform p, Vector3 center, Vector2 size, Color c)
        {
            var go = LP.Box(p, c, center + Vector3.down * 0.1f, new Vector3(size.x, 0.2f, size.y));
            return LP.Solid(go);
        }

        public static Transform Rocks(Transform p, Vector3 center, int count, float radius, Color c, float minS, float maxS, int seed, System.Func<float, float, float> h = null)
        {
            var t = G("Rocks", p, Vector3.zero);
            var rnd = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float a = (float)rnd.NextDouble() * 6.283f, r = Mathf.Sqrt((float)rnd.NextDouble()) * radius;
                float x = center.x + Mathf.Cos(a) * r, z = center.z + Mathf.Sin(a) * r;
                float s = Mathf.Lerp(minS, maxS, (float)rnd.NextDouble());
                float y = (h != null ? h(x, z) : center.y) + s * 0.15f;
                var col = Color.Lerp(c, c * 0.8f, (float)rnd.NextDouble());
                col.a = 1;
                LP.Rock(t, col, new Vector3(x, y, z), new Vector3(s, s * 0.6f, s * 0.9f), rnd.Next(), new Vector3(0, (float)rnd.NextDouble() * 360f, 0));
            }
            return t;
        }

        public static Transform Tufts(Transform p, int count, float radius, float minR, Color c, int seed, System.Func<float, float, float> h)
        {
            var t = G("Grass", p, Vector3.zero);
            var rnd = new System.Random(seed);
            var mesh = LP.PrismMesh(5, 0f);
            var mats = new[] { LP.Mat(c), LP.Mat(Color.Lerp(c, Pal.Ochre, 0.4f)), LP.Mat(Color.Lerp(c, Pal.Cream, 0.3f)) };
            for (int i = 0; i < count; i++)
            {
                float a = (float)rnd.NextDouble() * 6.283f, r = Mathf.Lerp(minR, radius, Mathf.Sqrt((float)rnd.NextDouble()));
                float x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float s = 0.25f + (float)rnd.NextDouble() * 0.45f;
                LP.Part(t, mesh, mats[i % 3], new Vector3(x, h(x, z) + s * 0.4f, z), new Vector3(s * 0.7f, s, s * 0.7f), new Vector3(0, (float)rnd.NextDouble() * 360f, 0), "Tuft");
            }
            return t;
        }

        public static GameObject Mountain(Transform p, Vector3 pos, Vector3 size, int seed, Color c, bool snow)
        {
            var m = LP.Rock(p, c, pos, size, seed);
            if (snow)
                LP.Rock(m.transform, Pal.Snow, new Vector3(0, 0.33f, 0), new Vector3(0.55f, 0.45f, 0.55f), seed + 3);
            return m;
        }

        public static Transform Crates(Transform p, Vector3 pos, float yaw, int n, int seed)
        {
            var t = G("Crates", p, pos, yaw);
            var rnd = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                float s = 0.5f + (float)rnd.NextDouble() * 0.3f;
                var b = LP.Box(t, Color.Lerp(Pal.Wood, Pal.Ochre, (float)rnd.NextDouble() * 0.3f),
                    new Vector3((i % 3) * 0.75f, s / 2 + (i / 3) * 0.6f, 0), new Vector3(s, s, s), new Vector3(0, (float)rnd.NextDouble() * 20f, 0));
                LP.Solid(b);
            }
            return t;
        }

        public static GameObject Barrel(Transform p, Vector3 pos, Color c)
        {
            var b = LP.Cyl(p, c, pos + Vector3.up * 0.45f, new Vector3(0.6f, 0.9f, 0.6f), 8);
            LP.Cyl(b.transform, Pal.Steel, new Vector3(0, 0.3f, 0), new Vector3(1.03f, 0.06f, 1.03f), 8);
            LP.Cyl(b.transform, Pal.Steel, new Vector3(0, -0.3f, 0), new Vector3(1.03f, 0.06f, 1.03f), 8);
            return LP.Solid(b);
        }

        public static Light PointLight(Transform p, Vector3 pos, Color c, float range, float intensity, bool shadows = false)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        public static ParticleSystem Particles(Transform p, Vector3 pos, Vector3 boxSize, Color c, float rate, float size, float speed, float life, Vector3 gravity, bool stretch = false, bool worldSpace = true)
        {
            var go = new GameObject("Particles");
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = c;
            main.maxParticles = 3000;
            main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.gravityModifier = 0f;
            var em = ps.emission;
            em.rateOverTime = rate;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = boxSize;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = gravity.x;
            vel.y = gravity.y;
            vel.z = gravity.z;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(1, 0.8f), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = LP.SoftParticle;
            if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f;
                r.lengthScale = 1f;
            }
            ps.Play();
            return ps;
        }

        public static void Burst(Transform p, Vector3 pos, Color c, int count, float size = 0.3f, float speed = 3f)
        {
            var ps = Particles(p, pos, Vector3.one * 0.5f, c, 0, size, speed, 1.2f, new Vector3(0, -1f, 0));
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.4f;
            ps.Emit(count);
            Object.Destroy(ps.gameObject, 3f);
        }

        // ================= СТЕПЬ (1928) =================
        public static Transform Tent(Transform p, Vector3 pos, float yaw, Color c)
        {
            var t = G("Tent", p, pos, yaw);
            LP.Solid(LP.Wedge(t, c, new Vector3(0, 0.85f, 0), new Vector3(2.4f, 1.7f, 3f)));
            LP.Wedge(t, Color.Lerp(c, Color.black, 0.55f), new Vector3(0, 0.55f, 1.51f), new Vector3(0.9f, 1.1f, 0.02f));
            LP.Beam(t, Pal.WoodDark, new Vector3(0, 0, 1.7f), new Vector3(0, 1.85f, 1.55f), 0.06f);
            LP.Beam(t, Pal.WoodDark, new Vector3(0, 0, -1.7f), new Vector3(0, 1.85f, -1.55f), 0.06f);
            LP.Beam(t, Pal.Canvas * 0.8f, new Vector3(0, 1.75f, 1.55f), new Vector3(0, 0, 2.6f), 0.02f);
            LP.Beam(t, Pal.Canvas * 0.8f, new Vector3(0, 1.75f, -1.55f), new Vector3(0, 0, -2.6f), 0.02f);
            return t;
        }

        /// <summary>Казахская юрта (киіз үй).</summary>
        public static Transform Yurt(Transform p, Vector3 pos, float yaw)
        {
            var t = G("Yurt", p, pos, yaw);
            LP.Solid(LP.Cyl(t, Pal.Felt, new Vector3(0, 0.85f, 0), new Vector3(5f, 1.7f, 5f), 12));
            LP.Cyl(t, Pal.Red, new Vector3(0, 1.62f, 0), new Vector3(5.05f, 0.16f, 5.05f), 12);
            LP.Cyl(t, Pal.Hex("D8CBA8"), new Vector3(0, 2.35f, 0), new Vector3(5.3f, 1.3f, 5.3f), 12, 0.22f);
            LP.Cyl(t, Pal.WoodDark, new Vector3(0, 3.02f, 0), new Vector3(1.2f, 0.1f, 1.2f), 10);
            for (int i = 0; i < 3; i++)
                LP.Cyl(t, Pal.Red * 0.9f, new Vector3(0, 0.25f + i * 0.55f, 0), new Vector3(5.02f, 0.04f, 5.02f), 12);
            LP.Box(t, Pal.Hex("B5562A"), new Vector3(0, 0.75f, 2.48f), new Vector3(0.95f, 1.5f, 0.1f));
            LP.Box(t, Pal.Gold, new Vector3(0, 0.95f, 2.54f), new Vector3(0.5f, 0.5f, 0.02f), new Vector3(0, 0, 45));
            return t;
        }

        public static Transform Horse(Transform p, Vector3 pos, float yaw, Color c)
        {
            var t = G("Horse", p, pos, yaw);
            Color dark = Color.Lerp(c, Color.black, 0.5f);
            LP.Part(t, LP.PrismMesh(6, 0.92f), LP.Mat(c), new Vector3(0, 1.2f, 0), new Vector3(0.55f, 1.4f, 0.62f), new Vector3(90, 0, 0), "Belly");
            var neck = G("Neck", t, new Vector3(0, 1.35f, 0.6f));
            LP.Box(neck, c, new Vector3(0, 0.35f, 0.15f), new Vector3(0.28f, 0.75f, 0.35f), new Vector3(35, 0, 0));
            LP.Box(neck, dark, new Vector3(0, 0.42f, 0.0f), new Vector3(0.08f, 0.7f, 0.2f), new Vector3(35, 0, 0));
            LP.Box(neck, c, new Vector3(0, 0.7f, 0.52f), new Vector3(0.22f, 0.24f, 0.55f), new Vector3(20, 0, 0));
            LP.Box(neck, dark, new Vector3(0, 0.88f, 0.32f), new Vector3(0.06f, 0.12f, 0.06f));
            var sw = neck.gameObject.AddComponent<Sway>(); sw.Axis = Vector3.right; sw.Amp = 6f; sw.Freq = 0.2f;
            foreach (var x in new[] { -0.17f, 0.17f })
            foreach (var z in new[] { -0.5f, 0.5f })
            {
                LP.Cyl(t, c, new Vector3(x, 0.55f, z), new Vector3(0.13f, 1.0f, 0.15f), 5, 0.75f);
                LP.Box(t, Pal.Ink, new Vector3(x, 0.05f, z + 0.02f), new Vector3(0.12f, 0.1f, 0.15f));
            }
            var tail = G("Tail", t, new Vector3(0, 1.35f, -0.72f));
            LP.Box(tail, dark, new Vector3(0, -0.3f, -0.08f), new Vector3(0.1f, 0.65f, 0.1f), new Vector3(-15, 0, 0));
            var ts = tail.gameObject.AddComponent<Sway>(); ts.Axis = Vector3.forward; ts.Amp = 10f; ts.Freq = 0.5f;
            // седло
            LP.Box(t, Pal.Leather, new Vector3(0, 1.52f, 0.05f), new Vector3(0.6f, 0.08f, 0.5f));
            LP.Box(t, Pal.Red, new Vector3(0, 1.48f, 0.05f), new Vector3(0.68f, 0.04f, 0.62f));
            LP.Solid(t.GetChild(0).gameObject);
            return t;
        }

        public static Transform Campfire(Transform p, Vector3 pos)
        {
            var t = G("Campfire", p, pos);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                LP.Rock(t, Pal.StoneDark, new Vector3(Mathf.Cos(a) * 0.6f, 0.08f, Mathf.Sin(a) * 0.6f), new Vector3(0.28f, 0.2f, 0.25f), i);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                LP.Beam(t, Pal.WoodDark, new Vector3(Mathf.Cos(a) * 0.5f, 0.05f, Mathf.Sin(a) * 0.5f), new Vector3(0, 0.35f, 0), 0.1f);
            }
            var flame = LP.Part(t, LP.PrismMesh(5, 0f), LP.Glow(Pal.Hex("FF8A2A"), 4f), new Vector3(0, 0.4f, 0), new Vector3(0.45f, 0.7f, 0.45f));
            var inner = LP.Part(flame.transform, LP.PrismMesh(5, 0f), LP.Glow(Pal.Hex("FFD36A"), 5f), new Vector3(0, -0.1f, 0), new Vector3(0.55f, 0.7f, 0.55f));
            var l = PointLight(t, new Vector3(0, 0.9f, 0), Pal.Hex("FF9A4A"), 9f, 2.2f, true);
            var f = t.gameObject.AddComponent<Flicker>();
            f.L = l; f.Base = 2.2f; f.Amp = 0.7f; f.ScaleTarget = flame.transform;
            flame.AddComponent<Spinner>().Speed = 40f;
            Fx.Sparks(t, new Vector3(0, 0.6f, 0), Pal.Hex("FFB35A"), 6f);
            Fx.SmokeColumn(t, new Vector3(0, 1.0f, 0), new Color(0.5f, 0.48f, 0.47f, 0.5f), 5f, 0.5f, 0.75f);
            return t;
        }

        /// <summary>Деревянная буровая вышка 1920-х.</summary>
        public static Transform DrillRig(Transform p, Vector3 pos, float yaw, out Transform pipe, out Transform wheel)
        {
            var t = G("DrillRig", p, pos, yaw);
            LP.Solid(LP.Box(t, Pal.WoodDark, new Vector3(0, 0.15f, 0), new Vector3(3.8f, 0.3f, 3.8f)));
            float H = 8f;
            var bases = new[] { new Vector3(-1.5f, 0.3f, -1.5f), new Vector3(1.5f, 0.3f, -1.5f), new Vector3(1.5f, 0.3f, 1.5f), new Vector3(-1.5f, 0.3f, 1.5f) };
            var tops = new Vector3[4];
            for (int i = 0; i < 4; i++) tops[i] = new Vector3(bases[i].x * 0.18f, H, bases[i].z * 0.18f);
            for (int i = 0; i < 4; i++) LP.Beam(t, Pal.Wood, bases[i], tops[i], 0.17f);
            float[] levels = { 2f, 4f, 6f };
            float prev = 0.3f;
            foreach (var y in levels)
            {
                float f = (y - 0.3f) / (H - 0.3f), f0 = (prev - 0.3f) / (H - 0.3f);
                for (int i = 0; i < 4; i++)
                {
                    var a = Vector3.Lerp(bases[i], tops[i], f);
                    var b = Vector3.Lerp(bases[(i + 1) % 4], tops[(i + 1) % 4], f);
                    LP.Beam(t, Pal.Wood, a, b, 0.1f);
                    var a0 = Vector3.Lerp(bases[i], tops[i], f0);
                    LP.Beam(t, Pal.WoodDark, a0, b, 0.06f);
                }
                prev = y;
            }
            LP.Box(t, Pal.WoodDark, new Vector3(0, H + 0.15f, 0), new Vector3(1.0f, 0.3f, 1.0f));
            var wp = G("Wheel", t, new Vector3(0, H + 0.6f, 0));
            LP.Cyl(wp, Pal.Steel, Vector3.zero, new Vector3(0.8f, 0.12f, 0.8f), 10, 1f, new Vector3(0, 0, 90));
            wheel = wp;
            var pp = G("Pipe", t, new Vector3(0, 0.3f, 0));
            LP.Cyl(pp, Pal.Steel, new Vector3(0, (H - 0.6f) / 2f, 0), new Vector3(0.14f, H - 0.6f, 0.14f), 6);
            LP.Box(pp, Pal.StoneDark, new Vector3(0, 1.2f, 0), new Vector3(0.3f, 0.12f, 0.3f));
            pipe = pp;
            // Лебёдка и сарай двигателя
            var shed = G("Shed", t, new Vector3(3.2f, 0, 0));
            LP.Solid(LP.Box(shed, Pal.Wood, new Vector3(0, 0.75f, 0), new Vector3(1.8f, 1.5f, 1.6f)));
            LP.Wedge(shed, Pal.WoodDark, new Vector3(0, 1.75f, 0), new Vector3(2.0f, 0.5f, 1.8f), new Vector3(0, 90, 0));
            LP.Cyl(shed, Pal.Steel, new Vector3(0.3f, 2.2f, 0.4f), new Vector3(0.18f, 1.2f, 0.18f), 6);
            LP.Beam(t, Pal.Ink, new Vector3(0, H + 0.6f, 0), new Vector3(2.6f, 1.2f, 0), 0.03f);
            // Трубы на земле
            for (int i = 0; i < 5; i++)
                LP.Cyl(t, Pal.Steel * 0.9f, new Vector3(-2.8f, 0.1f + (i % 2) * 0.12f, -1f + i * 0.15f), new Vector3(0.12f, 3.5f, 0.12f), 6, 1f, new Vector3(90, 0, 0));
            return t;
        }

        /// <summary>Колонка керна (образец породы) с рудными прослоями.</summary>
        public static Transform Core(Transform p, Vector3 pos)
        {
            var t = G("Core", p, pos);
            Color[] layers = { Pal.Stone, Pal.Steppe, Pal.Stone * 0.9f, Pal.Malachite, Pal.Bornite, Pal.Chalco, Pal.Malachite * 0.8f, Pal.Stone };
            float y = 0f;
            for (int i = 0; i < layers.Length; i++)
            {
                float hgt = i == 3 || i == 4 || i == 5 ? 0.18f : 0.13f;
                var col = layers[i]; col.a = 1;
                LP.Cyl(t, col, new Vector3(0, y + hgt / 2f, 0), new Vector3(0.16f, hgt, 0.16f), 8);
                y += hgt;
            }
            return t;
        }

        /// <summary>Выход медной руды: камни с малахитом / азуритом.</summary>
        public static Transform Outcrop(Transform p, Vector3 pos, Color stain, int seed)
        {
            var t = G("Outcrop", p, pos);
            var rnd = new System.Random(seed);
            for (int i = 0; i < 6; i++)
            {
                float s = 0.6f + (float)rnd.NextDouble() * 0.9f;
                var r = LP.Rock(t, Color.Lerp(Pal.Stone, Pal.SteppeDark, 0.4f), new Vector3((float)rnd.NextDouble() * 2.4f - 1.2f, s * 0.2f, (float)rnd.NextDouble() * 2.4f - 1.2f),
                    new Vector3(s, s * 0.65f, s * 0.9f), rnd.Next(), new Vector3(0, rnd.Next(0, 360), 0));
                if (i < 4)
                    LP.Rock(r.transform, stain, new Vector3(0.12f, 0.28f, 0.1f), new Vector3(0.55f, 0.35f, 0.6f), rnd.Next());
            }
            LP.Solid(t.GetChild(0).gameObject);
            return t;
        }

        // ================= МОСКВА (1930) =================
        public static Transform Building(Transform p, Vector3 pos, float yaw, float w, float d, int floors, Color wall, Color trim, bool pilasters, bool lit = false)
        {
            var t = G("Building", p, pos, yaw);
            float h = floors * 3.2f + 1.2f;
            LP.Solid(LP.Box(t, wall, new Vector3(0, h / 2f, 0), new Vector3(w, h, d)));
            int cols = Mathf.Max(1, Mathf.RoundToInt(w / 3f));
            var tex = Tex.Facade(wall, Pal.Glass, Color.Lerp(wall, Color.white, 0.35f), cols, floors,
                Mathf.RoundToInt(pos.x * 7f + pos.z * 13f), lit ? 0.85f : 0.22f, out var emi);
            var mat = new Material(LP.GlowMat) { name = "Facade" };
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.06f);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", emi);
            mat.SetColor("_EmissionColor", Color.white * 1.8f);
            var fac = LP.Part(t, LP.QuadMesh, mat, new Vector3(0, 1.2f + floors * 1.6f, d / 2f + 0.02f), new Vector3(w - 0.4f, floors * 3.2f, 1), new Vector3(0, 180, 0), "Facade");
            LP.Box(t, Color.Lerp(wall, Color.black, 0.35f), new Vector3(0, 0.6f, 0), new Vector3(w + 0.1f, 1.2f, d + 0.1f));
            LP.Box(t, trim, new Vector3(0, h + 0.15f, 0), new Vector3(w + 0.5f, 0.35f, d + 0.5f));
            LP.Box(t, trim, new Vector3(0, 1.25f + 3.2f, d / 2f + 0.08f), new Vector3(w, 0.18f, 0.16f));
            if (pilasters)
            {
                int n = Mathf.Max(2, Mathf.RoundToInt(w / 6f));
                for (int i = 0; i <= n; i++)
                    LP.Box(t, trim, new Vector3(-w / 2f + w * i / n, h / 2f + 0.6f, d / 2f + 0.1f), new Vector3(0.45f, h - 1.2f, 0.2f));
            }
            return t;
        }

        public static Transform StreetLamp(Transform p, Vector3 pos, bool on)
        {
            var t = G("Lamp", p, pos);
            LP.Cyl(t, Pal.Ink, new Vector3(0, 2.2f, 0), new Vector3(0.12f, 4.4f, 0.12f), 6);
            LP.Cyl(t, Pal.Ink, new Vector3(0, 0.3f, 0), new Vector3(0.3f, 0.6f, 0.3f), 6, 0.6f);
            LP.Beam(t, Pal.Ink, new Vector3(0, 4.3f, 0), new Vector3(0.7f, 4.45f, 0), 0.06f);
            LP.Part(t, LP.Ico0Mesh, on ? LP.Glow(Pal.LightWarm, 3f) : LP.Mat(Pal.Cream), new Vector3(0.75f, 4.2f, 0), new Vector3(0.35f, 0.35f, 0.35f));
            if (on) PointLight(t, new Vector3(0.75f, 4f, 0), Pal.LightWarm, 9f, 1.4f);
            return t;
        }

        /// <summary>Извозчичьи сани: лошадь под расписной дугой с бубенцами, оглобли, кузов, полозья, извозчик в армяке.</summary>
        public static Transform Sleigh(Transform p, Vector3 pos, float yaw, Color horse, Color body, int seed)
        {
            var t = G("Sleigh", p, pos, yaw);
            var run = t.gameObject.AddComponent<SleighRun>();
            // --- лошадь с подвижными ногами ---
            var hz = 2.35f;
            var hb = G("HorseBody", t, new Vector3(0, 0, hz));
            run.Body = hb;
            Color dark = Color.Lerp(horse, Color.black, 0.5f);
            LP.Part(hb, LP.PrismMesh(6, 0.92f), LP.Mat(horse), new Vector3(0, 1.2f, 0), new Vector3(0.55f, 1.4f, 0.62f), new Vector3(90, 0, 0), "Belly");
            var neck = G("Neck", hb, new Vector3(0, 1.35f, 0.6f));
            LP.Box(neck, horse, new Vector3(0, 0.35f, 0.15f), new Vector3(0.28f, 0.75f, 0.35f), new Vector3(35, 0, 0));
            LP.Box(neck, dark, new Vector3(0, 0.42f, 0.0f), new Vector3(0.08f, 0.7f, 0.2f), new Vector3(35, 0, 0));
            LP.Box(neck, horse, new Vector3(0, 0.7f, 0.52f), new Vector3(0.22f, 0.24f, 0.55f), new Vector3(20, 0, 0));
            LP.Box(neck, dark, new Vector3(0, 0.88f, 0.32f), new Vector3(0.06f, 0.12f, 0.06f));
            LP.Box(neck, Pal.Leather, new Vector3(0, 0.7f, 0.55f), new Vector3(0.24f, 0.05f, 0.4f), new Vector3(20, 0, 0)); // уздечка
            run.Neck = neck;
            var tail = G("Tail", hb, new Vector3(0, 1.35f, -0.72f));
            LP.Box(tail, dark, new Vector3(0, -0.3f, -0.08f), new Vector3(0.1f, 0.65f, 0.1f), new Vector3(-15, 0, 0));
            var ts = tail.gameObject.AddComponent<Sway>(); ts.Axis = Vector3.forward; ts.Amp = 12f; ts.Freq = 0.7f;
            run.Legs = new Transform[4];
            int li = 0;
            foreach (var z in new[] { 0.5f, -0.5f })
            foreach (var x in new[] { -0.17f, 0.17f })
            {
                var hip = G("Leg", hb, new Vector3(x, 1.05f, z));
                LP.Cyl(hip, horse, new Vector3(0, -0.5f, 0), new Vector3(0.13f, 1.0f, 0.15f), 5, 0.75f);
                LP.Box(hip, Pal.Ink, new Vector3(0, -1.0f, 0.02f), new Vector3(0.12f, 0.1f, 0.15f));
                run.Legs[li++] = hip;
            }
            // хомут и дуга с бубенцами — узнаваемый русский запряг
            LP.Part(hb, LP.PrismMesh(8, 1f), LP.Mat(Pal.Leather), new Vector3(0, 1.62f, 0.62f), new Vector3(0.5f, 0.12f, 0.5f), new Vector3(70, 0, 0), "Collar");
            var arc = G("Duga", hb, new Vector3(0, 1.15f, 0.5f));
            Color dugaCol = seed % 2 == 0 ? Pal.Red : Pal.Hex("2E5A3A");
            const int segs = 7;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * i / segs, a1 = Mathf.PI * (i + 1) / segs;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.42f, Mathf.Sin(a0) * 0.75f, 0);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.42f, Mathf.Sin(a1) * 0.75f, 0);
                LP.Beam(arc, i == segs / 2 ? Pal.Gold : dugaCol, p0, p1, 0.06f);
            }
            for (int i = -1; i <= 1; i++)
                LP.Part(arc, LP.IcoMesh, LP.Mat(Pal.Gold, 0.6f, 0.8f), new Vector3(i * 0.08f, 0.62f, 0), Vector3.one * 0.07f);
            // оглобли и постромки
            foreach (var sx in new[] { -1f, 1f })
            {
                LP.Beam(t, Pal.WoodDark, new Vector3(sx * 0.45f, 0.55f, 0.75f), new Vector3(sx * 0.4f, 1.2f, hz + 0.55f), 0.05f);
                LP.Beam(t, Pal.Leather, new Vector3(sx * 0.3f, 0.6f, 0.8f), new Vector3(sx * 0.25f, 1.25f, hz - 0.2f), 0.02f);
            }
            // --- кузов саней ---
            Color wood = body;
            foreach (var sx in new[] { -0.48f, 0.48f })
            {
                LP.Box(t, Pal.Steel, new Vector3(sx, 0.04f, -0.15f), new Vector3(0.06f, 0.05f, 2.0f));
                LP.Box(t, Pal.Steel, new Vector3(sx, 0.2f, 0.95f), new Vector3(0.06f, 0.05f, 0.45f), new Vector3(-45, 0, 0));
                for (int k = 0; k < 3; k++) LP.Box(t, Pal.WoodDark, new Vector3(sx, 0.2f, -0.9f + k * 0.75f), new Vector3(0.05f, 0.32f, 0.05f));
            }
            LP.Box(t, wood, new Vector3(0, 0.45f, -0.2f), new Vector3(1.05f, 0.35f, 1.7f));
            LP.Box(t, Color.Lerp(wood, Color.white, 0.15f), new Vector3(0, 0.75f, -0.95f), new Vector3(1.05f, 0.5f, 0.12f), new Vector3(-12, 0, 0));
            LP.Box(t, wood, new Vector3(0, 0.62f, 0.62f), new Vector3(1.0f, 0.3f, 0.12f), new Vector3(20, 0, 0));
            LP.Box(t, Pal.Hex("7A2A24"), new Vector3(0, 0.64f, -0.55f), new Vector3(0.95f, 0.06f, 0.65f)); // полость (меховое покрывало)
            LP.Box(t, Pal.Hex("5A4A3A"), new Vector3(0, 0.66f, 0.1f), new Vector3(0.7f, 0.08f, 0.45f));
            // извозчик
            var driver = CharacterFactory.Build("Извозчик", new Look
            {
                LongCoat = true, CoatColor = Pal.Hex(seed % 2 == 0 ? "2A3448" : "3A2E26"), Pants = Pal.Hex("2A2A2A"),
                Hat = Hat.Ushanka, HatColor = Pal.Hex("3A2E22"), Beard = true, Hair = Pal.Hex("6A4A2A")
            }, t, Vector3.zero, yaw);
            driver.transform.localPosition = new Vector3(0, 0.22f, 0.05f);
            driver.transform.localRotation = Quaternion.identity;
            driver.Pose = Pose.Sit;
            run.Driver = driver;
            return t;
        }

        public static Transform Tram(Transform p, Vector3 pos, float yaw)
        {
            var t = G("Tram", p, pos, yaw);
            LP.Box(t, Pal.Red, new Vector3(0, 1.05f, 0), new Vector3(2.3f, 1.2f, 9f));
            LP.Box(t, Pal.Cream, new Vector3(0, 2.15f, 0), new Vector3(2.25f, 1.0f, 8.8f));
            LP.Box(t, Pal.Steel, new Vector3(0, 2.75f, 0), new Vector3(2.1f, 0.2f, 8.4f));
            for (int i = 0; i < 6; i++)
            {
                float z = -3.5f + i * 1.4f;
                LP.Box(t, Pal.Glass, new Vector3(1.14f, 2.15f, z), new Vector3(0.04f, 0.7f, 1.0f));
                LP.Box(t, Pal.Glass, new Vector3(-1.14f, 2.15f, z), new Vector3(0.04f, 0.7f, 1.0f));
            }
            LP.Box(t, Pal.Glass, new Vector3(0, 2.15f, 4.41f), new Vector3(1.6f, 0.7f, 0.04f));
            LP.Box(t, Pal.Ink, new Vector3(0, 0.35f, 0), new Vector3(1.8f, 0.4f, 7.5f));
            LP.Beam(t, Pal.Ink, new Vector3(0, 2.85f, -2f), new Vector3(0, 5.3f, -4.5f), 0.06f);
            LP.Part(t, LP.Ico0Mesh, LP.Glow(Pal.LightWarm, 2f), new Vector3(0, 1.3f, 4.52f), new Vector3(0.25f, 0.25f, 0.1f));
            LP.Solid(t.GetChild(0).gameObject);
            return t;
        }

        public static Transform Door(Transform p, Vector3 pos, float yaw, Color frame, Color leaf, string plaque = null)
        {
            var t = G("Door", p, pos, yaw);
            LP.Box(t, frame, new Vector3(0, 1.25f, 0), new Vector3(1.5f, 2.5f, 0.12f));
            LP.Box(t, leaf, new Vector3(0, 1.15f, 0.05f), new Vector3(1.25f, 2.25f, 0.06f));
            LP.Box(t, Color.Lerp(leaf, Color.black, 0.2f), new Vector3(0, 1.6f, 0.085f), new Vector3(0.95f, 0.7f, 0.02f));
            LP.Box(t, Color.Lerp(leaf, Color.black, 0.2f), new Vector3(0, 0.65f, 0.085f), new Vector3(0.95f, 0.7f, 0.02f));
            LP.Ball(t, Pal.Gold, new Vector3(0.45f, 1.1f, 0.12f), Vector3.one * 0.07f, true);
            if (plaque != null)
            {
                LP.Box(t, Pal.Ink, new Vector3(0, 2.0f, 0.09f), new Vector3(0.7f, 0.2f, 0.02f));
                WorldText.Make(t, plaque, new Vector3(0, 2.0f, 0.105f), new Vector3(0, 180, 0), 0.09f, Pal.Gold, 0.68f);
            }
            return t;
        }

        public static Transform Bench(Transform p, Vector3 pos, float yaw, Color c)
        {
            var t = G("Bench", p, pos, yaw);
            LP.Solid(LP.Box(t, c, new Vector3(0, 0.45f, 0), new Vector3(2f, 0.08f, 0.45f)));
            LP.Box(t, c, new Vector3(0, 0.85f, -0.2f), new Vector3(2f, 0.5f, 0.06f));
            foreach (var x in new[] { -0.85f, 0.85f })
                LP.Box(t, Pal.Ink, new Vector3(x, 0.22f, 0), new Vector3(0.08f, 0.45f, 0.4f));
            return t;
        }

        public static GameObject GlobeLamp(Transform p, Vector3 pos, float intensity, float range)
        {
            var t = G("Globe", p, pos);
            LP.Beam(t, Pal.Ink, Vector3.zero, new Vector3(0, 0.6f, 0), 0.03f);
            LP.Part(t, LP.IcoMesh, LP.Glow(Pal.LightWarm, 2.2f), Vector3.zero, Vector3.one * 0.4f);
            if (intensity > 0) PointLight(t, new Vector3(0, -0.3f, 0), Pal.LightWarm, range, intensity);
            return t.gameObject;
        }

        /// <summary>Длинный коридор учреждения вдоль +Z: двухцветные стены, ковровая дорожка, двери.</summary>
        public static Transform Corridor(Transform p, Vector3 origin, float length, Color low, Color high, Color floor, bool carpet, int doors, string[] plaques, float lampIntensity = 1.1f)
        {
            var t = G("Corridor", p, origin);
            float w = 4.2f, h = 3.8f;
            Floor(t, new Vector3(0, 0, length / 2f), new Vector2(w, length + 2f), floor);
            LP.Box(t, Color.Lerp(high, Color.white, 0.2f), new Vector3(0, h + 0.1f, length / 2f), new Vector3(w, 0.2f, length + 2f));
            foreach (var sx in new[] { -1f, 1f })
            {
                LP.Solid(LP.Box(t, low, new Vector3(sx * (w / 2f + 0.1f), 0.8f, length / 2f), new Vector3(0.2f, 1.6f, length + 2f)));
                LP.Solid(LP.Box(t, high, new Vector3(sx * (w / 2f + 0.1f), 1.6f + (h - 1.6f) / 2f, length / 2f), new Vector3(0.2f, h - 1.6f, length + 2f)));
                LP.Box(t, Color.Lerp(low, Color.black, 0.3f), new Vector3(sx * (w / 2f - 0.01f), 1.6f, length / 2f), new Vector3(0.04f, 0.06f, length + 2f));
            }
            LP.Solid(LP.Box(t, high, new Vector3(0, h / 2f, -1.1f), new Vector3(w, h, 0.2f)));
            if (carpet)
            {
                var mat = LP.Tex(Tex.Carpet(Pal.DarkRed, Pal.LampGreen), Color.white, new Vector2(1, length / 2f));
                LP.Part(t, LP.QuadMesh, mat, new Vector3(0, 0.012f, length / 2f), new Vector3(1.8f, length, 1), new Vector3(90, 0, 0), "Carpet");
            }
            for (int i = 0; i < doors; i++)
            {
                float z = 4f + i * (length - 8f) / Mathf.Max(1, doors - 1);
                float sx = i % 2 == 0 ? -1f : 1f;
                string pl = plaques != null && i < plaques.Length ? plaques[i] : null;
                Door(t, new Vector3(sx * (w / 2f - 0.02f), 0, z), sx < 0 ? 90 : -90, Color.Lerp(low, Color.black, 0.4f), Pal.Wood, pl);
            }
            for (float z = 3f; z < length; z += 7f)
                GlobeLamp(t, new Vector3(0, h - 0.6f, z), lampIntensity, 9f);
            return t;
        }

        // ================= КАБИНЕТ =================
        public static Transform Desk(Transform p, Vector3 pos, float yaw, Color wood)
        {
            var t = G("Desk", p, pos, yaw);
            LP.Solid(LP.Box(t, wood, new Vector3(0, 0.76f, 0), new Vector3(2.0f, 0.08f, 1.05f)));
            LP.Box(t, Pal.LampGreen, new Vector3(0, 0.805f, 0), new Vector3(1.6f, 0.01f, 0.8f));
            LP.Box(t, Color.Lerp(wood, Color.black, 0.2f), new Vector3(-0.68f, 0.37f, 0), new Vector3(0.6f, 0.74f, 0.95f));
            LP.Box(t, Color.Lerp(wood, Color.black, 0.2f), new Vector3(0.68f, 0.37f, 0), new Vector3(0.6f, 0.74f, 0.95f));
            for (int i = 0; i < 3; i++)
            {
                LP.Box(t, Color.Lerp(wood, Color.black, 0.35f), new Vector3(0.68f, 0.15f + i * 0.22f, 0.48f), new Vector3(0.5f, 0.18f, 0.02f));
                LP.Ball(t, Pal.Gold, new Vector3(0.68f, 0.15f + i * 0.22f, 0.5f), Vector3.one * 0.04f, true);
            }
            return t;
        }

        public static Transform Chair(Transform p, Vector3 pos, float yaw, Color wood)
        {
            var t = G("Chair", p, pos, yaw);
            LP.Box(t, wood, new Vector3(0, 0.46f, 0), new Vector3(0.5f, 0.06f, 0.5f));
            LP.Box(t, wood, new Vector3(0, 0.85f, -0.23f), new Vector3(0.5f, 0.7f, 0.05f));
            foreach (var x in new[] { -0.22f, 0.22f })
            foreach (var z in new[] { -0.22f, 0.22f })
                LP.Box(t, wood, new Vector3(x, 0.23f, z), new Vector3(0.05f, 0.46f, 0.05f));
            return t;
        }

        /// <summary>Настольная лампа с зелёным абажуром.</summary>
        public static Light GreenLamp(Transform p, Vector3 pos, float yaw, float intensity = 2.6f)
        {
            var t = G("GreenLamp", p, pos, yaw);
            LP.Cyl(t, Pal.Gold * 0.8f, new Vector3(0, 0.03f, 0), new Vector3(0.22f, 0.06f, 0.22f), 8);
            LP.Beam(t, Pal.Gold * 0.8f, new Vector3(0, 0.05f, 0), new Vector3(0, 0.38f, 0.05f), 0.025f);
            LP.Part(t, LP.PrismMesh(8, 0.55f), LP.Glow(Pal.LampGreen, 0.35f), new Vector3(0, 0.42f, 0.08f), new Vector3(0.42f, 0.14f, 0.22f), new Vector3(0, 0, 0), "Shade");
            LP.Part(t, LP.Ico0Mesh, LP.Glow(Pal.LightWarm, 4f), new Vector3(0, 0.36f, 0.08f), Vector3.one * 0.08f);
            var l = PointLight(t, new Vector3(0, 0.3f, 0.1f), Pal.LightWarm, 7f, intensity, true);
            return l;
        }

        public static Transform Phone(Transform p, Vector3 pos, float yaw)
        {
            var t = G("Phone", p, pos, yaw);
            LP.Box(t, Pal.Ink, new Vector3(0, 0.05f, 0), new Vector3(0.22f, 0.1f, 0.18f));
            LP.Cyl(t, Pal.Cream * 0.9f, new Vector3(0, 0.1f, 0.05f), new Vector3(0.08f, 0.01f, 0.08f), 8);
            LP.Box(t, Pal.Ink, new Vector3(0, 0.15f, -0.02f), new Vector3(0.26f, 0.05f, 0.06f));
            return t;
        }

        public static GameObject Folder(Transform p, Vector3 pos, float yaw, Color c)
        {
            var go = LP.Box(p, c, pos, new Vector3(0.34f, 0.035f, 0.46f), new Vector3(0, yaw, 0));
            LP.Box(go.transform, Pal.Cream, new Vector3(0, 0.1f, 0), new Vector3(0.96f, 0.4f, 0.96f));
            LP.Box(go.transform, Pal.DarkRed, new Vector3(0.0f, 0.55f, 0.0f), new Vector3(0.05f, 0.1f, 1.02f));
            return go;
        }

        public static Transform Stamp(Transform p, Vector3 pos)
        {
            var t = G("Stamp", p, pos);
            LP.Box(t, Pal.DarkRed, new Vector3(0, 0.03f, 0), new Vector3(0.16f, 0.06f, 0.1f));
            LP.Box(t, Pal.WoodDark, new Vector3(0, 0.08f, 0), new Vector3(0.12f, 0.05f, 0.07f));
            LP.Cyl(t, Pal.WoodDark, new Vector3(0, 0.17f, 0), new Vector3(0.05f, 0.14f, 0.05f), 8);
            LP.Ball(t, Pal.WoodDark, new Vector3(0, 0.27f, 0), Vector3.one * 0.09f);
            return t;
        }

        public static Transform Bookshelf(Transform p, Vector3 pos, float yaw, float w, int shelves, int seed)
        {
            var t = G("Shelf", p, pos, yaw);
            var rnd = new System.Random(seed);
            float h = shelves * 0.45f + 0.1f;
            LP.Solid(LP.Box(t, Pal.WoodDark, new Vector3(0, h / 2f, -0.18f), new Vector3(w, h, 0.04f)));
            LP.Box(t, Pal.WoodDark, new Vector3(-w / 2f, h / 2f, 0), new Vector3(0.05f, h, 0.4f));
            LP.Box(t, Pal.WoodDark, new Vector3(w / 2f, h / 2f, 0), new Vector3(0.05f, h, 0.4f));
            Color[] bc = { Pal.DarkRed, Pal.Navy, Pal.LampGreen, Pal.Ochre * 0.8f, Pal.Leather, Pal.PaperDark };
            for (int s = 0; s < shelves; s++)
            {
                float y = 0.05f + s * 0.45f;
                LP.Box(t, Pal.Wood, new Vector3(0, y, 0), new Vector3(w, 0.04f, 0.4f));
                float x = -w / 2f + 0.06f;
                while (x < w / 2f - 0.12f)
                {
                    float bw = 0.05f + (float)rnd.NextDouble() * 0.06f, bh = 0.26f + (float)rnd.NextDouble() * 0.1f;
                    var col = bc[rnd.Next(bc.Length)];
                    if (rnd.NextDouble() < 0.12) { x += 0.12f; continue; }
                    LP.Box(t, col, new Vector3(x + bw / 2f, y + 0.02f + bh / 2f, 0), new Vector3(bw, bh, 0.28f));
                    x += bw + 0.005f;
                }
            }
            return t;
        }

        /// <summary>Архивный стеллаж с коробками.</summary>
        public static Transform ArchiveRack(Transform p, Vector3 pos, float yaw, float len, int seed)
        {
            var t = G("Rack", p, pos, yaw);
            var rnd = new System.Random(seed);
            for (int s = 0; s < 5; s++)
                LP.Box(t, Pal.Steel * 0.8f, new Vector3(0, 0.1f + s * 0.55f, 0), new Vector3(0.7f, 0.04f, len));
            foreach (var z in new[] { -len / 2f, len / 2f })
            foreach (var x in new[] { -0.33f, 0.33f })
                LP.Box(t, Pal.Steel * 0.7f, new Vector3(x, 1.3f, z), new Vector3(0.05f, 2.6f, 0.05f));
            for (int s = 0; s < 5; s++)
                for (float z = -len / 2f + 0.25f; z < len / 2f - 0.2f; z += 0.42f)
                {
                    if (rnd.NextDouble() < 0.15) continue;
                    var c = Color.Lerp(Pal.PaperDark, Pal.Ochre * 0.7f, (float)rnd.NextDouble()); c.a = 1;
                    LP.Box(t, c, new Vector3(0, 0.12f + s * 0.55f + 0.17f, z), new Vector3(0.6f, 0.34f, 0.38f));
                }
            LP.Solid(LP.Box(t, Pal.Steel, new Vector3(0, 1.3f, 0), new Vector3(0.6f, 2.6f, len - 0.1f))).GetComponent<MeshRenderer>().enabled = false;
            return t;
        }

        /// <summary>Настенная карта КазССР с подписями городов.</summary>
        public static Transform WallMap(Transform p, Vector3 pos, float yaw, float width, bool modern, out Renderer mapRenderer)
        {
            var t = G("Map", p, pos, yaw);
            float hgt = width * 500f / 860f;
            LP.Box(t, Pal.WoodDark, new Vector3(0, 0, 0.04f), new Vector3(width + 0.16f, hgt + 0.16f, 0.06f));
            var q = LP.Part(t, LP.QuadMesh, LP.Tex(Tex.Map(modern), Color.white, Vector2.one), Vector3.zero, new Vector3(width, hgt, 1), default, "MapSheet");
            mapRenderer = q.GetComponent<Renderer>();
            return t;
        }

        public static Vector3 MapPoint(float width, float lon, float lat)
        {
            float hgt = width * 500f / 860f;
            var uv = Tex.GeoToUV(lon, lat);
            return new Vector3((uv.x - 0.5f) * width, (uv.y - 0.5f) * hgt, -0.005f);
        }

        // ================= РУДНИК (1942) =================
        /// <summary>Шахтный копёр.</summary>
        public static Transform Headframe(Transform p, Vector3 pos, float yaw, out Transform wheel)
        {
            var t = G("Headframe", p, pos, yaw);
            Color c = Pal.Hex("3A2E28");
            float H = 12f;
            var bases = new[] { new Vector3(-2, 0, -2), new Vector3(2, 0, -2), new Vector3(2, 0, 2), new Vector3(-2, 0, 2) };
            foreach (var b in bases) LP.Beam(t, c, b, new Vector3(b.x * 0.35f, H, b.z * 0.35f), 0.25f);
            LP.Beam(t, c, new Vector3(0, 0, -6), new Vector3(0, H, -0.6f), 0.3f);
            for (float y = 3; y < H; y += 3)
            {
                float f = y / H;
                float s = Mathf.Lerp(2f, 0.7f, f);
                LP.Box(t, c, new Vector3(0, y, -s), new Vector3(s * 2f, 0.15f, 0.15f));
                LP.Box(t, c, new Vector3(0, y, s), new Vector3(s * 2f, 0.15f, 0.15f));
                LP.Box(t, c, new Vector3(-s, y, 0), new Vector3(0.15f, 0.15f, s * 2f));
                LP.Box(t, c, new Vector3(s, y, 0), new Vector3(0.15f, 0.15f, s * 2f));
            }
            LP.Box(t, c, new Vector3(0, H, 0), new Vector3(1.8f, 0.3f, 1.8f));
            var wp = G("Wheel", t, new Vector3(0, H + 1f, 0));
            LP.Cyl(wp, Pal.Steel, Vector3.zero, new Vector3(2f, 0.15f, 2f), 12, 1f, new Vector3(0, 0, 90));
            LP.Cyl(wp, Pal.Red, Vector3.zero, new Vector3(0.4f, 0.3f, 0.4f), 8, 1f, new Vector3(0, 0, 90));
            wheel = wp;
            LP.Solid(LP.Box(t, Pal.Hex("6A5A48"), new Vector3(0, 1.2f, 0), new Vector3(3.2f, 2.4f, 3.2f)));
            LP.Wedge(t, Pal.Hex("4A3E34"), new Vector3(0, 2.8f, 0), new Vector3(3.6f, 0.8f, 3.6f));
            LP.Box(t, Pal.Ink, new Vector3(0, 0.9f, 1.62f), new Vector3(1.2f, 1.8f, 0.05f));
            // Звезда на копре
            LP.Part(t, LP.StarMesh, LP.Glow(Pal.Red, 2f), new Vector3(0, H + 2.6f, 0), Vector3.one * 1.1f);
            return t;
        }

        public static Transform OrePile(Transform p, Vector3 pos, float size, Color c, int seed)
        {
            var t = G("Ore", p, pos);
            LP.Solid(LP.Part(t, LP.PrismMesh(7, 0.25f), LP.Mat(c), new Vector3(0, size * 0.3f, 0), new Vector3(size, size * 0.6f, size)));
            Rocks(t, Vector3.zero, 12, size * 0.6f, c * 1.2f, 0.25f, 0.6f, seed);
            return t;
        }

        public static Transform Barracks(Transform p, Vector3 pos, float yaw, float len, Color wall)
        {
            var t = G("Barracks", p, pos, yaw);
            LP.Solid(LP.Box(t, wall, new Vector3(0, 1.4f, 0), new Vector3(6f, 2.8f, len)));
            LP.Wedge(t, Pal.Hex("4B4540"), new Vector3(0, 3.5f, 0), new Vector3(6.8f, 1.4f, len + 0.6f));
            int wi = Mathf.Abs(Mathf.RoundToInt(pos.x * 3f + pos.z));
            for (float z = -len / 2f + 2f; z < len / 2f - 1f; z += 3f)
            {
                foreach (var sx in new[] { 1f, -1f })
                {
                    // рама, подоконник и стекло; часть окон горит — в бараках живут посменно
                    LP.Box(t, Pal.WoodDark, new Vector3(sx * 3.02f, 1.7f, z), new Vector3(0.06f, 1.18f, 1.28f));
                    LP.Box(t, Color.Lerp(wall, Color.white, 0.2f), new Vector3(sx * 3.06f, 1.08f, z), new Vector3(0.14f, 0.07f, 1.4f));
                    bool lit = (wi++ * 7 + 3) % 5 < 2;
                    var glass = LP.Box(t, Pal.Glass, new Vector3(sx * 3.05f, 1.7f, z), new Vector3(0.03f, 1f, 1.1f));
                    if (lit) glass.GetComponent<Renderer>().sharedMaterial = LP.Glow(new Color(1f, 0.6f, 0.28f), 0.75f);
                    LP.Box(t, Pal.WoodDark, new Vector3(sx * 3.07f, 1.7f, z), new Vector3(0.02f, 1f, 0.05f));
                    LP.Box(t, Pal.WoodDark, new Vector3(sx * 3.07f, 1.85f, z), new Vector3(0.02f, 0.05f, 1.1f));
                }
            }
            LP.Box(t, Pal.WoodDark, new Vector3(0, 1.1f, len / 2f + 0.03f), new Vector3(1.2f, 2.2f, 0.06f));
            return t;
        }

        public static Transform Loudspeaker(Transform p, Vector3 pos, float yaw)
        {
            var t = G("Loudspeaker", p, pos, yaw);
            LP.Cyl(t, Pal.WoodDark, new Vector3(0, 3.2f, 0), new Vector3(0.22f, 6.4f, 0.22f), 6);
            LP.Beam(t, Pal.WoodDark, new Vector3(-0.8f, 5.8f, 0), new Vector3(0.8f, 5.8f, 0), 0.1f);
            LP.Part(t, LP.PrismMesh(8, 0.25f), LP.Mat(Pal.Hex("3E4A44"), 0.4f), new Vector3(0, 5.9f, 0.5f), new Vector3(0.8f, 1.0f, 0.8f), new Vector3(-80, 0, 0), "Horn");
            return t;
        }

        public static Transform Rails(Transform p, Vector3 from, Vector3 to)
        {
            var t = G("Rails", p, Vector3.zero);
            Vector3 dir = (to - from).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir) * 0.75f;
            float len = Vector3.Distance(from, to);
            LP.Beam(t, Pal.Steel, from + side + Vector3.up * 0.12f, to + side + Vector3.up * 0.12f, 0.1f).transform.localScale = new Vector3(0.08f, len, 0.12f);
            LP.Beam(t, Pal.Steel, from - side + Vector3.up * 0.12f, to - side + Vector3.up * 0.12f, 0.1f).transform.localScale = new Vector3(0.08f, len, 0.12f);
            for (float d = 0; d < len; d += 1.2f)
            {
                var c = from + dir * d;
                LP.Box(t, Pal.WoodDark, c + Vector3.up * 0.04f, new Vector3(2.4f, 0.08f, 0.25f), new Vector3(0, Quaternion.LookRotation(dir).eulerAngles.y, 0));
            }
            return t;
        }

        public static Transform Wagon(Transform p, Vector3 pos, float yaw, Color c, bool loaded)
        {
            var t = G("Wagon", p, pos, yaw);
            LP.Solid(LP.Box(t, c, new Vector3(0, 1.5f, 0), new Vector3(2.8f, 1.6f, 8f)));
            LP.Box(t, Color.Lerp(c, Color.black, 0.3f), new Vector3(0, 0.55f, 0), new Vector3(2.2f, 0.4f, 7.4f));
            for (float z = -3f; z <= 3f; z += 6f)
            foreach (var x in new[] { -0.75f, 0.75f })
            {
                LP.Cyl(t, Pal.Ink, new Vector3(x, 0.45f, z - 0.5f), new Vector3(0.8f, 0.12f, 0.8f), 10, 1f, new Vector3(0, 0, 90));
                LP.Cyl(t, Pal.Ink, new Vector3(x, 0.45f, z + 0.5f), new Vector3(0.8f, 0.12f, 0.8f), 10, 1f, new Vector3(0, 0, 90));
            }
            for (float z = -3.5f; z <= 3.5f; z += 1.75f)
            {
                LP.Box(t, Color.Lerp(c, Color.black, 0.25f), new Vector3(1.42f, 1.5f, z), new Vector3(0.06f, 1.6f, 0.12f));
                LP.Box(t, Color.Lerp(c, Color.black, 0.25f), new Vector3(-1.42f, 1.5f, z), new Vector3(0.06f, 1.6f, 0.12f));
            }
            if (loaded) Rocks(t, new Vector3(0, 2.3f, 0), 18, 1.2f, Pal.Manganese, 0.4f, 0.8f, (int)(pos.z * 10));
            return t;
        }

        public static Transform Truck(Transform p, Vector3 pos, float yaw, Color body, out Transform[] wheels, out Transform load)
        {
            var t = G("Truck", p, pos, yaw);
            Color dark = Color.Lerp(body, Color.black, 0.45f);
            LP.Box(t, Pal.Ink, new Vector3(0, 0.75f, -0.2f), new Vector3(1.6f, 0.22f, 5.0f));
            LP.Box(t, body, new Vector3(0, 1.25f, 1.75f), new Vector3(1.05f, 0.75f, 1.4f));
            LP.Box(t, Pal.Hex("2B2B2B"), new Vector3(0, 1.25f, 2.47f), new Vector3(1.0f, 0.85f, 0.06f));
            for (int i = 0; i < 6; i++) LP.Box(t, Pal.Steel, new Vector3(-0.4f + i * 0.16f, 1.25f, 2.5f), new Vector3(0.03f, 0.7f, 0.02f));
            LP.Cyl(t, Pal.Cream, new Vector3(-0.62f, 1.45f, 2.35f), new Vector3(0.22f, 0.12f, 0.22f), 8, 1f, new Vector3(90, 0, 0));
            LP.Cyl(t, Pal.Cream, new Vector3(0.62f, 1.45f, 2.35f), new Vector3(0.22f, 0.12f, 0.22f), 8, 1f, new Vector3(90, 0, 0));
            LP.Box(t, dark, new Vector3(-0.82f, 1.0f, 1.75f), new Vector3(0.42f, 0.1f, 1.3f), new Vector3(-6, 0, 0));
            LP.Box(t, dark, new Vector3(0.82f, 1.0f, 1.75f), new Vector3(0.42f, 0.1f, 1.3f), new Vector3(-6, 0, 0));
            LP.Box(t, body, new Vector3(0, 1.6f, 0.45f), new Vector3(1.9f, 1.4f, 1.3f));
            LP.Box(t, dark, new Vector3(0, 2.34f, 0.45f), new Vector3(2.0f, 0.08f, 1.45f));
            LP.Box(t, Pal.Glass, new Vector3(0, 1.95f, 1.11f), new Vector3(1.5f, 0.5f, 0.03f));
            LP.Box(t, Pal.Glass, new Vector3(0.96f, 1.9f, 0.45f), new Vector3(0.03f, 0.5f, 0.8f));
            LP.Box(t, Pal.Glass, new Vector3(-0.96f, 1.9f, 0.45f), new Vector3(0.03f, 0.5f, 0.8f));
            LP.Box(t, Pal.Wood, new Vector3(0, 1.0f, -1.45f), new Vector3(2.1f, 0.12f, 2.9f));
            LP.Box(t, Pal.Wood, new Vector3(1.03f, 1.33f, -1.45f), new Vector3(0.07f, 0.55f, 2.9f));
            LP.Box(t, Pal.Wood, new Vector3(-1.03f, 1.33f, -1.45f), new Vector3(0.07f, 0.55f, 2.9f));
            LP.Box(t, Pal.Wood, new Vector3(0, 1.33f, -2.88f), new Vector3(2.1f, 0.55f, 0.07f));
            LP.Box(t, Pal.Wood, new Vector3(0, 1.33f, -0.02f), new Vector3(2.1f, 0.55f, 0.07f));
            load = G("Load", t, new Vector3(0, 1.1f, -1.45f));
            Rocks(load, Vector3.zero, 14, 0.9f, Pal.Manganese, 0.35f, 0.6f, 42);
            var ws = new List<Transform>();
            foreach (var z in new[] { 1.75f, -1.7f })
            foreach (var x in new[] { -0.85f, 0.85f })
            {
                var w = G("Wheel", t, new Vector3(x, 0.45f, z));
                LP.Cyl(w, Pal.Ink, Vector3.zero, new Vector3(0.9f, 0.26f, 0.9f), 10, 1f, new Vector3(0, 0, 90));
                LP.Cyl(w, Pal.Steel, new Vector3(x > 0 ? 0.08f : -0.08f, 0, 0), new Vector3(0.4f, 0.14f, 0.4f), 6, 1f, new Vector3(0, 0, 90));
                ws.Add(w);
            }
            wheels = ws.ToArray();
            return t;
        }

        /// <summary>Балбал — древнетюркское каменное изваяние на невысоком кургане.</summary>
        public static Transform Balbal(Transform p, Vector3 pos, float yaw)
        {
            var t = G("Balbal", p, pos, yaw);
            Color stone = Pal.Hex("8E8678"), dark = Pal.Hex("5E574C");
            // курган из камней
            LP.Part(t, LP.PrismMesh(9, 0.35f), LP.Mat(Pal.Hex("9A8A66")), new Vector3(0, -0.05f, 0), new Vector3(3.6f, 0.45f, 3.6f), default, "Kurgan");
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                LP.Rock(t, Pal.Hex("7A7264"), new Vector3(Mathf.Cos(a) * 1.5f, 0.12f, Mathf.Sin(a) * 1.5f), new Vector3(0.35f, 0.25f, 0.3f), i + 40);
            }
            var fig = G("Figure", t, new Vector3(0, 0.2f, 0), 0);
            fig.localEulerAngles = new Vector3(-4f, 0, 2f);
            LP.Solid(LP.Box(fig, stone, new Vector3(0, 0.6f, 0), new Vector3(0.52f, 1.2f, 0.32f)));
            LP.Part(fig, LP.Ico0Mesh, LP.Mat(stone), new Vector3(0, 1.38f, 0.01f), new Vector3(0.44f, 0.5f, 0.36f), default, "Head");
            // черты лица и руки с чашей, выбитые в камне
            LP.Box(fig, dark, new Vector3(-0.09f, 1.42f, 0.17f), new Vector3(0.1f, 0.03f, 0.02f));
            LP.Box(fig, dark, new Vector3(0.09f, 1.42f, 0.17f), new Vector3(0.1f, 0.03f, 0.02f));
            LP.Box(fig, dark, new Vector3(0, 1.3f, 0.18f), new Vector3(0.2f, 0.03f, 0.02f), new Vector3(0, 0, 0));
            LP.Box(fig, dark, new Vector3(-0.06f, 1.27f, 0.18f), new Vector3(0.12f, 0.025f, 0.02f), new Vector3(0, 0, 25));
            LP.Box(fig, dark, new Vector3(0.06f, 1.27f, 0.18f), new Vector3(0.12f, 0.025f, 0.02f), new Vector3(0, 0, -25));
            LP.Box(fig, dark, new Vector3(0, 0.78f, 0.165f), new Vector3(0.34f, 0.035f, 0.02f), new Vector3(0, 0, -12));
            LP.Cyl(fig, dark, new Vector3(0.05f, 0.86f, 0.17f), new Vector3(0.1f, 0.1f, 0.03f), 6, 0.8f, new Vector3(90, 0, 0));
            // лишайник
            LP.Box(fig, Pal.Hex("A8A04A"), new Vector3(0.18f, 0.25f, 0.165f), new Vector3(0.12f, 0.08f, 0.01f));
            LP.Box(fig, Pal.Hex("B89A4A"), new Vector3(-0.2f, 1.0f, -0.165f), new Vector3(0.1f, 0.14f, 0.01f));
            return t;
        }

        public static Transform Flag(Transform p, Vector3 pos, Color c, float h = 2.2f, bool indoor = false)
        {
            var t = G("Flag", p, pos);
            LP.Cyl(t, Pal.WoodDark, new Vector3(0, h / 2f, 0), new Vector3(0.07f, h, 0.07f), 6);
            float fw = Mathf.Clamp(h * 0.32f, 0.8f, 1.8f);
            var cloth = Fx.Cloth(t, new Vector3(0.03f, h - fw * 0.33f, 0), fw, fw * 0.62f, c);
            if (indoor) cloth.GetComponent<ClothWave>().Strength = 0.22f;
            else { var s = cloth.AddComponent<Sway>(); s.Axis = Vector3.up; s.Amp = 10f; s.Freq = 0.15f; }
            LP.Part(t, LP.IcoMesh, LP.Mat(Pal.Gold, 0.6f, 0.6f), new Vector3(0, h + 0.05f, 0), Vector3.one * 0.12f);
            return t;
        }

        // ================= АЛМА-АТА (1946) =================
        public static Transform Poplar(Transform p, Vector3 pos, float h, int seed)
        {
            var t = G("Poplar", p, pos);
            LP.Cyl(t, Pal.WoodDark, new Vector3(0, h * 0.15f, 0), new Vector3(0.3f, h * 0.3f, 0.3f), 5);
            var c = Color.Lerp(Pal.Poplar, Pal.Leaf, (seed % 5) / 5f);
            LP.Part(t, LP.PrismMesh(6, 0.15f), LP.Mat(c), new Vector3(0, h * 0.6f, 0), new Vector3(1.6f, h * 0.85f, 1.6f), new Vector3(0, seed * 37 % 60, 0), "Crown");
            LP.Solid(t.GetChild(0).gameObject);
            return t;
        }

        public static Transform AppleTree(Transform p, Vector3 pos, int seed)
        {
            var t = G("AppleTree", p, pos);
            LP.Cyl(t, Pal.WoodDark, new Vector3(0, 0.8f, 0), new Vector3(0.25f, 1.6f, 0.25f), 5, 0.8f);
            LP.Ball(t, Pal.Leaf, new Vector3(0, 2.3f, 0), new Vector3(2.6f, 2f, 2.6f), true);
            var rnd = new System.Random(seed);
            for (int i = 0; i < 9; i++)
            {
                var d = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() * 0.5f, (float)rnd.NextDouble() - 0.5f).normalized;
                LP.Ball(t, i % 3 == 0 ? Pal.Blossom : Color.white, new Vector3(0, 2.3f, 0) + d * 1.15f, Vector3.one * 0.35f, true);
            }
            LP.Solid(t.GetChild(0).gameObject);
            return t;
        }

        public static Transform Aryk(Transform p, Vector3 from, Vector3 to)
        {
            var t = G("Aryk", p, Vector3.zero);
            var dir = to - from;
            float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            var mid = (from + to) / 2f;
            LP.Box(t, Pal.StoneDark, mid + Vector3.up * 0.02f, new Vector3(1.1f, 0.05f, dir.magnitude), new Vector3(0, yaw, 0));
            var w = LP.Part(t, LP.BoxMesh, LP.Mat(Pal.Water, 0.9f), mid + Vector3.up * 0.06f, new Vector3(0.8f, 0.03f, dir.magnitude), new Vector3(0, yaw, 0), "Water");
            return t;
        }

        public static Transform House(Transform p, Vector3 pos, float yaw, Color wall, Color roof, Color shutters)
        {
            var t = G("House", p, pos, yaw);
            LP.Solid(LP.Box(t, wall, new Vector3(0, 1.5f, 0), new Vector3(7f, 3f, 5f)));
            LP.Wedge(t, roof, new Vector3(0, 3.6f, 0), new Vector3(5.6f, 1.2f, 7.6f), new Vector3(0, 90, 0));
            for (int i = -1; i <= 1; i++)
            {
                LP.Box(t, Pal.Glass, new Vector3(i * 2.2f, 1.7f, 2.52f), new Vector3(0.9f, 1.1f, 0.04f));
                LP.Box(t, shutters, new Vector3(i * 2.2f - 0.7f, 1.7f, 2.55f), new Vector3(0.45f, 1.2f, 0.05f));
                LP.Box(t, shutters, new Vector3(i * 2.2f + 0.7f, 1.7f, 2.55f), new Vector3(0.45f, 1.2f, 0.05f));
                LP.Box(t, Pal.Cream, new Vector3(i * 2.2f, 2.35f, 2.56f), new Vector3(1.4f, 0.12f, 0.06f));
            }
            return t;
        }

        /// <summary>Одна секция «Академии»: колонны, фронтон.</summary>
        public static Transform AcademyWing(Transform p, Vector3 pos, float yaw, float w, float h, Color wall, Color trim, bool portico)
        {
            var t = G("Wing", p, pos, yaw);
            LP.Solid(LP.Box(t, wall, new Vector3(0, h / 2f, 0), new Vector3(w, h, 8f)));
            LP.Box(t, trim, new Vector3(0, h + 0.2f, 0), new Vector3(w + 0.4f, 0.4f, 8.4f));
            LP.Box(t, Color.Lerp(wall, Color.black, 0.15f), new Vector3(0, 0.5f, 0), new Vector3(w + 0.2f, 1f, 8.2f));
            var tex = Tex.Window(wall, Pal.Glass, trim);
            var mat = LP.Tex(tex, Color.white, new Vector2(Mathf.Max(1, Mathf.Round(w / 3f)), Mathf.Max(1, Mathf.Round((h - 1f) / 3.2f))));
            LP.Part(t, LP.QuadMesh, mat, new Vector3(0, 1f + (h - 1f) / 2f, 4.02f), new Vector3(w - 0.6f, h - 1.4f, 1), new Vector3(0, 180, 0), "Facade");
            if (portico)
            {
                int n = 6;
                for (int i = 0; i < n; i++)
                    LP.Cyl(t, Pal.Cream, new Vector3(-w * 0.35f + i * w * 0.7f / (n - 1), h / 2f, 5.3f), new Vector3(0.6f, h, 0.6f), 8);
                LP.Box(t, trim, new Vector3(0, h + 0.1f, 5.3f), new Vector3(w * 0.8f, 0.5f, 1.6f));
                LP.Wedge(t, trim, new Vector3(0, h + 1.1f, 5.3f), new Vector3(w * 0.8f, 1.5f, 1.6f));
                LP.Box(t, Pal.Cream, new Vector3(0, 0.15f, 5.8f), new Vector3(w * 0.85f, 0.3f, 3f));
            }
            return t;
        }

        public static Transform Scaffold(Transform p, Vector3 pos, float yaw, float w, float h, float d)
        {
            var t = G("Scaffold", p, pos, yaw);
            Color c = Pal.Wood;
            for (float x = -w / 2f; x <= w / 2f + 0.01f; x += w / Mathf.Max(1, Mathf.Round(w / 2.5f)))
            {
                LP.Box(t, c, new Vector3(x, h / 2f, d / 2f), new Vector3(0.12f, h, 0.12f));
                LP.Box(t, c, new Vector3(x, h / 2f, d / 2f + 1.2f), new Vector3(0.12f, h, 0.12f));
            }
            for (float y = 2f; y < h; y += 2f)
            {
                LP.Box(t, c, new Vector3(0, y, d / 2f + 0.6f), new Vector3(w, 0.08f, 1.3f));
                LP.Box(t, c, new Vector3(0, y + 1f, d / 2f + 1.2f), new Vector3(w, 0.08f, 0.08f));
            }
            return t;
        }

        public static Transform Crane(Transform p, Vector3 pos, float yaw, float h)
        {
            var t = G("Crane", p, pos, yaw);
            LP.Box(t, Pal.Ochre, new Vector3(0, h / 2f, 0), new Vector3(0.6f, h, 0.6f));
            var arm = G("Arm", t, new Vector3(0, h, 0));
            LP.Box(arm, Pal.Ochre, new Vector3(0, 0, 4f), new Vector3(0.4f, 0.4f, 10f));
            LP.Box(arm, Pal.StoneDark, new Vector3(0, -0.4f, -1.2f), new Vector3(1f, 0.8f, 1f));
            LP.Beam(arm, Pal.Ink, new Vector3(0, 0, 8.5f), new Vector3(0, -6f, 8.5f), 0.04f);
            var s = arm.gameObject.AddComponent<Sway>(); s.Axis = Vector3.up; s.Amp = 25f; s.Freq = 0.05f;
            return t;
        }

        public static Transform Poster(Transform p, Vector3 pos, float yaw, Color bg, Color band, int seed, string caption)
        {
            var t = G("Poster", p, pos, yaw);
            LP.Part(t, LP.QuadMesh, LP.Tex(Tex.Poster(bg, band, Pal.Cream, seed), Color.white, Vector2.one), Vector3.zero, new Vector3(1.2f, 1.6f, 1), default, "Sheet");
            if (!string.IsNullOrEmpty(caption))
                WorldText.Make(t, caption, new Vector3(0, -0.55f, -0.01f), Vector3.zero, 0.13f, Pal.Cream, 1.1f, true);
            return t;
        }
    }
}
