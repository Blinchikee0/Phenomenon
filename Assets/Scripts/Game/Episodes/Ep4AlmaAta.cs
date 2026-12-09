using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Phenomenon
{
    /// <summary>Эпизод 4. Алма-Ата, 1946: «Дом для науки».</summary>
    public class Ep4AlmaAta : Episode
    {
        Npc geologist, chemist, historian, critic;
        Transform site;

        class Inst
        {
            public string Name, What;
            public int Cost;
            public bool Industry, Humanities;
        }

        static readonly Inst[] Insts =
        {
            new Inst { Name = "Институт геологических наук", What = "поиск месторождений", Cost = 3, Industry = true },
            new Inst { Name = "Химико-металлургический институт", What = "металл из руды", Cost = 3, Industry = true },
            new Inst { Name = "Институт энергетики", What = "электричество для заводов", Cost = 2, Industry = true },
            new Inst { Name = "Институт почвоведения и ботаники", What = "земля и урожай", Cost = 2 },
            new Inst { Name = "Институт истории, археологии и этнографии", What = "память народа", Cost = 2, Humanities = true },
            new Inst { Name = "Институт языка и литературы", What = "язык и эпос", Cost = 2, Humanities = true },
        };

        static readonly Vector3[] WingPos =
        {
            new Vector3(-17, 0, 60), new Vector3(17, 0, 60), new Vector3(-31, 0, 57), new Vector3(31, 0, 57), new Vector3(-45, 0, 54), new Vector3(45, 0, 54)
        };

        static float H(float x, float z) => (Mathf.PerlinNoise(x * 0.04f, z * 0.04f) - 0.5f) * 0.3f
                                             + Mathf.SmoothStep(0, 1, (z - 110f) / 60f) * 6f;

        Vector3 At(float x, float z) => new Vector3(x, H(x, z), z);

        public override IEnumerator Run()
        {
            G.EpisodeLabel = "1946 · Алма-Ата";
            NewRoot("Ep4_AlmaAta");
            Build();
            A.Outdoor(Pal.Hex("FFF1D6"), 1.35f, 42f, 200f, Pal.Hex("4E8FD4"), Pal.Hex("8A9A6A"), 0.8f, 1.25f,
                Pal.Hex("A8C4E0"), Pal.Hex("A8B48A"), Pal.Hex("5A6A40"), Pal.Hex("CFE0EC"), 60f, 420f);
            A.Clouds(0.42f, Color.white, Pal.Hex("B8C8DA"), 1.3f, 0.01f);
            A.Grade(12, 8, new Color(1f, 0.99f, 0.95f), 0.25f, 0.1f, 0.15f);
            Sfx.Loop(Sfx.Wind, 0.15f);
            Steps.Surface = "grass";
            SfxScatter.Add(Root, 3f, 7f, 22f, 0.3f, "lark");
            SfxScatter.Add(Root, 4f, 9f, 30f, 0.2f, "pick", "clank");
            // весна 1946-го: воробьи в тополях, кукушка из предгорий, стройка Академии
            SfxScatter.Add(Root, 2.5f, 6f, 14f, 0.28f, "sparrow").Height = 5f;
            SfxScatter.Add(Root, 18f, 35f, 70f, 0.3f, "cuckoo").Height = 12f;
            SfxScatter.Add(Root, 6f, 12f, 28f, 0.25f, "saw", "hammer");

            SpawnPlayer(Look.SatpayevSuit(), At(0, -24), 0);
            Control(false);
            yield return UI.TitleCard("Эпизод 4", "1946", "Дом для науки", "Алма-Ата. Город яблок у подножия гор");
            yield return Cam.Drift(new Vector3(-10, 3, -40), new Vector3(0, 6, -32), new Vector3(0, 8, 60), 5f);
            yield return Cam.Return(1f);
            Control(true);
            G.StartCoroutine(UI.Say("", "Весна. Шумят арыки, цветут яблони. Республике нужна своя Академия наук — а для неё нужны люди.", false, 5f));

            // 1. Пригласить учёных
            var list = new List<Interactable>
            {
                SpotOn(geologist, "Пригласить в Академию", 2.6f, 2.5f),
                SpotOn(chemist, "Пригласить в Академию", 2.6f, 2.5f),
                SpotOn(historian, "Пригласить в Академию", 2.6f, 2.5f)
            };
            var who = new Dictionary<Interactable, Npc> { { list[0], geologist }, { list[1], chemist }, { list[2], historian } };
            yield return CollectAll(list, "Пригласите учёных в будущую Академию", (it, n) => Invite(who[it]));

            // 2. Стройплощадка и бюджет
            var siteSpot = Spot(At(0, 44), "Открыть смету Академии", 3f, 2.4f);
            yield return Reach(siteSpot, "Идите к стройплощадке Академии");
            Control(false);
            yield return Cam.Move(At(0, 20) + new Vector3(0, 14, 0), At(0, 56) + Vector3.up * 4f, 1.4f);
            var picked = new List<int>();
            yield return Budget(picked);

            // Здание растёт
            G.StartCoroutine(UI.Say("", "Здания растут на глазах: каждый институт — новое крыло.", false, 3f));
            for (int i = 0; i < picked.Count && i < WingPos.Length; i++)
            {
                var w = BuildWing(i, Insts[picked[i]].Name);
                yield return Grow(w, 1.1f, Pal.Plaster);
                Sfx.Play(Sfx.Thud, 0.4f, 1.2f);
            }

            // 3. Критик и решение
            critic.gameObject.SetActive(true);
            P.Teleport(At(-1.5f, 40), 0);
            yield return Cam.TwoShot(P.transform, critic.transform);
            yield return Lines(
                "Член комиссии|Товарищ Сатпаев, зачем республике история, археология, язык? Стране нужны металл и уголь.",
                "Член комиссии|Предлагаю: все средства — на промышленные институты. Остальное — потом.");
            bool hadHum = false;
            foreach (var p in picked) if (Insts[p].Humanities) hadHum = true;
            yield return G.Decide("Комиссия требует отдать все средства промышленным наукам. Что решить?",
                new Option
                {
                    Title = "Вложить всё в промышленные науки",
                    Cost = "Быстрая польза заводам и шахтам, никто не упрекнёт. Но память и язык народа останутся без исследователей.",
                    AltTitle = "Тишина в архивах",
                    AltText = "Заводы получают новые методы. Но старые акыны уходят, не записав своих песен, рукописи пылятся без описи, " +
                              "курганы распахивают без раскопок. Через полвека внуки спросят: почему никто не сохранил?"
                },
                new Option
                {
                    Title = "Оставить место истории и языку",
                    Cost = "Скажут, что тратишь средства «не на то», — в те годы такая критика могла дорого обойтись. Зато наука будет целой.",
                    Historical = true, Delo = 6, Team = 8, Danger = 12
                });
            yield return Lines("Сатпаев|Академия без истории и языка — как дом без фундамента. Металл нужен сегодня. Память — всегда.");
            if (!hadHum)
            {
                var w = BuildWing(Mathf.Min(picked.Count, WingPos.Length - 1), "Гуманитарные институты");
                yield return Grow(w, 1.1f, Pal.Plaster);
            }
            yield return Lines("Член комиссии|…Я доложу о вашем решении. Подумайте, товарищ Сатпаев, как это будет выглядеть наверху.");
            critic.TurnAway = true;
            M.Add(0, 0, 4);
            yield return Cam.Move(At(0, 22) + Vector3.up * 6f, At(0, 58) + Vector3.up * 7f, 2f);
            G.StartCoroutine(UI.Caption("АКАДЕМИЯ НАУК КАЗАХСКОЙ ССР", 2.5f, 54));
            yield return Wait(3f);
            yield return G.ShowFact(Facts.Ep4);
            yield return UI.Fade(1, 1.2f);
        }

        IEnumerator Invite(Npc n)
        {
            string[] lines;
            if (n == geologist)
                lines = new[]
                {
                    "Геолог|Я приехал сюда в эвакуацию в сорок первом — и остался. Недр Казахстана хватит на сто лет работы.",
                    "Сатпаев|Тогда работайте здесь. Институту геологии нужен заведующий лабораторией."
                };
            else if (n == chemist)
                lines = new[]
                {
                    "Химик|Если научимся извлекать металл даже из бедной руды — заводы скажут нам спасибо.",
                    "Сатпаев|Вот и проверим. Лаборатория будет к осени."
                };
            else
                lines = new[]
                {
                    "Историк|Кто запишет песни акынов, если не мы? Народ без памяти — как степь без дорог.",
                    "Сатпаев|Найдётся и для этого место, аксакал. Обещаю."
                };
            yield return Talk(n, lines);
            M.Add(2, 4, 0);
            UI.Toast("Учёный принял приглашение", Pal.Cream);
        }

        // ================= ОКРУЖЕНИЕ =================
        void Build()
        {
            var ground = Foliage.Ground(Root, 420f, 140, Pal.SpringGrass, H, Flora.Spring, 9);
            LP.Box(Root, Pal.Hex("B8A888"), At(0, 10) + Vector3.up * 0.02f, new Vector3(8, 0.05f, 90));
            for (int i = 0; i < 8; i++)
            {
                float x = -160 + i * 45;
                Props.Mountain(Root, new Vector3(x, 0, 230 + (i % 3) * 25), new Vector3(90 + i % 3 * 30, 70 + i % 4 * 18, 70), i + 20, Pal.Mountain, true);
            }
            foreach (var sx in new[] { -1f, 1f })
            {
                Props.Aryk(Root, At(sx * 5.2f, -40), At(sx * 5.2f, 40));
                for (float az = -32f; az <= 32f; az += 16f)
                    Sfx.LoopAt("aryk", 0.4f, Root, At(sx * 5.2f, az) + Vector3.up * 0.2f, 1.5f, 11f);
                for (float z = -38; z < 40; z += 5.5f)
                    Props.Poplar(Root, At(sx * 7f, z), 11f + (z * 7 % 4), (int)(z * 3 + sx * 10));
                for (int i = 0; i < 5; i++)
                {
                    float z = -30 + i * 14;
                    Props.House(Root, At(sx * 15f, z), sx < 0 ? 90 : -90, i % 2 == 0 ? Pal.Plaster : Pal.Hex("E8E0D0"), Pal.Hex("6A5A4A"), i % 2 == 0 ? Pal.Hex("3E6A8A") : Pal.Hex("6A8A4A"));
                    Props.AppleTree(Root, At(sx * 21f, z + 5), i + (sx > 0 ? 10 : 0));
                }
            }
            for (int i = 0; i < 10; i++)
                Props.AppleTree(Root, At(-40 + i * 9, -55 + (i % 3) * 6), 40 + i);

            // Стройплощадка
            site = LP.Group("Site", Root, At(0, 50));
            LP.Box(site, Pal.Hex("8A7A62"), new Vector3(0, 0.15f, 8), new Vector3(110, 0.3f, 22));
            LP.Solid(LP.Box(site, Pal.Hex("6A5E50"), new Vector3(1.4f, 0.75f, -6.4f), new Vector3(1.6f, 0.06f, 1f)));
            LP.Box(site, Pal.WoodDark, new Vector3(1.4f, 0.37f, -6.4f), new Vector3(1.4f, 0.74f, 0.8f));
            LP.Box(site, Pal.Cream, new Vector3(1.3f, 0.79f, -6.4f), new Vector3(0.6f, 0.01f, 0.45f), new Vector3(0, 8, 0));
            Props.Crane(Root, At(-24, 70), 140, 20);
            Props.Crane(Root, At(26, 72), 220, 18);
            Props.Crates(Root, At(10, 44), 20, 6, 4);
            Props.Flag(Root, At(-6, 46), Pal.Red, 5f);
            // Главный корпус с портиком — всегда
            var main = Props.AcademyWing(Root, At(0, 62), 180, 22, 12, Pal.Hex("E2D2B0"), Pal.Cream, true);
            Props.Scaffold(Root, At(0, 62), 180, 22, 13, 8);
            Props.Poster(Root, At(-9, 47) + Vector3.up * 1.2f, 180, Pal.Hex("1E3A5A"), Pal.Gold, 6, "НАУКУ — НАРОДУ!");

            // Люди
            geologist = NPC("Геолог", new Look { Top = Pal.Hex("6A6A5A"), Pants = Pal.Hex("4A4A40"), Glasses = true, Beard = true, Hair = Pal.GreyHair, Skin = Pal.Hex("D8A888"), Hat = Hat.Fedora, HatColor = Pal.Hex("5A5A50"), Accent = Pal.Ink },
                At(-4.5f, -6), 90);
            chemist = NPC("Химик", new Look { Top = Pal.Cream, Pants = Pal.Hex("2E3A4E"), Skirt = true, LongHair = true, Hair = Pal.Hair, Skin = Pal.Skin },
                At(4.8f, 12), -90);
            historian = NPC("Историк", new Look { Top = Pal.Hex("4A3A2A"), Pants = Pal.Hex("2A2420"), LongCoat = true, CoatColor = Pal.Hex("5A3A2A"), Beard = true, Hair = Pal.Hex("D8D4CC"), Hat = Hat.Takiya, HatColor = Pal.Hex("1E1E2E"), Accent = Pal.Gold, Skin = Pal.SkinDark },
                At(-9f, 28), 120);
            Props.Bench(Root, At(-9.5f, 28.5f), 90, Pal.Wood);
            critic = NPC("Член комиссии", new Look { Top = Pal.Hex("3A3A3E"), Pants = Pal.Hex("2A2A2E"), Tie = true, Accent = Pal.Ink, Glasses = true, Hat = Hat.Fedora, HatColor = Pal.Hex("2A2A2E"), Briefcase = true, Skin = Pal.Hex("D8A888") },
                At(1.5f, 43.5f), 180, Pose.HandsBack);
            critic.gameObject.SetActive(false);
            Look builder = new Look { Top = Pal.Hex("8A8A7A"), Pants = Pal.Hex("4A4A40"), Hat = Hat.FieldCap, HatColor = Pal.Hex("D8D0C0") };
            for (int i = 0; i < 5; i++) NPC("Строитель", builder, At(-12 + i * 6, 52 + (i % 2) * 2), 180 + i * 30, Pose.Work);
            Look citizen = new Look { Top = Pal.Hex("6A5A8A"), Skirt = true, Pants = Pal.Hex("4A4060"), LongHair = true, Hat = Hat.Kerchief, Accent = Pal.Hex("E8C8C8") };
            for (int i = 0; i < 4; i++)
            {
                var n = NPC("Прохожий", i % 2 == 0 ? citizen : new Look { Top = Pal.Hex("5A6A7A"), Pants = Pal.Hex("3A3A4A"), Hat = Hat.FieldCap, HatColor = Pal.Hex("4A4A4A") }, At(-2.5f + i * 1.6f, -30 + i * 12), 0);
                n.Path = new[] { At(-2.5f + i * 1.6f, -35), At(-2.5f + i * 1.6f, 38) };
                n.PathSpeed = 1f;
            }

            Curio(LP.Group("ArykSpot", Root, At(4.6f, -16)).gameObject, "Осмотреть арык", "Арыки",
                "Арыки — открытые каналы вдоль улиц. Талая вода с гор бежит по ним к каждому дереву: без арыков город в предгорьях быстро бы высох.", 2.6f);
            Curio(LP.Group("AppleSpot", Root, At(-19.5f, -25)).gameObject, "Осмотреть яблоню", "Апорт",
                "Алма-атинский апорт — огромные душистые яблоки, слава города. Само название Алма-Ата связывают со словом «алма» — яблоко.", 3.2f);

            // Весна: трава, тюльпаны и маки, лепестки яблонь, пыльца в воздухе
            Foliage.Wind(0.16f, 1.1f, new Vector2(0.6f, 0.8f));
            Foliage.Grow(Root, new Vector3(0, 0, 10), 160f, 6500, H, Flora.Spring, 41, ground,
                (x, z) => Mathf.Abs(x) < 4.4f || (z > 46 && z < 74 && Mathf.Abs(x) < 57), 0f, 40000, new Vector3(0, 0, 0), 64f);
            Fx.Motes(Root, new Color(1f, 1f, 0.9f, 0.5f), 30f);
            Fx.Petals(Root, new Color(1f, 0.95f, 0.97f, 1f), new Color(1f, 0.8f, 0.86f, 1f), 14f);
            Fx.Flocks(Root, 9, 14f, Pal.Hex("2A2A30"));
            Fx.Chimney(Root, At(-34, 30), 9f, Pal.Hex("9A5A42"), new Color(0.75f, 0.75f, 0.78f, 0.3f));
        }

        Transform BuildWing(int slot, string label)
        {
            var p = WingPos[slot];
            var w = Props.AcademyWing(Root, At(p.x, p.z), 180, 12, 9 - slot * 0.6f, Pal.Hex("D8C8A4"), Pal.Cream, false);
            WorldText.Make(w, label, new Vector3(0, 9.6f - slot * 0.6f, 4.25f), new Vector3(0, 180, 0), 0.45f, Pal.DarkRed, 11f, true);
            w.gameObject.SetActive(false);
            return w;
        }

        // ================= МИНИ-ИГРА: БЮДЖЕТ =================
        IEnumerator Budget(List<int> picked)
        {
            const int Total = 10;
            var sel = new bool[Insts.Length];
            var panel = UI.Panel("Смета Академии: распределите средства", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), true);
            UIKit.Txt(panel, "Средств хватит не на всё. Каждый институт — это люди, лаборатории и годы работы.",
                23, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -100), new Vector2(-26, -58));
            var btns = new Button[Insts.Length];
            var budget = UIKit.Txt(panel, "", 30, Pal.Gold, TextAnchor.MiddleLeft, UIKit.Head, new Vector2(0, 0.02f), new Vector2(0.6f, 0.12f), new Vector2(30, 0), Vector2.zero);
            bool done = false;
            System.Func<int> spent = () =>
            {
                int s = 0;
                for (int i = 0; i < sel.Length; i++) if (sel[i]) s += Insts[i].Cost;
                return s;
            };
            for (int i = 0; i < Insts.Length; i++)
            {
                int idx = i;
                int col = i % 2, row = i / 2;
                float x0 = 0.03f + col * 0.485f, y1 = 0.84f - row * 0.22f;
                string tag = Insts[i].Industry ? "<color=#8A5A20>" + Loc.T("промышленность") + "</color>" : Insts[i].Humanities ? "<color=#6A2A5A>" + Loc.T("гуманитарные науки") + "</color>" : "<color=#3A6A2A>" + Loc.T("сельское хозяйство") + "</color>";
                btns[i] = UIKit.Btn(panel, "<b>" + Loc.T(Insts[i].Name) + "</b>\n<size=20>" + Loc.T(Insts[i].What) + " · " + tag + " · " + Loc.F("стоимость: {0}", Insts[i].Cost) + "</size>", 25, () =>
                {
                    if (!sel[idx] && spent() + Insts[idx].Cost > Total) { UI.Toast("Не хватает средств", Pal.Red); return; }
                    sel[idx] = !sel[idx];
                    Sfx.Play(Sfx.Paper, 0.6f);
                }, new Vector2(x0, y1 - 0.2f), new Vector2(x0 + 0.47f, y1), default, default, Pal.Cream, Pal.Ink, TextAnchor.MiddleLeft);
            }
            UIKit.Btn(panel, "УТВЕРДИТЬ СМЕТУ  ▶", 26, () => done = true, new Vector2(0.62f, 0.02f), new Vector2(0.97f, 0.12f), default, default, Pal.Red, Pal.Cream);
            while (!done || spent() == 0)
            {
                if (done && spent() == 0) { done = false; UI.Toast("Выберите хотя бы один институт", Pal.Red); }
                for (int i = 0; i < Insts.Length; i++) btns[i].GetComponent<Image>().color = sel[i] ? Pal.Gold : Pal.Cream;
                budget.text = Loc.F("Потрачено: {0} из {1}", spent(), Total);
                yield return null;
            }
            int ind = 0, hum = 0;
            for (int i = 0; i < sel.Length; i++)
                if (sel[i])
                {
                    picked.Add(i);
                    if (Insts[i].Industry) ind++;
                    if (Insts[i].Humanities) hum++;
                }
            UIManager.Kill(panel);
            M.Add(ind * 2, hum * 2 + 2, hum > 0 ? 3 : 0);
        }
    }
}
