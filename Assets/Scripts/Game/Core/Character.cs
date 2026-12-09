using UnityEngine;

namespace Phenomenon
{
    public enum Hat { None, FieldCap, Fedora, Ushanka, Kerchief, Furazhka, Takiya, Tymak }
    public enum Pose { Stand, Sit, Carry, Applaud, Point, Work, HandsBack, Hold }

    /// <summary>Описание внешности low-poly персонажа.</summary>
    public class Look
    {
        public Color Skin = Pal.Skin, Hair = Pal.Hair, Top = Pal.Khaki, Pants = Pal.Khaki, Boots = Pal.Ink, HatColor = Pal.Khaki, Accent = Pal.Red;
        public Hat Hat = Hat.None;
        public bool LongCoat, Skirt, Tie, TallBoots, Glasses, Mustache, Beard, Briefcase, LongHair, Bald;
        public Color CoatColor = Pal.Coat;
        public float Height = 1f, Build = 1f;

        public Look Clone() => (Look)MemberwiseClone();

        // ---------- Готовые образы ----------
        /// <summary>Сатпаев в поле, 1928.</summary>
        public static Look SatpayevField() => new Look
        {
            Top = Pal.Hex("8A7F55"), Pants = Pal.Hex("5E5638"), Boots = Pal.Hex("2A1E16"), TallBoots = true,
            Hat = Hat.FieldCap, HatColor = Pal.Hex("6E6646"), Height = 1.04f
        };

        /// <summary>Сатпаев в Москве, зима 1930.</summary>
        public static Look SatpayevWinter() => new Look
        {
            Top = Pal.Hex("3B3532"), Pants = Pal.Hex("2B2827"), LongCoat = true, CoatColor = Pal.Hex("2E2B2A"),
            Hat = Hat.Fedora, HatColor = Pal.Hex("242120"), Accent = Pal.Hex("6E1410"), Tie = true, Height = 1.04f
        };

        /// <summary>Сатпаев на руднике, 1942.</summary>
        public static Look SatpayevWar() => new Look
        {
            Top = Pal.Hex("4A4F3A"), Pants = Pal.Hex("3A3C30"), Boots = Pal.Hex("1E1814"), TallBoots = true,
            Hat = Hat.FieldCap, HatColor = Pal.Hex("3F4433"), Height = 1.04f
        };

        /// <summary>Сатпаев — президент Академии, 1946–1955.</summary>
        public static Look SatpayevSuit(bool grey = false) => new Look
        {
            Top = grey ? Pal.Hex("4A4C52") : Pal.Navy, Pants = grey ? Pal.Hex("3E4046") : Pal.Hex("262F3E"), Tie = true,
            Accent = Pal.Hex("7A1E18"), Boots = Pal.Hex("1A1614"), Height = 1.04f
        };
    }

    /// <summary>Скелет из суставов и процедурная анимация (ходьба, позы).</summary>
    public class LowPolyCharacter : MonoBehaviour
    {
        public Transform Rig, Pelvis, Torso, Head, HipL, HipR, KneeL, KneeR, ShL, ShR, ElL, ElR, HandR, HandL, Mouth, EyeL, EyeR;
        public float Speed;
        public Pose Pose = Pose.Stand;
        public Vector3? LookAt;
        /// <summary>Имя говорящего в субтитрах, которому принадлежит этот персонаж (по-русски).</summary>
        public string SpeakerId;
        public bool IsPlayer;
        /// <summary>Кто сейчас говорит (ставит UIManager.Say).</summary>
        public static string Speaking;
        float phase, idle;
        float seed;
        float sp;            // сглаженная скорость
        float lastCos = 1f;
        float blinkT, blinkLeft;
        float talkW;          // вес «разговорной» анимации
        float gestureT;
        Vector3 mouthBase, eyeBase;

        void Awake()
        {
            seed = Random.value * 10f;
            blinkT = Random.Range(1.5f, 4f);
        }

        void Start()
        {
            if (Mouth) mouthBase = Mouth.localScale;
            if (EyeL) eyeBase = EyeL.localScale;
            if (SpeakerId == null) SpeakerId = gameObject.name;
        }

