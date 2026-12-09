using UnityEngine;
using UnityEngine.UI;

namespace Phenomenon
{
    /// <summary>Шрифты и помощники для сборки uGUI из кода.</summary>
    public static class UIKit
    {
        static Font head, body, type;

        static Font Fallback => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static Font Os(string[] names, int size)
        {
            try
            {
                var f = Font.CreateDynamicFontFromOSFont(names, size);
                if (f != null) return f;
            }
            catch { }
            return Fallback;
        }

        static Font serif, narrow;

        /// <summary>Шрифт из Resources/Fonts (OFL, с казахскими буквами), иначе системный.</summary>
        static Font Res(string file, string[] os, int size)
        {
            var f = Resources.Load<Font>("Fonts/" + file);
            return f != null ? f : Os(os, size);
        }

        /// <summary>Заголовки: Oswald — узкий плакатный гротеск.</summary>
        public static Font Head => head ? head : (head = Res("Oswald-SemiBold", new[] { "Bahnschrift", "Arial Narrow", "Arial" }, 48));
        /// <summary>Основной текст: PT Sans.</summary>
        public static Font Body => body ? body : (body = Res("PT_Sans-Web-Regular", new[] { "Segoe UI", "Arial", "Tahoma" }, 32));
        /// <summary>Машинописный шрифт для документов: PT Mono.</summary>
        public static Font Type => type ? type : (type = Res("PTM55FT", new[] { "Courier New", "Consolas", "Lucida Console" }, 32));
        /// <summary>Книжный шрифт для фактов и цитат: PT Serif.</summary>
        public static Font Serif => serif ? serif : (serif = Res("PT_Serif-Web-Regular", new[] { "Georgia", "Times New Roman" }, 32));
        /// <summary>Узкий жирный для подписей и кнопок: PT Sans Narrow Bold.</summary>
        public static Font Narrow => narrow ? narrow : (narrow = Res("PT_Sans-Narrow-Web-Bold", new[] { "Arial Narrow", "Arial" }, 32));

