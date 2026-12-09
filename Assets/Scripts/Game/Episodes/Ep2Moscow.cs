using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Phenomenon
{
    /// <summary>Эпизод 2. Москва, 1930: «Закрытая дверь».</summary>
    public class Ep2Moscow : Episode
    {
        static readonly Vector3 In = new Vector3(300, 0, 0); // коридор
        Npc expert, secretary, chairman;

        class Doc
        {
            public string Title, Desc;
            public int Answers = -1; // номер возражения, на которое отвечает
        }

        static readonly Doc[] Docs =
        {
            new Doc { Title = "Подсчёт запасов меди", Desc = "Расчёт по скважинам и выработкам", Answers = 0 },
            new Doc { Title = "Химические анализы руды", Desc = "Содержание меди в пробах", Answers = 1 },
            new Doc { Title = "Образцы руды и керн", Desc = "Камень, который можно потрогать", Answers = 2 },
            new Doc { Title = "Геологическая карта района", Desc = "Выходы руды, копи, пласты", Answers = 3 },
            new Doc { Title = "Газетная заметка", Desc = "«Сказочные богатства степи»" },
            new Doc { Title = "Письмо знакомого", Desc = "Восторженный отзыв о геологе" },
            new Doc { Title = "Черновик расчётов", Desc = "Цифры ещё не перепроверены" },
        };

        static readonly string[] Objections =
        {
            "Джезказган — маленькое пятно на карте. Стоит ли ради него строить комбинат?",
            "Руда там бедная. Плавить её невыгодно.",
            "На бумаге всё гладко. Где доказательства, кроме слов?",
            "Допустим, руда есть. Но степь огромна — где именно её искать?"
        };

        static readonly string[] Answers =
        {
            "Вот подсчёт запасов по скважинам и старым выработкам. Это не пятно — это одно большое месторождение.",
            "Анализы проб показывают: меди достаточно, чтобы выплавка окупилась.",
            "Вот керн с шестидесяти метров. Медь видна невооружённым глазом.",
            "На карте — выходы руды, древние копи и направление пластов. Видно, где бурить дальше."
        };

        public override IEnumerator Run()
        {
            G.EpisodeLabel = "1930 · Москва";
            NewRoot("Ep2_Moscow");
            BuildStreet();
            BuildInterior();
            StreetLight();

            SpawnPlayer(Look.SatpayevWinter(), new Vector3(-6.5f, 0, -38), 0);
            var snow = Props.Particles(P.transform, new Vector3(0, 12, 0), new Vector3(40, 1, 40), new Color(1, 1, 1, 0.9f), 260, 0.08f, 0f, 9f, new Vector3(0.4f, -1.4f, 0), false, true);
            var breath = Fx.Breath(P.Body);
            Control(false);
            yield return UI.TitleCard("Эпизод 2", "1930", "Закрытая дверь", "Москва. Госплан СССР");
            yield return Cam.Drift(new Vector3(4, 9, -55), new Vector3(-2, 4, -46), new Vector3(-5, 2, -20), 4.5f);
            yield return Cam.Return(1f);
            Control(true);
            G.StartCoroutine(UI.Say("", "Москва. Снег, трамваи, очереди. В портфеле — три года работы в степи.", false, 4.5f));

            var entrance = Spot(new Vector3(0, 0, 55.5f), "Войти в здание", 3.4f, 3.6f);
            yield return Reach(entrance, "Дойдите до здания Госплана в конце улицы");
            yield return UI.Fade(1, 0.6f);
            InteriorLight();
            snow.gameObject.SetActive(false);
            if (breath) breath.gameObject.SetActive(false);
            P.Teleport(In + new Vector3(0.8f, 0, 1.2f), 0);
            Cam.Follow(P.transform);
            Sfx.Play("door_open", 0.6f);
            Sfx.Play("door_close", 0.5f);
            yield return UI.Fade(0, 0.8f);

            // Сбор папки
            var table = Spot(In + new Vector3(1.4f, 0, 3.2f), "Собрать папку", 2.2f, 1.8f);
            yield return Reach(table, "Подготовьте папку с документами");
            var chosen = new List<int>();
            yield return FolderGame(chosen);

            // Коридор, очередь, секретарь
            var secSpot = SpotOn(secretary, "Обратиться к секретарю", 2.6f, 2.4f);
            yield return Reach(secSpot, "Пройдите по коридору к приёмной");
            yield return Talk(secretary,
                "Секретарь|Приём на сегодня окончен, товарищ. Записывайтесь на следующую неделю.",
                "Сатпаев|Я приехал из Казахстана. У меня расчёты, которые нельзя отложить ещё на год.",
                "Секретарь|…Все так говорят. Ждите здесь. Узнаю.");
            Control(false);
            yield return UI.Say("", "Дверь закрыта. Очередь молчит. Минуты тянутся, как степная дорога.", false, 3f);
            yield return Wait(2.5f);
            yield return Lines("Секретарь|Проходите. У вас десять минут.");
            yield return UI.Fade(1, 0.5f);
            P.Teleport(In + new Vector3(0, 0, 47.5f), 0);
            yield return UI.Fade(0, 0.6f);

            // Поединок доводов
            yield return Duel(chosen);

            // Решение
            yield return Cam.TwoShot(P.transform, expert.transform);
            yield return Lines("Эксперт|Цифры у вас осторожные, товарищ Сатпаев. Напишите «вдвое больше» — и средства найдутся быстрее.");
            yield return G.Decide("Эксперт предлагает «округлить» запасы. Что ответить?",
                new Option
                {
                    Title = "Смириться с отказом",
                    Cost = "Без шума вернуться в степь и год копить данные. Никто не пострадает, но время уйдёт.",
                    AltTitle = "Год превращается в пять",
                    AltText = "Сатпаев возвращается ни с чем. Разведку урезают, геологов переводят на другие объекты. " +
                              "Когда о Джезказгане вспомнят снова, часть материалов уже будет потеряна."
                },
                new Option
                {
                    Title = "Преувеличить цифры ради поддержки",
                    Cost = "Деньги дадут сейчас. Но через пару лет цифры проверят бурением.",
                    AltTitle = "Цифры не сошлись",
                    AltText = "Средства выделены быстро. Но проверка находит меньше обещанного. Доверие к геологу потеряно, проект закрыт, " +
                              "а автора завышенных цифр обвиняют во «вредительстве» — в те годы это могло стоить свободы."
                },
                new Option
                {
                    Title = "Отстаивать проверенные данные",
                    Cost = "Медленнее и рискованнее: могут не дать ничего. Зато каждой цифре можно верить.",
                    Historical = true, Delo = 10, Team = 2, Danger = 5
                });
            yield return Lines(
                "Сатпаев|Я не буду писать «вдвое». Я напишу то, что проверено. А проверенного здесь — на целый комбинат.",
                "Председатель Госплана выслушал молодого геолога до конца. Работы на Джезказгане продолжились. Впереди — ещё годы споров, но первая закрытая дверь открылась.");
            yield return G.ShowFact(Facts.Ep2);
            yield return UI.Fade(1, 1.2f);
        }

        void StreetLight()
        {
            A.Outdoor(Pal.Hex("C9D4E0"), 0.55f, 25f, 160f, Pal.Hex("8C99A8"), Pal.Hex("8A8E94"), 0.9f, 0.9f,
                Pal.Hex("9AA6B4"), Pal.Hex("7E8792"), Pal.Hex("6A6E74"), Pal.Hex("B9C2CC"), 15f, 120f);
            A.Clouds(0.85f, Pal.Hex("C8CED6"), Pal.Hex("7A828C"), 1.6f, 0.004f);
            A.Grade(-25, 10, new Color(0.92f, 0.96f, 1f), 0.35f);
            Sfx.Loop(Sfx.Wind, 0.35f);
            Sfx.Loop("city", 0.4f);
            Steps.Surface = "snow";
            SfxScatter.Add(Root, 9f, 18f, 30f, 0.35f, "crow");
            SfxScatter.Add(Root, 14f, 26f, 35f, 0.45f, "tram_bell", "klaxon");
        }

        void InteriorLight()
        {
            A.Indoor(Pal.Hex("1A1814"), Pal.Hex("6A6253"), 0.4f, Pal.Hex("C9D4E0"), new Vector3(30, 120, 0), 70f);
            A.Grade(-10, 10, new Color(1f, 0.95f, 0.85f), 0.38f);
            Sfx.StopLoops();
            Sfx.Loop(Sfx.Room, 0.25f);
            Sfx.Loop("typewriter", 0.12f);
            Sfx.Loop("clock", 0.14f);
            Steps.Surface = "wood";
            SfxScatter.Add(Root, 25f, 45f, 12f, 0.2f, "phone");
        }

        // ================= УЛИЦА =================
        void BuildStreet()
        {
            Props.Ground(Root, 220f, 44, Pal.Snow, (x, z) => Mathf.Abs(x) < 9 ? 0 : (Mathf.PerlinNoise(x * 0.1f, z * 0.1f) - 0.5f) * 0.3f);
            LP.Box(Root, Pal.Hex("5A5A5E"), new Vector3(0, 0.01f, 5), new Vector3(10, 0.04f, 130));
            for (float z = -58; z < 70; z += 3.5f)
                LP.Box(Root, Color.Lerp(Pal.Snow, Pal.Hex("5A5A5E"), Random.Range(0.25f, 0.55f)), new Vector3(Random.Range(-4f, 4f), 0.035f, z), new Vector3(Random.Range(0.5f, 1.6f), 0.02f, Random.Range(0.3f, 0.9f)), new Vector3(0, Random.Range(-35f, 35f), 0));
            foreach (var sx in new[] { -1f, 1f })
            {
                LP.Box(Root, Pal.Hex("8A8A8C"), new Vector3(sx * 7.5f, 0.1f, 5), new Vector3(5, 0.2f, 130));
                LP.Box(Root, Pal.Snow, new Vector3(sx * 9.2f, 0.35f, 5), new Vector3(1.2f, 0.5f, 130));
            }
            LP.Box(Root, Pal.Steel, new Vector3(1.3f, 0.06f, 5), new Vector3(0.1f, 0.06f, 130));
            LP.Box(Root, Pal.Steel, new Vector3(2.7f, 0.06f, 5), new Vector3(0.1f, 0.06f, 130));
            LP.Beam(Root, Pal.Ink, new Vector3(2f, 5.6f, -60), new Vector3(2f, 5.6f, 70), 0.03f);

            Color[] walls = { Pal.PlasterYellow, Pal.Hex("C9A27A"), Pal.Hex("A8ACB0"), Pal.Hex("D8C9A8"), Pal.Brick, Pal.Hex("B8B0A0") };
            // вывески первых этажей — Москва 1930-го (оставлены по-русски, как на улице того времени)
            string[] shops = { "ХЛЕБ", "МОССЕЛЬПРОМ", "АПТЕКА", "ПАРИКМАХЕРСКАЯ", "КНИГИ", "ЧАЙНАЯ", "ГАСТРОНОМ", "ОБУВЬ", "ТАБАК", "МОЛОКО" };
            Color[] boards = { Pal.Hex("1E2A24"), Pal.Hex("5A1E1A"), Pal.Hex("1E2430"), Pal.Ink };
            int shop = 0;
            float z0 = -50;
            int i = 0;
            while (z0 < 48)
            {
                float w = Random.Range(14f, 22f);
                foreach (var sx in new[] { -1f, 1f })
                {
                    int floors = 4 + (i * 7 + (sx > 0 ? 3 : 0)) % 4;
                    Props.Building(Root, new Vector3(sx * 16f, 0, z0 + w / 2f), sx < 0 ? 90 : -90, w - 0.6f, 10f, floors, walls[(i + (sx > 0 ? 2 : 0)) % walls.Length], Pal.Cream, i % 2 == 0);
                    // печные трубы: Москва 1930-го топится дровами и углём
                    if ((i + (sx > 0 ? 1 : 0)) % 2 == 0)
                        Fx.RoofSmoke(Root, new Vector3(sx * 18.5f, floors * 3.2f + 1.5f, z0 + w * 0.3f), Pal.Brick, new Color(0.26f, 0.25f, 0.26f, 0.62f));
                    if ((i * 3 + (sx > 0 ? 1 : 0)) % 3 != 2)
                    {
                        float bw = Mathf.Min(w - 5f, 7f), bz = z0 + w * (sx < 0 ? 0.62f : 0.4f);
                        var bc = boards[shop % boards.Length];
                        LP.Box(Root, bc, new Vector3(sx * 10.93f, 4.0f, bz), new Vector3(0.1f, 0.78f, bw));
                        LP.Box(Root, Pal.Gold, new Vector3(sx * 10.95f, 4.0f, bz), new Vector3(0.06f, 0.86f, bw + 0.1f));
                        LP.Box(Root, bc, new Vector3(sx * 10.9f, 4.0f, bz), new Vector3(0.06f, 0.72f, bw - 0.06f));
                        WorldText.Make(Root, shops[shop % shops.Length], new Vector3(sx * 10.84f, 4.0f, bz), new Vector3(0, sx < 0 ? -90 : 90, 0), 0.5f, Pal.Cream, bw - 0.4f, true);
                        shop++;
                    }
                }
                z0 += w;
                i++;
            }
            // Госплан
            var gp = Props.Building(Root, new Vector3(0, 0, 66f), 180, 34f, 14f, 6, Pal.Hex("9E9A92"), Pal.Hex("D8D2C4"), true);
            Props.Door(Root, new Vector3(0, 0.2f, 58.92f), 180, Pal.Hex("3A3430"), Pal.WoodDark);
            LP.Box(Root, Pal.Hex("D8D2C4"), new Vector3(0, 0.1f, 57.5f), new Vector3(8, 0.2f, 3));
            LP.Box(Root, Pal.Ink, new Vector3(0, 4.3f, 58.85f), new Vector3(9, 1.1f, 0.1f));
            WorldText.Make(Root, "ГОСПЛАН СССР", new Vector3(0, 4.3f, 58.78f), Vector3.zero, 0.75f, Pal.Gold, 9f, true);
            Props.Flag(Root, new Vector3(-6, 0, 58.6f), Pal.Red, 6f);
            Props.Flag(Root, new Vector3(6, 0, 58.6f), Pal.Red, 6f);

            var p5 = Props.Poster(Root, new Vector3(-10.9f, 2.4f, -20f), -90, Pal.Red, Pal.Ink, 1, "ПЯТИЛЕТКУ — В ЧЕТЫРЕ ГОДА!");
            Curio(LP.Group("PosterSpot", Root, new Vector3(-8.6f, 0.2f, -20f)).gameObject, "Прочитать плакат", "Первая пятилетка",
                "Лозунг первой пятилетки, 1928–1932. Страна строит заводы и электростанции — и ей нужны медь, уголь и сталь. Медь Джезказгана могла бы стать её частью.", 3.2f);
            Curio(LP.Group("TramSpot", Root, new Vector3(-6.2f, 0.2f, -2f)).gameObject, "Посмотреть на трамвай", "Московский трамвай",
                "В 1930 году трамвай — главный транспорт Москвы, вагоны переполнены с утра до ночи. Метро только проектируют: первая линия откроется в 1935-м.", 3.2f);
            Props.Poster(Root, new Vector3(10.9f, 2.4f, 8f), 90, Pal.Hex("1E2A3E"), Pal.Red, 4, "ИНДУСТРИАЛИЗАЦИЯ");
            for (float z = -45; z < 56; z += 12)
            {
                Props.StreetLamp(Root, new Vector3(-9.6f, 0, z), false);
                Props.StreetLamp(Root, new Vector3(9.6f, 0, z + 6), false).localRotation = Quaternion.Euler(0, 180, 0);
            }
            var tram = Props.Tram(Root, new Vector3(2f, 0, -40), 0);
            var sh = tram.gameObject.AddComponent<Shuttle>();
            sh.From = new Vector3(2f, 0, -60);
            sh.To = new Vector3(2f, 0, 50);
            sh.Speed = 6f;
            sh.Sound = Sfx.Bell;
            // извозчики: в 1930-м по зимней Москве ещё больше саней, чем автомобилей
            var s1 = Props.Sleigh(Root, new Vector3(-3.2f, 0.02f, -30f), 0, Pal.Hex("5A3A26"), Pal.Hex("2E3A2E"), 0).GetComponent<SleighRun>();
            s1.Offset = 0.1f; s1.Speed = 3.6f;
            var s2 = Props.Sleigh(Root, new Vector3(4.2f, 0.02f, 20f), 180, Pal.Hex("2A2420"), Pal.Hex("4A2A22"), 1).GetComponent<SleighRun>();
            s2.Offset = 0.58f; s2.Speed = 3.1f;

            Look[] people =
            {
                new Look { LongCoat = true, CoatColor = Pal.Hex("3A3A40"), Hat = Hat.Ushanka, HatColor = Pal.Hex("4A3A2A"), Briefcase = true },
                new Look { LongCoat = true, CoatColor = Pal.Hex("5A3A2A"), Skirt = true, Pants = Pal.Hex("3A2A2A"), Hat = Hat.Kerchief, Accent = Pal.Hex("B8AA90"), LongHair = true },
                new Look { LongCoat = true, CoatColor = Pal.Hex("2A2E36"), Hat = Hat.Fedora, HatColor = Pal.Ink, Accent = Pal.Ink },
                new Look { Top = Pal.Hex("4A4A3A"), Pants = Pal.Hex("2A2A2A"), Hat = Hat.FieldCap, HatColor = Pal.Hex("3A3A3A") },
            };
            for (int k = 0; k < 8; k++)
            {
                float sx = k % 2 == 0 ? -7.2f : 7.6f;
                float zs = -45 + k * 12;
                var n = NPC("Прохожий", people[k % people.Length], new Vector3(sx, 0.2f, zs), 0);
                n.Path = new[] { new Vector3(sx, 0.2f, -48f), new Vector3(sx + 0.4f, 0.2f, 54f) };
                n.PathSpeed = 1.1f + (k % 3) * 0.25f;
                Fx.Breath(n.Body);
            }
        }

        // ================= ИНТЕРЬЕР =================
        void BuildInterior()
        {
            float len = 40f;
            Props.Corridor(Root, In, len, Pal.WallGreen, Pal.Plaster, Pal.Hex("5A3A26"), true, 6,
                new[] { "ОТДЕЛ ЦВЕТНЫХ МЕТАЛЛОВ", "СЕКТОР ЭНЕРГЕТИКИ", "ПЛАНОВЫЙ ОТДЕЛ", "СЕКТОР ТРАНСПОРТА", "СТАТИСТИКА", "АРХИВ" });
            // Торцевая стена с дверью в кабинет
            LP.Solid(LP.Box(Root, Pal.Plaster, In + new Vector3(-1.45f, 1.9f, len + 1.1f), new Vector3(1.3f, 3.8f, 0.2f)));
            LP.Solid(LP.Box(Root, Pal.Plaster, In + new Vector3(1.45f, 1.9f, len + 1.1f), new Vector3(1.3f, 3.8f, 0.2f)));
            LP.Box(Root, Pal.Plaster, In + new Vector3(0, 3.2f, len + 1.1f), new Vector3(1.6f, 1.2f, 0.2f));
            var blocker = LP.Solid(LP.Box(Root, Pal.WoodDark, In + new Vector3(0, 1.25f, len + 1.1f), new Vector3(1.6f, 2.5f, 0.15f)));
            LP.Box(Root, Pal.Ink, In + new Vector3(0, 2.75f, len + 0.98f), new Vector3(1.2f, 0.25f, 0.02f));
            WorldText.Make(Root, "ПРЕДСЕДАТЕЛЬ", In + new Vector3(0, 2.75f, len + 0.96f), Vector3.zero, 0.12f, Pal.Gold, 1.1f);

            // Стол для папки
            var t = LP.Box(Root, Pal.Wood, In + new Vector3(1.5f, 0.75f, 3.2f), new Vector3(0.9f, 0.06f, 1.4f));
            LP.Solid(t);
            LP.Box(Root, Pal.WoodDark, In + new Vector3(1.5f, 0.37f, 3.2f), new Vector3(0.8f, 0.74f, 1.3f));
            Props.Folder(Root, In + new Vector3(1.5f, 0.8f, 3.0f), 10, Pal.PaperDark);
            LP.Box(Root, Pal.Cream, In + new Vector3(1.45f, 0.785f, 3.55f), new Vector3(0.3f, 0.01f, 0.4f), new Vector3(0, -12, 0));

            // Очередь
            Look[] q =
            {
                new Look { Top = Pal.Hex("3A3A40"), Pants = Pal.Hex("2A2A30"), Tie = true, Briefcase = true, Glasses = true },
                new Look { Top = Pal.Hex("4A4236"), Pants = Pal.Hex("2E2A26"), Mustache = true, Briefcase = true },
                new Look { Top = Pal.Hex("5A4A3A"), Skirt = true, Pants = Pal.Hex("3A2E26"), LongHair = true, Hair = Pal.Hex("4A2E1E") },
                new Look { Top = Pal.Hex("2C3440"), Pants = Pal.Hex("22262C"), Tie = true, Bald = true, Briefcase = true },
                new Look { Top = Pal.Hex("5E5A4A"), Pants = Pal.Hex("3A382E"), Beard = true, Hair = Pal.GreyHair },
            };
            for (int i = 0; i < 4; i++)
            {
                Props.Bench(Root, In + new Vector3(-1.75f, 0, 10 + i * 6f), 90, Pal.WoodDark);
                var n = NPC("Посетитель", q[i % q.Length], In + new Vector3(-1.55f, 0, 9.6f + i * 6f), 90, Pose.Sit);
                n.HeadOnly = true;
                var n2 = NPC("Посетитель", q[(i + 2) % q.Length], In + new Vector3(-1.55f, 0, 10.5f + i * 6f), 90, Pose.Sit);
                n2.HeadOnly = true;
            }
            for (int i = 0; i < 4; i++)
            {
                var n = NPC("Посетитель", q[(i + 1) % q.Length], In + new Vector3(1.2f, 0, 30f + i * 1.6f), 0);
                n.HeadOnly = true;
            }
            secretary = NPC("Секретарь", new Look { Top = Pal.Hex("3A3A44"), Skirt = true, Pants = Pal.Hex("2A2A30"), LongHair = true, Hair = Pal.Hex("3A2618"), Glasses = true },
                In + new Vector3(-1.2f, 0, 37.5f), 90);
            LP.Solid(LP.Box(Root, Pal.WoodDark, In + new Vector3(-1.5f, 0.4f, 38.6f), new Vector3(1.1f, 0.8f, 1.6f)));
            Props.Phone(Root, In + new Vector3(-1.5f, 0.8f, 38.3f), 90);

            // Кабинет председателя (за дверью)
            var room = LP.Group("Cabinet", Root, In + new Vector3(0, 0, 46f));
            Props.Floor(room, new Vector3(0, 0, 2), new Vector2(9, 10), Pal.Hex("4A3020"));
            LP.Box(room, Pal.Hex("2E3530"), new Vector3(0, 4.1f, 2), new Vector3(9, 0.2f, 10));
            LP.Solid(LP.Box(room, Pal.Hex("6A5A48"), new Vector3(0, 2, 7.1f), new Vector3(9, 4, 0.2f)));
            LP.Solid(LP.Box(room, Pal.Hex("6A5A48"), new Vector3(-4.6f, 2, 2), new Vector3(0.2f, 4, 10)));
            LP.Solid(LP.Box(room, Pal.Hex("6A5A48"), new Vector3(4.6f, 2, 2), new Vector3(0.2f, 4, 10)));
            LP.Solid(LP.Box(room, Pal.Hex("6A5A48"), new Vector3(0, 2, -3.1f), new Vector3(9, 4, 0.2f)));
            LP.Box(room, Pal.Hex("C9D4E0"), new Vector3(4.48f, 2.2f, 3.5f), new Vector3(0.04f, 2.2f, 1.6f)).GetComponent<MeshRenderer>().sharedMaterial = LP.Glow(Pal.Hex("C9D4E0"), 1.2f);
            Props.Desk(room, new Vector3(0, 0, 4.2f), 180, Pal.Hex("4A2E1E"));
            Props.GreenLamp(room, new Vector3(-0.6f, 0.8f, 4.4f), 180, 1.8f);
            Props.Bookshelf(room, new Vector3(-3.2f, 0, 6.8f), 180, 2f, 6, 3);
            Props.Bookshelf(room, new Vector3(2.6f, 0, 6.8f), 180, 2f, 6, 4);
            var map = Props.WallMap(room, new Vector3(0, 2.4f, 6.95f), 0, 2.6f, false, out _);
            Sets.LabelOldMap(map, 2.6f);
            Props.PointLight(room, new Vector3(0, 3.5f, 2), Pal.LightWarm, 10, 1.2f);
            expert = NPC("Эксперт", new Look { Top = Pal.Hex("3E4048"), Pants = Pal.Hex("2E3036"), Tie = true, Glasses = true, Bald = true, Skin = Pal.Hex("D8A888") },
                room.TransformPoint(new Vector3(0.3f, 0, 4.9f)), 180);
            chairman = NPC("Председатель", new Look { Top = Pal.Hex("4A4A4A"), Pants = Pal.Hex("333333"), Tie = true, Glasses = true, Beard = true, Hair = Pal.GreyHair, Skin = Pal.Hex("D8A888") },
                room.TransformPoint(new Vector3(3.6f, 0, 3.4f)), 90, Pose.HandsBack);
            chairman.FacePlayer = false;
            chairman.HeadOnly = true;
        }

        // ================= МИНИ-ИГРА: ПАПКА =================
        IEnumerator FolderGame(List<int> chosen)
        {
            Control(false);
            const int Cap = 4;
            var panel = UI.Panel("Соберите папку для Госплана", new Vector2(0.12f, 0.1f), new Vector2(0.88f, 0.9f), true);
            UIKit.Txt(panel, Loc.F("В папку помещается {0} документа. Слабые бумаги лишь занимают место — выбирайте то, что можно проверить.", Cap),
                22, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -100), new Vector2(-26, -58));
            var sel = new bool[Docs.Length];
            var btns = new Button[Docs.Length];
            var counter = UIKit.Txt(panel, "", 28, Pal.Gold, TextAnchor.MiddleLeft, UIKit.Head, new Vector2(0, 0), new Vector2(0.5f, 0), new Vector2(30, 20), new Vector2(0, 80));
            bool done = false;
            Button ok = null;

            System.Action refresh = null;
            refresh = () =>
            {
                int n = 0;
                for (int i = 0; i < sel.Length; i++)
                {
                    if (sel[i]) n++;
                    btns[i].GetComponent<Image>().color = sel[i] ? Pal.Gold : Pal.Cream;
                }
                counter.text = Loc.F("В папке: {0} / {1}", n, Cap);
                ok.interactable = n > 0;
            };
            for (int i = 0; i < Docs.Length; i++)
            {
                int idx = i;
                int col = i % 2, row = i / 2;
                float x0 = 0.03f + col * 0.485f, y1 = 0.84f - row * 0.17f;
                btns[i] = UIKit.Btn(panel, "<b>" + Loc.T(Docs[i].Title) + "</b>\n<size=20>" + Loc.T(Docs[i].Desc) + "</size>", 28, () =>
                {
                    int n = 0;
                    foreach (var s in sel) if (s) n++;
                    if (!sel[idx] && n >= Cap) { UI.Toast("Папка полна", Pal.Red); return; }
                    sel[idx] = !sel[idx];
                    Sfx.Play(Sfx.Paper, 0.6f);
                    refresh();
                }, new Vector2(x0, y1 - 0.15f), new Vector2(x0 + 0.47f, y1), default, default, Pal.Cream, Pal.Ink, TextAnchor.MiddleLeft);
            }
            ok = UIKit.Btn(panel, "ЗАКРЫТЬ ПАПКУ  ▶", 26, () => done = true, new Vector2(0.62f, 0), new Vector2(0.97f, 0), new Vector2(0, 20), new Vector2(0, 80), Pal.Red, Pal.Cream);
            refresh();
            while (!done) yield return null;
            for (int i = 0; i < sel.Length; i++) if (sel[i]) chosen.Add(i);
            UIManager.Kill(panel);
            int strong = 0;
            foreach (var c in chosen) if (Docs[c].Answers >= 0) strong++;
            yield return UI.Say("Сатпаев", strong >= 4 ? "Расчёт, анализы, образцы, карта. С этим не стыдно войти в любой кабинет."
                : strong >= 2 ? "Кажется, всё нужное здесь… или почти всё." : "Бумаг много. Хватит ли доказательств?");
            Control(true);
        }

        // ================= МИНИ-ИГРА: ПОЕДИНОК ДОВОДОВ =================
        IEnumerator Duel(List<int> chosen)
        {
            Control(false);
            P.transform.rotation = Quaternion.LookRotation(expert.transform.position - P.transform.position);
            yield return Cam.TwoShot(P.transform, expert.transform);
            yield return Lines("Эксперт|Садитесь, товарищ Сатпаев. Председатель вас послушает. А я задам вопросы — у нас их много.");
            int won = 0;
            for (int o = 0; o < Objections.Length; o++)
            {
                yield return UI.Say("Эксперт", Objections[o]);
                int pick = -2;
                var panel = UI.Panel("Ваш довод", new Vector2(0.18f, 0.3f), new Vector2(0.82f, 0.82f));
                UIKit.Txt(panel, "«" + Loc.T(Objections[o]) + "»", 26, Pal.Cream, TextAnchor.UpperLeft, UIKit.Head, new Vector2(0, 1), new Vector2(1, 1), new Vector2(26, -130), new Vector2(-26, -60));
                int count = chosen.Count;
                for (int i = 0; i < count; i++)
                {
                    int di = chosen[i];
                    float y1 = 0.7f - i * (0.62f / Mathf.Max(4, count));
                    UIKit.Btn(panel, Docs[di].Title, 26, () => pick = di, new Vector2(0.05f, y1 - 0.62f / Mathf.Max(4, count) + 0.015f), new Vector2(0.95f, y1 - 0.015f),
                        default, default, Pal.Cream, Pal.Ink, TextAnchor.MiddleLeft);
                }
                UIKit.Btn(panel, "Промолчать", 22, () => pick = -1, new Vector2(0.7f, 0), new Vector2(0.95f, 0), new Vector2(0, 14), new Vector2(0, 56), Pal.PaperDark, Pal.Ink);
                UIManager.CursorFree(true);
                UI.Block(true);
                while (pick == -2) yield return null;
                UI.Block(false);
                UIManager.Kill(panel);
                if (pick >= 0 && Docs[pick].Answers == o)
                {
                    won++;
                    P.Body.Pose = Pose.Point;
                    yield return UI.Say("Сатпаев", Answers[o]);
                    P.Body.Pose = Pose.Stand;
                    UI.Toast("Довод принят", Pal.Hex("8FCB86"));
                    M.Add(6, 0, 0);
                }
                else
                {
                    string need = "";
                    foreach (var d in Docs) if (d.Answers == o) need = d.Title;
                    yield return UI.Say("Эксперт", pick < 0 ? "Молчите? Значит, ответа нет." : "Этот документ не отвечает на мой вопрос.");
                    UI.Toast(Loc.F("Нужен был документ: «{0}»", Loc.T(need)), Pal.Gold);
                    yield return UI.Say("Полевой дневник", "Довод должен отвечать именно на возражение. Нужный документ — в подсказке слева вверху.");
                    M.Add(-3, 0, 4);
                }
            }
            yield return UI.Say("", won >= 3 ? "Председатель, стоявший у окна, оборачивается и впервые смотрит прямо на вас."
                : "В кабинете повисла пауза. Председатель у окна молчит.", true);
            chairman.FacePlayer = true;
            chairman.HeadOnly = false;
            chairman.Body.Pose = Pose.Stand;
        }
    }
}
