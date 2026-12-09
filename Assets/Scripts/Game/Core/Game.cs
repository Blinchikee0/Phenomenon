using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Phenomenon
{
    /// <summary>Вариант решения. Historical = путь, по которому пошла история.</summary>
    public class Option
    {
        public string Title, Cost, AltTitle, AltText;
        public bool Historical;
        public float Delo, Team, Danger;
        public System.Func<IEnumerator> AltScene;
    }

    /// <summary>Страница «Как было на самом деле».</summary>
    public class FactCard
    {
        public string Id, Date, Title, Body, DocLabel, Doc, Source, PhotoCaption;
    }

    public class DiaryEntry
    {
        public string Date, Title, Body, DocLabel, Doc, Source, Caption;
        public Texture2D Photo;
    }

    /// <summary>Три шкалы: дело, команда, опасность.</summary>
    public class Meters
    {
        public float Delo = 50, Team = 50, Danger = 20;

        public void Reset()
        {
            Delo = 50; Team = 50; Danger = 20;
        }

        public void Add(float delo, float team, float danger)
        {
            Delo = Mathf.Clamp(Delo + delo, 0, 100);
            Team = Mathf.Clamp(Team + team, 0, 100);
            Danger = Mathf.Clamp(Danger + danger, 0, 100);
            var ui = UIManager.I;
            if (ui == null) return;
            if (Mathf.Abs(delo) >= 1) ui.Toast((delo > 0 ? "+" : "") + Mathf.RoundToInt(delo) + "  " + Loc.T("ДЕЛО"), Pal.Gold);
            if (Mathf.Abs(team) >= 1) ui.Toast((team > 0 ? "+" : "") + Mathf.RoundToInt(team) + "  " + Loc.T("КОМАНДА"), Pal.Hex("8FCB86"));
            if (Mathf.Abs(danger) >= 1) ui.Toast((danger > 0 ? "+" : "") + Mathf.RoundToInt(danger) + "  " + Loc.T("ОПАСНОСТЬ"), Pal.Hex("E2574C"));
            if (delo + team > 0.5f && danger < 1) Sfx.Play(Sfx.Get("ui_up"), 0.45f);
            else if (danger >= 1 || delo + team < -0.5f) Sfx.Play(Sfx.Get("ui_down"), 0.45f);
        }

        public bool TeamStrong => Team >= 60;
        public bool TeamWeak => Team < 40;
        public bool DeloStrong => Delo >= 65;
        public bool DangerHigh => Danger >= 50;
    }

    /// <summary>Главный управляющий: меню, порядок эпизодов, решения, факты, дневник.</summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public Meters M = new Meters();
        public readonly List<DiaryEntry> Diary = new List<DiaryEntry>();
        public readonly List<string> Decisions = new List<string>();
        public string FinalAnswer;
        public bool DiaryAllowed;
        public string EpisodeLabel = "";
        public UIManager UI;
        public CamRig Cam;
        public Atmos Atmos;

        [Tooltip("Для отладки: сразу запустить эпизод с этим номером (0 — пролог). -1 — обычное меню.")]
        public int DebugStartEpisode = -1;

        bool disclaimerShown;

        public static readonly string[] Chapters =
        {
            "Пролог.  1951",
            "1.  Жезказган, 1928 — «Земля молчит»",
            "2.  Москва, 1930 — «Закрытая дверь»",
            "3.  Жезды, 1942 — «Сталь для фронта»",
            "4.  Алма-Ата, 1946 — «Дом для науки»",
            "5.  1951 — «Удар»",
            "Финал.  1955"
        };

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
        }

        IEnumerator Start()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            Cam = CamRig.Create(cam);
            Atmos = gameObject.AddComponent<Atmos>();
            Atmos.Init(cam);
            UI = gameObject.AddComponent<UIManager>();
            UI.Build();
            UI.FadeInstant(1);

            if (DebugStartEpisode >= 0)
            {
                disclaimerShown = true;
                yield return RunFrom(DebugStartEpisode);
            }

            while (true)
            {
                Music.Play("menu", 3f);
                var backdrop = new MenuBackdrop();
                yield return backdrop.Run();
                int pick = -2;
                yield return UI.Fade(0, 1.2f);
                yield return UI.Menu(Chapters, i => pick = i);
                if (pick == -1)
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    yield break;
                }
                yield return UI.Fade(1, 0.8f);
                backdrop.Cleanup();
                if (!disclaimerShown)
                {
                    yield return UI.Disclaimer();
                    disclaimerShown = true;
                }
                if (pick == 0)
                {
                    M.Reset();
                    Diary.Clear();
                    Decisions.Clear();
                    FinalAnswer = null;
                }
                yield return RunFrom(pick);
                UI.FadeInstant(1);
            }
        }

        IEnumerator RunFrom(int idx)
        {
            DiaryAllowed = true;
            for (int i = idx; i < 7; i++)
            {
                var ep = MakeEpisode(i);
                Music.Play(Moods[i], 3f);
                yield return ep.Run();
                ep.Cleanup();
                UI.HideSubs();
                UI.Objective(null);
                UI.ShowHud(false);
                yield return null;
            }
            DiaryAllowed = false;
        }

        static readonly string[] Moods = { "prologue", "steppe", "moscow", "war", "spring", "blow", "finale" };

        static Episode MakeEpisode(int i)
        {
            switch (i)
            {
                case 0: return new Prologue();
                case 1: return new Ep1Zhezkazgan();
                case 2: return new Ep2Moscow();
                case 3: return new Ep3Zhezdy();
                case 4: return new Ep4AlmaAta();
                case 5: return new Ep5Blow();
                default: return new Finale();
            }
        }

        // ================= РЕШЕНИЯ =================
        public IEnumerator Decide(string question, params Option[] opts)
        {
            var tried = new bool[opts.Length];
            int alts = 0;
            while (true)
            {
                int pick = -1;
                yield return UI.Choose(question, opts, tried, i => pick = i);
                var o = opts[pick];
                if (o.Historical)
                {
                    M.Add(o.Delo, o.Team, o.Danger);
                    Decisions.Add(Loc.T(EpisodeLabel) + ": " + Loc.T(o.Title) + (alts > 0 ? "  " + Loc.T("(после альтернативного пути)") : ""));
                    yield break;
                }
                tried[pick] = true;
                alts++;
                yield return AltPath(o);
            }
        }

        IEnumerator AltPath(Option o)
        {
            float sat = Atmos.Saturation;
            Color filt = Atmos.FilterColor;
            StartCoroutine(Atmos.TweenSaturation(-75f, 0.6f));
            StartCoroutine(Atmos.TweenFilter(new Color(1f, 0.78f, 0.72f), 0.6f));
            yield return UI.Stamp("АЛЬТЕРНАТИВНЫЙ ПУТЬ", Pal.Red, 0.9f);
            if (o.AltScene != null) yield return o.AltScene();
            yield return UI.AltCard(o.AltTitle, o.AltText);
            M.Add(0, 0, 3);
            StartCoroutine(Atmos.TweenSaturation(sat, 0.6f));
            yield return Atmos.TweenFilter(filt, 0.6f);
        }

        // ================= ФАКТЫ =================
        public IEnumerator ShowFact(FactCard f)
        {
            Texture2D photo = Resources.Load<Texture2D>("Photos/" + f.Id);
            string caption = f.PhotoCaption;
            if (photo == null)
            {
                yield return Snapshot(t => photo = t);
                caption = Loc.T("Иллюстрация: сцена из игры (реконструкция).") + " " + Loc.T(f.PhotoCaption ?? "");
            }
            Diary.Add(new DiaryEntry
            {
                Date = f.Date, Title = f.Title, Body = f.Body, DocLabel = f.DocLabel, Doc = f.Doc, Source = f.Source, Caption = caption, Photo = photo
            });
            yield return UI.FactCard(new FactCard
            {
                Id = f.Id, Date = f.Date, Title = f.Title, Body = f.Body, DocLabel = f.DocLabel, Doc = f.Doc, Source = f.Source, PhotoCaption = caption
            }, photo);
        }

        public IEnumerator Snapshot(System.Action<Texture2D> result)
        {
            var canvas = UI.Root.GetComponent<Canvas>();
            canvas.enabled = false;
            yield return new WaitForEndOfFrame();
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            canvas.enabled = true;
            var sepia = Tex.Sepia(shot);
            Destroy(shot);
            result(sepia);
        }
    }
}