        public static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin = default, Vector2 oMax = default)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            return rt;
        }

        public static RectTransform Full(string name, Transform parent) => Rect(name, parent, Vector2.zero, Vector2.one);

        public static Image Img(Transform parent, Color c, Vector2 aMin, Vector2 aMax, Vector2 oMin = default, Vector2 oMax = default, string name = "Img")
        {
            var rt = Rect(name, parent, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        public static Text Txt(Transform parent, string s, int size, Color c, TextAnchor a, Font f, Vector2 aMin, Vector2 aMax, Vector2 oMin = default, Vector2 oMax = default, string name = "Text")
        {
            var rt = Rect(name, parent, aMin, aMax, oMin, oMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.text = Loc.T(s);
            if (!string.IsNullOrEmpty(s) && HasCyrillic(s))
            {
                var lt = rt.gameObject.AddComponent<LocText>();
                lt.Source = s;
                lt.Remember(t.text);
            }
            t.font = f ? f : Body;
            t.fontSize = size;
            t.color = c;
            t.alignment = a;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.lineSpacing = 1.05f;
            return t;
        }

        public static Button Btn(Transform parent, string label, int size, System.Action onClick, Vector2 aMin, Vector2 aMax, Vector2 oMin = default, Vector2 oMax = default,
            Color? bg = null, Color? fg = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var img = Img(parent, bg ?? Pal.Cream, aMin, aMax, oMin, oMax, "Button");
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1f, 0.86f, 0.62f);
            cb.pressedColor = new Color(0.85f, 0.45f, 0.4f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            b.targetGraphic = img;
            var t = Txt(img.transform, label, size, fg ?? Pal.Ink, align, Head, Vector2.zero, Vector2.one, new Vector2(18, 6), new Vector2(-18, -6), "Label");
            b.onClick.AddListener(() => { Sfx.Play(Sfx.Click, 0.7f); onClick?.Invoke(); });
            img.gameObject.AddComponent<BtnFx>();
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            return b;
        }

        /// <summary>
        /// «Призрачная» кнопка меню: тёмная полупрозрачная плашка с тонкой рамкой и номером,
        /// при наведении заливается красным. Номер — как в плакатной вёрстке 1920-х.
        /// </summary>
        public static Button Ghost(Transform parent, string label, int size, int number, System.Action onClick, Vector2 aMin, Vector2 aMax, Vector2 oMin = default, Vector2 oMax = default)
        {
            var b = Btn(parent, label, size, onClick, aMin, aMax, oMin, oMax, new Color(0.1f, 0.075f, 0.06f, 0.62f), Pal.Cream, TextAnchor.MiddleLeft);
            b.transition = Selectable.Transition.None;
            var fill = Img(b.transform, Pal.Red, Vector2.zero, Vector2.one, default, default, "Fill");
            fill.raycastTarget = false;
            fill.color = new Color(Pal.Red.r, Pal.Red.g, Pal.Red.b, 0f);
            fill.transform.SetSiblingIndex(0);
            b.GetComponent<BtnFx>().Fill = fill;
            Frame(b.transform, new Color(0.93f, 0.88f, 0.78f, 0.22f), 2f);
            if (number > 0)
            {
                var n = Txt(b.transform, number.ToString("00"), Mathf.RoundToInt(size * 0.7f), Pal.Ochre, TextAnchor.MiddleLeft, Head,
                    new Vector2(0, 0), new Vector2(0, 1), new Vector2(18, 0), new Vector2(70, 0), "Num");
                n.raycastTarget = false;
                var lab = (RectTransform)b.transform.Find("Label");
                if (lab) lab.offsetMin = new Vector2(68, lab.offsetMin.y);
            }
            return b;
        }

        /// <summary>Рамка из четырёх линий (для штампов и документов).</summary>
        public static void Frame(Transform parent, Color c, float thick)
        {
            Img(parent, c, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -thick), Vector2.zero, "FT");
            Img(parent, c, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, thick), "FB");
            Img(parent, c, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(thick, 0), "FL");
            Img(parent, c, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-thick, 0), Vector2.zero, "FR");
        }

        static bool HasCyrillic(string s)
        {
            foreach (var ch in s) if (ch >= '\u0400' && ch <= '\u04FF') return true;
            return false;
        }

        /// <summary>Разрядка букв: «Э П И З О Д» (с переводом).</summary>
        public static string Spaced(string s)
        {
            s = Loc.T(s);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append(s[i]);
                if (i < s.Length - 1) sb.Append(s[i] == ' ' ? "  " : " ");
            }
            return sb.ToString();
        }
    }

    /// <summary>Текст в 3D-мире (вывески, таблички, подписи на карте).</summary>
    public static class WorldText
    {
        public static Text Make(Transform parent, string text, Vector3 localPos, Vector3 localEuler, float lineHeight, Color c, float width, bool bold = false, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("WText", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            float scale = lineHeight / 80f;
            rt.localPosition = localPos;
            rt.localEulerAngles = localEuler;
            rt.localScale = Vector3.one * scale;
            rt.sizeDelta = new Vector2(width / scale, lineHeight * 3f / scale);
            var t = UIKit.Txt(go.transform, text, 80, c, anchor, UIKit.Head, Vector2.zero, Vector2.one);
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }
    }

    /// <summary>Отклик кнопки: при наведении чуть увеличивается, сдвигается и тихо щёлкает; при нажатии «проседает».</summary>
    public class BtnFx : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler,
        UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
    {
        float target = 1f, cur = 1f;
        bool over;
        RectTransform rt;
        Image accent;
        /// <summary>Заливка «призрачной» кнопки: проявляется при наведении.</summary>
        public Image Fill;
        public float FillAlpha = 0.92f;

        void Awake()
        {
            rt = (RectTransform)transform;
            // тонкая красная полоса слева, проявляется при наведении
            accent = UIKit.Img(transform, Pal.Red, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(6, 0), "Accent");
            accent.raycastTarget = false;
            accent.color = new Color(Pal.Red.r, Pal.Red.g, Pal.Red.b, 0f);
        }

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e)
        {
            var b = GetComponent<Button>();
            if (b && !b.interactable) return;
            over = true;
            target = 1.035f;
            Sfx.Play("ui_hover", 0.35f);
        }

        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { over = false; target = 1f; }
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { target = 0.97f; }
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) { target = over ? 1.035f : 1f; }

        void OnDisable() { cur = target = 1f; if (rt) rt.localScale = Vector3.one; }

        void Update()
        {
            cur = Mathf.Lerp(cur, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            rt.localScale = new Vector3(cur, cur, 1f);
            if (accent)
            {
                var c = accent.color;
                c.a = Mathf.MoveTowards(c.a, over ? 1f : 0f, Time.unscaledDeltaTime * 8f);
                accent.color = c;
            }
            if (Fill)
            {
                var c = Fill.color;
                c.a = Mathf.MoveTowards(c.a, over ? FillAlpha : 0f, Time.unscaledDeltaTime * 6f);
                Fill.color = c;
            }
        }
    }
}
