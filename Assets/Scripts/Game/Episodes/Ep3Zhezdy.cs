using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Phenomenon
{
    /// <summary>Эпизод 3. Жезды, 1942: «Сталь для фронта».</summary>
    public class Ep3Zhezdy : Episode
    {
        Npc aigul;
        Transform truck, truckLoad;
        Transform[] wheels;
        readonly List<Vector3> obstacles = new List<Vector3>();
        static readonly Vector3[] Route =
        {
            new Vector3(8, 0, -12), new Vector3(14, 0, -30), new Vector3(8, 0, -50), new Vector3(24, 0, -68), new Vector3(44, 0, -80), new Vector3(62, 0, -90)
        };
        float throughput = 0.5f;

        static float H(float x, float z) => (Mathf.PerlinNoise(x * 0.03f + 7, z * 0.03f) - 0.5f) * 0.5f
                                             + Mathf.SmoothStep(0, 1, (new Vector2(x - 30, z + 45).magnitude - 120f) / 60f) * Mathf.PerlinNoise(x * 0.01f, z * 0.01f) * 20f;

        Vector3 At(float x, float z) => new Vector3(x, H(x, z), z);

        public override IEnumerator Run()
        {
            G.EpisodeLabel = "1942 · Жезды";
            NewRoot("Ep3_Zhezdy");
            Build();
            A.Outdoor(Pal.Hex("FF9E70"), 1.15f, 10f, 70f, Pal.Hex("3E3C5A"), Pal.Hex("5A3A30"), 2.2f, 1.1f,
                Pal.Hex("8A8094"), Pal.Hex("94705E"), Pal.Hex("3A2C26"), Pal.Hex("B88A74"), 35f, 220f);
            A.Clouds(0.35f, Pal.Hex("FF9A70"), Pal.Hex("5A3A48"), 1.1f, 0.008f);
            A.Grade(-10, 14, new Color(1f, 0.95f, 0.9f), 0.34f, 0.22f);
            Sfx.Loop(Sfx.Wind, 0.3f);
            Steps.Surface = "dirt";
            SfxScatter.Add(Root, 2.5f, 6f, 30f, 0.3f, "pick");
            SfxScatter.Add(Root, 8f, 16f, 35f, 0.25f, "clank");
            SfxScatter.Add(Root, 25f, 50f, 50f, 0.2f, "hawk");

            SpawnPlayer(Look.SatpayevWar(), At(-6, 14), 160);
            Control(false);
            yield return UI.TitleCard("Эпизод 3", "1942", "Сталь для фронта", "Жезды. Марганцевый рудник");
            yield return Cam.Drift(new Vector3(-30, 16, 30), new Vector3(-14, 8, 22), new Vector3(0, 6, 0), 4.5f);
            yield return Cam.Return(1f);
            Control(true);
            var radio = G.StartCoroutine(RadioLoop());

            // 1. Бригадир
            var aSpot = SpotOn(aigul, "Поговорить с бригадиром", 2.6f, 2.5f);
            yield return Reach(aSpot, "Найдите бригадира Айгуль у копра");
            yield return Talk(aigul,
                "Айгуль|Вы меня не помните, Каныш Имантаевич? Я дочь Ермека, бурового мастера. Отец ушёл на фронт осенью.",
                "Сатпаев|Айгуль… Та девочка, что спрашивала, умеют ли камни говорить. Выросла.",
                "Айгуль|Каныш Имантаевич, людей — двенадцать бригад. Половина — женщины и подростки, мужчины на фронте.",
                "Айгуль|Все хотят помочь, но рвутся в забой. А руду ещё везти и грузить.",
                "Сатпаев|Значит, сначала — расчёт. Покажи мне всю цепочку: от забоя до вагона.");

            // 2. Распределение
            Control(false);
            yield return Cam.Move(new Vector3(30, 40, 10), new Vector3(32, 0, -48), 1.6f);
            yield return Allocate();
            yield return Cam.Return(0.8f);
            Control(true);

            // 3. Рейс на грузовике
            var tSpot = Spot(truck.position + truck.right * 1.6f, "Сесть за руль", 2.8f, 3f);
            yield return Reach(tSpot, "Сами отвезите первую руду к эшелону");
            yield return Drive();

            // 4. Решение
            Control(false);
            G.StopCoroutine(radio);
            yield return Cam.TwoShot(P.transform, aigul.transform);
            yield return Lines(
                "Айгуль|Эшелон уйдёт через двое суток. Если не догрузим — уйдёт полупустым.",
                M.TeamWeak ? "Айгуль|Люди валятся с ног. Вчера девчонка уснула прямо на погрузке." : "Айгуль|Люди держатся. Но силы не бесконечны.");
            yield return G.Decide("Эшелон уходит через двое суток. Как организовать работу?",
                new Option
                {
                    Title = "Гнать смены без отдыха",
                    Cost = "Руды будет больше прямо сейчас. Но уставшие люди ошибаются — в забое это опасно.",
                    AltTitle = "Обвал в забое",
                    AltText = "На третьи сутки без сна крепильщица не замечает трещину в кровле. Обвал. Двое ранены, забой закрыт на неделю. " +
                              "Эшелон уходит полупустым, а люди перестают верить начальству."
                },
                new Option
                {
                    Title = "Ждать техники из центра",
                    Cost = "Люди отдохнут, машины облегчат труд. Но техника может прийти через месяцы.",
                    AltTitle = "Эшелон ушёл пустым",
                    AltText = "Заявку отправили. Ответ пришёл через месяц: «техники нет — всё для фронта». " +
                              "Всё это время рудник стоял. Заводы Урала ждали марганец — и не дождались."
                },
                new Option
                {
                    Title = "Работать посменно, по графику",
                    Cost = "Сложнее управлять: нужен точный график и сменщики. Но и люди целы, и руда идёт без остановки.",
                    Historical = true, Delo = 8, Team = 10, Danger = -4
                });
            yield return Lines(
                "Сатпаев|Три смены по восемь часов. Каждая бригада знает своё время. Отдохнувший человек сделает больше уставшего.",
                "Айгуль|Сделаем, Каныш Имантаевич. Я сама составлю списки.");
            // Отправка эшелона
            yield return Cam.Move(new Vector3(52, 9, -80), new Vector3(80, 1, -104), 1.6f);
            Sfx.Play(Sfx.Whistle, 0.7f);
            var trainLoop = Sfx.Loop("train", 0.55f);
            var train = Root.Find("Train");
            if (train)
            {
                Vector3 p0 = train.position;
                G.StartCoroutine(UI.Say("", "Первый эшелон с марганцем уходит на Урал — в Магнитогорск.", false, 4f));
                for (float t = 0; t < 5f; t += Time.deltaTime)
                {
                    train.position = p0 + Vector3.right * (t * t * 1.6f);
                    yield return null;
                }
            }
            yield return G.ShowFact(Facts.Ep3);
            yield return UI.Fade(1, 1.2f);
        }

        IEnumerator RadioLoop()
        {
            string[] lines =
            {
                "Внимание, говорит радиоузел рудника. Заводам Урала нужен марганец: без него нет прочной броневой стали.",
                "Товарищи горняки! Каждая тонна руды — это броня для танка, который защитит чьего-то сына.",
                "Сменам, отработавшим норму, — горячий обед в столовой барака номер два."
            };
            int i = 0;
            yield return new WaitForSeconds(6f);
            while (true)
            {
                if (!UI.Blocking) yield return UI.Say("Репродуктор (художественный текст)", lines[i % lines.Length], false, 5f);
                i++;
                yield return new WaitForSeconds(22f);
            }
        }

        // ================= ОКРУЖЕНИЕ =================
        void Build()
        {
            var ground = Foliage.Ground(Root, 360f, 130, Pal.Hex("A4866A"), H, Flora.DrySteppe, 5);
            Props.Rocks(Root, new Vector3(30, 0, -45), 50, 130f, Pal.Hex("6A4A40"), 0.6f, 1.8f, 7, H);

            Props.Headframe(Root, At(0, 0), 0, out var hw);
            hw.gameObject.AddComponent<Spinner>().Axis = Vector3.right;
            Props.OrePile(Root, At(7, -3), 6f, Pal.Manganese, 3);
            Props.OrePile(Root, At(-6, -6), 4f, Pal.Manganese, 4);
            Props.Barracks(Root, At(-24, 8), 0, 24, Pal.Hex("8A7058"));
            Props.Barracks(Root, At(-34, 8), 0, 24, Pal.Hex("7A6450"));
            var speaker = Props.Loudspeaker(Root, At(-12, 2), 120);
            Curio(LP.Group("SpeakerSpot", Root, At(-11, 3)).gameObject, "Послушать репродуктор", "Сводки Совинформбюро",
                "Каждое утро рудник слушал сводки Совинформбюро. Люди знали: марганец из Жезды идёт на броню танков, которые сейчас под Сталинградом и на Дону.", 3f);
            Curio(LP.Group("OreSpot", Root, At(8.5f, -5.5f)).gameObject, "Осмотреть руду", "Марганец Жезды",
                "Когда Никополь оказался в оккупации, страна потеряла главный источник марганца. Сатпаев предложил Жездинское месторождение — и рудник дал руду уже в 1942 году.", 3f);
            Props.Flag(Root, At(-8, 12), Pal.Red, 4f);
            Props.Poster(Root, At(-20.93f, 8.5f) + new Vector3(0, 1.8f, 0), -90, Pal.Red, Pal.Ink, 2, "ВСЁ ДЛЯ ФРОНТА!");
            Props.Crates(Root, At(4, 8), 0, 6, 9);
            for (int i = 0; i < 5; i++) Props.Barrel(Root, At(-14 + i * 0.8f, -10), i % 2 == 0 ? Pal.Steel : Pal.Olive);

            // Дорога
            for (int i = 0; i < Route.Length - 1; i++)
            {
                var a = Route[i];
                var b = Route[i + 1];
                var d = b - a;
                var mid = (a + b) / 2f;
                LP.Box(Root, Pal.Hex("7A5A40"), new Vector3(mid.x, H(mid.x, mid.z) + 0.03f, mid.z), new Vector3(5.5f, 0.06f, d.magnitude + 5f), new Vector3(0, Quaternion.LookRotation(d).eulerAngles.y, 0));
                var flag = Props.Flag(Root, At(b.x + 3.2f, b.z), Pal.Red, 2.2f);
                // камни-препятствия по краям и пара на самой дороге
                var side = Vector3.Cross(Vector3.up, d.normalized);
                for (int k = 1; k < 4; k++)
                {
                    var p = a + d * (k / 4f) + side * (k % 2 == 0 ? 2.1f : -2.1f) * (i % 2 == 0 ? 1 : -1);
                    LP.Rock(Root, Pal.StoneDark, At(p.x, p.z) + Vector3.up * 0.2f, new Vector3(1.1f, 0.8f, 1.1f), i * 10 + k);
                    obstacles.Add(new Vector3(p.x, 0, p.z));
                }
            }

            // Станция, склад, эшелон
            Props.Rails(Root, new Vector3(10, 0.05f, -104), new Vector3(150, 0.05f, -104));
            var store = LP.Group("Store", Root, At(66, -94));
            LP.Solid(LP.Box(store, Pal.Wood, new Vector3(0, 2, 0), new Vector3(10, 4, 6)));
            LP.Wedge(store, Pal.WoodDark, new Vector3(0, 4.6f, 0), new Vector3(10.6f, 1.2f, 6.6f), new Vector3(0, 90, 0));
            WorldText.Make(store, "СКЛАД № 1", new Vector3(0, 3.2f, 3.05f), new Vector3(0, 180, 0), 0.5f, Pal.Cream, 5f, true);
            Props.OrePile(Root, At(58, -99), 4f, Pal.Manganese, 8);
            var train = LP.Group("Train", Root, new Vector3(0, 0, 0));
            for (int i = 0; i < 6; i++)
                Props.Wagon(train, new Vector3(56 + i * 8.6f, 0.1f, -104), 90, Pal.Hex("6A3A2A"), i < 2);
            var loco = LP.Group("Loco", train, new Vector3(108, 0.1f, -104), 90);
            LP.Cyl(loco, Pal.Ink, new Vector3(0, 2.1f, 1.5f), new Vector3(2f, 6f, 2f), 10, 1f, new Vector3(90, 0, 0));
            LP.Box(loco, Pal.Ink, new Vector3(0, 2.4f, -2.6f), new Vector3(2.6f, 2.8f, 2.6f));
            LP.Cyl(loco, Pal.Ink, new Vector3(0, 3.6f, 3.6f), new Vector3(0.6f, 1.2f, 0.6f), 8, 1.3f);
            LP.Box(loco, Pal.Red, new Vector3(0, 0.8f, 0), new Vector3(2.4f, 0.6f, 8f));
            LP.Part(loco, LP.StarMesh, LP.Glow(Pal.Red, 1.5f), new Vector3(0, 2.1f, 4.55f), Vector3.one * 0.9f);
            Fx.SmokeColumn(loco, new Vector3(0, 4.3f, 3.6f), new Color(0.82f, 0.8f, 0.78f, 0.45f), 6f, 1.0f, 1.8f);
            Fx.Chimney(Root, At(-16, -20), 13f, Pal.Hex("8A4A36"), new Color(0.35f, 0.33f, 0.32f, 0.45f));

            var trk = Props.Truck(Root, At(Route[0].x, Route[0].z), Quaternion.LookRotation(Route[1] - Route[0]).eulerAngles.y, Pal.Olive, out wheels, out truckLoad);
            truck = trk;
            Props.Truck(Root, At(-4, -14), 30, Pal.Hex("4A5A3A"), out _, out _);

            // Люди
            aigul = NPC("Айгуль", new Look { Top = Pal.Hex("5A5A44"), Skirt = true, Pants = Pal.Hex("3A3A30"), Hat = Hat.Kerchief, Accent = Pal.Red, Skin = Pal.SkinDark, LongHair = true, TallBoots = true },
                At(4, 6), 200);
            Look worker = new Look { Top = Pal.Hex("4A443A"), Pants = Pal.Hex("2E2A26"), Hat = Hat.FieldCap, HatColor = Pal.Hex("3A3A3A"), Skin = Pal.SkinDark, TallBoots = true };
            Look woman = new Look { Top = Pal.Hex("6A5A48"), Skirt = true, Pants = Pal.Hex("4A3A2E"), Hat = Hat.Kerchief, Accent = Pal.Hex("D8CBA8"), LongHair = true };
            for (int i = 0; i < 4; i++) NPC("Горняк", worker, At(-3 + i * 2.2f, 3.5f + (i % 2)), 180 + i * 20, Pose.Work);
            for (int i = 0; i < 3; i++)
            {
                var n = NPC("Работница", woman, At(57, -96 + i), 90, Pose.Carry);
                n.Path = new[] { At(57, -97 + i), At(62.5f, -101.6f + i * 0.2f) };
                n.PathSpeed = 1f;
            }
            for (int i = 0; i < 2; i++) NPC("Работница", woman, At(10 + i * 1.5f, -4), 250, Pose.Work);

            // Сухая выжженная степь, пыль, дым
            Foliage.Wind(0.2f, 1.4f, new Vector2(0.8f, -0.6f));
            Foliage.Grow(Root, new Vector3(20, 0, -40), 150f, 5000, H, Flora.DrySteppe, 31, ground,
                (x, z) => (z > -110 && z < -98 && x > 0) || (x > 50 && x < 160 && z > -112 && z < -86), 0f, 30000, new Vector3(2, 0, -14), 60f);
            Fx.Motes(Root, new Color(1f, 0.8f, 0.65f, 0.5f), 30f);
            Fx.WindDust(Root, new Color(0.7f, 0.45f, 0.35f, 0.1f), 8f, 4f);
            Fx.DustDevil(Root, new Vector3(-20, 0, -60), 60f, H, new Color(0.62f, 0.42f, 0.32f, 0.3f), 23);
            Fx.Tumbleweeds(Root, 2, H, 9);
            Fx.Raptors(Root, new Vector3(0, 0, -30), 1, 36f, 8);
            truckDust = Fx.Trail(trk, new Vector3(0, 0.4f, -2.6f), new Color(0.62f, 0.45f, 0.35f, 0.35f));
        }

        ParticleSystem truckDust;

        // ================= МИНИ-ИГРА: РАСПРЕДЕЛЕНИЕ =================
        IEnumerator Allocate()
        {
            const int Total = 12;
            int[] n = { 4, 4, 4 };
            string[] names = { "ШАХТА", "ДОРОГА", "СКЛАД И ПОГРУЗКА" };
            string[] what = { "добывают руду\n10 т на бригаду", "возят руду\n20 т на бригаду", "грузят в вагоны\n20 т на бригаду" };
            float[] per = { 10, 20, 20 };
            var panel = UI.Panel("Распределите 12 бригад", new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f), true);
            UIKit.Txt(panel, "Руда идёт по цепочке: шахта → дорога → склад. Цепочка работает со скоростью самого слабого звена.",
                23, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -100), new Vector2(-26, -58));
            var counts = new UnityEngine.UI.Text[3];
            var fills = new UnityEngine.UI.Image[3];
            var caps = new UnityEngine.UI.Text[3];
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float x0 = 0.04f + i * 0.32f;
                var col = UIKit.Img(panel, new Color(1, 1, 1, 0.05f), new Vector2(x0, 0.24f), new Vector2(x0 + 0.29f, 0.82f));
                UIKit.Txt(col.transform, names[i], 28, Pal.Gold, TextAnchor.UpperCenter, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -50), new Vector2(0, -12));
                UIKit.Txt(col.transform, what[i], 20, Pal.Cream, TextAnchor.UpperCenter, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -110), new Vector2(0, -56));
                counts[i] = UIKit.Txt(col.transform, "", 70, Pal.Cream, TextAnchor.MiddleCenter, UIKit.Head, new Vector2(0.3f, 0.36f), new Vector2(0.7f, 0.66f));
                UIKit.Btn(col.transform, "−", 44, () => { if (n[idx] > 0) { n[idx]--; Sfx.Play(Sfx.Click, 0.5f); } }, new Vector2(0.06f, 0.4f), new Vector2(0.28f, 0.62f), default, default, Pal.Cream, Pal.Ink);
                UIKit.Btn(col.transform, "+", 44, () => { if (n[0] + n[1] + n[2] < Total) { n[idx]++; Sfx.Play(Sfx.Click, 0.5f); } }, new Vector2(0.72f, 0.4f), new Vector2(0.94f, 0.62f), default, default, Pal.Cream, Pal.Ink);
                var bg = UIKit.Img(col.transform, new Color(1, 1, 1, 0.1f), new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.22f));
                fills[i] = UIKit.Img(bg.transform, Pal.Gold, Vector2.zero, new Vector2(0.5f, 1));
                caps[i] = UIKit.Txt(col.transform, "", 20, Pal.Cream, TextAnchor.MiddleCenter, UIKit.Head, new Vector2(0, 0.0f), new Vector2(1, 0.11f));
            }
            var free = UIKit.Txt(panel, "", 26, Pal.Cream, TextAnchor.MiddleLeft, UIKit.Head, new Vector2(0, 0.12f), new Vector2(0.5f, 0.2f), new Vector2(30, 0), Vector2.zero);
            var result = UIKit.Txt(panel, "", 30, Pal.Gold, TextAnchor.MiddleLeft, UIKit.Head, new Vector2(0, 0.02f), new Vector2(0.6f, 0.12f), new Vector2(30, 0), Vector2.zero);
            bool done = false;
            UIKit.Btn(panel, "НАЧАТЬ СМЕНУ  ▶", 26, () => done = true, new Vector2(0.64f, 0.03f), new Vector2(0.96f, 0.13f), default, default, Pal.Red, Pal.Cream);
            while (!done)
            {
                float[] cap = { n[0] * per[0], n[1] * per[1], n[2] * per[2] };
                float flow = Mathf.Min(cap[0], Mathf.Min(cap[1], cap[2]));
                int weakest = cap[0] <= cap[1] && cap[0] <= cap[2] ? 0 : cap[1] <= cap[2] ? 1 : 2;
                for (int i = 0; i < 3; i++)
                {
                    counts[i].text = n[i].ToString();
                    fills[i].rectTransform.anchorMax = new Vector2(Mathf.Clamp01(cap[i] / 120f), 1);
                    fills[i].color = i == weakest ? Pal.Red : Pal.Hex("6FA86A");
                    caps[i].text = Loc.F("{0} т/смену", cap[i]) + (i == weakest ? "  " + Loc.T("← слабое звено") : "");
                }
                free.text = Loc.F("Свободно бригад: {0}", Total - n[0] - n[1] - n[2]);
                result.text = Loc.F("До эшелона доходит: {0} т за смену", flow);
                yield return null;
            }
            float best = 60f;
            float got = Mathf.Min(n[0] * per[0], Mathf.Min(n[1] * per[1], n[2] * per[2]));
            throughput = got / best;
            UIManager.Kill(panel);
            if (throughput >= 0.99f)
            {
                M.Add(8, 6, 0);
                yield return UI.Say("Айгуль", "Ни одна бригада не стоит без дела! Руда идёт ровно, как вода по арыку.");
            }
            else if (throughput >= 0.6f)
            {
                M.Add(4, 2, 0);
                yield return UI.Say("Айгуль", "Работа идёт, но где-то руда копится, а где-то люди ждут. Подправим на ходу.");
            }
            else
            {
                M.Add(0, -4, 3);
                yield return UI.Say("Айгуль", "Забой завален рудой, а возить некому… Люди злятся, что работают впустую.");
                yield return UI.Say("Полевой дневник", "Подсказка: шахта даёт 10 т на бригаду, а дорога и склад — по 20. Значит, в забое нужно вдвое больше людей: 6, 3 и 3.");
            }
        }

        // ================= МИНИ-ИГРА: ГРУЗОВИК =================
        IEnumerator Drive()
        {
            Control(false);
            UI.ShowHud(true);
            UIManager.CursorFree(false);
            P.gameObject.SetActive(false);
            var engine = Sfx.Loop(Sfx.Engine, 0.4f, truck);
            float speed = 0f, yaw = truck.eulerAngles.y, load = 1f, time = 0f;
            int cp = 1;
            var cpMarker = Marker.Create(Root, At(Route[cp].x, Route[cp].z) + Vector3.up * 3f);
            float bumpCd = 0f;
            UI.Prompt(null);
            var hud = UI.Panel("Рейс", new Vector2(0.74f, 0.7f), new Vector2(0.97f, 0.88f));
            var info = UIKit.Txt(hud, "", 24, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, Vector2.zero, Vector2.one, new Vector2(24, 14), new Vector2(-16, -56));
            UI.Objective("Доведите полуторку до эшелона по красным флажкам");
            G.StartCoroutine(UI.Say("", "W / S — газ и тормоз, A / D — руль. Не задевайте камни — руда сыплется из кузова.", false, 5f));
            while (cp < Route.Length)
            {
                float dt = Time.deltaTime;
                time += dt;
                var kb = Keyboard.current;
                float gas = 0, steer = 0;
                if (kb != null)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) gas += 1;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) gas -= 1;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1;
                }
                if (Dev.Auto)
                {
                    var tg = Route[cp];
                    var to = new Vector3(tg.x - truck.position.x, 0, tg.z - truck.position.z);
                    float ang = Vector3.SignedAngle(Quaternion.Euler(0, yaw, 0) * Vector3.forward, to, Vector3.up);
                    steer = Mathf.Clamp(ang / 20f, -1f, 1f);
                    gas = Mathf.Abs(ang) > 70f ? 0.25f : 1f;
                }
                // Вне дороги — песок, медленнее
                float roadDist = DistToRoad(truck.position);
                float maxSp = roadDist < 3f ? 11f : 5f;
                speed += gas * 7f * dt;
                speed -= Mathf.Sign(speed) * Mathf.Min(Mathf.Abs(speed), (gas == 0 ? 3f : 0.5f) * dt);
                speed = Mathf.Clamp(speed, -3f, maxSp);
                if (speed > maxSp) speed = Mathf.MoveTowards(speed, maxSp, 10f * dt);
                yaw += steer * 55f * dt * Mathf.Clamp(speed / 4f, -1f, 1f);
                Vector3 fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                Vector3 pos = truck.position + fwd * speed * dt;
                pos.y = H(pos.x, pos.z);
                truck.SetPositionAndRotation(pos, Quaternion.Euler(Mathf.Sin(time * 9f) * Mathf.Abs(speed) * 0.08f, yaw, 0));
                foreach (var w in wheels) w.Rotate(speed * dt * 130f, 0, 0, Space.Self);
                Fx.SetTrail(truckDust, Mathf.Abs(speed) * 2.2f);
                engine.pitch = 0.7f + Mathf.Abs(speed) / 10f;

                bumpCd -= dt;
                foreach (var o in obstacles)
                {
                    if (bumpCd > 0) break;
                    if (new Vector2(o.x - pos.x, o.z - pos.z).magnitude < 1.9f)
                    {
                        speed = -speed * 0.35f;
                        load = Mathf.Max(0.3f, load - 0.1f);
                        bumpCd = 0.8f;
                        Sfx.Play("clank", 0.7f, 0.1f);
                        Sfx.Play("rock_break", 0.5f, 0.1f);
                        Cam.Shake(0.2f, 0.4f);
                        Props.Burst(Root, pos + Vector3.up * 1.5f - fwd * 1.5f, Pal.Manganese, 12, 0.3f, 2f);
                        Fx.Puff(pos + fwd * 1.8f, new Color(0.6f, 0.45f, 0.36f, 0.5f), 12, 0.9f, 1.6f);
                        truckLoad.localScale = new Vector3(1, load, 1);
                        UI.Toast("−10% руды", Pal.Red);
                    }
                }

                var target = Route[cp];
                if (new Vector2(target.x - pos.x, target.z - pos.z).magnitude < 4.5f)
                {
                    cp++;
                    Sfx.Play(Sfx.Bell, 0.4f, 1.4f);
                    Object.Destroy(cpMarker);
                    if (cp < Route.Length) cpMarker = Marker.Create(Root, At(Route[cp].x, Route[cp].z) + Vector3.up * 3f);
                }

                // Камера за грузовиком
                Vector3 camWant = pos - fwd * 9f + Vector3.up * 4.2f;
                Cam.Cinematic = true;
                Cam.transform.position = Vector3.Lerp(Cam.transform.position, camWant, 1f - Mathf.Exp(-4f * dt));
                Cam.transform.rotation = Quaternion.Slerp(Cam.transform.rotation, Quaternion.LookRotation(pos + fwd * 4f + Vector3.up * 1f - Cam.transform.position), 1f - Mathf.Exp(-6f * dt));

                info.text = Loc.F("Скорость: {0} км/ч\nРуда в кузове: {1}%\nФлажок: {2} / {3}\nВремя: {4} с", Mathf.RoundToInt(Mathf.Abs(speed) * 3.6f), Mathf.RoundToInt(load * 100), Mathf.Min(cp, Route.Length - 1), Route.Length - 1, Mathf.FloorToInt(time));
                yield return null;
            }
            engine.volume = 0;
            UIManager.Kill(hud);
            UI.Objective(null);
            float score = load * (time < 70 ? 1f : 0.8f);
            M.Add(Mathf.Round(score * 8), 2, load < 0.7f ? 3 : 0);
            // Выйти из машины
            P.gameObject.SetActive(true);
            P.Teleport(truck.position + truck.right * 2.2f, truck.eulerAngles.y);
            aigul.transform.position = At(62, -94);
            aigul.ResetBase();
            Cam.Follow(P.transform);
            yield return Lines(load > 0.85f ? "Айгуль|Довезли почти всё! Вагон примет." : "Айгуль|Половину рассыпали по дороге… Ничего, следующий рейс аккуратнее.");
            Sfx.Play("ore_pour", 0.8f);
            Fx.Puff(At(62, -100) + Vector3.up * 1.6f, new Color(0.3f, 0.26f, 0.26f, 0.55f), 22, 1.2f, 1.2f);
            Fx.SetTrail(truckDust, 0f);
        }

        float DistToRoad(Vector3 p)
        {
            float best = 999f;
            for (int i = 0; i < Route.Length - 1; i++)
            {
                Vector3 a = Route[i], b = Route[i + 1];
                Vector2 pa = new Vector2(p.x - a.x, p.z - a.z), ba = new Vector2(b.x - a.x, b.z - a.z);
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
                best = Mathf.Min(best, (pa - ba * h).magnitude);
            }
            return best;
        }
    }
}
