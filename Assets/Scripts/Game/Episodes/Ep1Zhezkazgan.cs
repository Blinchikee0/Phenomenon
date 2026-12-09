using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Phenomenon
{
    /// <summary>Эпизод 1. Жезказган, 1928: «Земля молчит».</summary>
    public class Ep1Zhezkazgan : Episode
    {
        Npc ermek, inspector;
        static readonly Vector3 NewSite = new Vector3(36f, 0, 30f);

        static float H(float x, float z)
        {
            float d = new Vector2(x, z).magnitude;
            float n = (Mathf.PerlinNoise(x * 0.025f + 10f, z * 0.025f + 3f) - 0.5f) * 2.4f;
            float flat = Mathf.SmoothStep(0.15f, 1f, d / 40f);
            float hills = Mathf.SmoothStep(0f, 1f, (d - 85f) / 70f) * Mathf.PerlinNoise(x * 0.012f + 5f, z * 0.012f) * 26f;
            return n * flat + hills;
        }

        Vector3 At(float x, float z) => new Vector3(x, H(x, z), z);

        public override IEnumerator Run()
        {
            G.EpisodeLabel = "1928 · Жезказган";
            NewRoot("Ep1_Zhezkazgan");
            Build();
            A.Outdoor(Pal.Hex("FFC488"), 1.3f, 14f, 235f, Pal.Hex("4F6E9E"), Pal.Hex("6A4A32"), 1.6f, 1.1f,
                Pal.Hex("9A9CB2"), Pal.Hex("A68E6E"), Pal.Hex("4E4234"), Pal.Hex("D2B492"), 40f, 240f);
            A.Clouds(0.38f, Pal.Hex("FFD2A0"), Pal.Hex("8A6A7A"), 1.0f, 0.006f);
            A.Grade(-4, 12, new Color(1f, 0.97f, 0.92f), 0.32f);
            Sfx.Loop(Sfx.Wind, 0.5f);
            Steps.Surface = "dirt";
            SfxScatter.Add(Root, 4f, 9f, 28f, 0.32f, "lark");
            SfxScatter.Add(Root, 20f, 40f, 60f, 0.25f, "hawk");
            SfxScatter.Add(Root, 10f, 22f, 45f, 0.22f, "sheep");
            SfxScatter.Add(Root, 14f, 30f, 20f, 0.2f, "tumble");
            Sfx.LoopAt("fire", 0.5f, Root, At(1.5f, 2.5f), 1.5f, 14f);

            SpawnPlayer(Look.SatpayevField(), At(-6, -14), 20);
            Control(false);
            yield return UI.TitleCard("Эпизод 1", "1928", "Земля молчит", "Жезказган. Степь Центрального Казахстана");
            // Пролёт над степью
            yield return Cam.Drift(new Vector3(-40, 14, -50), new Vector3(-14, 5, -26), new Vector3(4, 2, 4), 5f);
            yield return Cam.Return(1.2f);
            Control(true);
            G.StartCoroutine(UI.Say("", "Степь молчит. Но где-то под ней — медь. Нужно, чтобы земля заговорила.", false, 4.5f));

            // 1. Ермек
            var ermekSpot = SpotOn(ermek, "Поговорить с Ермеком", 2.6f, 2.5f);
            yield return Reach(ermekSpot, "Поговорите с буровым мастером Ермеком");
            yield return Talk(ermek,
                "Ермек|Каныш, буров осталось всего три. Сломаем — новые привезут только к осени.",
                "Сатпаев|Значит, бурить будем там, где земля сама подскажет.",
                "Ермек|Моя Айгуль всё спрашивает: «Папа, а камни правда умеют говорить?» Я сказал — спроси у Каныша.",
                "Сатпаев|Умеют. Только говорят тихо — надо уметь слушать.",
                "Ермек|Инспектор из треста третий день ходит хмурый. Поговори с ним, пока он не уехал.");

            // 2. Инспектор
            var inspSpot = SpotOn(inspector, "Поговорить с инспектором", 2.6f, 2.5f);
            yield return Reach(inspSpot, "Поговорите с инспектором треста");
            yield return Talk(inspector,
                "Инспектор|Товарищ Сатпаев, трест ждёт цифр, а не камешков. Даю неделю.",
                "Инспектор|Не будет результата — напишу в отчёте: Джезказган бесперспективен, работы закрыть.",
                "Сатпаев|Неделя так неделя. Посмотрим, что скажет степь.");

            // 3. Признаки руды
            var clues = BuildClues(out var clueTexts, out var clueLooks);
            yield return CollectAll(clues, "Найдите в степи признаки медной руды", (it, n) => ClueScene(it, clueTexts[it], clueLooks[it]));
            UI.Objective(null);
            yield return Lines("Сатпаев|Малахит, азурит, древние копи, наклонные пласты… Всё складывается в одну картину. Руда уходит вглубь — вон туда.");

            // 4. Решение
            Control(false);
            yield return Cam.TwoShot(P.transform, inspector.transform);
            yield return G.Decide("Буров — три. Инспектор ждёт результата через неделю. Как поступить?",
                new Option
                {
                    Title = "Бурить глубже на старом участке",
                    Cost = "Понятно и привычно. Но если пласт ушёл в сторону, последние буры уйдут в пустую породу.",
                    AltTitle = "Пустая скважина",
                    AltText = "Скважина уходит всё глубже — и всё в серую пустую породу. На сороковом метре ломается последний бур. " +
                              "Инспектор уезжает с отчётом «перспектив нет». Разведку Джезказгана откладывают на годы, а медь так и лежит под степью."
                },
                new Option
                {
                    Title = "Перенести участок по геологическим признакам",
                    Cost = "Придётся спорить с инспектором и терять дни на переезд. Но малахит, азурит и наклон пластов указывают одно место.",
                    Historical = true, Delo = 8, Team = 4, Danger = 6
                },
                new Option
                {
                    Title = "Свернуть работы до весны",
                    Cost = "Люди и буры целы, никто не рискует. Но инспектор уедет с отчётом «пусто».",
                    AltTitle = "Степь молчит дальше",
                    AltText = "Лагерь сворачивают, Ермек увозит буры. Через полгода приходит письмо: финансирование разведки закрыто. " +
                              "Без новых данных никто не станет спорить с отчётом инспектора — и большое месторождение остаётся «маленьким пятном» на карте."
                });
            yield return Lines(
                "Инспектор|Переносите? Это ещё два дня… Ладно. Но если там пусто — отвечать будете вы.",
                M.TeamStrong ? "Ермек|Ребята за тобой пойдут, Каныш. Грузим вышку!" : "Ермек|Люди устали… но раз ты уверен — грузим вышку.");
            yield return Cam.Return(0.6f);
            Control(true);

            // 5. Буровая на новом месте
            var site = Spot(NewSite, "Поставить буровую здесь", 3.2f, 3f);
            yield return Reach(site, "Поставьте буровую на новом участке");
            Control(false);
            ermek.transform.position = At(NewSite.x + 3.5f, NewSite.z - 3f);
            ermek.ResetBase();
            var worker = NPC("Рабочий", new Look { Top = Pal.Hex("8A7A5A"), Pants = Pal.Hex("4A4234"), Hat = Hat.Takiya, HatColor = Pal.Hex("2A2A40"), Accent = Pal.Gold, Mustache = true }, At(NewSite.x - 3f, NewSite.z - 2f), 60, Pose.Work);
            var rig = Props.DrillRig(Root, At(NewSite.x, NewSite.z + 2.5f), 0, out var pipe, out var wheel);
            rig.gameObject.SetActive(false);
            Vector3 rigPos = rig.position;
            yield return Cam.Move(rigPos + new Vector3(-9, 5, -10), rigPos + Vector3.up * 3f, 1.2f);
            Sfx.Play("clank", 0.5f);
            yield return Grow(rig, 2.2f, Pal.Steppe);
            Sfx.Play(Sfx.Thud, 0.5f);
            Sfx.Play("clank", 0.4f);
            yield return Lines("Ермек|Вышка стоит! Давление держи ровно, Каныш: пережмёшь — бур сломается, ослабишь — не пробьём песчаник.");

            // 6. Бурение
            yield return Drill(pipe, wheel, rigPos);

            // 7. Керн
            var core = Props.Core(Root, rigPos + new Vector3(2.2f, -1.2f, -2.6f));
            var stand = LP.Box(Root, Pal.WoodDark, rigPos + new Vector3(2.2f, 0.4f, -2.6f), new Vector3(0.6f, 0.8f, 0.6f));
            Vector3 cp = rigPos + new Vector3(2.2f, 0.8f, -2.6f);
            G.StartCoroutine(Cam.Move(cp + new Vector3(-1.1f, 0.9f, -1.5f), cp + Vector3.up * 0.55f, 1.6f));
            for (float t = 0; t < 1.8f; t += Time.deltaTime)
            {
                core.position = Vector3.Lerp(cp + Vector3.down * 2f, cp, Mathf.SmoothStep(0, 1, t / 1.8f));
                core.Rotate(0, 40f * Time.deltaTime, 0);
                yield return null;
            }
            core.gameObject.AddComponent<Spinner>().Speed = 20f;
            Sfx.Play(Sfx.Bell, 0.5f, 0.8f);
            yield return Lines(
                "Керн — столбик породы с глубины. Зелёный малахит, пёстрый борнит, латунно-жёлтый халькопирит: всё это минералы меди.",
                "Ермек|Земля заговорила, Каныш!",
                M.DangerHigh
                    ? "Инспектор|…Хорошо. Я напишу, что видел своими глазами. Но в Москве такие камешки не все любят."
                    : "Инспектор|…Признаю. Такого я не ждал. Напишу как есть.",
                "Сатпаев|Это не пятно на карте. Это целый медный край под степью.");
            M.Add(6, 3, 0);

            yield return G.ShowFact(Facts.Ep1);
            yield return UI.Fade(1, 1.2f);
        }

        // ================= ОКРУЖЕНИЕ =================
        void Build()
        {
            var ground = Foliage.Ground(Root, 380f, 150, Pal.Hex("B9A874"), H, Flora.Steppe, 3);
            Props.Rocks(Root, Vector3.zero, 70, 110f, Pal.SteppeDark, 0.5f, 1.6f, 5, H);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                float r = 170f + (i % 3) * 25f;
                Props.Mountain(Root, new Vector3(Mathf.Cos(a) * r, H(Mathf.Cos(a) * r, Mathf.Sin(a) * r) - 4f, Mathf.Sin(a) * r),
                    new Vector3(60 + i % 4 * 15, 22 + i % 3 * 8, 50), i, Pal.Hex("9C7A5A"), false);
            }
            // Лагерь
            Props.Yurt(Root, At(9, -7), 210);
            Props.Tent(Root, At(-6, 10), 160, Pal.Canvas);
            Props.Tent(Root, At(-11, 4), 120, Pal.Canvas * 0.95f);
            Props.Campfire(Root, At(1.5f, 2.5f));
            Props.Crates(Root, At(-3, 7), 30, 5, 3);
            Props.Barrel(Root, At(-2, 9.5f), Pal.Wood);
            Props.Barrel(Root, At(-1.2f, 10f), Pal.WoodDark);
            Props.Horse(Root, At(-9, -4), 80, Pal.Hex("7A4A2A"));
            Props.Horse(Root, At(-10, -1.5f), 95, Pal.Hex("3A2A22"));
            Props.Horse(Root, At(14, 6), 200, Pal.Hex("B89870"));
            LP.Beam(Root, Pal.WoodDark, At(-8, -6.5f), At(-8, -6.5f) + Vector3.up * 1.3f, 0.12f);
            LP.Beam(Root, Pal.WoodDark, At(-8, 1f), At(-8, 1f) + Vector3.up * 1.3f, 0.12f);
            LP.Beam(Root, Pal.Canvas, At(-8, -6.5f) + Vector3.up * 1.2f, At(-8, 1f) + Vector3.up * 1.2f, 0.03f);
            Props.Flag(Root, At(4, -3), Pal.Red, 3f);
            // Старый участок
            var old = At(-16, 22);
            LP.Beam(Root, Pal.WoodDark, old + new Vector3(-1, 0, -1), old + Vector3.up * 3f, 0.12f);
            LP.Beam(Root, Pal.WoodDark, old + new Vector3(1, 0, -1), old + Vector3.up * 3f, 0.12f);
            LP.Beam(Root, Pal.WoodDark, old + new Vector3(0, 0, 1.2f), old + Vector3.up * 3f, 0.12f);
            Props.Rocks(Root, old, 8, 2.5f, Pal.Stone, 0.3f, 0.6f, 9, H);
            WorldText.Make(Root, "старый участок", old + new Vector3(0, 3.6f, 0), new Vector3(0, -16, 0), 0.4f, Pal.Cream, 4f).canvas.gameObject.AddComponent<FaceCamera>();

            // Персонажи
            ermek = NPC("Ермек", new Look
            {
                Top = Pal.Hex("6A4A32"), Pants = Pal.Hex("3A2E24"), LongCoat = true, CoatColor = Pal.Hex("5A3E2A"),
                Hat = Hat.Tymak, HatColor = Pal.Hex("4A3A2A"), Mustache = true, Skin = Pal.SkinDark, Height = 0.98f, Build = 1.08f
            }, At(3.5f, 4f), 200);
            inspector = NPC("Инспектор", new Look
            {
                Top = Pal.Hex("2A201A"), Pants = Pal.Hex("222020"), LongCoat = true, CoatColor = Pal.Hex("2B1E17"),
                Hat = Hat.Furazhka, HatColor = Pal.Hex("2C2C30"), Glasses = true, Briefcase = true, Skin = Pal.Hex("D8A888"), Hair = Pal.Hex("5A4A3A")
            }, At(-4.5f, 4.5f), 130, Pose.HandsBack);
            NPC("Табунщик", new Look { Top = Pal.Hex("7A6A4A"), Pants = Pal.Hex("3A3024"), Hat = Hat.Tymak, HatColor = Pal.Hex("5A4630"), Mustache = true, Skin = Pal.SkinDark },
                At(-8.5f, -2.5f), 270);
            NPC("Повар", new Look { Top = Pal.Hex("B8AA88"), Pants = Pal.Hex("4A4030"), Hat = Hat.Takiya, HatColor = Pal.Hex("1E2A3E"), Accent = Pal.Gold, Skin = Pal.SkinDark }, At(0.2f, 4.2f), 160, Pose.Sit);

            // Древний балбал на кургане и необязательные находки
            var balbal = Props.Balbal(Root, At(-19, -8), 150);
            Curio(balbal.gameObject, "Осмотреть каменное изваяние", "Балбал",
                "Балбал — каменное изваяние древних тюрков, VI–VIII века. Такие стоят по всей Сарыарке: степь помнит гораздо больше, чем кажется.");
            Curio(Root.Find("Yurt").gameObject, "Осмотреть юрту", "Юрта",
                "Юрта — разборный дом кочевника. Решётки-кереге, купол из жердей-уыков, войлок сверху. Её ставят за час и увозят на одном верблюде.", 5f);
            Curio(LP.Group("HerdSpot", Root, At(-9.5f, -2.8f)).gameObject, "Посмотреть на лошадей", "Тебеневка",
                "Казахская лошадь неприхотлива: зимой она сама добывает траву из-под снега, разбивая наст копытом. Это называется тебеневка.", 3.2f);

            // Живая степь: ковыль, полынь, цветы, камешки; ветер, пыль, птицы, перекати-поле
            Foliage.Wind(0.24f, 1.25f, new Vector2(1f, 0.35f));
            Foliage.Grow(Root, Vector3.zero, 135f, 7500, H, Flora.Steppe, 11, ground, ClearSpot, 0f, 46000, new Vector3(16, 0, 16), 62f);
            Fx.Motes(Root, new Color(1f, 0.92f, 0.75f, 0.55f), 35f);
            Fx.WindDust(Root, new Color(0.85f, 0.7f, 0.5f, 0.09f), 6f, 4.5f);
            Fx.DustDevil(Root, new Vector3(30, 0, 10), 70f, H, new Color(0.8f, 0.68f, 0.52f, 0.55f), 7);
            Fx.DustDevil(Root, new Vector3(-40, 0, 50), 80f, H, new Color(0.8f, 0.68f, 0.52f, 0.5f), 19);
            Fx.Tumbleweeds(Root, 3, H, 5);
            Fx.Raptors(Root, new Vector3(10, 0, 20), 2, 32f, 3);
            Fx.Flocks(Root, 7, 16f, Pal.Hex("3A3028"));
        }

        /// <summary>Места, где траве расти нельзя: улики, новый участок, костёр, тропа к ним.</summary>
        static bool ClearSpot(float x, float z)
        {
            bool Near(float cx, float cz, float r) => (x - cx) * (x - cx) + (z - cz) * (z - cz) < r * r;
            return Near(22, 12, 2.2f) || Near(42, 16, 2.2f) || Near(28, 44, 3.6f) || Near(50, 34, 4.5f)
                || Near(NewSite.x, NewSite.z + 2.5f, 5f) || Near(1.5f, 2.5f, 1.6f) || Near(-16, 22, 2.5f);
        }

        List<Interactable> BuildClues(out Dictionary<Interactable, string> texts, out Dictionary<Interactable, Vector3> looks)
        {
            var tx = new Dictionary<Interactable, string>();
            var lk = new Dictionary<Interactable, Vector3>();
            texts = tx;
            looks = lk;
            var list = new List<Interactable>();

            var c1 = Props.Outcrop(Root, At(22, 12), Pal.Malachite, 1);
            Add(c1, "Осмотреть камни", "Зелёная корка на камнях — малахит. Медь, выходя к поверхности, окисляется и окрашивает породу в зелёный цвет.");
            var c2 = Props.Outcrop(Root, At(42, 16), Pal.Azurite, 2);
            Add(c2, "Осмотреть камни", "Синие пятна — азурит, ещё один минерал меди. Две разные «подписи» меди рядом — это уже не случайность.");

            var pit = LP.Group("AncientPit", Root, At(28, 44));
            LP.Part(pit, LP.PrismMesh(10, 0.6f), LP.Mat(Pal.Hex("3A2C20")), new Vector3(0, -0.15f, 0), new Vector3(4.5f, 0.4f, 4.5f), new Vector3(180, 0, 0), "Hole");
            Props.Rocks(pit, Vector3.zero, 16, 3.2f, Pal.Stone, 0.4f, 0.9f, 21);
            LP.Beam(pit, Pal.WoodDark, new Vector3(-1.5f, 0.2f, -0.8f), new Vector3(1.2f, 0.4f, 1.1f), 0.15f);
            LP.Rock(pit, Pal.Malachite, new Vector3(0.6f, 0.1f, -0.4f), new Vector3(0.5f, 0.3f, 0.5f), 4);
            Add(pit, "Осмотреть древнюю выработку", "Древняя выработка. Медь в этих местах добывали ещё в древности. Значит, руда выходила к поверхности на большой площади.");

            var layers = LP.Group("Layers", Root, At(50, 34), -30);
            for (int i = 0; i < 6; i++)
            {
                var col = i % 2 == 0 ? Pal.Hex("B9824E") : Pal.Hex("8E5A3A");
                LP.Box(layers, col, new Vector3(0, 0.3f + i * 0.32f, i * 0.45f), new Vector3(7f, 0.3f, 1.2f), new Vector3(-25, 0, 0));
            }
            LP.Box(layers, Pal.Malachite, new Vector3(1.2f, 1.0f, 1.2f), new Vector3(1.2f, 0.12f, 0.6f), new Vector3(-25, 0, 0));
            LP.Solid(layers.GetChild(0).gameObject);
            Add(layers, "Осмотреть пласты", "Слои песчаника наклонены и уходят под степь. Если медь сидит в этих пластах, рудное тело тянется далеко под землёй.");
            return list;

            void Add(Transform t, string prompt, string text)
            {
                var it = Interactable.Add(t.gameObject, prompt, 3.4f, 2.8f);
                it.Ready = false;
                list.Add(it);
                tx[it] = text;
                lk[it] = t.position;
            }
        }

        IEnumerator ClueScene(Interactable it, string text, Vector3 look)
        {
            Control(false);
            Vector3 from = P.transform.position + Vector3.up * 1.6f - (look - P.transform.position).normalized * 1.2f;
            Vector3 dir = (look - P.transform.position);
            dir.y = 0;
            dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            yield return Cam.Move(look - dir * 3.2f + side * 1.4f + Vector3.up * 1.8f, look + Vector3.up * 0.3f, 0.9f);
            P.Body.Pose = Pose.Point;
            Sfx.Play(Sfx.Paper, 0.6f);
            yield return UI.Say("Полевой дневник", text);
            P.Body.Pose = Pose.Stand;
            M.Add(3, 0, 0);
            yield return Cam.Return(0.6f);
            Control(true);
        }

        // ================= МИНИ-ИГРА: БУРЕНИЕ =================
        IEnumerator Drill(Transform pipe, Transform wheel, Vector3 rigPos)
        {
            Control(false);
            yield return Cam.Move(rigPos + new Vector3(-6.5f, 3.2f, -7.5f), rigPos + new Vector3(0, 2.6f, 0), 1f);
            var panel = UI.Panel("Бурение", new Vector2(0.73f, 0.18f), new Vector2(0.97f, 0.86f));
            UIKit.Txt(panel, "Удерживайте ПРОБЕЛ — давление растёт.\nДержите стрелку в зелёной зоне.", 20, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -120), new Vector2(-20, -60));
            var gauge = UIKit.Img(panel, new Color(1, 1, 1, 0.08f), new Vector2(0.08f, 0.08f), new Vector2(0.3f, 0.78f));
            var red = UIKit.Img(gauge.transform, new Color(0.7f, 0.15f, 0.12f, 0.6f), new Vector2(0, 0.8f), Vector2.one);
            var zone = UIKit.Img(gauge.transform, new Color(0.3f, 0.75f, 0.35f, 0.85f), Vector2.zero, Vector2.one);
            var needle = UIKit.Img(gauge.transform, Pal.Cream, new Vector2(-0.2f, 0), new Vector2(1.2f, 0), new Vector2(0, -3), new Vector2(0, 3));
            var depthT = UIKit.Txt(panel, "", 46, Pal.Gold, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0.38f, 0.62f), new Vector2(1, 0.78f), new Vector2(0, 0), new Vector2(-10, 0));
            var layerT = UIKit.Txt(panel, "", 22, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0.38f, 0.5f), new Vector2(1, 0.62f), new Vector2(0, 0), new Vector2(-10, 0));
            var bitsT = UIKit.Txt(panel, "", 24, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0.38f, 0.38f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(-10, 0));
            UIKit.Txt(panel, "НАГРЕВ", 18, Pal.Ochre, TextAnchor.LowerLeft, UIKit.Head, new Vector2(0.38f, 0.26f), new Vector2(1, 0.32f));
            var heatBg = UIKit.Img(panel, new Color(1, 1, 1, 0.1f), new Vector2(0.38f, 0.2f), new Vector2(0.92f, 0.25f));
            var heatFill = UIKit.Img(heatBg.transform, Pal.Red, Vector2.zero, new Vector2(0, 1));
            var hum = Sfx.Loop(Sfx.Hum, 0.0f, null);

            string[] layerNames = { "Суглинок", "Песчаник", "Медистый песчаник" };
            float[] until = { 14f, 36f, 60f };
            float[] centers = { 0.35f, 0.62f, 0.5f };
            float[] widths = { 0.28f, 0.2f, 0.15f };
            float pressure = 0.15f, depth = 0f, heat = 0f, time = 0f;
            int bits = 3;
            bool holdLast = false;
            while (depth < until[2])
            {
                float dt = Time.deltaTime;
                time += dt;
                int L = depth < until[0] ? 0 : depth < until[1] ? 1 : 2;
                var kb = Keyboard.current;
                bool hold = (kb != null && kb.spaceKey.isPressed) || (Mouse.current != null && Mouse.current.leftButton.isPressed);
                if (Dev.Auto) hold = pressure < centers[L] + Mathf.Sin(time * 1.3f) * 0.07f;
                if (hold && !holdLast) Sfx.Play(Sfx.Click, 0.3f);
                holdLast = hold;
                pressure += (hold ? 0.78f : -0.62f) * dt + (Mathf.PerlinNoise(time * 2f, 3f) - 0.5f) * 0.25f * dt;
                pressure = Mathf.Clamp01(pressure);
                float c = centers[L] + Mathf.Sin(time * 1.3f) * 0.07f;
                float half = widths[L] / 2f;
                if (Mathf.Abs(pressure - c) < half)
                {
                    depth += 4.6f * dt;
                    heat = Mathf.Max(0, heat - 0.5f * dt);
                }
                else if (pressure > c + half)
                {
                    depth += 1.2f * dt;
                    heat += (0.45f + (pressure - c - half) * 3f) * dt;
                }
                else heat = Mathf.Max(0, heat - 0.6f * dt);

                if (heat >= 1f)
                {
                    bits--;
                    heat = 0;
                    pressure = 0.05f;
                    Sfx.Play("snap", 1f, 0.05f);
                    Cam.Shake(0.25f, 0.5f);
                    Props.Burst(Root, rigPos + Vector3.up * 0.5f, Pal.Steppe, 30, 0.4f, 3f);
                    M.Add(0, -2, 2);
                    UI.Toast("Бур сломан!", Pal.Red);
                    if (bits <= 0)
                    {
                        hum.volume = 0;
                        yield return UI.Stamp("АЛЬТЕРНАТИВНЫЙ ПУТЬ", Pal.Red, 0.8f);
                        yield return UI.AltCard("Последний бур сломан",
                            "Без буров работы встают. Новые привезут только осенью, инспектор уже пишет отчёт «перспектив нет».\n\n" +
                            "Сатпаев так не поступил бы: давление нужно держать ровно, не «давить» силой. Попробуйте ещё раз.");
                        bits = 3;
                        depth = Mathf.Max(0, depth - 10f);
                    }
                }

                // Визуал
                pipe.Rotate(0, (200f + pressure * 900f) * dt, 0, Space.Self);
                wheel.Rotate(0, 0, (60f + pressure * 300f) * dt, Space.Self);
                hum.volume = 0.12f + pressure * 0.25f;
                hum.pitch = 0.8f + pressure * 0.6f;
                zone.rectTransform.anchorMin = new Vector2(0, Mathf.Clamp01(c - half));
                zone.rectTransform.anchorMax = new Vector2(1, Mathf.Clamp01(c + half));
                needle.rectTransform.anchorMin = new Vector2(-0.2f, pressure);
                needle.rectTransform.anchorMax = new Vector2(1.2f, pressure);
                heatFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(heat), 1);
                depthT.text = Loc.F("{0} м / {1} м", Mathf.FloorToInt(depth), until[2]);
                layerT.text = Loc.F("Слой: {0}", Loc.T(layerNames[L]));
                bitsT.text = Loc.F("Буров: {0}", new string('■', bits) + new string('□', 3 - bits));
                yield return null;
            }
            hum.volume = 0;
            UIManager.Kill(panel);
            M.Add(bits * 2, bits, 0);
            yield return UI.Say("", "Шестьдесят метров. Бур поднимают на поверхность…", false, 2f);
        }
    }
}
