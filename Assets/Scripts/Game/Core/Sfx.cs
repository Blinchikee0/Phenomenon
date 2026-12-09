using System.Collections.Generic;
using UnityEngine;

namespace Phenomenon
{
    /// <summary>Случайные звуки вокруг героя: жаворонки, вороны, трамваи, кирки вдалеке.</summary>
    public class SfxScatter : MonoBehaviour
    {
        public string[] Names;
        public float MinGap = 4f, MaxGap = 10f, Radius = 25f, Vol = 0.4f, Height = 3f;
        float t;

        public static SfxScatter Add(Transform root, float minGap, float maxGap, float radius, float vol, params string[] names)
        {
            var go = new GameObject("Scatter_" + names[0]);
            go.transform.SetParent(root, false);
            var s = go.AddComponent<SfxScatter>();
            s.Names = names; s.MinGap = minGap; s.MaxGap = maxGap; s.Radius = radius; s.Vol = vol;
            return s;
        }

        void Start() => t = Random.Range(MinGap * 0.3f, MaxGap);

        void Update()
        {
            t -= Time.deltaTime;
            if (t > 0) return;
            t = Random.Range(MinGap, MaxGap);
            Vector3 c = PlayerController.I ? PlayerController.I.transform.position : (Camera.main ? Camera.main.transform.position : transform.position);
            var d = Random.insideUnitCircle.normalized * Random.Range(Radius * 0.4f, Radius);
            Sfx.At(Names[Random.Range(0, Names.Length)], c + new Vector3(d.x, Height, d.y), Vol, 0.1f, Radius * 0.35f);
        }
    }

    /// <summary>Шаги: звук зависит от поверхности, которую задаёт эпизод (dirt, grass, snow, wood, stone).</summary>
    public static class Steps
    {
        public static string Surface = "dirt";

        public static void Play(LowPolyCharacter c, Vector3 pos, float run)
        {
            var cam = Camera.main;
            if (!c.IsPlayer && cam && (cam.transform.position - pos).sqrMagnitude > 16f * 16f) return;
            float vol = c.IsPlayer ? 0.5f + run * 0.25f : 0.28f;
            Sfx.At("step_" + Surface, pos, vol, 0.08f, 1.5f);
        }
    }

    /// <summary>Процедурные звуки: ветер, дождь, штамп, щелчки, гудок, мотор, шёпот, аплодисменты.</summary>
    public static class Sfx
    {
        const int SR = 44100;
        static AudioSource oneShot;
        static readonly List<AudioSource> loops = new List<AudioSource>();
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        public static float Master = 0.8f;

        static AudioSource OneShot
        {
            get
            {
                if (oneShot == null)
                {
                    var go = new GameObject("SFX");
                    Object.DontDestroyOnLoad(go);
                    oneShot = go.AddComponent<AudioSource>();
                    oneShot.playOnAwake = false;
                    oneShot.spatialBlend = 0f;
                }
                return oneShot;
            }
        }

