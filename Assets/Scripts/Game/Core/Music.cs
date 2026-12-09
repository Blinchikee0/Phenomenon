using UnityEngine;

namespace Phenomenon
{
    /// <summary>
    /// Фоновая музыка. Треки лежат в Resources/Music/{настроение} (их синтезирует Tools/make_audio.py:
    /// домбра, кобыз, сыбызгы, струнные, фортепиано). Плавная смена треков и приглушение под голос.
    /// </summary>
    public class Music : MonoBehaviour
    {
        static Music inst;
        public static float Volume = 0.55f;

        AudioSource a, b;
        AudioSource cur;
        string mood;
        float duckUntil;
        float duck = 1f;
        float fadeT = 1f;
        float fadeDur = 2.5f;
        AudioSource from;
        float baseVolume = 1f;

        static Music Inst
        {
            get
            {
                if (inst == null)
                {
                    var go = new GameObject("Music");
                    DontDestroyOnLoad(go);
                    inst = go.AddComponent<Music>();
                    inst.a = inst.Make();
                    inst.b = inst.Make();
                }
                return inst;
            }
        }

        AudioSource Make()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0;
            s.priority = 10;
            s.volume = 0;
            return s;
        }

        /// <summary>Сменить настроение: menu, steppe, moscow, war, spring, blow, finale, или null — тишина.</summary>
        public static void Play(string mood, float fade = 2.5f, float volume = 1f)
        {
            var m = Inst;
            if (m.mood == mood) { m.baseVolume = volume; return; }
            m.mood = mood;
            m.baseVolume = volume;
            AudioClip clip = string.IsNullOrEmpty(mood) ? null : Resources.Load<AudioClip>("Music/" + mood);
            m.from = m.cur;
            var next = m.cur == m.a ? m.b : m.a;
            next.Stop();
            next.clip = clip;
            next.volume = 0;
            if (clip != null) next.Play();
            m.cur = clip != null ? next : null;
            m.fadeT = 0;
            m.fadeDur = Mathf.Max(0.05f, fade);
        }

        public static void Stop(float fade = 2f) => Play(null, fade);

        /// <summary>Приглушить музыку на время реплики.</summary>
        public static void Duck(float seconds)
        {
            var m = Inst;
            m.duckUntil = Mathf.Max(m.duckUntil, Time.unscaledTime + seconds);
        }

        void Update()
        {
            float target = Time.unscaledTime < duckUntil || Voice.Playing ? 0.42f : 1f;
            duck = Mathf.MoveTowards(duck, target, Time.unscaledDeltaTime * (target < duck ? 2.5f : 0.6f));
            fadeT = Mathf.Min(1f, fadeT + Time.unscaledDeltaTime / fadeDur);
            float v = Volume * Sfx.Master * duck * baseVolume;
            if (cur) cur.volume = v * Mathf.SmoothStep(0, 1, fadeT);
            if (from && from != cur)
            {
                from.volume = v * (1f - Mathf.SmoothStep(0, 1, fadeT));
                if (fadeT >= 1f) { from.Stop(); from = null; }
            }
        }
    }
}
