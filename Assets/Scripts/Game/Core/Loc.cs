using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Phenomenon
{
    /// <summary>
    /// Локализация. Исходные строки в коде — на русском; казахский перевод лежит в Resources/Loc/kk.txt
    /// (строки «русский<TAB>казахский», \n — перенос строки). По умолчанию игра на казахском.
    /// </summary>
    public static class Loc
    {
        public const string KK = "kk", RU = "ru";
        static string lang;
        static Dictionary<string, string> kk;
        public static event System.Action Changed;

        public static string Lang
        {
            get
            {
                if (lang == null) lang = PlayerPrefs.GetString("lang", KK);
                return lang;
            }
            set
            {
                if (lang == value) return;
                lang = value;
                PlayerPrefs.SetString("lang", value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static bool Kazakh => Lang == KK;

        /// <summary>Перевести строку на текущий язык (если перевода нет — вернуть как есть).</summary>
        public static string T(string ru)
        {
            if (string.IsNullOrEmpty(ru) || Lang == RU) return ru;
            if (kk == null) Load();
            if (kk.TryGetValue(ru, out var s)) return s;
            // Ключи хранятся без пробелов по краям — пробуем обрезать и вернуть пробелы на место.
            string trimmed = ru.Trim();
            if (trimmed.Length != ru.Length && trimmed.Length > 0 && kk.TryGetValue(trimmed, out s))
            {
                int lead = ru.IndexOf(trimmed, System.StringComparison.Ordinal);
                return ru.Substring(0, lead) + s + ru.Substring(lead + trimmed.Length);
            }
            return ru;
        }

        /// <summary>Перевести шаблон и подставить значения: Loc.F("В папке: {0} / {1}", n, cap).</summary>
        public static string F(string ru, params object[] args) => string.Format(T(ru), args);

        static void Load()
        {
            kk = new Dictionary<string, string>();
            var ta = Resources.Load<TextAsset>("Loc/kk");
            if (ta == null) return;
            foreach (var raw in ta.text.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#') continue;
                int i = line.IndexOf('\t');
                if (i <= 0) continue;
                var key = Unescape(line.Substring(0, i)).Trim();
                var val = Unescape(line.Substring(i + 1)).Trim();
                if (val.Length > 0) kk[key] = val;
            }
        }

        static string Unescape(string s) => s.Replace("\\n", "\n").Replace("\\t", "\t");
    }

    /// <summary>Перерисовывает статичную надпись при смене языка.</summary>
    public class LocText : MonoBehaviour
    {
        public string Source;
        Text t;
        string shown;

        void Awake() => t = GetComponent<Text>();

        void OnEnable()
        {
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => Loc.Changed -= Refresh;

        public void Remember(string shownText) => shown = shownText;

        void Refresh()
        {
            if (!t || Source == null) return;
            // Если текст с тех пор поменяли из кода — не трогаем.
            if (shown != null && t.text != shown) return;
            shown = Loc.T(Source);
            t.text = shown;
        }
    }
}
