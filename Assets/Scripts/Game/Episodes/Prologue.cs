using System.Collections;
using UnityEngine;

namespace Phenomenon
{
    /// <summary>Пролог «1951»: кабинет, папка, красный штамп, карта оживает.</summary>
    public class Prologue : Episode
    {
        public override IEnumerator Run()
        {
            G.EpisodeLabel = "Пролог";
            NewRoot("Prologue");
            var o = Sets.Office(Root, Vector3.zero);
            Sets.OfficeLight(A);
            A.Grade(-20, 14, new Color(1f, 0.94f, 0.86f), 0.5f);
            Sfx.Loop(Sfx.Rain, 0.4f);
            Sfx.Loop(Sfx.Room, 0.2f);
            Sfx.Loop("clock", 0.2f);
            Steps.Surface = "wood";
            var lightning = o.Lightning ? G.StartCoroutine(Sets.LightningLoop(o.Lightning)) : null;

            UI.ShowHud(false);
            UIManager.CursorFree(false);
            yield return UI.Letterbox(true, 0.01f);
            Cam.Shot(new Vector3(-2.6f, 1.5f, -2.5f), o.DeskTop + Vector3.up * 0.4f);
            var drift = G.StartCoroutine(Cam.Drift(new Vector3(-2.6f, 1.5f, -2.5f), new Vector3(-1.4f, 1.6f, -1.6f), o.DeskTop + Vector3.up * 0.4f, 9f));
            yield return UI.Fade(0, 2.5f);
            G.StartCoroutine(UI.Caption("1951", 2.2f, 120));
            yield return Wait(3.2f);
            yield return UI.Say("", "Поздний вечер. Дождь. Лампа под зелёным абажуром ещё горит.", false, 3f);

            // Папка падает на стол
            G.StopCoroutine(drift);
            yield return Cam.Move(o.DeskTop + new Vector3(-0.9f, 0.9f, -1.1f), o.DeskTop, 1.4f);
            var folder = Props.Folder(Root, o.DeskTop + Vector3.up * 1.6f, 8, Pal.PaperDark);
            for (float t = 0; t < 0.45f; t += Time.deltaTime)
            {
                float f = t / 0.45f;
                folder.transform.position = o.DeskTop + Vector3.up * (0.03f + 1.6f * (1 - f * f));
                yield return null;
            }
            folder.transform.position = o.DeskTop + Vector3.up * 0.03f;
            Sfx.Play(Sfx.Paper, 1f);
            Cam.Shake(0.05f, 0.2f);
            yield return Wait(0.8f);

            // Красный штамп
            var stamp = Props.Stamp(Root, o.DeskTop + new Vector3(0.05f, 1.2f, 0));
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                stamp.position = o.DeskTop + new Vector3(0.05f, Mathf.Lerp(1.2f, 0.5f, t / 0.6f), 0);
                yield return null;
            }
            yield return Wait(0.3f);
            for (float t = 0; t < 0.09f; t += Time.deltaTime)
            {
                stamp.position = o.DeskTop + new Vector3(0.05f, Mathf.Lerp(0.5f, 0.07f, t / 0.09f), 0);
                yield return null;
            }
            Sfx.Play(Sfx.Thud, 1.2f);
            Cam.Shake(0.18f, 0.5f);
            var mark = LP.Box(folder.transform, Pal.Red, new Vector3(0.05f, 0.6f, 0), new Vector3(0.6f, 0.02f, 0.3f));
            mark.GetComponent<MeshRenderer>().sharedMaterial = LP.Glow(Pal.Red, 0.6f);
            yield return Wait(0.25f);
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                stamp.position = o.DeskTop + new Vector3(0.05f, Mathf.Lerp(0.07f, 0.9f, t / 0.4f), 0);
                yield return null;
            }
            stamp.gameObject.SetActive(false);
            yield return UI.Say("", "Красный штамп. Решение уже принято. Но чтобы понять его, нужно вернуться к началу — туда, где всё началось.", true);

            // Карта оживает
            Vector3 mapC = o.Map.position;
            yield return Cam.Move(mapC + new Vector3(0, -0.1f, -3.3f), mapC, 2.2f);
            var r1 = Sets.Route(o.Map, o.MapWidth, Pal.Red, new Vector2(75.7f, 50.8f), new Vector2(73.1f, 49.8f), new Vector2(67.7f, 47.8f));
            var r2 = Sets.Route(o.Map, o.MapWidth, Pal.DarkRed, new Vector2(67.7f, 47.8f), new Vector2(47.5f, 54.5f));
            var r3 = Sets.Route(o.Map, o.MapWidth, Pal.Red, new Vector2(67.7f, 47.8f), new Vector2(67.05f, 48.07f));
            var r4 = Sets.Route(o.Map, o.MapWidth, Pal.Red, new Vector2(67.05f, 48.07f), new Vector2(76.9f, 43.25f));
            G.StartCoroutine(UI.Say("", "Баянаул. Томск. Джезказган. Москва. Жезды. Алма-Ата. Линии одной жизни.", false, 5f));
            yield return Sets.Draw(r1, 1.2f);
            yield return Sets.Draw(r2, 1.0f);
            yield return Sets.Draw(r3, 0.5f);
            yield return Sets.Draw(r4, 1.2f);
            yield return Wait(0.6f);

            // Наезд на Джезказган и вспышка
            Vector3 zh = o.Map.TransformPoint(Props.MapPoint(o.MapWidth, 67.7f, 47.8f));
            G.StartCoroutine(Cam.Move(zh + new Vector3(0, 0, -0.25f), zh, 2.4f));
            yield return Wait(1.6f);
            yield return UI.Fade(1, 0.8f, new Color(1f, 0.9f, 0.75f));
            if (lightning != null) G.StopCoroutine(lightning);
            yield return UI.Fade(1, 0.6f, Color.black);
            yield return UI.Caption("За 23 года до этого…", 1.8f, 52);
            yield return UI.Letterbox(false, 0.01f);
        }
    }
}
