using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Phenomenon
{
    public class OfficeSet
    {
        public Transform Root, Map, DeskRoot;
        public Renderer MapR;
        public Light Lamp;
        public Vector3 DeskTop;   // мировая точка на столе
        public float MapWidth;
        public Light Lightning;
    }

    /// <summary>Повторяющиеся декорации: кабинет 1951 года с картой.</summary>
    public static class Sets
    {
        public static OfficeSet Office(Transform parent, Vector3 origin, bool rain = true)
        {
            var r = new OfficeSet();
            var t = LP.Group("Office", parent, origin);
            r.Root = t;
            Color low = Pal.Hex("3A281D"), high = Pal.Hex("46584C"), floor = Pal.Hex("3A271C");
            float W = 7f, D = 6f, H = 3.6f;
            Props.Floor(t, Vector3.zero, new Vector2(W, D), floor);
            for (float x = -W / 2f + 0.3f; x < W / 2f; x += 0.6f)
                LP.Box(t, Color.Lerp(floor, Color.black, 0.25f), new Vector3(x, 0.002f, 0), new Vector3(0.02f, 0.004f, D));
            LP.Box(t, Pal.Hex("2E3530"), new Vector3(0, H + 0.1f, 0), new Vector3(W, 0.2f, D));
            // Задняя стена
            LP.Solid(LP.Box(t, low, new Vector3(0, 0.6f, D / 2f + 0.1f), new Vector3(W, 1.2f, 0.2f)));
            LP.Solid(LP.Box(t, high, new Vector3(0, 1.2f + (H - 1.2f) / 2f, D / 2f + 0.1f), new Vector3(W, H - 1.2f, 0.2f)));
            // Правая и передняя
            LP.Solid(LP.Box(t, low, new Vector3(W / 2f + 0.1f, 0.6f, 0), new Vector3(0.2f, 1.2f, D)));
            LP.Solid(LP.Box(t, high, new Vector3(W / 2f + 0.1f, 1.2f + (H - 1.2f) / 2f, 0), new Vector3(0.2f, H - 1.2f, D)));
            LP.Solid(LP.Box(t, high, new Vector3(0, H / 2f, -D / 2f - 0.1f), new Vector3(W, H, 0.2f)));
            // Левая стена с окном (окно z∈[-0.6,1.4], y∈[1,2.8])
            float lx = -W / 2f - 0.1f;
            LP.Solid(LP.Box(t, high, new Vector3(lx, H / 2f, (-D / 2f + -0.6f) / 2f), new Vector3(0.2f, H, -0.6f + D / 2f)));
            LP.Solid(LP.Box(t, high, new Vector3(lx, H / 2f, (1.4f + D / 2f) / 2f), new Vector3(0.2f, H, D / 2f - 1.4f)));
            LP.Solid(LP.Box(t, low, new Vector3(lx, 0.5f, 0.4f), new Vector3(0.2f, 1f, 2f)));
            LP.Box(t, high, new Vector3(lx, 3.2f, 0.4f), new Vector3(0.2f, 0.8f, 2f));
            LP.Box(t, Pal.Hex("1B2A3A"), new Vector3(lx - 0.05f, 1.9f, 0.4f), new Vector3(0.04f, 1.8f, 2f));
            LP.Box(t, Pal.Wood, new Vector3(lx + 0.06f, 1.9f, 0.4f), new Vector3(0.05f, 1.8f, 0.06f));
            LP.Box(t, Pal.Wood, new Vector3(lx + 0.06f, 1.9f, 0.4f), new Vector3(0.05f, 0.06f, 2f));
            LP.Box(t, Pal.Wood, new Vector3(lx + 0.15f, 0.98f, 0.4f), new Vector3(0.3f, 0.05f, 2.1f));
            if (rain)
            {
                Props.Particles(t, new Vector3(lx - 1.2f, 4.5f, 0.4f), new Vector3(1.5f, 0.1f, 4f), new Color(0.6f, 0.7f, 0.85f, 0.5f), 220, 0.03f, 0f, 0.7f, new Vector3(0.5f, -11f, 0), true);
                var lg = new GameObject("Lightning");
                lg.transform.SetParent(t, false);
                lg.transform.localPosition = new Vector3(lx - 2f, 2.5f, 0.4f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = 90;
                l.range = 14;
                l.intensity = 0;
                l.color = new Color(0.75f, 0.85f, 1f);
                lg.transform.localRotation = Quaternion.Euler(0, 90, 0);
                r.Lightning = l;
            }

            // Стол, лампа, бумаги
            r.DeskRoot = Props.Desk(t, new Vector3(0, 0, 0.9f), 180, Pal.Hex("5A3A26"));
            Props.Chair(t, new Vector3(0, 0, 1.75f), 180, Pal.Hex("4A2E1E"));
            r.Lamp = Props.GreenLamp(t, new Vector3(-0.62f, 0.8f, 1.12f), 180);
            Props.Phone(t, new Vector3(0.7f, 0.8f, 1.1f), 200);
            // Стакан чая в подстаканнике — пар поднимается в свете лампы
            var tea = LP.Group("Tea", t, new Vector3(0.62f, 0.81f, 0.72f));
            LP.Cyl(tea, Pal.Hex("B8B2A4"), new Vector3(0, 0.045f, 0), new Vector3(0.085f, 0.09f, 0.085f), 8, 1.1f);
            LP.Cyl(tea, Pal.Hex("7A2E0E"), new Vector3(0, 0.07f, 0), new Vector3(0.07f, 0.13f, 0.07f), 8);
            LP.Box(tea, Pal.Hex("B8B2A4"), new Vector3(0.055f, 0.06f, 0), new Vector3(0.02f, 0.07f, 0.012f));
            LP.Cyl(tea, Pal.Hex("D8D4CC"), new Vector3(-0.02f, 0.15f, 0.01f), new Vector3(0.006f, 0.12f, 0.006f), 4, 1f, new Vector3(0, 0, 18));
            Fx.SmokeColumn(tea, new Vector3(0, 0.15f, 0), new Color(1f, 1f, 1f, 0.12f), 2.5f, 0.05f, 0.1f, 0.05f);
            LP.Box(t, Pal.Cream, new Vector3(0.25f, 0.815f, 0.95f), new Vector3(0.3f, 0.01f, 0.42f), new Vector3(0, 12, 0));
            LP.Box(t, Pal.Cream * 0.95f, new Vector3(0.32f, 0.825f, 0.9f), new Vector3(0.3f, 0.01f, 0.42f), new Vector3(0, -8, 0));
            LP.Cyl(t, Pal.Ink, new Vector3(-0.2f, 0.84f, 1.25f), new Vector3(0.08f, 0.08f, 0.08f), 6);
            r.DeskTop = t.TransformPoint(new Vector3(0, 0.81f, 0.75f));

            // Карта
            r.MapWidth = 3.4f;
            r.Map = Props.WallMap(t, new Vector3(0, 2.2f, D / 2f - 0.02f), 0, r.MapWidth, false, out r.MapR);
            LabelOldMap(r.Map, r.MapWidth);

            Props.Bookshelf(t, new Vector3(2.7f, 0, D / 2f - 0.25f), 180, 1.3f, 5, 11);
            Props.Bookshelf(t, new Vector3(W / 2f - 0.25f, 0, -1.2f), -90, 1.6f, 5, 12);
            Props.Door(t, new Vector3(W / 2f - 0.02f, 0, 1.7f), -90, Pal.WoodDark, Pal.Wood);
            // Вешалка с пальто
            var rack = LP.Group("CoatRack", t, new Vector3(-2.8f, 0, 2.5f));
            LP.Cyl(rack, Pal.WoodDark, new Vector3(0, 0.9f, 0), new Vector3(0.06f, 1.8f, 0.06f), 6);
            LP.Cyl(rack, Pal.Coat, new Vector3(0.1f, 1.2f, 0), new Vector3(0.4f, 0.9f, 0.3f), 6, 0.6f);
            LP.Cyl(rack, Pal.Hex("242120"), new Vector3(0, 1.85f, 0), new Vector3(0.3f, 0.12f, 0.3f), 8);
            return r;
        }

        public static void LabelOldMap(Transform map, float width)
        {
            Label(map, width, 67.7f, 47.8f, "Джезказган", 0.4f, -0.08f);
            Label(map, width, 67.05f, 48.07f, "Жезды", -0.38f, 0.05f);
            Label(map, width, 76.9f, 43.25f, "Алма-Ата", 0f, -0.08f);
            Label(map, width, 73.1f, 49.8f, "Караганда", 0.38f, 0.06f);
            Label(map, width, 71.45f, 51.17f, "Акмолинск", 0f, 0.08f);
            Label(map, width, 75.7f, 50.8f, "Баянаул", 0.3f, 0.07f);
            WorldText.Make(map, "← в Москву", MapPoint(width, 47.5f, 54.5f), Vector3.zero, 0.07f, Pal.DarkRed, 0.6f);
            WorldText.Make(map, "КАЗАХСКАЯ ССР", MapPoint(width, 62f, 49.4f), Vector3.zero, 0.11f, new Color(0.35f, 0.22f, 0.12f), 1.4f, true);
        }

        public static void LabelModernMap(Transform map, float width)
        {
            Label(map, width, 67.7f, 47.8f, "Жезқазған", 0.42f, -0.06f, Pal.Navy);
            Label(map, width, 67.4f, 47.95f, "Сәтбаев", -0.36f, 0.04f, Pal.Red);
            Label(map, width, 76.9f, 43.25f, "Алматы", 0f, -0.08f, Pal.Navy);
            Label(map, width, 71.45f, 51.17f, "Астана", 0f, 0.08f, Pal.Navy);
            Label(map, width, 73.1f, 49.8f, "Қарағанды", 0.38f, 0.06f, Pal.Navy);
            Label(map, width, 75.7f, 50.8f, "Баянауыл", 0.32f, 0.07f, Pal.Navy);
            WorldText.Make(map, "ҚАЗАҚСТАН", MapPoint(width, 62f, 49.4f), Vector3.zero, 0.13f, Pal.Hex("2E6E8E"), 1.4f, true);
        }

        static Vector3 MapPoint(float width, float lon, float lat) => Props.MapPoint(width, lon, lat) + Vector3.back * 0.006f;

        static void Label(Transform map, float width, float lon, float lat, string text, float dx, float dy, Color? c = null)
        {
            var p = MapPoint(width, lon, lat);
            LP.Ball(map, c ?? Pal.Red, p + Vector3.back * 0.01f, Vector3.one * 0.05f, true);
            WorldText.Make(map, text, p + new Vector3(dx, dy, -0.004f), Vector3.zero, 0.055f, c ?? Pal.Ink, 0.7f);
        }

        /// <summary>Линия маршрута по карте (в локальных координатах карты).</summary>
        public static LineRenderer Route(Transform map, float width, Color c, params Vector2[] lonLat)
        {
            var go = new GameObject("Route");
            go.transform.SetParent(map, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.sharedMaterial = LP.Unlit(c);
            lr.widthMultiplier = 0.028f;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 3;
            lr.alignment = LineAlignment.TransformZ;
            var pts = new List<Vector3>();
            for (int i = 0; i < lonLat.Length - 1; i++)
            {
                var a = MapPoint(width, lonLat[i].x, lonLat[i].y) + Vector3.back * 0.008f;
                var b = MapPoint(width, lonLat[i + 1].x, lonLat[i + 1].y) + Vector3.back * 0.008f;
                for (int k = 0; k < 12; k++)
                {
                    float f = k / 12f;
                    var p = Vector3.Lerp(a, b, f);
                    p += Vector3.up * Mathf.Sin(f * Mathf.PI) * 0.08f;
                    pts.Add(p);
                }
            }
            pts.Add(MapPoint(width, lonLat[lonLat.Length - 1].x, lonLat[lonLat.Length - 1].y) + Vector3.back * 0.008f);
            lr.positionCount = 0;
            go.AddComponent<RouteData>().Points = pts.ToArray();
            return lr;
        }

        public static IEnumerator Draw(LineRenderer lr, float dur)
        {
            var pts = lr.GetComponent<RouteData>().Points;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                int n = Mathf.Clamp(Mathf.CeilToInt(pts.Length * t / dur), 1, pts.Length);
                lr.positionCount = n;
                for (int i = 0; i < n; i++) lr.SetPosition(i, pts[i]);
                yield return null;
            }
            lr.positionCount = pts.Length;
            lr.SetPositions(pts);
        }

        public static IEnumerator LightningLoop(Light l)
        {
            while (l)
            {
                yield return new WaitForSeconds(Random.Range(6f, 12f));
                if (!l) yield break;
                for (int i = 0; i < 2; i++)
                {
                    l.intensity = 6f;
                    yield return new WaitForSeconds(0.06f);
                    if (!l) yield break;
                    l.intensity = 0;
                    yield return new WaitForSeconds(0.08f);
                }
                // гром приходит позже вспышки — гроза где-то за городом
                yield return new WaitForSeconds(Random.Range(0.6f, 2.2f));
                if (Sfx.Get("thunder") != null) Sfx.Play("thunder", 0.55f, 0.08f); else Sfx.Play(Sfx.Thud, 0.35f, 0.5f);
            }
        }

        public static void OfficeLight(Atmos a)
        {
            a.Indoor(Pal.Hex("07080B"), Pal.Hex("1A1D24"), 0f, Color.white, new Vector3(30, 60, 0), 25f);
        }
    }

    public class RouteData : MonoBehaviour
    {
        public Vector3[] Points;
    }

    /// <summary>Фон главного меню: кабинет, дождь, медленная камера.</summary>
    public class MenuBackdrop
    {
        Transform root;
        Coroutine drift, light;

        public IEnumerator Run()
        {
            root = new GameObject("MenuBackdrop").transform;
            var o = Sets.Office(root, Vector3.zero);
            Sets.OfficeLight(Game.I.Atmos);
            Game.I.Atmos.Grade(-15, 12, new Color(1f, 0.95f, 0.88f), 0.45f);
            Sfx.Loop(Sfx.Rain, 0.35f);
            drift = Game.I.StartCoroutine(Game.I.Cam.Drift(new Vector3(-2.2f, 1.7f, -2.4f), new Vector3(0.5f, 1.9f, -2.6f), o.DeskTop + Vector3.up * 0.9f, 60f));
            if (o.Lightning) light = Game.I.StartCoroutine(Sets.LightningLoop(o.Lightning));
            yield break;
        }

        public void Cleanup()
        {
            if (drift != null) Game.I.StopCoroutine(drift);
            if (light != null) Game.I.StopCoroutine(light);
            Sfx.StopLoops();
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
