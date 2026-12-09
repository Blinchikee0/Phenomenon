using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Phenomenon
{
    /// <summary>Базовый эпизод: окружение, герой, диалоги, задачи.</summary>
    public abstract class Episode
    {
        protected Game G => Game.I;
        protected UIManager UI => UIManager.I;
        protected CamRig Cam => CamRig.I;
        protected Atmos A => Game.I.Atmos;
        protected Meters M => Game.I.M;
        protected Transform Root;
        protected PlayerController P;

        public abstract IEnumerator Run();

        protected Transform NewRoot(string n)
        {
            Root = new GameObject(n).transform;
            return Root;
        }

        public virtual void Cleanup()
        {
            if (P) Object.Destroy(P.gameObject);
            P = null;
            if (Root) Object.Destroy(Root.gameObject);
            Sfx.StopLoops();
            UI.ClearStamps();
            A.Grade(0, 8, Color.white, 0.3f);
        }

        protected void SpawnPlayer(Look l, Vector3 pos, float yaw)
        {
            P = PlayerController.Create(l, Root, pos, yaw);
            Cam.Follow(P.transform);
        }

        /// <summary>Включить/выключить управление героем.</summary>
        protected void Control(bool on)
        {
            if (P)
            {
                P.CanMove = on;
                if (!on) P.Stop();
            }
            UIManager.CursorFree(!on);
            UI.ShowHud(on);
            if (on && P) Cam.Cinematic = false;
        }

        protected IEnumerator Say(string who, string text) => UI.Say(who, text);

        /// <summary>Строки вида «Кто|Текст». Без «|» — закадровый текст.</summary>
        protected IEnumerator Lines(params string[] lines)
        {
            foreach (var l in lines)
            {
                int i = l.IndexOf('|');
                if (i < 0) yield return UI.Say("", l);
                else yield return UI.Say(l.Substring(0, i), l.Substring(i + 1));
            }
        }

        /// <summary>Разговор с NPC: камера «восьмёркой», потом возврат управления.</summary>
        protected IEnumerator Talk(Npc other, params string[] lines)
        {
            Control(false);
            if (other && P)
            {
                Vector3 d = other.transform.position - P.transform.position;
                d.y = 0;
                if (d.sqrMagnitude > 0.01f) P.transform.rotation = Quaternion.LookRotation(d);
                P.Body.LookAt = other.Body.Head.position;
                other.Body.LookAt = P.Body.Head.position;
                yield return Cam.TwoShot(P.transform, other.transform);
            }
            yield return Lines(lines);
            if (P) P.Body.LookAt = null;
            if (other) other.Body.LookAt = null;
            if (P) yield return Cam.Return(0.6f);
            Control(true);
        }

        /// <summary>Довести игрока до точки и дождаться нажатия E.</summary>
        protected IEnumerator Reach(Interactable it, string objective)
        {
            UI.Objective(objective);
            it.Used = false;
            it.Ready = true;
            it.Mark(true);
            while (!it.Used) yield return null;
            it.Mark(false);
            it.Ready = false;
        }

        /// <summary>Собрать все предметы (в любом порядке).</summary>
        protected IEnumerator CollectAll(List<Interactable> items, string objective, System.Func<Interactable, int, IEnumerator> onEach, bool markers = true)
        {
            var done = new HashSet<Interactable>();
            foreach (var it in items) { it.Used = false; it.Ready = true; if (markers) it.Mark(true); }
            while (done.Count < items.Count)
            {
                UI.Objective(Loc.T(objective) + "  (" + done.Count + "/" + items.Count + ")");
                Interactable hit = null;
                foreach (var it in items) if (it.Used && !done.Contains(it)) { hit = it; break; }
                if (hit != null)
                {
                    done.Add(hit);
                    hit.Mark(false);
                    hit.Ready = false;
                    if (onEach != null) yield return onEach(hit, done.Count);
                }
                yield return null;
            }
        }

        protected Npc NPC(string name, Look l, Vector3 pos, float yaw, Pose pose = Pose.Stand)
        {
            var n = CharacterFactory.Npc(name, l, Root, pos, yaw, pose);
            return n;
        }

        protected Interactable SpotOn(Component target, string prompt, float radius = 2.4f, float markerHeight = 2.6f)
        {
            var it = Interactable.Add(target.gameObject, prompt, radius, markerHeight);
            it.Ready = false;
            return it;
        }

        protected Interactable Spot(Vector3 pos, string prompt, float radius = 2.4f, float markerHeight = 2.6f)
        {
            var it = Interactable.At(Root, pos, prompt, radius, markerHeight);
            it.Ready = false;
            return it;
        }

        /// <summary>Необязательная находка: осмотреть → короткий рассказ и запись с зарисовкой в полевом дневнике.</summary>
        protected Interactable Curio(GameObject go, string prompt, string title, string body, float radius = 3f)
        {
            var it = Interactable.Add(go, prompt, radius, 2.4f);
            it.OnUse = () =>
            {
                it.Ready = false;
                G.StartCoroutine(CurioRoutine(title, body));
            };
            return it;
        }

        IEnumerator CurioRoutine(string title, string body)
        {
            Texture2D photo = null;
            yield return G.Snapshot(t => photo = t);
            string label = G.EpisodeLabel ?? "";
            string year = label.Length >= 4 ? label.Substring(0, 4) : "";
            G.Diary.Add(new DiaryEntry { Date = year, Title = title, Body = body, Caption = "Зарисовка из полевого дневника.", Photo = photo });
            Sfx.Play("paper", 0.5f);
            UI.Toast(Loc.T("Запись в дневнике") + ": " + Loc.T(title), Pal.Gold);
            yield return UI.Say("", body, false, 5f);
        }

        protected IEnumerator Wait(float s)
        {
            yield return new WaitForSeconds(s);
        }

        /// <summary>Плавно вырастить объект (масштаб 0 → 1) с «пылью».</summary>
        protected IEnumerator Grow(Transform t, float dur, Color dust)
        {
            Vector3 s = t.localScale;
            t.localScale = new Vector3(s.x, 0.001f, s.z);
            t.gameObject.SetActive(true);
            Props.Burst(Root, t.position + Vector3.up * 0.3f, dust, 25, 0.5f, 2.5f);
            for (float k = 0; k < dur; k += Time.deltaTime)
            {
                float f = Mathf.SmoothStep(0, 1, k / dur);
                t.localScale = new Vector3(s.x, s.y * f, s.z);
                yield return null;
            }
            t.localScale = s;
        }

        protected static float Clamp01(float v) => Mathf.Clamp01(v);
    }
}
