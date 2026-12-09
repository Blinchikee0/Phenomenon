using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Phenomenon
{
    /// <summary>Эпизод 5. 1951: «Удар». Цвет уходит из мира.</summary>
    public class Ep5Blow : Episode
    {
        static readonly Vector3 Arch = new Vector3(200, 0, 0);
        static readonly Vector3 Off = new Vector3(400, 0, 0);
        readonly List<Npc> colleagues = new List<Npc>();
        Npc official;
        OfficeSet office;
        Light lamp;

        static readonly string[] Whispers =
        {
            "…говорят, «национализм»… в газете уже было…",
            "…лучше с ним сейчас не здороваться…",
            "…а ведь это он позвал нас всех в Академию…",
            "…комиссия из центра сидит третий день…",
            "…у меня семья, понимаешь… я не могу…"
        };

        static readonly string[] Pages =
        {
            "«…Джезказганское месторождение меди: подсчёт запасов…»",
            "«…марганцевые руды Джезды — для металлургии…»",
            "«…прогнозные металлогенические карты Центрального Казахстана…»",
            "«…проект структуры институтов Академии наук…»",
            "«…записи эпоса, собранные экспедицией института языка…»",
            "«…список сотрудников, приглашённых в 1946 году…»"
        };

        public override IEnumerator Run()
        {
            G.EpisodeLabel = "1951 · Удар";
            NewRoot("Ep5_Blow");
            BuildCorridor();
            BuildArchive();
            office = Sets.Office(Root, Off, true);
            official = NPC("Представитель комиссии", new Look { Top = Pal.Hex("2E2E32"), Pants = Pal.Hex("222226"), Tie = true, Accent = Pal.Ink, Glasses = true, Skin = Pal.Hex("D8A888"), Hair = Pal.Hex("3A3A3A") },
                Off + new Vector3(-0.8f, 0, 0.1f), 160, Pose.HandsBack);
            official.FacePlayer = false;

            A.Indoor(Pal.Hex("15161A"), Pal.Hex("5A5C62"), 0.5f, Pal.Hex("D0D4DA"), new Vector3(40, 70, 0), 60f);
            A.Grade(-10, 14, Color.white, 0.4f);
            Sfx.Loop(Sfx.Room, 0.25f);
            Sfx.Loop("clock", 0.16f);
            Steps.Surface = "wood";

            SpawnPlayer(Look.SatpayevSuit(true), new Vector3(0, 0, 2.2f), 0);
            Control(false);
            yield return UI.TitleCard("Эпизод 5", "1951", "Удар", "Алма-Ата. Академия наук");
            yield return Cam.Return(0.1f);
            Control(true);
            G.StartCoroutine(UI.Say("", "Те же коридоры, что строились с такой надеждой. Но люди теперь отводят глаза.", false, 4.5f));

            // Коридор: цвет уходит, люди отворачиваются
            var door = Spot(new Vector3(0, 0, 35.5f), "Спуститься в архив", 2.4f, 2.6f);
            UI.Objective("Пройдите по коридору в архив");
            door.Used = false; door.Ready = true; door.Mark(true);
            int wi = 0;
            float nextWhisper = 2f;
            while (!door.Used)
            {
                float z = P.transform.position.z;
                A.Saturation = Mathf.Lerp(-10f, -85f, Mathf.Clamp01(z / 30f));
                nextWhisper -= Time.deltaTime;
                foreach (var c in colleagues)
                {
                    if (nextWhisper <= 0 && Vector3.Distance(c.transform.position, P.transform.position) < 4.5f)
                    {
                        G.StartCoroutine(UI.Say("Шёпот", Whispers[wi % Whispers.Length], false, 3f));
                        Sfx.Play(Sfx.Whisper, 0.5f);
                        wi++;
                        nextWhisper = 4.5f;
                        break;
                    }
                }
                yield return null;
            }
            door.Mark(false);

            // Архив
            yield return UI.Fade(1, 0.6f);
            P.Teleport(Arch + new Vector3(0, 0, -6.5f), 0);
            Sfx.Play("door_open", 0.6f);
            Steps.Surface = "stone";
            Cam.Follow(P.transform);
            A.Indoor(Pal.Hex("050506"), Pal.Hex("0C0C0E"), 0f, Color.white, new Vector3(40, 70, 0), 25f);
            A.Saturation = -85f;
            AttachLamp();
            yield return UI.Fade(0, 0.8f);
            yield return Archive();
            DetachLamp();

            // Кабинет: требование комиссии
            yield return UI.Fade(1, 0.6f);
            Sets.OfficeLight(A);
            A.Saturation = -85f;
            P.Teleport(Off + new Vector3(0.4f, 0, -1.4f), 0);
            Steps.Surface = "wood";
            Cam.Follow(P.transform);
            var lightning = office.Lightning ? G.StartCoroutine(Sets.LightningLoop(office.Lightning)) : null;
            Sfx.Loop(Sfx.Rain, 0.35f);
            yield return UI.Fade(0, 0.8f);
            Control(false);
            yield return Cam.TwoShot(P.transform, official.transform);
            yield return Lines(
                "Представитель комиссии|Каныш Имантаевич, вопрос о вас решается. Но его можно закрыть.",
                "Представитель комиссии|Вот список. Пять сотрудников — «чуждые элементы». Подпишите приказ об увольнении, и к вам вопросов не будет.",
                "Это те, кого ты сам приглашал в Академию в сорок шестом.");
            yield return G.Decide("Подписать приказ об увольнении коллег?",
                new Option
                {
                    Title = "Уволить коллег и сохранить пост",
                    Cost = "Ты останешься президентом и, может быть, сумеешь защитить Академию. Но люди, которые тебе поверили, потеряют работу.",
                    AltTitle = "Пост сохранён",
                    AltText = "Приказ подписан. Пятеро сотрудников собирают вещи. Пост сохранён — но в коридорах Академии теперь тихо: " +
                              "никто больше не спорит и не предлагает. Люди перестают доверять друг другу. Академия всё ещё стоит, но это уже другая Академия.",
                    AltScene = EmptyCorridor
                },
                new Option
                {
                    Title = "Отказаться",
                    Cost = "Тебя могут снять с поста. Но ты не предашь людей, которых сам позвал в науку.",
                    Historical = true, Delo = -6, Team = 15, Danger = 20
                });
            yield return Lines(
                "Сатпаев|Я этих людей звал не для того, чтобы выгонять. Подписывать не буду.",
                "Представитель комиссии|Как знаете. Решение примут без вас.");
            official.gameObject.SetActive(false);

            // Поворот: штамп из пролога
            yield return UI.Letterbox(true, 0.5f);
            yield return Cam.Move(office.DeskTop + new Vector3(-0.9f, 0.9f, -1.1f), office.DeskTop, 1.2f);
            var folder = Props.Folder(Root, office.DeskTop + Vector3.up * 1.4f, 8, Pal.PaperDark);
            for (float t = 0; t < 0.4f; t += Time.deltaTime)
            {
                folder.transform.position = office.DeskTop + Vector3.up * (0.03f + 1.4f * (1 - (t / 0.4f) * (t / 0.4f)));
                yield return null;
            }
            folder.transform.position = office.DeskTop + Vector3.up * 0.03f;
            Sfx.Play(Sfx.Paper, 1f);
            yield return Wait(0.6f);
            yield return UI.Stamp("ОСВОБОДИТЬ ОТ ДОЛЖНОСТИ", Pal.Red, 2.2f, true, 0.95f);
            yield return UI.Say("", "Даже верный выбор не спасает от удара. Теперь понятно, что за папка лежала на столе в начале.", true);
            yield return UI.Say("", "Но выбор сохранил главное — людей и самого себя.", true);
            UI.ClearStamps();
            yield return UI.Letterbox(false, 0.5f);
            if (lightning != null) G.StopCoroutine(lightning);
            M.Add(-10, 0, 0);
            yield return G.ShowFact(Facts.Ep5);
            yield return UI.Fade(1, 1.5f);
        }

        IEnumerator EmptyCorridor()
        {
            var keep = P.transform.position;
            foreach (var c in colleagues) c.gameObject.SetActive(false);
            yield return UI.Fade(1, 0.4f);
            Cam.Shot(new Vector3(0, 1.7f, 1f), new Vector3(0, 1.4f, 30f));
            yield return UI.Fade(0, 0.4f);
            yield return Cam.Drift(new Vector3(0, 1.7f, 1f), new Vector3(0, 1.7f, 9f), new Vector3(0, 1.4f, 30f), 3.5f);
            yield return UI.Fade(1, 0.4f);
            foreach (var c in colleagues) c.gameObject.SetActive(true);
            yield return Cam.TwoShot(P.transform, official.transform, 0.01f);
            yield return UI.Fade(0, 0.4f);
        }

        // ================= КОРИДОР =================
        void BuildCorridor()
        {
            Props.Corridor(Root, Vector3.zero, 36, Pal.Hex("5A6A6E"), Pal.Hex("C8C2B4"), Pal.Hex("4A3A2E"), true, 6,
                new[] { "ИНСТИТУТ ГЕОЛОГИИ", "ИНСТИТУТ ХИМИИ", "ИНСТИТУТ ИСТОРИИ", "ИНСТИТУТ ЯЗЫКА", "УЧЁНЫЙ СОВЕТ", "ПРЕЗИДИУМ" }, 0.9f);
            LP.Solid(LP.Box(Root, Pal.Hex("C8C2B4"), new Vector3(0, 1.9f, 37.1f), new Vector3(4.2f, 3.8f, 0.2f)));
            Props.Door(Root, new Vector3(0, 0, 36.98f), 180, Pal.Hex("3A3430"), Pal.WoodDark, "АРХИВ");
            Look[] looks =
            {
                new Look { Top = Pal.Hex("4A4A50"), Pants = Pal.Hex("2E2E34"), Tie = true, Glasses = true },
                new Look { Top = Pal.Hex("5A5048"), Skirt = true, Pants = Pal.Hex("3A3430"), LongHair = true, Hair = Pal.Hex("3A2618") },
                new Look { Top = Pal.Cream, Pants = Pal.Hex("3A3A3A"), Bald = true, Mustache = true },
                new Look { Top = Pal.Hex("3A4048"), Pants = Pal.Hex("262A30"), Tie = true, Accent = Pal.Hex("4A2A2A"), Beard = true, Hair = Pal.GreyHair },
                new Look { Top = Pal.Hex("6A6A6A"), Skirt = true, Pants = Pal.Hex("3A3A3A"), Glasses = true, LongHair = true },
            };
            for (int i = 0; i < 9; i++)
            {
                float sx = i % 2 == 0 ? -1.4f : 1.4f;
                var n = NPC("Коллега", looks[i % looks.Length], new Vector3(sx, 0, 5 + i * 3.4f), sx < 0 ? 90 : -90);
                n.FacePlayer = false;
                n.TurnAway = true;
                n.FaceRange = 4.2f;
                colleagues.Add(n);
            }
        }

        // ================= АРХИВ =================
        void BuildArchive()
        {
            var t = LP.Group("Archive", Root, Arch);
            Props.Floor(t, new Vector3(0, 0, 0), new Vector2(18, 16), Pal.Hex("3A3632"));
            LP.Box(t, Pal.Hex("2A2826"), new Vector3(0, 3.6f, 0), new Vector3(18, 0.2f, 16));
            LP.Solid(LP.Box(t, Pal.Hex("4A4640"), new Vector3(-9.1f, 1.8f, 0), new Vector3(0.2f, 3.6f, 16)));
            LP.Solid(LP.Box(t, Pal.Hex("4A4640"), new Vector3(9.1f, 1.8f, 0), new Vector3(0.2f, 3.6f, 16)));
            LP.Solid(LP.Box(t, Pal.Hex("4A4640"), new Vector3(0, 1.8f, 8.1f), new Vector3(18, 3.6f, 0.2f)));
            LP.Solid(LP.Box(t, Pal.Hex("4A4640"), new Vector3(0, 1.8f, -8.1f), new Vector3(18, 3.6f, 0.2f)));
            int seed = 0;
            for (float x = -6f; x <= 6.1f; x += 3f)
                for (float z = -3f; z <= 5.1f; z += 4.5f)
                    Props.ArchiveRack(t, new Vector3(x, 0, z), 0, 3.2f, seed++);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 1.7f;
                LP.Box(t, Pal.Cream * 0.8f, new Vector3(Mathf.Sin(a) * 7f, 0.01f, Mathf.Cos(a * 1.3f) * 6f), new Vector3(0.25f, 0.01f, 0.32f), new Vector3(0, a * 40, 0));
            }
        }

        void AttachLamp()
        {
            var hand = P.Body.HandR;
            var g = LP.Group("Lamp", hand, new Vector3(0, -0.12f, 0.05f));
            LP.Cyl(g, Pal.Steel, new Vector3(0, -0.05f, 0), new Vector3(0.14f, 0.08f, 0.14f), 8);
            LP.Ball(g, Pal.LightWarm, new Vector3(0, -0.14f, 0), new Vector3(0.12f, 0.16f, 0.12f)).GetComponent<MeshRenderer>().sharedMaterial = LP.Glow(Pal.LightWarm, 3f);
            LP.Cyl(g, Pal.Steel, new Vector3(0, -0.24f, 0), new Vector3(0.16f, 0.06f, 0.16f), 8);
            var lg = new GameObject("LampLight");
            lg.transform.SetParent(P.transform, false);
            lg.transform.localPosition = new Vector3(0.3f, 1.3f, 0.3f);
            lamp = lg.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = Pal.LightWarm;
            lamp.range = 8f;
            lamp.intensity = 2.6f;
            lamp.shadows = LightShadows.Soft;
            var f = lg.AddComponent<Flicker>();
            f.L = lamp; f.Base = 2.6f; f.Amp = 0.25f; f.Speed = 5f;
            P.Body.Pose = Pose.Hold;
        }

        void DetachLamp()
        {
            if (lamp) Object.Destroy(lamp.gameObject);
            var l = P.Body.HandR.Find("Lamp");
            if (l) Object.Destroy(l.gameObject);
            P.Body.Pose = Pose.Stand;
        }

        IEnumerator Archive()
        {
            Vector3[] spots =
            {
                new Vector3(-7.5f, 0, -5f), new Vector3(-4.5f, 0, 4f), new Vector3(-1.5f, 0, 7f),
                new Vector3(1.5f, 0, -2f), new Vector3(4.5f, 0, 6.5f), new Vector3(7.5f, 0, -0.5f)
            };
            var items = new List<Interactable>();
            var pageTex = new Dictionary<Interactable, int>();
            for (int i = 0; i < spots.Length; i++)
            {
                var g = LP.Group("Page", Root, Arch + spots[i]);
                var pg = LP.Part(g, LP.BoxMesh, LP.Tex(Tex.Page(i + 3), Color.white, Vector2.one), new Vector3(0, 0.02f, 0), new Vector3(0.32f, 0.01f, 0.42f), new Vector3(0, i * 37, 0));
                LP.Part(g, LP.BoxMesh, LP.Glow(Pal.Cream, 0.5f), new Vector3(0, 0.012f, 0), new Vector3(0.36f, 0.005f, 0.46f), new Vector3(0, i * 37, 0));
                var it = Interactable.Add(g.gameObject, "Поднять страницу", 1.8f, 0.9f);
                it.Ready = false;
                items.Add(it);
                pageTex[it] = i;
            }
            UI.Objective("Соберите разорванные страницы своих трудов, пока горит лампа");
            float fuel = 1f;
            var panel = UI.Panel("Лампа", new Vector2(0.8f, 0.78f), new Vector2(0.97f, 0.88f));
            var bg = UIKit.Img(panel, new Color(1, 1, 1, 0.1f), new Vector2(0.08f, 0.2f), new Vector2(0.92f, 0.45f));
            var fill = UIKit.Img(bg.transform, Pal.Ochre, Vector2.zero, Vector2.one);
            var done = new HashSet<Interactable>();
            foreach (var it in items) { it.Used = false; it.Ready = true; }
            // с потолка подвала капает — дождь третий день
            var drips = SfxScatter.Add(Root, 1.2f, 3.5f, 7f, 0.35f, "drip");
            drips.Height = 2.4f;
            G.StartCoroutine(UI.Say("", "В архиве темно. Кто-то уже здесь побывал: страницы разорваны и разбросаны. Масла в лампе — ненадолго.", false, 5f));
            while (done.Count < items.Count)
            {
                fuel -= Time.deltaTime / 80f;
                fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fuel), 1);
                if (lamp) { lamp.range = Mathf.Lerp(3.2f, 8f, fuel); lamp.GetComponent<Flicker>().Base = Mathf.Lerp(1.2f, 2.6f, fuel); }
                UI.Objective(Loc.F("Соберите разорванные страницы своих трудов  ({0}/{1})", done.Count, items.Count));
                foreach (var it in items)
                {
                    if (it.Used && !done.Contains(it))
                    {
                        done.Add(it);
                        it.Ready = false;
                        it.gameObject.SetActive(false);
                        Sfx.Play(Sfx.Paper, 1f);
                        G.StartCoroutine(UI.Say("Страница", Pages[pageTex[it]], false, 3.2f));
                        M.Add(2, 0, 0);
                        break;
                    }
                }
                if (fuel <= 0f)
                {
                    Control(false);
                    if (lamp) lamp.intensity = 0.2f;
                    yield return UI.Stamp("АЛЬТЕРНАТИВНЫЙ ПУТЬ", Pal.Red, 0.8f);
                    yield return UI.AltCard("Лампа погасла",
                        "В темноте часть страниц так и осталась лежать на полу. Утром их унесут вместе с мусором — и годы работы пропадут.\n\n" +
                        "Сатпаев сохранил свои труды. Попробуйте ещё раз — новая лампа уже зажжена.");
                    fuel = 1f;
                    Control(true);
                }
                yield return null;
            }
            UIManager.Kill(panel);
            if (drips) Object.Destroy(drips.gameObject);
            UI.Objective(null);
            yield return UI.Say("Сатпаев", "Всё на месте. Можно отнять должность. Нельзя отнять то, что уже открыто и записано.");
        }
    }
}
