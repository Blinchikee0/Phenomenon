using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Phenomenon
{
    /// <summary>Весь интерфейс игры: HUD, субтитры, решения, штампы, титры, факты, дневник, меню.</summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager I;
        public RectTransform Root, Layer, Hud, Subs, Over;
        public bool Blocking => blockCount > 0 || DiaryOpen;
        public bool DiaryOpen { get; private set; }

        int blockCount;
        Image fade;
        RectTransform lbTop, lbBot;
        Text objText, promptText, hintText, captionText;
        CanvasGroup hudCg, captionCg;
        GameObject promptBox, objBox;
        RectTransform toastRoot;
        readonly MeterView[] meters = new MeterView[3];
        GameObject subBox;
        Text subName, subText, subMore;
        float subBaseY;
        int subToken;
        float subPop = 1f;
        CanvasScaler scaler;
        CanvasGroup subCg;

        class MeterView
        {
            public Image Fill;
            public Text Value;
            public float Shown;
        }

        // ================= ПОСТРОЕНИЕ =================
        public void Build()
        {
            I = this;
            var cgo = new GameObject("UI", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            this.scaler = scaler;
            cgo.AddComponent<GraphicRaycaster>();
            Root = (RectTransform)cgo.transform;

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                var mod = es.AddComponent<InputSystemUIInputModule>();
                mod.AssignDefaultActions();
            }

            Layer = UIKit.Full("Layer", Root);
            Hud = UIKit.Full("HUD", Root);
            hudCg = Hud.gameObject.AddComponent<CanvasGroup>();
            hudCg.blocksRaycasts = false;
            lbTop = UIKit.Img(Root, Color.black, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, 0), "LBTop").rectTransform;
            lbBot = UIKit.Img(Root, Color.black, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 0), "LBBot").rectTransform;
            // субтитры — поверх кинополос, иначе нижняя полоса их закрывает
            Subs = UIKit.Full("Subs", Root);
            fade = UIKit.Img(Root, Color.black, Vector2.zero, Vector2.one, default, default, "Fade");
            Over = UIKit.Full("Over", Root);

            BuildHud();
            BuildSubs();
            var cap = UIKit.Txt(Over, "", 46, Pal.Cream, TextAnchor.MiddleCenter, UIKit.Head, new Vector2(0.1f, 0.55f), new Vector2(0.9f, 0.75f), default, default, "Caption");
            cap.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            captionText = cap;
            captionCg = cap.gameObject.AddComponent<CanvasGroup>();
            captionCg.alpha = 0;
            ShowHud(false);
        }

        void BuildHud()
        {
            // Шкалы
            string[] names = { "ДЕЛО", "КОМАНДА", "ОПАСНОСТЬ" };
            Color[] cols = { Pal.Gold, Pal.Hex("6FA86A"), Pal.Red };
            var box = UIKit.Img(Hud, new Color(0.08f, 0.07f, 0.06f, 0.72f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -170), new Vector2(380, -24), "Meters");
            UIKit.Img(box.transform, Pal.Red, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(6, 0));
            for (int i = 0; i < 3; i++)
            {
                float y = -18 - i * 44;
                UIKit.Txt(box.transform, names[i], 22, Pal.Cream, TextAnchor.MiddleLeft, UIKit.Head, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, y - 30), new Vector2(160, y));
                var bg = UIKit.Img(box.transform, new Color(1, 1, 1, 0.12f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(160, y - 24), new Vector2(300, y - 8));
                var fill = UIKit.Img(bg.transform, cols[i], Vector2.zero, new Vector2(0.5f, 1), default, default, "Fill");
                var val = UIKit.Txt(box.transform, "50", 22, Pal.Cream, TextAnchor.MiddleRight, UIKit.Head, new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, y - 30), new Vector2(344, y));
                meters[i] = new MeterView { Fill = fill, Value = val, Shown = -1 };
            }
            toastRoot = UIKit.Rect("Toasts", Hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(395, -170), new Vector2(700, -24));

            var ob = UIKit.Img(Hud, new Color(0.08f, 0.07f, 0.06f, 0.72f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -262), new Vector2(620, -184), "Objective");
            objBox = ob.gameObject;
            UIKit.Img(ob.transform, Pal.Red, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, -7), new Vector2(32, 7));
            UIKit.Txt(ob.transform, "ЗАДАЧА", 18, Pal.Ochre, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 0), new Vector2(1, 1), new Vector2(44, 0), new Vector2(-12, -8));
            objText = UIKit.Txt(ob.transform, "", 25, Pal.Cream, TextAnchor.LowerLeft, UIKit.Head, new Vector2(0, 0), new Vector2(1, 1), new Vector2(44, 10), new Vector2(-12, -28));
            objBox.SetActive(false);

            var pb = UIKit.Img(Hud, new Color(0.08f, 0.07f, 0.06f, 0.8f), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-260, 256), new Vector2(260, 308), "Prompt");
            promptBox = pb.gameObject;
            UIKit.Img(pb.transform, Pal.Red, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(54, 0));
            UIKit.Txt(pb.transform, "E", 30, Pal.Cream, TextAnchor.MiddleCenter, UIKit.Head, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(54, 0));
            promptText = UIKit.Txt(pb.transform, "", 27, Pal.Cream, TextAnchor.MiddleLeft, UIKit.Head, Vector2.zero, Vector2.one, new Vector2(72, 0), new Vector2(-10, 0));
            promptBox.SetActive(false);

            hintText = UIKit.Txt(Hud, "WASD — идти   Shift — бег   Мышь — камера   E — действие   Tab — полевой дневник", 19,
                new Color(1, 1, 1, 0.55f), TextAnchor.LowerRight, UIKit.Head, new Vector2(0.4f, 0), new Vector2(1, 0), new Vector2(0, 16), new Vector2(-24, 50));
        }

        void BuildSubs()
        {
            var box = UIKit.Img(Subs, new Color(0.06f, 0.05f, 0.045f, 0.84f), new Vector2(0.15f, 0), new Vector2(0.85f, 0), new Vector2(0, 56), new Vector2(0, 236), "SubBox");
            subBaseY = box.rectTransform.anchoredPosition.y;
            UIKit.Img(box.transform, Pal.Red, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -5), Vector2.zero);
            subName = UIKit.Txt(box.transform, "", 24, Pal.Ochre, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -46), new Vector2(-30, -14));
            subText = UIKit.Txt(box.transform, "", 30, Pal.Cream, TextAnchor.UpperLeft, UIKit.Body, Vector2.zero, Vector2.one, new Vector2(30, 24), new Vector2(-30, -48));
            // длинные (особенно казахские) реплики не вылезают за плашку — шрифт чуть уменьшается
            subText.resizeTextForBestFit = true;
            subText.resizeTextMinSize = 20;
            subText.resizeTextMaxSize = 30;
            subText.verticalOverflow = VerticalWrapMode.Truncate;
            subMore = UIKit.Txt(box.transform, "▶  пробел", 18, new Color(1, 1, 1, 0.5f), TextAnchor.LowerRight, UIKit.Head, Vector2.zero, Vector2.one, new Vector2(0, 8), new Vector2(-16, 0));
            subBox = box.gameObject;
            subCg = subBox.AddComponent<CanvasGroup>();
            subCg.blocksRaycasts = false;
            subBox.SetActive(false);
        }

        // ================= ВВОД / КУРСОР =================
        /// <summary>Отладка: автоматически «нажимать пробел» (только в редакторе).</summary>
        public static bool AutoAdvance;
        static int autoFrame;

        public static bool AdvancePressed()
        {
#if UNITY_EDITOR
            if (AutoAdvance && Time.frameCount - autoFrame > 45) { autoFrame = Time.frameCount; return true; }
#endif
            var kb = Keyboard.current;
            var m = Mouse.current;
            return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
                   || (m != null && m.leftButton.wasPressedThisFrame);
        }

        public static void CursorFree(bool free)
        {
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        public IEnumerator WaitAdvance()
        {
            yield return null;
            while (!AdvancePressed()) yield return null;
            yield return null;
        }

        // ================= HUD =================
        public void ShowHud(bool on)
        {
            hudCg.alpha = on ? 1 : 0;
            if (!on) Prompt(null);
        }

        public void ShowMeters(bool on) => Hud.Find("Meters").gameObject.SetActive(on);

        public void Objective(string text)
        {
            objBox.SetActive(!string.IsNullOrEmpty(text));
            objText.text = Loc.T(text) ?? "";
        }

        public void Prompt(string text)
        {
            bool on = !string.IsNullOrEmpty(text);
            if (promptBox.activeSelf != on) promptBox.SetActive(on);
            if (on) promptText.text = Loc.T(text);
        }

        public void SetMeters(float delo, float team, float danger)
        {
            float[] v = { delo, team, danger };
            for (int i = 0; i < 3; i++) meters[i].Shown = v[i];
        }

        void Update()
        {
            // Широкие экраны: масштаб по высоте, чтобы заголовки и кнопки не наезжали друг на друга
            if (scaler) scaler.matchWidthOrHeight = Screen.width / (float)Mathf.Max(1, Screen.height) > 1.8f ? 1f : 0.5f;
            var g = Game.I;
            if (g != null)
            {
                float[] v = { g.M.Delo, g.M.Team, g.M.Danger };
                for (int i = 0; i < 3; i++)
                {
                    var mv = meters[i];
                    mv.Shown = mv.Shown < 0 ? v[i] : Mathf.MoveTowards(mv.Shown, v[i], 40f * Time.deltaTime);
                    mv.Fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(mv.Shown / 100f), 1);
                    mv.Value.text = Mathf.RoundToInt(mv.Shown).ToString();
                }
            }
            if (subPop < 1f && subBox.activeSelf)
            {
                subPop = Mathf.Min(1f, subPop + Time.deltaTime * 6f);
                float e = 1 - (1 - subPop) * (1 - subPop);
                var srt = (RectTransform)subBox.transform;
                srt.anchoredPosition = new Vector2(0, subBaseY + Mathf.Lerp(-18f, 0f, e));
                subCg.alpha = e;
            }
            if (subMore.enabled) subMore.color = new Color(1, 1, 1, 0.35f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f));
            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame && Game.I != null && Game.I.DiaryAllowed && blockCount == 0)
                ToggleDiary();
            if (DiaryOpen && kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) ToggleDiary();
                if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) DiaryPage(diaryPage + 1);
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) DiaryPage(diaryPage - 1);
            }
        }

        public void Toast(string text, Color c)
        {
            StartCoroutine(ToastCo(text, c));
        }

        IEnumerator ToastCo(string text, Color c)
        {
            var t = UIKit.Txt(toastRoot, text, 26, c, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -40), Vector2.zero);
            t.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            var rt = t.rectTransform;
            int idx = toastRoot.childCount - 1;
            for (float k = 0; k < 2.4f; k += Time.deltaTime)
            {
                rt.anchoredPosition = new Vector2(0, -idx * 34 + k * 10f);
                var col = c;
                col.a = Mathf.Clamp01(k * 5f) * Mathf.Clamp01((2.4f - k) * 2f);
                t.color = col;
                yield return null;
            }
            Destroy(t.gameObject);
        }

        // ================= ЗАТЕМНЕНИЕ / ЛЕТТЕРБОКС / ПОДПИСИ =================
        public void FadeInstant(float a) => fade.color = new Color(0, 0, 0, a);

        public IEnumerator Fade(float to, float dur, Color? c = null)
        {
            Color col = c ?? Color.black;
            float from = fade.color.a;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                col.a = Mathf.Lerp(from, to, t / dur);
                fade.color = col;
                yield return null;
            }
            col.a = to;
            fade.color = col;
        }

        public IEnumerator Letterbox(bool on, float dur = 0.6f)
        {
            float from = -lbTop.offsetMin.y, to = on ? 110f : 0f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float h = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / dur));
                SetLB(h);
                yield return null;
            }
            SetLB(to);
        }

        /// <summary>Высота кино-полос; HUD и субтитры отодвигаются, чтобы полосы их не перекрывали.</summary>
        void SetLB(float h)
        {
            lbTop.offsetMin = new Vector2(0, -h);
            lbBot.offsetMax = new Vector2(0, h);
            Hud.offsetMin = new Vector2(0, h);
            Hud.offsetMax = new Vector2(0, -h);
            Subs.offsetMin = new Vector2(0, Mathf.Max(0f, h - 40f));
        }

        /// <summary>Крупная надпись по центру (закадровый текст).</summary>
        public IEnumerator Caption(string text, float hold, int size = 46)
        {
            hold = Mathf.Max(hold, Voice.Play(text, "") - 0.6f);
            captionText.text = Loc.T(text);
            captionText.fontSize = size;
            for (float t = 0; t < 0.6f; t += Time.deltaTime) { captionCg.alpha = t / 0.6f; yield return null; }
            captionCg.alpha = 1;
            yield return new WaitForSeconds(hold);
            for (float t = 0; t < 0.6f; t += Time.deltaTime) { captionCg.alpha = 1 - t / 0.6f; yield return null; }
            captionCg.alpha = 0;
        }

        // ================= СУБТИТРЫ =================
        /// <summary>Реплика. wait=true — ждёт пробел; иначе висит hold секунд.</summary>
        public IEnumerator Say(string who, string text, bool wait = true, float hold = 0f)
        {
            int token = ++subToken;
            float vlen = Voice.Play(text, who);
            string whoRu = who;
            LowPolyCharacter.Speaking = string.IsNullOrEmpty(who) ? null : who;
            who = Loc.T(who);
            text = Loc.T(text) ?? "";
            if (!subBox.activeSelf) subPop = 0f;
            subBox.SetActive(true);
            subName.text = string.IsNullOrEmpty(who) ? "" : UIKit.Spaced(who.ToUpper());
            subText.fontStyle = string.IsNullOrEmpty(who) ? FontStyle.Italic : FontStyle.Normal;
            subText.text = "";
            subMore.enabled = false;
            bool counted = wait;
            if (wait) blockCount++;
            try
            {
                float t = 0;
                int n = 0;
                // Печать текста: под голос — чуть быстрее голоса, без голоса — 48 знаков/с
                float cps = vlen > 0.5f ? Mathf.Max(30f, text.Length / (vlen * 0.85f)) : 48f;
                yield return null;
                while (n < text.Length)
                {
                    if (token != subToken) yield break;
                    t += Time.deltaTime * cps;
                    n = Mathf.Min(text.Length, Mathf.FloorToInt(t));
                    subText.text = text.Substring(0, n);
                    if (wait && AdvancePressed()) { subText.text = text; yield return null; break; }
                    yield return null;
                }
                if (wait)
                {
                    subMore.enabled = true;
                    while (!AdvancePressed())
                    {
                        if (token != subToken) yield break;
                        yield return null;
                    }
                    if (token == subToken) Voice.Stop();
                    yield return null;
                }
                else
                {
                    float h = hold > 0 ? hold : 1.6f + text.Length * 0.045f;
                    h = Mathf.Max(h, vlen + 0.35f);
                    for (float k = 0; k < h; k += Time.deltaTime)
                    {
                        if (token != subToken) yield break;
                        yield return null;
                    }
                }
                if (token == subToken) subBox.SetActive(false);
            }
            finally
            {
                if (counted) blockCount = Mathf.Max(0, blockCount - 1);
                if (token == subToken && LowPolyCharacter.Speaking == whoRu) LowPolyCharacter.Speaking = null;
            }
        }

        /// <summary>Мягкое появление окна: масштаб 0.9 → 1 с лёгким перелётом.</summary>
        public static IEnumerator PopIn(RectTransform rt, float dur = 0.28f)
        {
            if (rt == null) yield break;
            // Не «??»: у Unity-объектов отсутствующий компонент в редакторе — не настоящий null.
            var cg = rt.GetComponent<CanvasGroup>();
            if (cg == null) cg = rt.gameObject.AddComponent<CanvasGroup>();
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime)
            {
                if (rt == null || cg == null) yield break;
                float f = t / dur;
                float s = 1f + 0.08f * Mathf.Sin(f * Mathf.PI) - 0.1f * (1 - f) * (1 - f);
                rt.localScale = Vector3.one * s;
                cg.alpha = Mathf.Clamp01(f * 2.2f);
                yield return null;
            }
            if (rt == null || cg == null) yield break;
            rt.localScale = Vector3.one;
            cg.alpha = 1;
        }

        public void HideSubs()
        {
            subToken++;
            subBox.SetActive(false);
        }

        // ================= РЕШЕНИЕ =================
        public IEnumerator Choose(string question, Option[] opts, bool[] tried, System.Action<int> result)
        {
            blockCount++;
            CursorFree(true);
            Prompt(null);
            var dim = UIKit.Img(Over, new Color(0, 0, 0, 0.6f), Vector2.zero, Vector2.one, default, default, "Choice");
            dim.raycastTarget = true;
            var cg = dim.gameObject.AddComponent<CanvasGroup>();
            var box = UIKit.Img(dim.transform, Pal.InkSoft, new Vector2(0.2f, 0.08f), new Vector2(0.8f, 0.92f));
            UIKit.Img(box.transform, Pal.Red, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -10), Vector2.zero);
            UIKit.Txt(box.transform, UIKit.Spaced("РЕШЕНИЕ"), 24, Pal.Red, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -64), new Vector2(-40, -26));
            UIKit.Txt(box.transform, question, 36, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 0.66f), new Vector2(1, 1), new Vector2(40, 0), new Vector2(-40, -72));
            int pick = -1;
            float hgt = 0.62f / Mathf.Max(3, opts.Length);
            for (int i = 0; i < opts.Length; i++)
            {
                int idx = i;
                var o = opts[i];
                float top = 0.66f - i * hgt;
                string label = "<b>" + (i + 1) + ".  " + Loc.T(o.Title) + "</b>\n<size=22><color=#C9BA92>" + Loc.T(o.Cost) + "</color></size>";
                if (tried[i]) label += "\n<size=18><color=#B0281F>✕ " + Loc.T("этот путь уже пройден — он уводит от истории") + "</color></size>";
                var b = UIKit.Btn(box.transform, label, 29, () => pick = idx, new Vector2(0.04f, top - hgt + 0.012f), new Vector2(0.96f, top - 0.012f), default, default,
                    tried[i] ? Pal.PaperDark : Pal.Cream, Pal.Ink, TextAnchor.MiddleLeft);
            }
            UIKit.Txt(box.transform, "Варианты выбора — художественные. У каждого своя цена.", 18, new Color(1, 1, 1, 0.45f), TextAnchor.LowerCenter, UIKit.Head,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 8), new Vector2(0, 36));
            Voice.Play(question, "");
            var brt = box.rectTransform;
            for (float t = 0; t < 0.3f; t += Time.deltaTime)
            {
                float f = t / 0.3f;
                cg.alpha = f;
                brt.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, 1 - (1 - f) * (1 - f));
                yield return null;
            }
            cg.alpha = 1;
            brt.localScale = Vector3.one;
            Sfx.Play(Sfx.Bell, 0.4f);
            while (pick < 0)
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.digit1Key.wasPressedThisFrame && opts.Length > 0) pick = 0;
                    if (kb.digit2Key.wasPressedThisFrame && opts.Length > 1) pick = 1;
                    if (kb.digit3Key.wasPressedThisFrame && opts.Length > 2) pick = 2;
                }
                yield return null;
            }
            Voice.Stop();
            Sfx.Play(Sfx.Paper, 0.8f);
            for (float t = 0; t < 0.25f; t += Time.deltaTime) { cg.alpha = 1 - t / 0.25f; yield return null; }
            Destroy(dim.gameObject);
            blockCount--;
            result(pick);
        }

        // ================= ШТАМП =================
        public IEnumerator Stamp(string text, Color c, float hold = 1.1f, bool persist = false, float size = 1f)
        {
            var root = UIKit.Rect("Stamp", Over, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            root.sizeDelta = new Vector2(1000, 210) * size;
            root.localEulerAngles = new Vector3(0, 0, -9);
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            UIKit.Frame(root, c, 12 * size);
            var inner = UIKit.Rect("Inner", root, Vector2.zero, Vector2.one, new Vector2(22, 22) * size, new Vector2(-22, -22) * size);
            UIKit.Frame(inner, c, 4 * size);
            var t = UIKit.Txt(root, text, Mathf.RoundToInt(78 * size), c, TextAnchor.MiddleCenter, UIKit.Head, Vector2.zero, Vector2.one);
            t.fontStyle = FontStyle.Bold;
            for (float k = 0; k < 0.16f; k += Time.deltaTime)
            {
                float f = k / 0.16f;
                root.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, f * f);
                cg.alpha = Mathf.Lerp(0f, 0.93f, f);
                yield return null;
            }
            root.localScale = Vector3.one;
            cg.alpha = 0.93f;
            Sfx.Play(Sfx.Thud, 1f);
            if (CamRig.I) CamRig.I.Shake(0.25f, 0.4f);
            yield return new WaitForSeconds(hold);
            if (persist) yield break;
            for (float k = 0; k < 0.4f; k += Time.deltaTime) { cg.alpha = 0.93f * (1 - k / 0.4f); yield return null; }
            Destroy(root.gameObject);
        }

        public void ClearStamps()
        {
            foreach (Transform ch in Over)
                if (ch.name == "Stamp") Destroy(ch.gameObject);
        }

        /// <summary>Карточка «альтернативного пути» с кнопкой возврата.</summary>
        public IEnumerator AltCard(string title, string text)
        {
            blockCount++;
            CursorFree(true);
            var dim = UIKit.Img(Over, new Color(0.15f, 0.02f, 0.02f, 0.55f), Vector2.zero, Vector2.one, default, default, "Alt");
            dim.raycastTarget = true;
            var box = UIKit.Img(dim.transform, Pal.Paper, new Vector2(0.27f, 0.2f), new Vector2(0.73f, 0.8f));
            UIKit.Frame(box.transform, Pal.Red, 6);
            UIKit.Txt(box.transform, UIKit.Spaced("АЛЬТЕРНАТИВНЫЙ ПУТЬ"), 22, Pal.Red, TextAnchor.UpperCenter, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -70), new Vector2(-30, -30));
            UIKit.Txt(box.transform, title, 40, Pal.Ink, TextAnchor.UpperCenter, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -150), new Vector2(-40, -80));
            var body = UIKit.Txt(box.transform, text, 27, Pal.InkSoft, TextAnchor.UpperLeft, UIKit.Body, new Vector2(0, 0), new Vector2(1, 1), new Vector2(50, 110), new Vector2(-50, -170));
            body.resizeTextForBestFit = true; body.resizeTextMinSize = 16; body.resizeTextMaxSize = 27; body.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.Txt(box.transform, "Так могло бы случиться. История пошла иначе.", 20, Pal.Red, TextAnchor.LowerCenter, UIKit.Head, new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 76), new Vector2(-30, 104));
            bool done = false;
            UIKit.Btn(box.transform, "ВЕРНУТЬСЯ К РЕШЕНИЮ", 26, () => done = true, new Vector2(0.25f, 0), new Vector2(0.75f, 0), new Vector2(0, 18), new Vector2(0, 68), Pal.Red, Pal.Cream);
            Voice.Play(text, "");
            yield return PopIn(box.rectTransform);
            while (!done) yield return null;
            Voice.Stop();
            Destroy(dim.gameObject);
            blockCount--;
        }

        // ================= ТИТР ЭПИЗОДА =================
        public IEnumerator TitleCard(string episode, string year, string title, string place, float hold = 3.4f)
        {
            var bg = UIKit.Img(Over, Color.black, Vector2.zero, Vector2.one, default, default, "TitleCard");
            var cg = bg.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0;
            var band = UIKit.Img(bg.transform, Pal.DarkRed, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-1500, -70), new Vector2(1500, 70), "Band");
            band.rectTransform.localEulerAngles = new Vector3(0, 0, 12);
            band.rectTransform.anchoredPosition = new Vector2(0, 60);
            var yt = UIKit.Txt(bg.transform, year, 230, Pal.Red, TextAnchor.MiddleLeft, UIKit.Head, new Vector2(0.1f, 0.42f), new Vector2(0.9f, 0.82f), default, default, "Year");
            yt.fontStyle = FontStyle.Bold;
            UIKit.Txt(bg.transform, UIKit.Spaced(Loc.T(episode).ToUpper()), 26, Pal.Cream, TextAnchor.LowerLeft, UIKit.Head, new Vector2(0.1f, 0.78f), new Vector2(0.9f, 0.86f));
            UIKit.Txt(bg.transform, "«" + Loc.T(title) + "»", 70, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0.1f, 0.2f), new Vector2(0.9f, 0.42f));
            UIKit.Txt(bg.transform, place, 34, Pal.Ochre, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0.1f, 0.12f), new Vector2(0.9f, 0.22f));
            var yrt = yt.rectTransform;
            for (float t = 0; t < 0.7f; t += Time.deltaTime)
            {
                cg.alpha = t / 0.7f;
                yrt.anchoredPosition = new Vector2(Mathf.Lerp(-80, 0, Mathf.SmoothStep(0, 1, t / 0.7f)), 0);
                yield return null;
            }
            cg.alpha = 1;
            Sfx.Play(Sfx.Thud, 0.5f, 0.8f);
            Sfx.Play("whoosh", 0.5f);
            float k = 0;
            while (k < hold && !(k > 0.8f && AdvancePressed())) { k += Time.deltaTime; yield return null; }
            FadeInstant(0);
            for (float t = 0; t < 0.9f; t += Time.deltaTime) { cg.alpha = 1 - t / 0.9f; yield return null; }
            Destroy(bg.gameObject);
        }

        // ================= «КАК БЫЛО НА САМОМ ДЕЛЕ» =================
        public IEnumerator FactCard(FactCard f, Texture2D photo)
        {
            blockCount++;
            CursorFree(true);
            Prompt(null);
            var dim = UIKit.Img(Over, new Color(0, 0, 0, 0.7f), Vector2.zero, Vector2.one, default, default, "Fact");
            dim.raycastTarget = true;
            var cg = dim.gameObject.AddComponent<CanvasGroup>();
            var card = UIKit.Img(dim.transform, Pal.Paper, new Vector2(0.07f, 0.06f), new Vector2(0.93f, 0.94f));
            BuildPage(card.rectTransform, f.Date, f.Title, f.Body, f.DocLabel, f.Doc, f.Source, photo, f.PhotoCaption, true);
            UIKit.Txt(card.transform, "✓  Страница добавлена в полевой дневник (Tab)", 22, Pal.LampGreen, TextAnchor.MiddleLeft, UIKit.Head,
                new Vector2(0, 0), new Vector2(0.6f, 0), new Vector2(40, 18), new Vector2(0, 66));
            bool done = false;
            UIKit.Btn(card.transform, "ПРОДОЛЖИТЬ  ▶", 26, () => done = true, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-300, 18), new Vector2(-36, 72), Pal.Red, Pal.Cream);
            Sfx.Play(Sfx.Paper, 1f);
            Voice.Play(f.Body, "");
            for (float t = 0; t < 0.4f; t += Time.deltaTime) { cg.alpha = t / 0.4f; card.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.96f, 1f, t / 0.4f); yield return null; }
            cg.alpha = 1;
            card.rectTransform.localScale = Vector3.one;
            yield return new WaitForSeconds(0.5f);
            while (!done)
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) done = true;
                yield return null;
            }
            Voice.Stop();
            for (float t = 0; t < 0.3f; t += Time.deltaTime) { cg.alpha = 1 - t / 0.3f; yield return null; }
            Destroy(dim.gameObject);
            blockCount--;
        }

        /// <summary>Разворот: слева фото, справа дата/заголовок/текст/документ/источник.</summary>
        void BuildPage(RectTransform card, string date, string title, string body, string docLabel, string doc, string source, Texture2D photo, string caption, bool header)
        {
            float top = header ? -84 : -24;
            if (header)
            {
                var hb = UIKit.Img(card, Pal.Red, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -64), Vector2.zero);
                UIKit.Txt(hb.transform, UIKit.Spaced("КАК БЫЛО НА САМОМ ДЕЛЕ"), 28, Pal.Cream, TextAnchor.MiddleLeft, UIKit.Head, Vector2.zero, Vector2.one, new Vector2(40, 0), new Vector2(-40, 0));
                UIKit.Txt(hb.transform, "ПОЛЕВОЙ ДНЕВНИК", 20, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleRight, UIKit.Head, Vector2.zero, Vector2.one, new Vector2(40, 0), new Vector2(-40, 0));
            }
            // Фото
            var frame = UIKit.Img(card, Color.white, new Vector2(0.035f, 0.3f), new Vector2(0.43f, 1f), new Vector2(0, 0), new Vector2(0, top - 10), "PhotoFrame");
            frame.rectTransform.localEulerAngles = new Vector3(0, 0, 1.2f);
            if (photo != null)
            {
                var raw = UIKit.Rect("Photo", frame.transform, Vector2.zero, Vector2.one, new Vector2(14, 14), new Vector2(-14, -14)).gameObject.AddComponent<RawImage>();
                raw.texture = photo;
                raw.raycastTarget = false;
                var fit = raw.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = photo.width / (float)photo.height;
                var mask = frame.gameObject.AddComponent<RectMask2D>();
                mask.padding = new Vector4(14, 14, 14, 14);
            }
            else
            {
                UIKit.Img(frame.transform, Pal.PaperDark, Vector2.zero, Vector2.one, new Vector2(14, 14), new Vector2(-14, -14));
            }
            var cap = UIKit.Txt(card, caption ?? "", 19, Pal.InkSoft, TextAnchor.UpperLeft, UIKit.Body, new Vector2(0.035f, 0.12f), new Vector2(0.43f, 0.29f), new Vector2(4, 0), new Vector2(0, 0));
            cap.fontStyle = FontStyle.Italic;
            cap.resizeTextForBestFit = true; cap.resizeTextMinSize = 13; cap.resizeTextMaxSize = 19; cap.verticalOverflow = VerticalWrapMode.Truncate;

            // Текст
            var dt = UIKit.Txt(card, date, 58, Pal.Red, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0.47f, 1), new Vector2(0.97f, 1), new Vector2(0, top - 76), new Vector2(0, top));
            dt.fontStyle = FontStyle.Bold;
            dt.resizeTextForBestFit = true; dt.resizeTextMinSize = 30; dt.resizeTextMaxSize = 58; dt.verticalOverflow = VerticalWrapMode.Truncate;
            UIKit.Txt(card, title, 34, Pal.Ink, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0.47f, 1), new Vector2(0.97f, 1), new Vector2(0, top - 130), new Vector2(0, top - 80));
            var bt = UIKit.Txt(card, body, 24, Pal.InkSoft, TextAnchor.UpperLeft, UIKit.Body, new Vector2(0.47f, 0.42f), new Vector2(0.97f, 1), new Vector2(0, 0), new Vector2(0, top - 138));
            bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 15; bt.resizeTextMaxSize = 24; bt.verticalOverflow = VerticalWrapMode.Truncate;
            if (!string.IsNullOrEmpty(doc))
            {
                var db = UIKit.Img(card, Pal.PaperDark, new Vector2(0.47f, 0.17f), new Vector2(0.97f, 0.4f), default, default, "Doc");
                UIKit.Img(db.transform, Pal.Ink, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(4, 0));
                UIKit.Txt(db.transform, UIKit.Spaced(Loc.T(docLabel ?? "ДОКУМЕНТ").ToUpper()), 16, Pal.Red, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -30), new Vector2(-10, -8));
                var dtxt = UIKit.Txt(db.transform, doc, 20, Pal.Ink, TextAnchor.UpperLeft, UIKit.Type, Vector2.zero, Vector2.one, new Vector2(20, 10), new Vector2(-14, -34));
                dtxt.resizeTextForBestFit = true; dtxt.resizeTextMinSize = 13; dtxt.resizeTextMaxSize = 20; dtxt.verticalOverflow = VerticalWrapMode.Truncate;
            }
            var src = UIKit.Txt(card, Loc.T("Источник:") + " " + Loc.T(source), 17, new Color(0.3f, 0.27f, 0.22f), TextAnchor.UpperLeft, UIKit.Body, new Vector2(0.47f, 0.07f), new Vector2(0.97f, 0.16f), default, default);
            src.resizeTextForBestFit = true; src.resizeTextMinSize = 12; src.resizeTextMaxSize = 17; src.verticalOverflow = VerticalWrapMode.Truncate;
        }

        // ================= ПОЛЕВОЙ ДНЕВНИК =================
        GameObject diaryGo;
        RectTransform diaryPageRoot;
        Text diaryCounter;
        int diaryPage;
        bool diaryCursorWasFree;

        public void ToggleDiary()
        {
            if (DiaryOpen)
            {
                DiaryOpen = false;
                if (diaryGo) Destroy(diaryGo);
                CursorFree(diaryCursorWasFree);
                return;
            }
            DiaryOpen = true;
            Sfx.Play("book", 0.7f);
            diaryCursorWasFree = Cursor.lockState != CursorLockMode.Locked;
            CursorFree(true);
            Prompt(null);
            var dim = UIKit.Img(Over, new Color(0, 0, 0, 0.75f), Vector2.zero, Vector2.one, default, default, "Diary");
            dim.raycastTarget = true;
            diaryGo = dim.gameObject;
            var book = UIKit.Img(dim.transform, Pal.Hex("3A2A20"), new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));
            var page = UIKit.Img(book.transform, Pal.Paper, Vector2.zero, Vector2.one, new Vector2(18, 70), new Vector2(-18, -60));
            UIKit.Img(page.transform, new Color(0, 0, 0, 0.12f), new Vector2(0.45f, 0), new Vector2(0.45f, 1), new Vector2(-2, 0), new Vector2(2, 0));
            UIKit.Txt(book.transform, UIKit.Spaced("ПОЛЕВОЙ ДНЕВНИК"), 28, Pal.Gold, TextAnchor.MiddleLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -56), new Vector2(-30, -6));
            diaryPageRoot = page.rectTransform;
            diaryCounter = UIKit.Txt(book.transform, "", 22, Pal.Cream, TextAnchor.MiddleCenter, UIKit.Head, new Vector2(0.35f, 0), new Vector2(0.65f, 0), new Vector2(0, 12), new Vector2(0, 60));
            UIKit.Btn(book.transform, "◀", 30, () => DiaryPage(diaryPage - 1), new Vector2(0.25f, 0), new Vector2(0.25f, 0), new Vector2(-40, 12), new Vector2(40, 60), Pal.Cream, Pal.Ink);
            UIKit.Btn(book.transform, "▶", 30, () => DiaryPage(diaryPage + 1), new Vector2(0.75f, 0), new Vector2(0.75f, 0), new Vector2(-40, 12), new Vector2(40, 60), Pal.Cream, Pal.Ink);
            UIKit.Btn(book.transform, "ЗАКРЫТЬ (Tab)", 22, ToggleDiary, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-230, -54), new Vector2(-24, -10), Pal.Red, Pal.Cream);
            DiaryPage(Game.I != null ? Mathf.Max(0, Game.I.Diary.Count - 1) : 0);
        }

        void DiaryPage(int idx)
        {
            if (!DiaryOpen || Game.I == null) return;
            var pages = Game.I.Diary;
            int total = pages.Count + 1; // + страница решений
            int was = diaryPage;
            diaryPage = Mathf.Clamp(idx, 0, total - 1);
            if (was != diaryPage && diaryPageRoot.childCount > 1) Sfx.Play("page_turn", 0.6f);
            for (int i = diaryPageRoot.childCount - 1; i >= 1; i--) Destroy(diaryPageRoot.GetChild(i).gameObject);
            diaryCounter.text = (diaryPage + 1) + " / " + total;
            if (diaryPage < pages.Count)
            {
                var p = pages[diaryPage];
                BuildPage(diaryPageRoot, p.Date, p.Title, p.Body, p.DocLabel, p.Doc, p.Source, p.Photo, p.Caption, false);
            }
            else
            {
                UIKit.Txt(diaryPageRoot, "Мои решения", 40, Pal.Red, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0.04f, 0.85f), new Vector2(0.96f, 0.97f));
                var sb = new System.Text.StringBuilder();
                foreach (var d in Game.I.Decisions) sb.AppendLine("•  " + d).AppendLine();
                if (Game.I.Decisions.Count == 0) sb.Append(Loc.T("Пока решений нет."));
                if (!string.IsNullOrEmpty(Game.I.FinalAnswer)) sb.AppendLine().Append(Loc.T("Моё препятствие: «") + Game.I.FinalAnswer + "»");
                var t = UIKit.Txt(diaryPageRoot, sb.ToString(), 24, Pal.InkSoft, TextAnchor.UpperLeft, UIKit.Body, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.84f));
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = 24; t.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }

        // ================= ПАНЕЛИ ДЛЯ МИНИ-ИГР =================
        public RectTransform Panel(string title, Vector2 aMin, Vector2 aMax, bool dim = false)
        {
            Transform parent = Layer;
            if (dim) parent = UIKit.Img(Layer, new Color(0, 0, 0, 0.55f), Vector2.zero, Vector2.one, default, default, "Dim").transform;
            var box = UIKit.Img(parent, new Color(0.09f, 0.08f, 0.07f, 0.92f), aMin, aMax, default, default, "Panel");
            box.raycastTarget = true;
            UIKit.Img(box.transform, Pal.Red, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -6), Vector2.zero);
            if (!string.IsNullOrEmpty(title))
                UIKit.Txt(box.transform, UIKit.Spaced(Loc.T(title).ToUpper()), 24, Pal.Ochre, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -52), new Vector2(-26, -14));
            return box.rectTransform;
        }

        public static void Kill(RectTransform panel)
        {
            if (panel == null) return;
            var go = panel.parent != null && panel.parent.name == "Dim" ? panel.parent.gameObject : panel.gameObject;
            Destroy(go);
        }

        public void Block(bool on) => blockCount = Mathf.Max(0, blockCount + (on ? 1 : -1));

        // ================= ДИСКЛЕЙМЕР / МЕНЮ / ВВОД =================
        public IEnumerator Disclaimer()
        {
            var bg = UIKit.Img(Over, Color.black, Vector2.zero, Vector2.one, default, default, "Disclaimer");
            var cg = bg.gameObject.AddComponent<CanvasGroup>();
            UIKit.Txt(bg.transform, UIKit.Spaced("ПРЕЖДЕ ЧЕМ НАЧАТЬ"), 26, Pal.Red, TextAnchor.UpperCenter, UIKit.Head, new Vector2(0.15f, 0.7f), new Vector2(0.85f, 0.8f));
            UIKit.Txt(bg.transform,
                "Это художественная игра по мотивам биографии академика\nКаныша Имантаевича Сатпаева (1899–1964).\n\n" +
                "Персонажи (кроме исторических лиц), их реплики и варианты выбора — художественные.\n" +
                "Даты и события эпохи собраны на страницах «Как было на самом деле» с указанием источников.",
                32, Pal.Cream, TextAnchor.UpperCenter, UIKit.Head, new Vector2(0.12f, 0.3f), new Vector2(0.88f, 0.68f));
            Voice.Play("Это художественная игра по мотивам биографии академика\nКаныша Имантаевича Сатпаева (1899–1964).\n\n" +
                "Персонажи (кроме исторических лиц), их реплики и варианты выбора — художественные.\n" +
                "Даты и события эпохи собраны на страницах «Как было на самом деле» с указанием источников.", "");
            UIKit.Txt(bg.transform, "Нажмите пробел", 22, new Color(1, 1, 1, 0.5f), TextAnchor.LowerCenter, UIKit.Head, new Vector2(0, 0.12f), new Vector2(1, 0.2f));
            for (float t = 0; t < 0.6f; t += Time.deltaTime) { cg.alpha = t / 0.6f; yield return null; }
            yield return WaitAdvance();
            Voice.Stop();
            for (float t = 0; t < 0.6f; t += Time.deltaTime) { cg.alpha = 1 - t / 0.6f; yield return null; }
            Destroy(bg.gameObject);
        }

        public IEnumerator Menu(string[] chapters, System.Action<int> onPick)
        {
            CursorFree(true);
            var root = UIKit.Full("Menu", Over);
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            var left = UIKit.Img(root, new Color(0.07f, 0.05f, 0.04f, 0.88f), new Vector2(0, 0), new Vector2(0.42f, 1));
            UIKit.Img(left.transform, Pal.Red, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-10, 0), Vector2.zero);
            var star = UIKit.Txt(left.transform, "★", 120, Pal.Red, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(70, -230), new Vector2(0, -60));
            var t1 = UIKit.Txt(left.transform, "ФЕНОМЕН\nСАТПАЕВА", 92, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(70, -470), new Vector2(-30, -230));
            t1.fontStyle = FontStyle.Bold;
            t1.lineSpacing = 0.9f;
            UIKit.Txt(left.transform, "Пять решений одной жизни. 1928 — 1955", 28, Pal.Ochre, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(72, -530), new Vector2(-30, -480));
            int pick = -2;
            var btns = UIKit.Rect("Buttons", left.transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(70, 120), new Vector2(-80, 470));
            var startBtn = UIKit.Btn(btns, "НАЧАТЬ ИГРУ", 32, () => pick = 0, new Vector2(0, 0.78f), new Vector2(1, 1), default, default, Pal.Red, Pal.Cream, TextAnchor.MiddleLeft);
            {
                var n = UIKit.Txt(startBtn.transform, "01", 22, new Color(1f, 0.85f, 0.7f, 0.8f), TextAnchor.MiddleLeft, UIKit.Head, new Vector2(0, 0), new Vector2(0, 1), new Vector2(18, 0), new Vector2(70, 0), "Num");
                n.raycastTarget = false;
                var lab = (RectTransform)startBtn.transform.Find("Label");
                if (lab) lab.offsetMin = new Vector2(68, lab.offsetMin.y);
                UIKit.Txt(startBtn.transform, "▶", 24, Pal.Cream, TextAnchor.MiddleRight, UIKit.Head, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-60, 0), new Vector2(-22, 0), "Arrow").raycastTarget = false;
            }
            RectTransform chapterBox = null;
            UIKit.Ghost(btns, "ЭПИЗОДЫ", 28, 2, () =>
            {
                if (chapterBox != null) { Destroy(chapterBox.gameObject); chapterBox = null; return; }
                chapterBox = UIKit.Img(root, new Color(0.07f, 0.05f, 0.04f, 0.92f), new Vector2(0.45f, 0.1f), new Vector2(0.75f, 0.9f)).rectTransform;
                UIKit.Img(chapterBox, Pal.Red, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(6, 0), "Edge");
                for (int i = 0; i < chapters.Length; i++)
                {
                    int idx = i;
                    float y0 = 1f - (i + 1) / (float)chapters.Length;
                    UIKit.Ghost(chapterBox, chapters[i], 24, 0, () => pick = idx, new Vector2(0.05f, y0 + 0.01f), new Vector2(0.95f, y0 + 1f / chapters.Length - 0.01f));
                }
                StartCoroutine(PopIn(chapterBox, 0.22f));
            }, new Vector2(0, 0.52f), new Vector2(1, 0.72f));
            UIKit.Ghost(btns, "ПОЛЕВОЙ ДНЕВНИК", 28, 3, () => { if (Game.I.Diary.Count > 0) ToggleDiary(); else Toast("Дневник пока пуст", Pal.Cream); },
                new Vector2(0, 0.26f), new Vector2(1, 0.46f));
            UIKit.Ghost(btns, "ВЫХОД", 28, 4, () => pick = -1, new Vector2(0, 0), new Vector2(1, 0.2f));
            // Переключатель языка
            Text langLabel = null;
            var langBtn = UIKit.Btn(root, LangCaption(), 22, () =>
            {
                Loc.Lang = Loc.Kazakh ? Loc.RU : Loc.KK;
                if (langLabel) langLabel.text = LangCaption();
            }, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-470, -84), new Vector2(-30, -28), Pal.Cream, Pal.Ink);
            langLabel = langBtn.GetComponentInChildren<Text>();
            var llt = langLabel.GetComponent<LocText>();
            if (llt) Destroy(llt);
            UIKit.Txt(left.transform, "WASD — идти · Мышь — камера · E — действие · Пробел — далее · Tab — дневник", 18, new Color(1, 1, 1, 0.5f), TextAnchor.LowerLeft, UIKit.Head,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(72, 40), new Vector2(-30, 90));
            for (float t = 0; t < 0.8f; t += Time.deltaTime) { cg.alpha = t / 0.8f; yield return null; }
            while (pick == -2) yield return null;
            if (DiaryOpen) ToggleDiary();
            for (float t = 0; t < 0.5f; t += Time.deltaTime) { cg.alpha = 1 - t / 0.5f; yield return null; }
            Destroy(root.gameObject);
            onPick(pick);
        }

        static string LangCaption() => Loc.Kazakh
            ? "ТІЛ / ЯЗЫК:   <color=#B0281F>ҚАЗАҚША</color>   ·   РУССКИЙ"
            : "ТІЛ / ЯЗЫК:   ҚАЗАҚША   ·   <color=#B0281F>РУССКИЙ</color>";

        public IEnumerator AskText(string question, string placeholder, System.Action<string> result)
        {
            blockCount++;
            CursorFree(true);
            var bg = UIKit.Img(Over, new Color(0, 0, 0, 0.72f), Vector2.zero, Vector2.one, default, default, "Ask");
            bg.raycastTarget = true;
            UIKit.Txt(bg.transform, question, 64, Pal.Cream, TextAnchor.MiddleCenter, UIKit.Head, new Vector2(0.1f, 0.58f), new Vector2(0.9f, 0.8f));
            var fieldImg = UIKit.Img(bg.transform, Pal.Paper, new Vector2(0.2f, 0.42f), new Vector2(0.8f, 0.52f));
            fieldImg.raycastTarget = true;
            var input = fieldImg.gameObject.AddComponent<InputField>();
            var txt = UIKit.Txt(fieldImg.transform, "", 34, Pal.Ink, TextAnchor.MiddleLeft, UIKit.Head, Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-24, 0));
            txt.supportRichText = false;
            var ph = UIKit.Txt(fieldImg.transform, placeholder, 30, new Color(0, 0, 0, 0.35f), TextAnchor.MiddleLeft, UIKit.Head, Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-24, 0));
            ph.fontStyle = FontStyle.Italic;
            input.textComponent = txt;
            input.placeholder = ph;
            input.characterLimit = 120;
            input.lineType = InputField.LineType.SingleLine;
            input.ActivateInputField();
            Voice.Play(question, "");
            bool done = false;
            UIKit.Btn(bg.transform, "ЗАПИСАТЬ В ДНЕВНИК", 28, () => done = true, new Vector2(0.38f, 0.28f), new Vector2(0.62f, 0.36f), default, default, Pal.Red, Pal.Cream);
            while (!done)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.enterKey.wasPressedThisFrame && input.text.Trim().Length > 0) done = true;
                yield return null;
            }
            string answer = input.text.Trim();
            Destroy(bg.gameObject);
            blockCount--;
            result(answer);
        }
    }
}