        bool IsSpeaking => Speaking != null && (Speaking == SpeakerId || (IsPlayer && Speaking == "Сатпаев"));

        void Update()
        {
            float dt = Time.deltaTime;
            idle += dt;
            sp = Mathf.MoveTowards(sp, Speed, (Speed > sp ? 9f : 7f) * dt);
            float k = Mathf.Clamp01(sp / 2.2f);
            float run = Mathf.Clamp01((sp - 2.8f) / 2f);
            phase += dt * (sp > 0.05f ? 4.2f + sp * 1.6f : 0f);
            float s = Mathf.Sin(phase);
            float swing = s * (32f + run * 18f) * k;

            // Шаги: стопа касается земли в крайних точках маха
            float cs = Mathf.Cos(phase);
            if (k > 0.25f && Mathf.Sign(cs) != Mathf.Sign(lastCos) && Pose != Pose.Sit)
                Steps.Play(this, (cs > 0 ? HipL : HipR).position, run);
            lastCos = cs;

            // Моргание
            blinkT -= dt;
            if (blinkT <= 0) { blinkLeft = 0.12f; blinkT = Random.Range(2.2f, 5.5f); }
            if (EyeL)
            {
                blinkLeft -= dt;
                float e = blinkLeft > 0 ? 0.12f : 1f;
                EyeL.localScale = new Vector3(eyeBase.x, eyeBase.y * e, eyeBase.z);
                EyeR.localScale = EyeL.localScale;
            }

            // Разговор: губы по громкости голоса, лёгкие кивки и жесты
            bool talking = IsSpeaking;
            talkW = Mathf.MoveTowards(talkW, talking ? 1f : 0f, dt * 4f);
            if (Mouth)
            {
                float open = 0f;
                if (talking) open = Voice.Playing ? Mathf.Clamp01(Voice.Level * 9f) : Mathf.Max(0f, Mathf.Sin(idle * 17f + seed)) * 0.6f;
                Mouth.localScale = new Vector3(mouthBase.x * (1f - open * 0.25f), mouthBase.y * (1f + open * 5f), mouthBase.z);
            }

            // Ноги
            float kneeL = Mathf.Max(0f, -Mathf.Sin(phase + 0.6f)) * 55f * k;
            float kneeR = Mathf.Max(0f, Mathf.Sin(phase + 0.6f)) * 55f * k;
            float bob = Mathf.Abs(Mathf.Cos(phase)) * 0.045f * k;
            float rigY = 0f;

            if (Pose == Pose.Sit)
            {
                HipL.localRotation = Quaternion.Euler(-88f, 0, 3f);
                HipR.localRotation = Quaternion.Euler(-88f, 0, -3f);
                KneeL.localRotation = Quaternion.Euler(88f, 0, 0);
                KneeR.localRotation = Quaternion.Euler(88f, 0, 0);
                rigY = -0.44f;
            }
            else
            {
                HipL.localRotation = Quaternion.Euler(swing, 0, 0);
                HipR.localRotation = Quaternion.Euler(-swing, 0, 0);
                KneeL.localRotation = Quaternion.Euler(kneeL, 0, 0);
                KneeR.localRotation = Quaternion.Euler(kneeR, 0, 0);
            }
            // Перенос веса: покачивание таза при ходьбе и лёгкое «переминание» стоя
            float sway = Mathf.Sin(phase) * 0.028f * k + Mathf.Sin(idle * 0.45f + seed) * 0.012f * (1f - k);
            Rig.localPosition = new Vector3(sway, rigY + bob - 0.02f * k, 0);
            Rig.localRotation = Quaternion.Euler(0, Mathf.Sin(phase) * 7f * k, Mathf.Sin(phase) * -2.5f * k);

            // Торс: дыхание + наклон при беге + встречный поворот плеч
            float breathe = Mathf.Sin(idle * 1.8f + seed) * 1.2f;
            float talkLean = talkW * Mathf.Sin(idle * 1.3f + seed) * 2.5f;
            Torso.localRotation = Quaternion.Euler(breathe + run * 8f + (Pose == Pose.Work ? 12f : 0f) + talkLean, -Mathf.Sin(phase) * 11f * k + talkW * Mathf.Sin(idle * 0.7f) * 4f, 0);

            // Руки
            Quaternion shL, shR, elL, elR;
            switch (Pose)
            {
                case Pose.Carry:
                    shL = Quaternion.Euler(-55f, 0, -8f); shR = Quaternion.Euler(-55f, 0, 8f);
                    elL = Quaternion.Euler(-40f, 0, 0); elR = Quaternion.Euler(-40f, 0, 0);
                    break;
                case Pose.Applaud:
                {
                    float c = Mathf.Sin(idle * 16f + seed) * 10f;
                    shL = Quaternion.Euler(-50f, 0, -c - 10f); shR = Quaternion.Euler(-50f, 0, c + 10f);
                    elL = Quaternion.Euler(-70f, 25f, 0); elR = Quaternion.Euler(-70f, -25f, 0);
                    break;
                }
                case Pose.Point:
                    shL = Quaternion.Euler(swing * 0.6f, 0, -4f); shR = Quaternion.Euler(-80f, 0, 6f);
                    elL = Quaternion.Euler(-10f, 0, 0); elR = Quaternion.Euler(-5f, 0, 0);
                    break;
                case Pose.Work:
                {
                    float w = Mathf.Sin(idle * 3.5f + seed);
                    shL = Quaternion.Euler(-60f + w * 45f, 0, -10f); shR = Quaternion.Euler(-60f + w * 45f, 0, 10f);
                    elL = Quaternion.Euler(-30f, 0, 0); elR = Quaternion.Euler(-30f, 0, 0);
                    break;
                }
                case Pose.HandsBack:
                    shL = Quaternion.Euler(20f, 0, -12f); shR = Quaternion.Euler(20f, 0, 12f);
                    elL = Quaternion.Euler(-60f, 0, 30f); elR = Quaternion.Euler(-60f, 0, -30f);
                    break;
                case Pose.Hold:
                    shL = Quaternion.Euler(swing * 0.7f, 0, -5f); shR = Quaternion.Euler(-35f, 0, 6f);
                    elL = Quaternion.Euler(-12f, 0, 0); elR = Quaternion.Euler(-55f, 0, 0);
                    break;
                case Pose.Sit:
                    shL = Quaternion.Euler(-25f, 0, -6f); shR = Quaternion.Euler(-25f, 0, 6f);
                    elL = Quaternion.Euler(-45f, 0, 0); elR = Quaternion.Euler(-45f, 0, 0);
                    break;
                default:
                {
                    float armSway = Mathf.Sin(idle * 1.8f + seed) * 2f;
                    shL = Quaternion.Euler(-swing * 0.9f + armSway, 0, -5f); shR = Quaternion.Euler(swing * 0.9f + armSway, 0, 5f);
                    elL = Quaternion.Euler(-12f - 20f * k, 0, 0); elR = Quaternion.Euler(-12f - 20f * k, 0, 0);
                    if (talkW > 0.01f && k < 0.3f)
                    {
                        // жест: то правая, то левая рука поднимается и «объясняет»
                        gestureT += dt;
                        float cycle = (gestureT + seed) % 6f;
                        float g = Mathf.SmoothStep(0, 1, Mathf.Clamp01(cycle * 1.5f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((3.2f - cycle) * 1.5f));
                        bool right = ((int)((gestureT + seed) / 6f)) % 2 == 0;
                        float beat = Mathf.Sin(idle * 5.5f) * 8f;
                        var up = Quaternion.Euler(-42f + beat, right ? 12f : -12f, right ? 14f : -14f);
                        var elUp = Quaternion.Euler(-68f, 0, 0);
                        float w = g * talkW;
                        if (right) { shR = Quaternion.Slerp(shR, up, w); elR = Quaternion.Slerp(elR, elUp, w); }
                        else { shL = Quaternion.Slerp(shL, up, w); elL = Quaternion.Slerp(elL, elUp, w); }
                    }
                    break;
                }
            }
            float lerp = 1f - Mathf.Exp(-12f * dt);
            ShL.localRotation = Quaternion.Slerp(ShL.localRotation, shL, lerp);
            ShR.localRotation = Quaternion.Slerp(ShR.localRotation, shR, lerp);
            ElL.localRotation = Quaternion.Slerp(ElL.localRotation, elL, lerp);
            ElR.localRotation = Quaternion.Slerp(ElR.localRotation, elR, lerp);

            // Голова
            float nod = talkW * (Mathf.Sin(idle * 3.1f + seed) * 3f + Mathf.Sin(idle * 7.3f) * 1.2f);
            Quaternion headRot = Quaternion.Euler(Mathf.Sin(idle * 0.9f + seed) * 2f + nod, Mathf.Sin(idle * 0.37f + seed) * 6f, 0);
            if (LookAt.HasValue)
            {
                Vector3 d = transform.InverseTransformDirection(LookAt.Value - Head.position);
                float yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -65f, 65f);
                float pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -25f, 25f);
                headRot = Quaternion.Euler(pitch + nod, yaw, 0);
            }
            Head.localRotation = Quaternion.Slerp(Head.localRotation, headRot, 1f - Mathf.Exp(-6f * dt));
        }
    }

    /// <summary>Собирает low-poly человека из призм и икосаэдров.</summary>
    public static class CharacterFactory
    {
        static Transform Pivot(string n, Transform p, Vector3 pos)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p, false);
            t.localPosition = pos;
            return t;
        }

        public static LowPolyCharacter Build(string name, Look L, Transform parent, Vector3 pos, float yaw)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0, yaw, 0);
            var c = root.gameObject.AddComponent<LowPolyCharacter>();
            var body = Pivot("Body", root, Vector3.zero);
            body.localScale = new Vector3(L.Build, L.Height, L.Build);
            c.Rig = Pivot("Rig", body, Vector3.zero);
            var rig = c.Rig;

            Color legCol = L.Pants;
            // Ноги
            c.HipL = Pivot("HipL", rig, new Vector3(-0.1f, 0.92f, 0));
            c.HipR = Pivot("HipR", rig, new Vector3(0.1f, 0.92f, 0));
            foreach (var hip in new[] { c.HipL, c.HipR })
            {
                LP.Part(hip, LP.PrismMesh(6, 0.82f), LP.Mat(legCol), new Vector3(0, -0.23f, 0), new Vector3(0.17f, 0.46f, 0.18f), new Vector3(180, 0, 0), "Thigh");
                var knee = Pivot("Knee", hip, new Vector3(0, -0.46f, 0));
                LP.Part(knee, LP.PrismMesh(6, 0.8f), LP.Mat(L.TallBoots ? L.Boots : legCol), new Vector3(0, -0.21f, 0), new Vector3(0.14f, 0.42f, 0.15f), new Vector3(180, 0, 0), "Shin");
                LP.Box(knee, L.Boots, new Vector3(0, -0.43f, 0.04f), new Vector3(0.13f, 0.08f, 0.25f));
                if (hip == c.HipL) c.KneeL = knee; else c.KneeR = knee;
            }
            // Таз
            c.Pelvis = LP.Box(rig, legCol, new Vector3(0, 0.95f, 0), new Vector3(0.36f, 0.17f, 0.22f)).transform;

            // Длинное пальто / юбка (не двигается вместе с ногами)
            if (L.LongCoat)
                LP.Cyl(rig, L.CoatColor, new Vector3(0, 0.66f, 0), new Vector3(0.5f, 0.62f, 0.34f), 8, 0.8f);
            if (L.Skirt)
                LP.Cyl(rig, L.Pants, new Vector3(0, 0.68f, 0), new Vector3(0.46f, 0.5f, 0.34f), 8, 0.72f);

            // Торс
            c.Torso = Pivot("Torso", rig, new Vector3(0, 0.98f, 0));
            Color top = L.LongCoat ? L.CoatColor : L.Top;
            LP.Part(c.Torso, LP.PrismMesh(6, 1.18f), LP.Mat(top), new Vector3(0, 0.27f, 0), new Vector3(0.4f, 0.54f, 0.25f), default, "Chest");
            if (!L.LongCoat) LP.Box(c.Torso, Pal.Hex("2A221C"), new Vector3(0, 0.03f, 0), new Vector3(0.39f, 0.06f, 0.24f));
            if (L.LongCoat) LP.Box(c.Torso, Color.Lerp(L.CoatColor, Color.black, 0.3f), new Vector3(0, 0.48f, 0.02f), new Vector3(0.46f, 0.1f, 0.3f)); // воротник
            if (L.Tie)
            {
                LP.Box(c.Torso, Pal.Cream, new Vector3(0, 0.46f, 0.12f), new Vector3(0.12f, 0.1f, 0.02f));
                LP.Box(c.Torso, L.Accent, new Vector3(0, 0.34f, 0.135f), new Vector3(0.05f, 0.22f, 0.02f));
            }
            LP.Cyl(c.Torso, L.Skin, new Vector3(0, 0.57f, 0), new Vector3(0.1f, 0.1f, 0.1f), 6);

            // Голова
            c.Head = Pivot("Head", c.Torso, new Vector3(0, 0.6f, 0));
            LP.Part(c.Head, LP.IcoMesh, LP.Mat(L.Skin), new Vector3(0, 0.13f, 0), new Vector3(0.23f, 0.27f, 0.25f), default, "Face");
            LP.Box(c.Head, L.Skin, new Vector3(0, 0.11f, 0.125f), new Vector3(0.04f, 0.06f, 0.05f), new Vector3(10, 0, 0));
            c.EyeL = LP.Box(c.Head, Pal.Ink, new Vector3(-0.05f, 0.15f, 0.112f), new Vector3(0.035f, 0.02f, 0.02f)).transform;
            c.EyeR = LP.Box(c.Head, Pal.Ink, new Vector3(0.05f, 0.15f, 0.112f), new Vector3(0.035f, 0.02f, 0.02f)).transform;
            Color brow = L.Bald ? L.Skin * 0.7f : L.Hair;
            LP.Box(c.Head, brow, new Vector3(-0.05f, 0.185f, 0.112f), new Vector3(0.05f, 0.015f, 0.02f), new Vector3(0, 0, 6));
            LP.Box(c.Head, brow, new Vector3(0.05f, 0.185f, 0.112f), new Vector3(0.05f, 0.015f, 0.02f), new Vector3(0, 0, -6));
            c.Mouth = LP.Box(c.Head, Color.Lerp(L.Skin, Pal.Hex("4A1A14"), 0.6f), new Vector3(0, 0.06f, 0.115f), new Vector3(0.06f, 0.012f, 0.02f)).transform; // рот
            if (!L.Bald)
            {
                LP.Part(c.Head, LP.IcoMesh, LP.Mat(L.Hair), new Vector3(0, 0.205f, -0.015f), new Vector3(0.245f, 0.16f, 0.255f), default, "Hair");
                LP.Box(c.Head, L.Hair, new Vector3(0, 0.15f, -0.09f), new Vector3(0.2f, 0.14f, 0.08f));
                if (L.LongHair) LP.Box(c.Head, L.Hair, new Vector3(0, 0.02f, -0.1f), new Vector3(0.2f, 0.28f, 0.07f));
            }
            if (L.Mustache) LP.Box(c.Head, L.Hair, new Vector3(0, 0.08f, 0.125f), new Vector3(0.1f, 0.025f, 0.03f));
            if (L.Beard) LP.Part(c.Head, LP.Ico0Mesh, LP.Mat(L.Hair), new Vector3(0, 0.01f, 0.08f), new Vector3(0.16f, 0.12f, 0.1f), default, "Beard");
            if (L.Glasses)
            {
                LP.Box(c.Head, Pal.Ink, new Vector3(-0.05f, 0.15f, 0.125f), new Vector3(0.06f, 0.045f, 0.008f));
                LP.Box(c.Head, Pal.Ink, new Vector3(0.05f, 0.15f, 0.125f), new Vector3(0.06f, 0.045f, 0.008f));
                LP.Box(c.Head, Pal.Ink, new Vector3(0, 0.155f, 0.125f), new Vector3(0.04f, 0.01f, 0.008f));
            }
            BuildHat(c.Head, L);

            // Руки
            c.ShL = Pivot("ShL", c.Torso, new Vector3(-0.255f, 0.49f, 0));
            c.ShR = Pivot("ShR", c.Torso, new Vector3(0.255f, 0.49f, 0));
            foreach (var sh in new[] { c.ShL, c.ShR })
            {
                LP.Part(sh, LP.PrismMesh(6, 0.85f), LP.Mat(top), new Vector3(0, -0.15f, 0), new Vector3(0.12f, 0.32f, 0.13f), new Vector3(180, 0, 0), "Upper");
                var el = Pivot("Elbow", sh, new Vector3(0, -0.3f, 0));
                LP.Part(el, LP.PrismMesh(6, 0.85f), LP.Mat(top), new Vector3(0, -0.13f, 0), new Vector3(0.105f, 0.28f, 0.115f), new Vector3(180, 0, 0), "Fore");
                var hand = Pivot("Hand", el, new Vector3(0, -0.31f, 0));
                LP.Part(hand, LP.Ico0Mesh, LP.Mat(L.Skin), Vector3.zero, new Vector3(0.085f, 0.1f, 0.085f), default, "Palm");
                if (sh == c.ShL) { c.ElL = el; c.HandL = hand; } else { c.ElR = el; c.HandR = hand; }
            }
            if (L.Briefcase)
                LP.Box(c.HandR, Pal.Leather, new Vector3(0, -0.14f, 0), new Vector3(0.08f, 0.26f, 0.36f));

            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f * L.Height, 0);
            col.height = 1.8f * L.Height;
            col.radius = 0.28f;
            return c;
        }

        static void BuildHat(Transform head, Look L)
        {
            Color h = L.HatColor;
            switch (L.Hat)
            {
                case Hat.FieldCap:
                    LP.Cyl(head, h, new Vector3(0, 0.27f, -0.005f), new Vector3(0.265f, 0.09f, 0.275f), 8, 1.04f);
                    LP.Box(head, Color.Lerp(h, Color.black, 0.4f), new Vector3(0, 0.235f, 0.14f), new Vector3(0.19f, 0.015f, 0.1f), new Vector3(-8, 0, 0));
                    break;
                case Hat.Fedora:
                    LP.Cyl(head, h, new Vector3(0, 0.25f, 0), new Vector3(0.42f, 0.02f, 0.42f), 10);
                    LP.Cyl(head, h, new Vector3(0, 0.33f, 0), new Vector3(0.26f, 0.15f, 0.27f), 8, 0.85f);
                    LP.Cyl(head, L.Accent * 0.6f, new Vector3(0, 0.275f, 0), new Vector3(0.27f, 0.035f, 0.28f), 8);
                    break;
                case Hat.Ushanka:
                    LP.Cyl(head, h, new Vector3(0, 0.28f, 0), new Vector3(0.32f, 0.16f, 0.33f), 8, 0.9f);
                    LP.Box(head, h, new Vector3(-0.14f, 0.15f, 0), new Vector3(0.05f, 0.14f, 0.16f));
                    LP.Box(head, h, new Vector3(0.14f, 0.15f, 0), new Vector3(0.05f, 0.14f, 0.16f));
                    break;
                case Hat.Kerchief:
                    LP.Cyl(head, L.Accent, new Vector3(0, 0.22f, -0.01f), new Vector3(0.28f, 0.2f, 0.29f), 8, 0.75f);
                    LP.Box(head, L.Accent, new Vector3(0, 0.12f, -0.13f), new Vector3(0.1f, 0.1f, 0.05f), new Vector3(20, 0, 0));
                    break;
                case Hat.Furazhka:
                    LP.Cyl(head, h, new Vector3(0, 0.275f, 0), new Vector3(0.26f, 0.08f, 0.27f), 8);
                    LP.Cyl(head, h, new Vector3(0, 0.33f, 0.01f), new Vector3(0.33f, 0.05f, 0.34f), 10);
                    LP.Box(head, Pal.Ink, new Vector3(0, 0.24f, 0.14f), new Vector3(0.2f, 0.015f, 0.1f), new Vector3(-12, 0, 0));
                    break;
                case Hat.Takiya:
                    LP.Cyl(head, h, new Vector3(0, 0.28f, 0), new Vector3(0.24f, 0.07f, 0.25f), 4, 0.8f, new Vector3(0, 45, 0));
                    LP.Cyl(head, L.Accent, new Vector3(0, 0.255f, 0), new Vector3(0.245f, 0.02f, 0.255f), 4, 1f, new Vector3(0, 45, 0));
                    break;
                case Hat.Tymak:
                    LP.Cyl(head, h, new Vector3(0, 0.3f, 0), new Vector3(0.28f, 0.2f, 0.29f), 6, 0.5f);
                    LP.Cyl(head, Pal.Hex("6B5032"), new Vector3(0, 0.23f, 0), new Vector3(0.31f, 0.07f, 0.32f), 8);
                    LP.Box(head, Pal.Hex("6B5032"), new Vector3(-0.15f, 0.12f, -0.02f), new Vector3(0.05f, 0.2f, 0.18f));
                    LP.Box(head, Pal.Hex("6B5032"), new Vector3(0.15f, 0.12f, -0.02f), new Vector3(0.05f, 0.2f, 0.18f));
                    LP.Box(head, Pal.Hex("6B5032"), new Vector3(0, 0.1f, -0.14f), new Vector3(0.22f, 0.22f, 0.05f));
                    break;
            }
        }

        public static Npc Npc(string name, Look L, Transform parent, Vector3 pos, float yaw, Pose pose = Pose.Stand)
        {
            var c = Build(name, L, parent, pos, yaw);
            c.Pose = pose;
            c.gameObject.layer = 2; // камера не упирается в NPC
            var n = c.gameObject.AddComponent<Npc>();
            n.Body = c;
            return n;
        }
    }

    /// <summary>NPC: поворачивается к игроку (или отворачивается), может ходить по маршруту.</summary>
    public class Npc : MonoBehaviour
    {
        public LowPolyCharacter Body;
        public bool FacePlayer = true;
        public bool TurnAway;
        public float FaceRange = 5f;
        public Vector3[] Path;
        public float PathSpeed = 1.3f;
        public bool HeadOnly;
        int pi;
        Quaternion baseRot;
        bool started;

        void Start()
        {
            baseRot = transform.rotation;
            started = true;
        }

        public void ResetBase()
        {
            baseRot = transform.rotation;
        }

        void Update()
        {
            if (!started) return;
            float dt = Time.deltaTime;
            if (Path != null && Path.Length > 1)
            {
                Vector3 to = Path[pi] - transform.position;
                to.y = 0;
                if (to.magnitude < 0.4f) { pi = (pi + 1) % Path.Length; return; }
                transform.position += to.normalized * PathSpeed * dt;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 5f * dt);
                Body.Speed = PathSpeed;
                return;
            }
            Body.Speed = 0;
            var p = PlayerController.I;
            Quaternion want = baseRot;
            Body.LookAt = null;
            if (p)
            {
                Vector3 d = p.transform.position - transform.position;
                d.y = 0;
                if (d.magnitude < FaceRange && d.sqrMagnitude > 0.01f)
                {
                    if (TurnAway) want = Quaternion.LookRotation(-d);
                    else if (FacePlayer)
                    {
                        Body.LookAt = p.transform.position + Vector3.up * 1.6f;
                        if (!HeadOnly) want = Quaternion.LookRotation(d);
                    }
                }
            }
            transform.rotation = Quaternion.Slerp(transform.rotation, want, (TurnAway ? 2.2f : 3f) * dt);
        }
    }
}