        static AudioClip Build(string name, float seconds, System.Func<int, float, float> f)
        {
            if (cache.TryGetValue(name, out var c) && c) return c;
            // Записанная/синтезированная заранее версия (Tools/make_audio.py) важнее процедурной.
            var pre = Get(name);
            if (pre != null) { cache[name] = pre; return pre; }
            int n = Mathf.CeilToInt(seconds * SR);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i, i / (float)SR), -1f, 1f);
            c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(data, 0);
            cache[name] = c;
            return c;
        }

        static readonly Dictionary<string, AudioClip[]> banks = new Dictionary<string, AudioClip[]>();
        static readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();

        /// <summary>
        /// Звук из Resources/Audio. Если есть варианты name_1..name_N — каждый раз берётся другой,
        /// чтобы шаги, бумага, щелчки не звучали одинаково.
        /// </summary>
        public static AudioClip Get(string name)
        {
            if (!banks.TryGetValue(name, out var bank))
            {
                var list = new List<AudioClip>();
                var single = Resources.Load<AudioClip>("Audio/" + name);
                if (single) list.Add(single);
                for (int i = 1; i <= 12; i++)
                {
                    var v = Resources.Load<AudioClip>("Audio/" + name + "_" + i);
                    if (v) list.Add(v); else if (i > 1) break;
                }
                bank = list.ToArray();
                banks[name] = bank;
            }
            if (bank.Length == 0) return null;
            if (bank.Length == 1) return bank[0];
            lastPick.TryGetValue(name, out int last);
            int k = Random.Range(0, bank.Length - 1);
            if (k >= last) k++;
            lastPick[name] = k;
            return bank[k];
        }

        /// <summary>Звук в точке мира, с небольшим разбросом высоты тона.</summary>
        public static void At(string name, Vector3 pos, float vol = 1f, float pitchJitter = 0.06f, float minDist = 2f)
        {
            var c = Get(name);
            if (c == null) return;
            var go = new GameObject("Sfx3D_" + name);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            s.clip = c;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = minDist;
            s.maxDistance = 60f;
            s.dopplerLevel = 0f;
            s.volume = vol * Master;
            s.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            s.Play();
            Object.Destroy(go, c.length / Mathf.Max(0.5f, s.pitch) + 0.1f);
        }

        /// <summary>Звук интерфейса/2D с разбросом высоты тона.</summary>
        public static void Play(string name, float vol = 1f, float pitchJitter = 0.04f)
        {
            var c = Get(name);
            if (c) Play(c, vol, 1f + Random.Range(-pitchJitter, pitchJitter));
        }

        static System.Random R = new System.Random(7);
        static float Noise() => (float)R.NextDouble() * 2f - 1f;

        public static AudioClip Wind => BuildLoopNoise("wind", 8f, 0.012f, 0.55f, 0.25f);
        public static AudioClip Rain => BuildLoopNoise("rain", 6f, 0.25f, 0.35f, 0.02f);
        public static AudioClip Room => BuildLoopNoise("room", 6f, 0.006f, 0.25f, 0.1f);

        static AudioClip BuildLoopNoise(string name, float sec, float lp, float amp, float mod)
        {
            float y = 0f;
            int n = Mathf.CeilToInt(sec * SR);
            return Build(name, sec, (i, t) =>
            {
                y += (Noise() - y) * lp;
                float m = 1f - mod + mod * Mathf.Sin(t * 0.7f * Mathf.PI) * Mathf.Sin(t * 0.23f * Mathf.PI * 2f);
                float fade = Mathf.Min(1f, Mathf.Min(i, n - i) / (SR * 0.3f));
                return y * amp * m * (lp < 0.05f ? 6f : 1f) * fade;
            });
        }

        public static AudioClip Thud => Build("thud", 0.6f, (i, t) =>
            (Mathf.Sin(2 * Mathf.PI * (55f + 40f * Mathf.Exp(-t * 20f)) * t) * Mathf.Exp(-t * 7f) * 0.9f) + Noise() * Mathf.Exp(-t * 40f) * 0.5f);

        public static AudioClip Click => Build("click", 0.05f, (i, t) => Noise() * Mathf.Exp(-t * 160f) * 0.6f);

        public static AudioClip Paper
        {
            get
            {
                float y = 0;
                return Build("paper", 0.35f, (i, t) => { y += (Noise() - y) * 0.5f; return (Noise() - y) * 0.35f * Mathf.Sin(Mathf.PI * t / 0.35f) * (0.6f + 0.4f * Mathf.Sin(t * 90f)); });
            }
        }

        public static AudioClip Bell => Build("bell", 1.2f, (i, t) =>
            (Mathf.Sin(2 * Mathf.PI * 880f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 1320f * t) * 0.25f) * Mathf.Exp(-t * 4f) * 0.4f);

        public static AudioClip Whistle => Build("whistle", 2.2f, (i, t) =>
        {
            float env = Mathf.Clamp01(t * 8f) * Mathf.Clamp01((2.2f - t) * 3f);
            float vib = 1f + 0.01f * Mathf.Sin(t * 30f);
            return (Mathf.Sin(2 * Mathf.PI * 560f * vib * t) * 0.4f + Mathf.Sin(2 * Mathf.PI * 700f * vib * t) * 0.3f + Noise() * 0.05f) * env * 0.5f;
        });

        public static AudioClip Hum => Build("hum", 2f, (i, t) =>
        {
            float ph = (t * 80f) % 1f;
            return ((ph * 2f - 1f) * 0.25f + Mathf.Sin(2 * Mathf.PI * 160f * t) * 0.15f) * (0.85f + 0.15f * Mathf.Sin(t * 2 * Mathf.PI * 3f));
        });

        public static AudioClip Engine => Build("engine", 1f, (i, t) =>
        {
            float ph = (t * 42f) % 1f;
            return (ph < 0.25f ? 0.6f : -0.15f) * 0.35f + Noise() * 0.05f;
        });

        public static AudioClip Whisper
        {
            get
            {
                float y = 0;
                return Build("whisper", 3f, (i, t) =>
                {
                    y += (Noise() - y) * 0.35f;
                    float syl = Mathf.Max(0f, Mathf.Sin(t * 2 * Mathf.PI * 3.3f) * Mathf.Sin(t * 2 * Mathf.PI * 0.7f));
                    float fade = Mathf.Min(1f, Mathf.Min(t, 3f - t) * 4f);
                    return (Noise() - y) * syl * 0.4f * fade;
                });
            }
        }

        public static AudioClip Applause => Build("applause", 4f, (i, t) =>
        {
            float env = Mathf.Clamp01(t * 2f) * Mathf.Clamp01((4f - t) * 1.5f);
            return (R.NextDouble() < 0.02 ? Noise() : Noise() * 0.08f) * env * 0.7f;
        });

        public static void Play(AudioClip c, float vol = 1f, float pitch = 1f)
        {
            if (c == null) return;
            OneShot.pitch = pitch;
            OneShot.PlayOneShot(c, vol * Master);
        }

        /// <summary>Петля по имени из Resources/Audio (null, если звука нет).</summary>
        public static AudioSource Loop(string name, float vol, Transform at = null, float pitch = 1f)
        {
            var c = Get(name);
            return c ? Loop(c, vol, at, pitch) : null;
        }

        /// <summary>Петля в точке мира (костёр, машинка, часы).</summary>
        public static AudioSource LoopAt(string name, float vol, Transform parent, Vector3 pos, float minDist = 2f, float maxDist = 25f)
        {
            var c = Get(name);
            if (c == null) return null;
            var go = new GameObject("Loop3D_" + name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            s.clip = c;
            s.loop = true;
            s.volume = vol * Master;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = minDist;
            s.maxDistance = maxDist;
            s.dopplerLevel = 0;
            s.time = Random.Range(0f, c.length * 0.9f);
            s.Play();
            return s;
        }

        public static AudioSource Loop(AudioClip c, float vol, Transform at = null, float pitch = 1f)
        {
            if (c == null) return null;
            var go = new GameObject("Loop_" + c.name);
            if (at) { go.transform.SetParent(at, false); }
            var s = go.AddComponent<AudioSource>();
            s.clip = c;
            s.loop = true;
            s.volume = vol * Master;
            s.pitch = pitch;
            s.spatialBlend = at ? 0.85f : 0f;
            s.minDistance = 3f;
            s.maxDistance = 40f;
            s.Play();
            loops.Add(s);
            return s;
        }

        public static void StopLoops()
        {
            foreach (var s in loops) if (s) Object.Destroy(s.gameObject);
            loops.Clear();
        }
    }
}
