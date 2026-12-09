using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Phenomenon
{
    /// <summary>
    /// Атмосферные эффекты: пыль и пылинки в воздухе, позёмка, степные смерчи, перекати-поле,
    /// парящие беркуты и стайки птиц, дым и искры костра, лепестки, лучи света, флаги на ветру.
    /// </summary>
    public static class Fx
    {
        /// <summary>Направление ветра (мир, xz).</summary>
        public static Vector3 Wind = new Vector3(1f, 0f, 0.35f).normalized;

        static Material _alpha, _add, _smoke, _petal, _shaft;
        static Texture2D _smokeTex, _petalTex, _shaftTex;

        static Material NewParticle(Texture tex, bool additive)
        {
            var m = new Material(LP.ParticleMat);
            m.SetTexture("_BaseMap", tex);
            m.SetTexture("_MainTex", tex);
            if (additive)
            {
                m.SetFloat("_Blend", 2f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.One);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            }
            m.renderQueue = 3000;
            return m;
        }

        public static Material Additive => _add ? _add : (_add = NewParticle(Tex.SoftDot(), true));
        public static Material Smoke => _smoke ? _smoke : (_smoke = NewParticle(SmokeTex, false));
        public static Material Petal => _petal ? _petal : (_petal = NewParticle(PetalTex, false));
        public static Material Shaft => _shaft ? _shaft : (_shaft = NewParticle(ShaftTex, true));

        /// <summary>Клуб дыма/пыли: мягкое пятно с шумом по краю.</summary>
        static Texture2D SmokeTex
        {
            get
            {
                if (_smokeTex) return _smokeTex;
                int n = 128;
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float nz = Mathf.PerlinNoise(x * 0.07f, y * 0.07f) * 0.6f + Mathf.PerlinNoise(x * 0.17f + 9, y * 0.17f + 3) * 0.4f;
                    float a = Mathf.Clamp01(1f - r * (0.85f + nz * 0.5f));
                    a = a * a * (3f - 2f * a);
                    a *= 0.55f + nz * 0.6f;
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(a));
                }
                return _smokeTex = Tex.Make(n, n, px, TextureWrapMode.Clamp);
            }
        }

        /// <summary>Лепесток: вытянутый овал с прожилкой.</summary>
        static Texture2D PetalTex
        {
            get
            {
                if (_petalTex) return _petalTex;
                int n = 32;
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx * 2.2f + dy * dy);
                    float a = Mathf.Clamp01((1f - r) * 6f);
                    float shade = 0.85f + 0.15f * (1f - Mathf.Abs(dx) * 2f);
                    px[y * n + x] = new Color(shade, shade, shade, a);
                }
                return _petalTex = Tex.Make(n, n, px, TextureWrapMode.Clamp);
            }
        }

        /// <summary>Луч света: мягкие края по ширине, затухание по длине.</summary>
        static Texture2D ShaftTex
        {
            get
            {
                if (_shaftTex) return _shaftTex;
                int w = 64, h = 128;
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                    float edge = Mathf.Sin(u * Mathf.PI);
                    edge = Mathf.Pow(edge, 1.6f);
                    float streak = 0.75f + 0.25f * Mathf.PerlinNoise(u * 9f, 0.5f);
                    float fade = Mathf.SmoothStep(0, 1, v) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1f - v) * 6f));
                    px[y * w + x] = new Color(1, 1, 1, edge * fade * streak);
                }
                return _shaftTex = Tex.Make(w, h, px, TextureWrapMode.Clamp);
            }
        }

        static ParticleSystem NewPS(Transform parent, string name, Vector3 pos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 2000;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static Gradient Fade(Color c, float inT = 0.15f, float outT = 0.75f)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(c.a, inT), new GradientAlphaKey(c.a, outT), new GradientAlphaKey(0, 1) });
            return g;
        }

        // ================= Вокруг камеры =================

        /// <summary>Пылинки, медленно плывущие в воздухе (видны в солнечном свете).</summary>
        public static ParticleSystem Motes(Transform parent, Color c, float rate = 40f, float area = 26f)
        {
            var ps = NewPS(parent, "Motes", Vector3.zero, LP.SoftParticle);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
            main.startColor = Color.white;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(area, 6f, area);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = Wind.x * 0.25f; vel.y = 0.03f; vel.z = Wind.z * 0.25f;
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.25f; nz.frequency = 0.3f; nz.scrollSpeed = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(c, 0.2f, 0.7f);
            ps.gameObject.AddComponent<FollowCam>().Offset = new Vector3(0, 2.5f, 0);
            ps.Play();
            return ps;
        }

        /// <summary>Позёмка: низкие облачка пыли, гонимые ветром по земле.</summary>
        public static ParticleSystem WindDust(Transform parent, Color c, float rate = 7f, float speed = 4f)
        {
            var ps = NewPS(parent, "WindDust", Vector3.zero, Smoke);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = Color.white;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(60f, 0.3f, 60f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(Wind.x * speed * 0.6f, Wind.x * speed * 1.3f);
            vel.y = new ParticleSystem.MinMaxCurve(0.05f, 0.3f);
            vel.z = new ParticleSystem.MinMaxCurve(Wind.z * speed * 0.6f, Wind.z * speed * 1.3f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.4f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(c, 0.3f, 0.6f);
            ps.gameObject.AddComponent<FollowCam>().Offset = new Vector3(0, -1.2f, 0);
            ps.Play();
            return ps;
        }

        /// <summary>Снег/лепестки/пепел, падающие вокруг камеры.</summary>
        public static ParticleSystem Petals(Transform parent, Color a, Color b, float rate = 18f)
        {
            var ps = NewPS(parent, "Petals", Vector3.zero, Petal);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 1f, 30f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(Wind.x * 0.6f, Wind.x * 1f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.7f, -0.4f);
            vel.z = new ParticleSystem.MinMaxCurve(Wind.z * 0.6f, Wind.z * 1f);
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.8f; nz.frequency = 0.6f; nz.scrollSpeed = 0.4f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(Color.white, 0.1f, 0.85f);
            ps.gameObject.AddComponent<FollowCam>().Offset = new Vector3(0, 7f, 0);
            ps.Play();
            return ps;
        }

        // ================= Точечные =================

        /// <summary>Дым костра/трубы: клубы растут, светлеют и сносятся ветром.</summary>
        public static ParticleSystem SmokeColumn(Transform parent, Vector3 pos, Color c, float rate = 5f, float size = 0.6f, float rise = 0.8f, float drift = 1f)
        {
            var ps = NewPS(parent, "Smoke", pos, Smoke);
            var main = ps.main;
            bool small = size < 0.2f;
            main.startLifetime = small ? new ParticleSystem.MinMaxCurve(2f, 3.2f) : new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(rise * 0.6f, rise);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = Color.white;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.15f;
            sh.rotation = new Vector3(-90, 0, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0, 1, Wind.x * 1.4f * drift));
            vel.y = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Constant(0, 1, 0f));
            vel.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0, 1, Wind.z * 1.4f * drift));
            var nz = ps.noise; nz.enabled = true; nz.strength = small ? 0.03f : 0.35f; nz.frequency = small ? 2f : 0.35f; nz.scrollSpeed = 0.3f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.5f, 1, 3.5f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c * 0.7f, 0), new GradientColorKey(c, 0.4f), new GradientColorKey(Color.Lerp(c, Color.white, 0.3f), 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(c.a, 0.12f), new GradientAlphaKey(c.a * 0.5f, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            ps.Play();
            return ps;
        }

        /// <summary>Искры: яркие точки, вылетают вверх и гаснут.</summary>
        public static ParticleSystem Sparks(Transform parent, Vector3 pos, Color c, float rate = 7f)
        {
            var ps = NewPS(parent, "Sparks", pos, Additive);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
            main.startColor = c;
            main.gravityModifier = -0.05f;
            var em = ps.emission; em.rateOverTime = rate;
            em.SetBursts(new[] { new ParticleSystem.Burst(0.5f, 4, 10, 0, 2.7f) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 18f; sh.radius = 0.2f; sh.rotation = new Vector3(-90, 0, 0);
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.5f; nz.frequency = 1.2f; nz.scrollSpeed = 1f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(c, 0.3f), new GradientColorKey(new Color(1f, 0.3f, 0.1f), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.6f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f;
            r.lengthScale = 1.5f;
            ps.Play();
            return ps;
        }

        /// <summary>Пыльный столб/облако при ударе, падении, выгрузке руды.</summary>
        public static void Puff(Vector3 pos, Color c, int count = 14, float size = 0.8f, float speed = 1.4f)
        {
            var ps = NewPS(null, "Puff", pos, Smoke);
            var main = ps.main;
            main.loop = false;
            main.duration = 0.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = Color.white;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.4f;
            var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 0.3f; lim.dampen = 0.08f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.6f, 1, 2.2f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(c, 0.05f, 0.4f);
            ps.Play();
        }

        /// <summary>Шлейф пыли за машиной/телегой: интенсивность задаётся извне (SetTrail).</summary>
        public static ParticleSystem Trail(Transform parent, Vector3 localPos, Color c)
        {
            var ps = NewPS(parent, "Trail", localPos, Smoke);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = Color.white;
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1.8f, 0.2f, 0.4f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.5f, 1, 2.6f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(c, 0.1f, 0.4f);
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.3f; nz.frequency = 0.4f;
            ps.Play();
            return ps;
        }

        public static void SetTrail(ParticleSystem ps, float rate)
        {
            if (!ps) return;
            var em = ps.emission;
            em.rateOverTime = rate;
        }

        /// <summary>Кирпичная труба котельной с дымом.</summary>
        public static Transform Chimney(Transform parent, Vector3 pos, float h, Color brick, Color smoke)
        {
            var t = LP.Group("Chimney", parent, pos);
            LP.Solid(LP.Cyl(t, brick, new Vector3(0, h / 2f, 0), new Vector3(1.1f, h, 1.1f), 8, 0.7f));
            LP.Cyl(t, brick * 0.8f, new Vector3(0, h, 0), new Vector3(0.95f, 0.35f, 0.95f), 8);
            LP.Box(t, brick * 0.9f, new Vector3(0, 0.8f, 0), new Vector3(2.4f, 1.6f, 2.4f));
            SmokeColumn(t, new Vector3(0, h + 0.3f, 0), smoke, 5f, 1.2f, 1.4f);
            return t;
        }

        /// <summary>Степной смерч-«пылевой дьявол»: бродит по степи, то возникает, то исчезает.</summary>
        public static Transform DustDevil(Transform parent, Vector3 center, float radius, Func<float, float, float> h, Color c, int seed)
        {
            var ps = NewPS(parent, "DustDevil", center, Smoke);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission; em.rateOverTime = 60f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.5f; sh.rotation = new Vector3(-90, 0, 0);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.radial = new ParticleSystem.MinMaxCurve(0.1f, 0.6f);
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.y = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.2f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(c, 0.15f, 0.55f);
            var w = ps.gameObject.AddComponent<Wanderer>();
            w.Center = center; w.Radius = radius; w.Height = h; w.Seed = seed; w.PS = ps; w.Rate = 60f;
            ps.Play();
            return ps.transform;
        }

        /// <summary>Перекати-поле: катится по ветру, подпрыгивает, возвращается с наветренной стороны.</summary>
        public static void Tumbleweeds(Transform parent, int n, Func<float, float, float> h, int seed)
        {
            var rnd = new System.Random(seed);
            var mesh = TumbleMesh(seed);
            var mat = LP.Mat(Pal.Hex("A88A5A"));
            for (int i = 0; i < n; i++)
            {
                var go = LP.Part(parent, mesh, mat, new Vector3(0, -100, 0), Vector3.one * (0.7f + (float)rnd.NextDouble() * 0.6f), default, "Tumbleweed");
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                var tw = go.AddComponent<Tumble>();
                tw.Height = h;
                tw.Delay = i * 6f + (float)rnd.NextDouble() * 6f;
            }
        }

        static Mesh TumbleMesh(int seed)
        {
            var mb = new MeshBuilder();
            var rnd = new System.Random(seed);
            for (int i = 0; i < 70; i++)
            {
                var a = UnityEngine.Random.onUnitSphere * 0.42f;
                var dir = UnityEngine.Random.onUnitSphere;
                var b = a + dir * (0.25f + (float)rnd.NextDouble() * 0.35f);
                b = Vector3.ClampMagnitude(b, 0.48f);
                var side = Vector3.Cross(dir, UnityEngine.Random.onUnitSphere).normalized * 0.018f;
                mb.Tri(a - side, a + side, b, Vector3.Cross(b - a, side));
                mb.Tri(a - side, b, a + side, -Vector3.Cross(b - a, side));
            }
            return mb.Build("Tumbleweed");
        }

        /// <summary>Парящие хищные птицы (беркут, коршун) — медленные круги в небе.</summary>
        public static void Raptors(Transform parent, Vector3 center, int n, float height, int seed)
        {
            var rnd = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                var bird = Bird(parent, Pal.Hex("3A2E26"), 1.6f);
                var s = bird.gameObject.AddComponent<Soar>();
                s.Center = center + new Vector3((float)rnd.NextDouble() * 40 - 20, height + (float)rnd.NextDouble() * 12f, (float)rnd.NextDouble() * 40 - 20);
                s.Radius = 18f + (float)rnd.NextDouble() * 20f;
                s.Speed = 0.12f + (float)rnd.NextDouble() * 0.06f;
                s.Phase = (float)rnd.NextDouble() * 6.28f;
                s.Wings = bird.GetComponent<BirdWings>();
            }
        }

        /// <summary>Стайка мелких птиц, время от времени пролетающая над степью.</summary>
        public static void Flocks(Transform parent, int birds, float height, Color c)
        {
            var root = LP.Group("Flock", parent, Vector3.zero);
            var f = root.gameObject.AddComponent<Flock>();
            f.Height = height;
            for (int i = 0; i < birds; i++)
            {
                var b = Bird(root, c, 0.35f);
                b.GetComponent<BirdWings>().Speed = 14f + UnityEngine.Random.value * 6f;
                f.Birds.Add(b);
            }
        }

        static Transform Bird(Transform parent, Color c, float span)
        {
            var t = LP.Group("Bird", parent, new Vector3(0, -100, 0));
            var mat = LP.Mat(c);
            var body = LP.Part(t, LP.PrismMesh(4, 0.3f), mat, Vector3.zero, new Vector3(0.12f, 0.5f, 0.12f) * span, new Vector3(90, 0, 0), "Body");
            var wl = LP.Group("WingL", t, Vector3.zero);
            var wr = LP.Group("WingR", t, Vector3.zero);
            LP.Box(wl, c, new Vector3(-0.25f * span, 0, 0.02f * span), new Vector3(0.5f * span, 0.01f * span, 0.18f * span), new Vector3(0, 8, 0));
            LP.Box(wr, c, new Vector3(0.25f * span, 0, 0.02f * span), new Vector3(0.5f * span, 0.01f * span, 0.18f * span), new Vector3(0, -8, 0));
            LP.Box(t, c, new Vector3(0, 0, -0.26f * span), new Vector3(0.12f * span, 0.01f * span, 0.14f * span));
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            var w = t.gameObject.AddComponent<BirdWings>();
            w.L = wl; w.R = wr;
            return t;
        }

        /// <summary>Луч света из окна/лампы (аддитивная полупрозрачная плоскость крест-накрест).</summary>
        public static Transform LightShaft(Transform parent, Vector3 top, Vector3 dir, float length, float width, Color c)
        {
            var t = LP.Group("LightShaft", parent, top);
            t.rotation = Quaternion.FromToRotation(Vector3.down, dir.normalized);
            var mat = new Material(Shaft);
            mat.SetColor("_BaseColor", c);
            for (int i = 0; i < 2; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                UnityEngine.Object.Destroy(q.GetComponent<Collider>());
                q.name = "Shaft";
                q.transform.SetParent(t, false);
                q.transform.localPosition = new Vector3(0, -length / 2f, 0);
                q.transform.localRotation = Quaternion.Euler(0, i * 90f, 0);
                q.transform.localScale = new Vector3(width, length, 1);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            t.gameObject.AddComponent<ShaftShimmer>().Mat = mat;
            // пылинки, кружащие в луче
            var ps = NewPS(t, "BeamDust", new Vector3(0, -length * 0.5f, 0), Additive);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.035f);
            main.startColor = new Color(c.r, c.g, c.b, 1f);
            var em = ps.emission; em.rateOverTime = 10f * width * length;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(width * 0.5f, length * 0.9f, width * 0.5f);
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.1f; nz.frequency = 0.4f; nz.scrollSpeed = 0.1f;
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(new Color(1, 1, 1, 0.8f), 0.2f, 0.7f);
            ps.Play();
            return t;
        }

        /// <summary>Пар изо рта на морозе.</summary>
        public static Breath Breath(LowPolyCharacter c)
        {
            if (c == null || c.Head == null) return null;
            var ps = NewPS(c.Head, "Breath", new Vector3(0, -0.06f, 0.16f), Smoke);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = Color.white;
            main.playOnAwake = false;
            var em = ps.emission; em.rateOverTime = 0f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = 0.02f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.6f, 1, 3.2f));
            var col = ps.colorOverLifetime; col.enabled = true; col.color = Fade(new Color(0.95f, 0.97f, 1f, 0.32f), 0.08f, 0.35f);
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.12f; nz.frequency = 0.8f;
            ps.Play();
            var b = ps.gameObject.AddComponent<Breath>();
            b.PS = ps;
            return b;
        }

        /// <summary>Печная труба на крыше с дымком.</summary>
        public static void RoofSmoke(Transform parent, Vector3 pos, Color brick, Color smoke)
        {
            var t = LP.Group("RoofChimney", parent, pos);
            LP.Box(t, brick, new Vector3(0, 0.6f, 0), new Vector3(0.6f, 1.2f, 0.6f));
            LP.Box(t, brick * 0.8f, new Vector3(0, 1.25f, 0), new Vector3(0.75f, 0.12f, 0.75f));
            SmokeColumn(t, new Vector3(0, 1.4f, 0), smoke, 3f, 0.5f, 0.9f);
        }

        // ================= Флаг =================
        /// <summary>Ткань флага: сетка, волна бежит от древка.</summary>
        public static GameObject Cloth(Transform parent, Vector3 pos, float w, float h, Color c)
        {
            var go = new GameObject("Cloth");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Foliage.PlainMat;
            mr.shadowCastingMode = ShadowCastingMode.On;
            var cl = go.AddComponent<ClothWave>();
            cl.Init(mf, w, h, c);
            return go;
        }
    }

    // ================= Компоненты =================

    /// <summary>Держит объект у камеры (для эффектов «вокруг игрока»).</summary>
    public class FollowCam : MonoBehaviour
    {
        public Vector3 Offset;
        Transform cam;
        void LateUpdate()
        {
            if (!cam) { var c = Camera.main; if (!c) return; cam = c.transform; }
            transform.position = cam.position + Offset;
        }
    }

    public class Wanderer : MonoBehaviour
    {
        public Vector3 Center;
        public float Radius = 60f, Rate = 40f;
        public Func<float, float, float> Height;
        public int Seed;
        public ParticleSystem PS;
        Vector3 target;
        float life, cycle;

        void Start()
        {
            UnityEngine.Random.InitState(Seed);
            Respawn();
        }

        void Respawn()
        {
            var a = UnityEngine.Random.value * 6.28f;
            var r = Mathf.Lerp(Radius * 0.3f, Radius, UnityEngine.Random.value);
            var p = Center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            transform.position = p;
            target = p + Fx.Wind * 40f + new Vector3(UnityEngine.Random.value * 20 - 10, 0, UnityEngine.Random.value * 20 - 10);
            cycle = 18f + UnityEngine.Random.value * 14f;
            life = 0;
        }

        void Update()
        {
            life += Time.deltaTime;
            var p = Vector3.MoveTowards(transform.position, target, 2.2f * Time.deltaTime);
            p += new Vector3(Mathf.Sin(Time.time * 0.7f + Seed), 0, Mathf.Cos(Time.time * 0.5f + Seed)) * Time.deltaTime;
            if (Height != null) p.y = Height(p.x, p.z);
            transform.position = p;
            float k = Mathf.Clamp01(life / 3f) * Mathf.Clamp01((cycle - life) / 4f);
            var em = PS.emission;
            em.rateOverTime = Rate * k;
            if (life > cycle + 5f) Respawn();
        }
    }

    public class Tumble : MonoBehaviour
    {
        public Func<float, float, float> Height;
        public float Delay;
        float speed, radius, hop, wait;
        bool active;
        Vector3 vel;

        void Start() { radius = 0.45f * transform.localScale.x; wait = Delay; Hide(); }

        void Hide() { active = false; transform.position = new Vector3(0, -100, 0); }

        void Respawn()
        {
            var pl = PlayerController.I ? PlayerController.I.transform.position : Vector3.zero;
            var side = Vector3.Cross(Vector3.up, Fx.Wind);
            var p = pl - Fx.Wind * (35f + UnityEngine.Random.value * 15f) + side * (UnityEngine.Random.value * 50f - 25f);
            transform.position = new Vector3(p.x, Height != null ? Height(p.x, p.z) + radius : p.y, p.z);
            speed = 2.2f + UnityEngine.Random.value * 2.2f;
            vel = Fx.Wind * speed;
            hop = 0;
            active = true;
        }

        void Update()
        {
            if (!active)
            {
                wait -= Time.deltaTime;
                if (wait <= 0) Respawn();
                return;
            }
            // порывы и рысканье
            float gust = 0.6f + Mathf.PerlinNoise(Time.time * 0.3f, transform.GetInstanceID() * 0.01f) * 0.9f;
            var side = Vector3.Cross(Vector3.up, Fx.Wind) * (Mathf.PerlinNoise(Time.time * 0.2f, 7f) - 0.5f) * 1.2f;
            var v = (Fx.Wind + side).normalized * speed * gust;
            vel = Vector3.Lerp(vel, v, Time.deltaTime * 1.5f);
            var p = transform.position + vel * Time.deltaTime;
            hop -= 9.8f * Time.deltaTime * 0.35f;
            float ground = Height != null ? Height(p.x, p.z) + radius : p.y;
            float y = transform.position.y + hop * Time.deltaTime;
            if (y <= ground) { y = ground; hop = UnityEngine.Random.value < 0.25f ? 1.2f + UnityEngine.Random.value * 1.6f : 0f; }
            p.y = y;
            transform.position = p;
            var axis = Vector3.Cross(Vector3.up, vel.normalized);
            transform.Rotate(axis, vel.magnitude / Mathf.Max(radius, 0.1f) * Mathf.Rad2Deg * Time.deltaTime, Space.World);
            var pl = PlayerController.I ? PlayerController.I.transform.position : Vector3.zero;
            if (Vector3.Dot(p - pl, Fx.Wind) > 45f || (p - pl).magnitude > 90f) { Hide(); wait = 4f + UnityEngine.Random.value * 12f; }
        }
    }

    public class BirdWings : MonoBehaviour
    {
        public Transform L, R;
        public float Speed = 3f, Amp = 30f, Glide;
        float ph;
        void Start() => ph = UnityEngine.Random.value * 6.28f;
        void Update()
        {
            ph += Time.deltaTime * Speed * (1f - Glide * 0.9f);
            float a = Mathf.Sin(ph) * Amp * (1f - Glide) + 6f;
            if (L) L.localRotation = Quaternion.Euler(0, 0, -a);
            if (R) R.localRotation = Quaternion.Euler(0, 0, a);
        }
    }

    public class Soar : MonoBehaviour
    {
        public Vector3 Center;
        public float Radius = 25f, Speed = 0.15f, Phase;
        public BirdWings Wings;
        float flapT;

        void Update()
        {
            float a = Phase + Time.time * Speed;
            var p = Center + new Vector3(Mathf.Cos(a) * Radius, Mathf.Sin(a * 0.7f) * 2f, Mathf.Sin(a) * Radius);
            var tangent = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(tangent) * Quaternion.Euler(0, 0, -22f);
            Center += Fx.Wind * 0.15f * Time.deltaTime;
            if (Wings)
            {
                flapT -= Time.deltaTime;
                if (flapT < -2.5f) flapT = 1.2f + UnityEngine.Random.value * 6f;
                Wings.Glide = flapT > 0 ? 1f : Mathf.Lerp(Wings.Glide, 0.2f, Time.deltaTime * 3f);
                Wings.Speed = 5f;
            }
        }
    }

    public class Flock : MonoBehaviour
    {
        public List<Transform> Birds = new List<Transform>();
        public float Height = 18f;
        Vector3 from, to;
        float t = 1f, dur, wait;
        readonly List<Vector3> offs = new List<Vector3>();

        void Update()
        {
            if (offs.Count != Birds.Count)
            {
                offs.Clear();
                foreach (var _ in Birds) offs.Add(UnityEngine.Random.insideUnitSphere * 3f);
            }
            if (t >= 1f)
            {
                wait -= Time.deltaTime;
                foreach (var b in Birds) b.position = new Vector3(0, -100, 0);
                if (wait > 0) return;
                var pl = PlayerController.I ? PlayerController.I.transform.position : Vector3.zero;
                float a = UnityEngine.Random.value * 6.28f;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var side = Vector3.Cross(Vector3.up, d) * (UnityEngine.Random.value * 30f - 15f);
                from = pl - d * 70f + side + Vector3.up * Height;
                to = pl + d * 70f + side + Vector3.up * (Height + UnityEngine.Random.value * 8f);
                dur = 140f / (9f + UnityEngine.Random.value * 4f);
                t = 0;
                wait = 20f + UnityEngine.Random.value * 30f;
            }
            t += Time.deltaTime / dur;
            var dir = (to - from).normalized;
            for (int i = 0; i < Birds.Count; i++)
            {
                var o = offs[i] + new Vector3(Mathf.Sin(Time.time * 1.3f + i), Mathf.Sin(Time.time * 2.1f + i * 1.7f) * 0.5f, Mathf.Cos(Time.time * 1.1f + i)) * 0.6f;
                Birds[i].position = Vector3.Lerp(from, to, t) + o;
                Birds[i].rotation = Quaternion.LookRotation(dir);
            }
        }
    }

    public class Breath : MonoBehaviour
    {
        public ParticleSystem PS;
        float t;
        void Start() => t = UnityEngine.Random.value * 3f;
        void Update()
        {
            t -= Time.deltaTime;
            if (t > 0 || !PS) return;
            t = 2.4f + UnityEngine.Random.value * 1.8f;
            PS.Emit(5 + UnityEngine.Random.Range(0, 4));
        }
    }

    public class ShaftShimmer : MonoBehaviour
    {
        public Material Mat;
        Color c0;
        void Start() { if (Mat) c0 = Mat.GetColor("_BaseColor"); }
        void Update()
        {
            if (!Mat) return;
            float k = 0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 0.25f, 3.3f);
            Mat.SetColor("_BaseColor", new Color(c0.r, c0.g, c0.b, c0.a * k));
        }
    }

    /// <summary>Флаг на ветру: бегущая волна по сетке ткани (CPU, ~100 вершин).</summary>
    public class ClothWave : MonoBehaviour
    {
        const int NX = 12, NY = 7;
        Mesh mesh;
        Vector3[] baseV, v;
        float w, h, ph;
        public float Strength = 1f;

        public void Init(MeshFilter mf, float width, float height, Color c)
        {
            w = width; h = height;
            mesh = new Mesh { name = "Cloth" };
            mesh.MarkDynamic();
            baseV = new Vector3[NX * NY];
            v = new Vector3[NX * NY];
            var cols = new Color[NX * NY];
            var lc = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c;
            lc.a = 0;
            for (int y = 0; y < NY; y++)
            for (int x = 0; x < NX; x++)
            {
                int i = y * NX + x;
                baseV[i] = new Vector3(x / (NX - 1f) * w, (y / (NY - 1f) - 0.5f) * h, 0);
                // лёгкая игра света по складкам
                float k = 0.92f + 0.08f * Mathf.Sin(x * 1.3f);
                cols[i] = new Color(lc.r * k, lc.g * k, lc.b * k, 0);
            }
            var tris = new List<int>();
            for (int y = 0; y < NY - 1; y++)
            for (int x = 0; x < NX - 1; x++)
            {
                int i = y * NX + x;
                tris.Add(i); tris.Add(i + NX); tris.Add(i + 1);
                tris.Add(i + 1); tris.Add(i + NX); tris.Add(i + NX + 1);
            }
            mesh.vertices = baseV;
            mesh.colors = cols;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(new Vector3(w / 2, 0, 0), new Vector3(w * 1.5f, h * 1.5f, w));
            mf.sharedMesh = mesh;
            ph = UnityEngine.Random.value * 10f;
        }

        void Update()
        {
            if (mesh == null) return;
            float t = Time.time * Mathf.Lerp(1.6f, 4.2f, Strength) + ph;
            float gust = 0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 0.35f, ph);
            for (int i = 0; i < baseV.Length; i++)
            {
                var b = baseV[i];
                float u = b.x / w;
                float amp = u * 0.22f * w * gust * Strength;
                float z = Mathf.Sin(u * 7f - t + b.y * 0.8f) * amp + Mathf.Sin(u * 13f - t * 1.7f) * amp * 0.25f;
                float droop = (1f - gust * Strength) * u * u * 0.25f * h;
                v[i] = new Vector3(b.x * (0.96f + 0.04f * gust), b.y - droop, z);
            }
            mesh.vertices = v;
            mesh.RecalculateNormals();
        }
    }
}
