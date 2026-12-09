using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Phenomenon
{
    /// <summary>Финал. 1955: цвет возвращается, старая карта становится современной.</summary>
    public class Finale : Episode
    {
        static readonly Vector3 Hall = new Vector3(600, 0, 0);
        readonly List<Npc> corridorPeople = new List<Npc>();
        readonly List<Npc> audience = new List<Npc>();
        Npc chairman;
        Transform oldMap, newMap;
        const float MapW = 5.2f;

        public override IEnumerator Run()
        {
            G.EpisodeLabel = "1955 · Возвращение";
            NewRoot("Finale");
            BuildCorridor();
            BuildHall();

            A.Indoor(Pal.Hex("15161A"), Pal.Hex("6A6C72"), 0.6f, Pal.LightWarm, new Vector3(40, 70, 0), 60f);
            A.Grade(-85, 14, Color.white, 0.4f);
            Sfx.Loop(Sfx.Room, 0.25f);
            Steps.Surface = "wood";

            SpawnPlayer(Look.SatpayevSuit(true), new Vector3(0, 0, 2.2f), 0);
            Control(false);
            yield return UI.TitleCard("Финал", "1955", "Возвращение", "Алма-Ата. Академия наук");
            yield return Cam.Return(0.1f);
            Control(true);
            G.StartCoroutine(UI.Say("", "Прошло четыре года. Тот же коридор. Но теперь люди не отводят глаза.", false, 4.5f));

            // ===== Коридор: с каждым шагом возвращается цвет =====
            var door = Spot(new Vector3(0, 0, 35.5f), "Войти в зал заседаний", 2.4f, 2.6f);
            UI.Objective("Пройдите по коридору в зал заседаний");
            door.Ready = true;
            door.Mark(true);
            var clap = Sfx.Loop(Sfx.Applause, 0f);
            var greetings = Greetings();
            var greeted = new HashSet<Npc>();
            int gi = 0;
            float nextLine = 1.5f;
            while (!door.Used)
            {
                float z = P.transform.position.z;
                float k = Mathf.Clamp01(z / 30f);
                A.Saturation = Mathf.Lerp(-85f, 8f, k);
                nextLine -= Time.deltaTime;
                int applauding = 0;
                foreach (var n in corridorPeople)
                {
                    if (!greeted.Contains(n) && n.transform.position.z < z + 3f)
                    {
                        greeted.Add(n);
                        n.Body.Pose = Pose.Applaud;
                        if (nextLine <= 0 && gi < greetings.Count)
                        {
                            G.StartCoroutine(UI.Say(n.name, greetings[gi++], false, 3.4f));
                            nextLine = 3.6f;
                        }
                    }
                    if (n.Body.Pose == Pose.Applaud) applauding++;
                }
                if (clap) clap.volume = Mathf.Lerp(clap.volume, 0.45f * applauding / Mathf.Max(1, corridorPeople.Count), 2f * Time.deltaTime);
                yield return null;
            }
            door.Mark(false);
            UI.Objective(null);
            A.Saturation = 8f;

            // ===== Зал общего собрания =====
            yield return UI.Fade(1, 0.6f);
            if (clap) clap.volume = 0f;
            P.Teleport(Hall + new Vector3(0, 0, -6.6f), 0);
            Cam.Follow(P.transform);
            Sfx.Play("door_open", 0.6f);
            var murmur = Sfx.Loop("crowd", 0.35f);
            var coughs = SfxScatter.Add(Root, 6f, 14f, 9f, 0.25f, "cough", "chair");
            A.Indoor(Pal.Hex("D8D0C0"), Pal.Hex("A89E8C"), 0f, Color.white, new Vector3(38, -35, 0), 80f);
            A.Grade(8, 10, new Color(1f, 0.97f, 0.92f), 0.28f);
            yield return UI.Fade(0, 0.8f);
            G.StartCoroutine(UI.Say("", "Общее собрание Академии наук Казахской ССР. Зал полон.", false, 4f));
            var podium = Spot(Hall + new Vector3(2.4f, 0, 3.3f), "Подойти к трибуне", 1.8f, 2.4f);
            yield return Reach(podium, "Пройдите к трибуне");

            Control(false);
            if (murmur) murmur.volume *= 0.2f;
            if (coughs) coughs.enabled = false;
            Music.Play("finale", 2f, 0.5f);
            P.Teleport(Hall + new Vector3(2.4f, 0, 4.25f), 180);
            yield return UI.Letterbox(true, 0.5f);
            Cam.Shot(Hall + new Vector3(-3.5f, 2.4f, -5f), Hall + new Vector3(0, 1.2f, 4f));
            var drift = G.StartCoroutine(Cam.Drift(Hall + new Vector3(-3.5f, 2.4f, -5f), Hall + new Vector3(-1.5f, 2.1f, -2.5f), Hall + new Vector3(1f, 1.3f, 4f), 9f));
            yield return Lines(
                "Председатель собрания|Товарищи! Объявляю результаты голосования.",
                "Председатель собрания|Президентом Академии наук Казахской ССР избран… Каныш Имантаевич Сатпаев!");

            // Зал встаёт волной
            Music.Play("triumph", 0.6f);
            var ovation = Sfx.Loop(Sfx.Applause, 0f);
            G.StartCoroutine(Ovation(ovation));
            yield return Wait(1.2f);
            if (drift != null) G.StopCoroutine(drift);
            yield return Cam.TwoShot(P.transform, chairman.transform);
            yield return Lines(TeamLines());
            yield return Lines(
                "Айгуль|Каныш-ага, я теперь тоже геолог. Отец вернулся с фронта и первым делом спросил: «Где Каныш?»",
                "Сатпаев|Передай Ермеку: степь заговорила. И теперь её слушают.");
            yield return Lines(
                "Сатпаев|Спасибо, товарищи. Четыре года — большой срок для науки. Значит, работать будем вдвое быстрее.",
                "Сатпаев|Земля Казахстана ещё не рассказала и половины того, что знает. Нам её слушать.");
            if (ovation) ovation.volume = 0.2f;

            // ===== Камера поднимается над картой =====
            Vector3 mapC = oldMap.position;
            yield return Cam.Move(mapC + new Vector3(0, -0.4f, -6.5f), mapC, 2.6f);
            var r1 = Sets.Route(oldMap, MapW, Pal.Red, new Vector2(75.7f, 50.8f), new Vector2(73.1f, 49.8f), new Vector2(67.7f, 47.8f));
            var r2 = Sets.Route(oldMap, MapW, Pal.Red, new Vector2(67.7f, 47.8f), new Vector2(67.05f, 48.07f));
            var r3 = Sets.Route(oldMap, MapW, Pal.Red, new Vector2(67.05f, 48.07f), new Vector2(76.9f, 43.25f));
            G.StartCoroutine(UI.Say("", "Баянаул — Джезказган — Жезды — Алма-Ата. Путь длиной в целую жизнь.", false, 5f));
            yield return Sets.Draw(r1, 1.4f);
            yield return Sets.Draw(r2, 0.6f);
            yield return Sets.Draw(r3, 1.4f);
            yield return Cam.Move(mapC + new Vector3(0, 0.3f, -2.3f), mapC + Vector3.up * 0.1f, 3f);
            if (ovation) ovation.volume = 0f;
            yield return UI.Fade(1, 0.9f, new Color(1f, 0.95f, 0.85f));
            oldMap.gameObject.SetActive(false);
            newMap.gameObject.SetActive(true);
            foreach (var n in audience) n.Body.Pose = Pose.Stand;
            A.Grade(12, 10, Color.white, 0.22f);
            Cam.Shot(mapC + new Vector3(0, 0.3f, -2.3f), mapC + Vector3.up * 0.1f);
            yield return UI.Fade(0, 1.2f);
            drift = G.StartCoroutine(Cam.Drift(mapC + new Vector3(0, 0.3f, -2.3f), mapC + new Vector3(0, 0.1f, -4.2f), mapC, 14f));
            yield return UI.Caption("Сегодня", 1.6f, 64);
            yield return Lines(
                "На этой карте есть город Сәтбаев, названный его именем.",
                "Медь Жезказгана, в которую он поверил в 1920-х, добывают до сих пор.",
                "В Алматы работает Satbayev University, где учатся геологи и инженеры.",
                "А Академия наук, которую он строил, стала Национальной академией наук Казахстана.");
            yield return UI.Letterbox(false, 0.5f);
            yield return G.ShowFact(Facts.Final);
            if (drift != null) G.StopCoroutine(drift);

            // ===== Итог пути и последний вопрос =====
            Music.Play("menu", 4f, 0.75f);
            yield return Summary();
            string answer = null;
            yield return UI.AskText("Какое препятствие преодолеешь ты?", "Напиши своё…", s => answer = s);
            if (string.IsNullOrEmpty(answer)) answer = "…";
            G.FinalAnswer = answer;
            G.Diary.Add(new DiaryEntry
            {
                Date = System.DateTime.Now.Year.ToString(),
                Title = "Моё препятствие",
                Body = "«" + answer + "»\n\n" + Loc.T("Сатпаеву восемь лет отказывали, его снимали с должности, но он возвращался к делу. Теперь твоя очередь."),
                DocLabel = "Запись",
                Doc = "Сделана игроком в конце игры.",
                Source = "—",
                Caption = ""
            });
            yield return UI.Fade(1, 1.2f);
            yield return UI.Caption("«" + answer + "»", 2.6f, 50);
            yield return UI.Caption("Феномен Сатпаева не в том, что ему было легко.\nА в том, что он не сворачивал с пути.", 4.2f, 46);
            yield return UI.Caption("Спасибо за игру", 2.4f, 60);
        }

        List<string> Greetings()
        {
            var l = new List<string>
            {
                "С возвращением, Каныш Имантаевич!",
                "Мы сохранили все ваши карты. Ни одной не отдали.",
                "Институт языка работает — эпос готовим к изданию."
            };
            if (M.TeamStrong) l.Add("Никто из тех, кого вы отстояли, не ушёл из науки.");
            else if (M.TeamWeak) l.Add("Не все дождались этого дня… Но мы начнём заново.");
            else l.Add("Мы ждали. Многие ждали.");
            if (M.DeloStrong) l.Add("Джезказган растёт. Нужна новая разведка — без вас никак.");
            else l.Add("Работы накопилось на годы вперёд.");
            return l;
        }

        string[] TeamLines()
        {
            if (M.TeamStrong)
                return new[] { "Коллега-геолог|Мы все здесь, Каныш Имантаевич. Все, кого вы когда-то позвали." };
            if (M.TeamWeak)
                return new[] { "Коллега-геолог|Зал полон, но многих не хватает. Вы сами знаете, кого." };
            return new[] { "Коллега-геолог|Мы верили, что вы вернётесь." };
        }

        IEnumerator Ovation(AudioSource src)
        {
            var order = new List<Npc>(audience);
            order.Sort((a, b) => b.transform.position.z.CompareTo(a.transform.position.z));
            for (int i = 0; i < order.Count; i++)
            {
                if (order[i]) order[i].Body.Pose = Pose.Applaud;
                if (src) src.volume = 0.6f * (i + 1) / order.Count;
                yield return new WaitForSeconds(0.06f);
            }
        }

        IEnumerator Summary()
        {
            var panel = UI.Panel("Твой путь", new Vector2(0.18f, 0.1f), new Vector2(0.82f, 0.9f), true);
            UIManager.CursorFree(true);
            var m = M;
            string[] names = { "Дело", "Команда", "Опасность" };
            float[] vals = { m.Delo, m.Team, m.Danger };
            Color[] cols = { Pal.Ochre, Pal.Hex("6FA06A"), Pal.Red };
            for (int i = 0; i < 3; i++)
            {
                float y0 = 0.80f - i * 0.075f;
                UIKit.Txt(panel, names[i], 28, Pal.Cream, TextAnchor.MiddleLeft, UIKit.Head, new Vector2(0.05f, y0), new Vector2(0.3f, y0 + 0.06f));
                var bg = UIKit.Img(panel, new Color(1, 1, 1, 0.1f), new Vector2(0.3f, y0 + 0.015f), new Vector2(0.85f, y0 + 0.045f));
                UIKit.Img(bg.transform, cols[i], Vector2.zero, new Vector2(Mathf.Clamp01(vals[i] / 100f), 1));
                UIKit.Txt(panel, Mathf.RoundToInt(vals[i]).ToString(), 26, Pal.Cream, TextAnchor.MiddleRight, UIKit.Head, new Vector2(0.85f, y0), new Vector2(0.95f, y0 + 0.06f));
            }
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Твои решения:");
            foreach (var d in G.Decisions) sb.AppendLine("•  " + d);
            if (G.Decisions.Count == 0) sb.AppendLine("•  " + Loc.T("(эпизоды проходились по отдельности)"));
            sb.AppendLine();
            sb.Append(Loc.F("Страниц в полевом дневнике: {0}.  Открыть дневник — клавиша Tab.", G.Diary.Count));
            var t = UIKit.Txt(panel, sb.ToString(), 24, Pal.Cream, TextAnchor.UpperLeft, UIKit.Body, new Vector2(0.05f, 0.14f), new Vector2(0.95f, 0.56f));
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = 24;
            UIKit.Txt(panel, "Каждое решение Сатпаева имело цену. Ты прошёл его путь — и видел, чего стоил каждый шаг.", 22, Pal.Ochre, TextAnchor.MiddleCenter, UIKit.Body,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.13f));
            UIKit.Txt(panel, "▶  пробел", 18, new Color(1, 1, 1, 0.5f), TextAnchor.LowerRight, UIKit.Head, new Vector2(0, 0), new Vector2(0.98f, 0.04f));
            yield return UI.WaitAdvance();
            UIManager.Kill(panel);
        }

        // ================= КОРИДОР =================
        void BuildCorridor()
        {
            Props.Corridor(Root, Vector3.zero, 36, Pal.Hex("5A6A6E"), Pal.Hex("C8C2B4"), Pal.Hex("4A3A2E"), true, 6,
                new[] { "ИНСТИТУТ ГЕОЛОГИИ", "ИНСТИТУТ ХИМИИ", "ИНСТИТУТ ИСТОРИИ", "ИНСТИТУТ ЯЗЫКА", "УЧЁНЫЙ СОВЕТ", "ЗАЛ ЗАСЕДАНИЙ" }, 1.2f);
            LP.Solid(LP.Box(Root, Pal.Hex("C8C2B4"), new Vector3(0, 1.9f, 37.1f), new Vector3(4.2f, 3.8f, 0.2f)));
            Props.Door(Root, new Vector3(0, 0, 36.98f), 180, Pal.Hex("3A3430"), Pal.WoodDark, "ЗАЛ ЗАСЕДАНИЙ");
            for (int i = 0; i < 4; i++)
                Props.Poster(Root, new Vector3(i % 2 == 0 ? -2.08f : 2.08f, 2.1f, 8 + i * 7.5f), i % 2 == 0 ? 90 : -90, Pal.Cream, Pal.Red, 30 + i,
                    i % 2 == 0 ? "НАУКА — НАРОДУ" : "БОГАТСТВА НЕДР — НА СЛУЖБУ РОДИНЕ");
            Look[] looks =
            {
                new Look { Top = Pal.Hex("4A4A50"), Pants = Pal.Hex("2E2E34"), Tie = true, Glasses = true },
                new Look { Top = Pal.Hex("8A4A3A"), Skirt = true, Pants = Pal.Hex("3A3430"), LongHair = true, Hair = Pal.Hex("3A2618") },
                new Look { Top = Pal.Cream, Pants = Pal.Hex("3A3A3A"), Bald = true, Mustache = true },
                new Look { Top = Pal.Hex("3A4048"), Pants = Pal.Hex("262A30"), Tie = true, Accent = Pal.Red, Beard = true, Hair = Pal.GreyHair },
                new Look { Top = Pal.Hex("4A6A5A"), Skirt = true, Pants = Pal.Hex("3A3A3A"), Glasses = true, LongHair = true },
            };
            for (int i = 0; i < 10; i++)
            {
                float sx = i % 2 == 0 ? -1.4f : 1.4f;
                var n = NPC("Коллега", looks[i % looks.Length], new Vector3(sx, 0, 5 + i * 3f), sx < 0 ? 90 : -90);
                n.FaceRange = 6f;
                corridorPeople.Add(n);
            }
        }

        // ================= ЗАЛ =================
        void BuildHall()
        {
            var t = LP.Group("Hall", Root, Hall);
            float W = 18f, D = 16f, H = 5.6f;
            Color wall = Pal.Hex("E6DCC6"), low = Pal.Hex("6A4A36");
            Props.Floor(t, Vector3.zero, new Vector2(W, D), Pal.Hex("6A4630"));
            LP.Box(t, Pal.Hex("F0E8D8"), new Vector3(0, H + 0.1f, 0), new Vector3(W, 0.2f, D));
            foreach (var sx in new[] { -1f, 1f })
            {
                LP.Solid(LP.Box(t, low, new Vector3(sx * (W / 2f + 0.1f), 0.6f, 0), new Vector3(0.2f, 1.2f, D)));
                LP.Solid(LP.Box(t, wall, new Vector3(sx * (W / 2f + 0.1f), 1.2f + (H - 1.2f) / 2f, 0), new Vector3(0.2f, H - 1.2f, D)));
                // высокие окна
                var winMat = LP.Tex(Tex.Window(wall, Pal.Hex("BFD8E8"), Pal.Hex("F4F0E6"), true), Color.white, Vector2.one, true);
                for (float z = -5f; z <= 5.1f; z += 3.4f)
                {
                    LP.Part(t, LP.QuadMesh, winMat, new Vector3(sx * (W / 2f - 0.01f), 3.1f, z), new Vector3(1.6f, 3f, 1), new Vector3(0, sx * 90f, 0));
                    LP.Box(t, Pal.Hex("F4F0E6"), new Vector3(sx * (W / 2f - 0.15f), 1.5f, z), new Vector3(0.3f, 0.08f, 1.9f));
                }
                // солнечные лучи из окон
                if (sx > 0)
                    for (float z = -5f; z <= 5.1f; z += 3.4f)
                        Fx.LightShaft(t, new Vector3(W / 2f - 0.2f, 3.6f, z), new Vector3(-0.62f, -0.62f, 0.35f), 6.5f, 1.5f, new Color(1f, 0.93f, 0.78f, 0.07f));
                // колонны
                for (float z = -6.7f; z <= 6.8f; z += 3.4f)
                    LP.Solid(LP.Cyl(t, Pal.Hex("F2ECE0"), new Vector3(sx * (W / 2f - 0.5f), H / 2f, z), new Vector3(0.6f, H, 0.6f), 10));
            }
            LP.Solid(LP.Box(t, wall, new Vector3(0, H / 2f, D / 2f + 0.1f), new Vector3(W, H, 0.2f)));
            LP.Solid(LP.Box(t, wall, new Vector3(0, H / 2f, -D / 2f - 0.1f), new Vector3(W, H, 0.2f)));
            for (float x = -5f; x <= 5.1f; x += 5f)
            for (float z = -4f; z <= 4.1f; z += 4f)
                Props.GlobeLamp(t, new Vector3(x, H - 0.7f, z), z == 0 || (x == 0 && z > 0) ? 1.5f : 0f, 11f);

            // Сцена и президиум
            LP.Solid(LP.Box(t, Pal.Hex("5A3A26"), new Vector3(0, 0.15f, 6.4f), new Vector3(12f, 0.3f, 3.2f)));
            LP.Box(t, Pal.Red, new Vector3(0, 0.75f, 5.9f), new Vector3(6.4f, 0.9f, 0.9f));
            LP.Box(t, Pal.DarkRed, new Vector3(0, 1.21f, 5.9f), new Vector3(6.5f, 0.04f, 0.95f));
            for (int i = 0; i < 5; i++)
                Props.Chair(t, new Vector3(-2.4f + i * 1.2f, 0.3f, 6.7f), 180, Pal.WoodDark);
            for (int i = 0; i < 6; i++)
                LP.Cyl(t, Pal.Water, new Vector3(-2.6f + i * 1.05f, 1.32f, 5.7f), new Vector3(0.07f, 0.18f, 0.07f), 6);
            // Трибуна
            var tri = LP.Group("Tribune", t, new Vector3(2.4f, 0, 3.6f), 180);
            LP.Solid(LP.Box(tri, Pal.Hex("6A4630"), new Vector3(0, 0.55f, 0), new Vector3(0.9f, 1.1f, 0.6f)));
            LP.Wedge(tri, Pal.Hex("5A3A26"), new Vector3(0, 1.17f, 0.05f), new Vector3(0.95f, 0.14f, 0.6f));
            LP.Part(tri, LP.StarMesh, LP.Glow(Pal.Gold, 1.2f), new Vector3(0, 0.6f, 0.31f), Vector3.one * 0.32f, new Vector3(0, 180, 0));
            // Флаги и транспарант
            Props.Flag(t, new Vector3(-5.4f, 0.3f, 7.4f), Pal.Red, 3.2f, true);
            Props.Flag(t, new Vector3(5.4f, 0.3f, 7.4f), Pal.Red, 3.2f, true);
            LP.Box(t, Pal.Red, new Vector3(0, H - 0.45f, D / 2f - 0.02f), new Vector3(11f, 0.6f, 0.04f));
            WorldText.Make(t, "ОБЩЕЕ СОБРАНИЕ АКАДЕМИИ НАУК КАЗАХСКОЙ ССР", new Vector3(0, H - 0.45f, D / 2f - 0.06f), Vector3.zero, 0.3f, Pal.Cream, 10.5f, true);

            // Карта: старая и (скрытая) современная
            Renderer r;
            var mapPos = new Vector3(0, 3.25f, D / 2f - 0.05f);
            oldMap = Props.WallMap(t, mapPos, 0, MapW, false, out r);
            Sets.LabelOldMap(oldMap, MapW);
            newMap = Props.WallMap(t, mapPos, 0, MapW, true, out r);
            Sets.LabelModernMap(newMap, MapW);
            newMap.gameObject.SetActive(false);

            // Председатель
            chairman = NPC("Председатель собрания", new Look { Top = Pal.Hex("3A3A40"), Pants = Pal.Hex("2A2A30"), Tie = true, Accent = Pal.DarkRed, Glasses = true, Hair = Pal.GreyHair },
                Hall + new Vector3(-1.2f, 0.3f, 6.3f), 180);
            chairman.HeadOnly = true;

            // Ряды кресел: заполненность зала зависит от шкалы «Команда»
            float fill = Mathf.Lerp(0.45f, 0.95f, Mathf.Clamp01(M.Team / 100f));
            var rnd = new System.Random(1955);
            Color[] tops = { Pal.Hex("3A3A40"), Pal.Hex("4A4A50"), Pal.Hex("5A5048"), Pal.Cream, Pal.Hex("3A4048"), Pal.Hex("6A3A34"), Pal.Hex("4A5A4A"), Pal.Hex("7A6A5A") };
            for (float z = -4.6f; z <= 1.9f; z += 1.3f)
            {
                for (float x = -6.6f; x <= 6.61f; x += 0.95f)
                {
                    if (Mathf.Abs(x) < 0.9f) continue;
                    Props.Chair(t, new Vector3(x, 0, z), 0, Pal.Hex("6A2A24"));
                    if (rnd.NextDouble() > fill) continue;
                    bool woman = rnd.NextDouble() < 0.35;
                    var look = new Look
                    {
                        Top = tops[rnd.Next(tops.Length)],
                        Pants = Pal.Hex("2E2E34"),
                        Skirt = woman,
                        LongHair = woman,
                        Tie = !woman && rnd.NextDouble() < 0.6,
                        Glasses = rnd.NextDouble() < 0.3,
                        Bald = !woman && rnd.NextDouble() < 0.15,
                        Mustache = !woman && rnd.NextDouble() < 0.3,
                        Hair = rnd.NextDouble() < 0.3 ? Pal.GreyHair : Pal.Hair,
                        Skin = rnd.NextDouble() < 0.5 ? Pal.Skin : Pal.SkinDark,
                        Accent = Pal.DarkRed,
                        Height = 0.95f + (float)rnd.NextDouble() * 0.1f
                    };
                    var n = NPC("Участник собрания", look, Hall + new Vector3(x, 0, z + 0.2f), 0, Pose.Sit);
                    n.HeadOnly = true;
                    n.FaceRange = 3f;
                    audience.Add(n);
                }
            }
        }
    }
}
