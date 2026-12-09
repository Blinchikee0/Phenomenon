using System.Text;
using UnityEngine;

namespace Phenomenon
{
    /// <summary>
    /// Озвучка реплик. Клипы лежат в Resources/Voice/{ключ}.mp3, ключ = MD5("язык|русский исходник")[0..16].
    /// Клипы создаёт Tools/make_voice.py (Microsoft Edge TTS: казахские голоса Айгуль и Даулет, русские — Дмитрий и Светлана).
    /// </summary>
    public static class Voice
    {
        public static float Volume = 1f;
        static AudioSource src;
        static AudioLowPassFilter lowPass;
        static AudioHighPassFilter highPass;
        static AudioDistortionFilter distortion;
        static AudioReverbFilter reverb;

        public static bool Playing => src != null && src.isPlaying;

        static readonly float[] probe = new float[256];
        static int levelFrame = -1;
        static float level;

        /// <summary>Текущая громкость голоса (0..~0.3) — для движения губ.</summary>
        public static float Level
        {
            get
            {
                if (levelFrame == Time.frameCount) return level;
                levelFrame = Time.frameCount;
                if (!Playing) { level = 0; return 0; }
                src.GetOutputData(probe, 0);
                float s = 0;
                for (int i = 0; i < probe.Length; i++) s += probe[i] * probe[i];
                float v = Mathf.Sqrt(s / probe.Length) / Mathf.Max(0.05f, src.volume);
                level = Mathf.Lerp(level, v, 0.5f);
                return level;
            }
        }

        static void Ensure()
        {
            if (src) return;
            var go = new GameObject("Voice");
            Object.DontDestroyOnLoad(go);
            src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.priority = 0;
            lowPass = go.AddComponent<AudioLowPassFilter>();
            highPass = go.AddComponent<AudioHighPassFilter>();
            distortion = go.AddComponent<AudioDistortionFilter>();
            reverb = go.AddComponent<AudioReverbFilter>();
            SetEffect(Effect.None);
        }

        public enum Effect { None, Radio, Whisper, Hall }

        static void SetEffect(Effect e)
        {
            lowPass.enabled = e == Effect.Radio || e == Effect.Whisper;
            lowPass.cutoffFrequency = e == Effect.Radio ? 3200f : 5200f;
            highPass.enabled = e == Effect.Radio;
            highPass.cutoffFrequency = 650f;
            distortion.enabled = e == Effect.Radio;
            distortion.distortionLevel = 0.35f;
            reverb.enabled = e == Effect.Hall || e == Effect.Whisper;
            reverb.reverbPreset = e == Effect.Hall ? AudioReverbPreset.Auditorium : AudioReverbPreset.Room;
        }

        public static string Key(string lang, string ruText)
        {
            using var md5 = System.Security.Cryptography.MD5.Create();
            var b = md5.ComputeHash(Encoding.UTF8.GetBytes(lang + "|" + ruText));
            var sb = new StringBuilder(16);
            for (int i = 0; i < 8; i++) sb.Append(b[i].ToString("x2"));
            return sb.ToString();
        }

        public static AudioClip Clip(string ruText)
        {
            if (string.IsNullOrEmpty(ruText)) return null;
            return Resources.Load<AudioClip>("Voice/" + Key(Loc.Lang, ruText));
        }

        /// <summary>Проиграть реплику (русский исходник). Возвращает длительность или 0, если клипа нет.</summary>
        public static float Play(string ruText, string ruSpeaker = null)
        {
            var clip = Clip(ruText);
            if (clip == null) return 0f;
            Ensure();
            var e = Effect.None;
            if (!string.IsNullOrEmpty(ruSpeaker))
            {
                if (ruSpeaker.StartsWith("Репродуктор")) e = Effect.Radio;
                else if (ruSpeaker == "Шёпот") e = Effect.Whisper;
                else if (ruSpeaker == "Председатель собрания") e = Effect.Hall;
            }
            SetEffect(e);
            src.Stop();
            src.clip = clip;
            src.volume = Sfx.Master * Volume * (e == Effect.Whisper ? 0.7f : 1f);
            src.Play();
            Music.Duck(clip.length);
            return clip.length;
        }

        public static void Stop()
        {
            if (src) src.Stop();
        }
    }
}
