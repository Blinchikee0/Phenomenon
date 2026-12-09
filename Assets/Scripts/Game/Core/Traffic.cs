using UnityEngine;

namespace Phenomenon
{
    /// <summary>
    /// Сани извозчика: едут по одной стороне улицы, разворачиваются полукругом и возвращаются по другой.
    /// Лошадь бежит рысью (диагональные пары ног), покачивает головой; бубенцы и полозья — 3D-петлёй.
    /// </summary>
    public class SleighRun : MonoBehaviour
    {
        public Transform Body, Neck, Tail;
        public Transform[] Legs;
        public LowPolyCharacter Driver;
        public float LaneA = -3.2f, LaneB = 4.2f, ZMin = -46f, ZMax = 40f, Speed = 3.4f, Offset;
        float s, gait, snortAt;
        AudioSource loop;

        float R => Mathf.Abs(LaneB - LaneA) * 0.5f;
        float Cx => (LaneA + LaneB) * 0.5f;
        float Straight => ZMax - ZMin;
        float Total => Straight * 2f + Mathf.PI * R * 2f;

        void Start()
        {
            s = Offset * Total;
            loop = Sfx.LoopAt("sleigh", 0.55f, transform, transform.position + Vector3.up, 3f, 32f);
            snortAt = Time.time + Random.Range(6f, 14f);
            Place(0f);
        }

        Vector3 At(float d)
        {
            float L = Total;
            d = Mathf.Repeat(d, L);
            float half = Mathf.PI * R;
            if (d < Straight) return new Vector3(LaneA, 0, ZMin + d);
            d -= Straight;
            if (d < half)
            {
                float a = Mathf.PI - d / R; // от стороны A к стороне B через «верх» (+z)
                return new Vector3(Cx + Mathf.Cos(a) * R, 0, ZMax + Mathf.Sin(a) * R);
            }
            d -= half;
            if (d < Straight) return new Vector3(LaneB, 0, ZMax - d);
            d -= Straight;
            {
                float a = -d / R;
                return new Vector3(Cx + Mathf.Cos(a) * R, 0, ZMin + Mathf.Sin(a) * R);
            }
        }

        void Place(float dt)
        {
            var p = At(s);
            var ahead = At(s + 0.6f);
            var dir = ahead - p;
            dir.y = 0;
            var y = transform.localPosition.y;
            transform.localPosition = new Vector3(p.x, y, p.z);
            if (dir.sqrMagnitude > 1e-4f)
            {
                var target = Quaternion.LookRotation(dir.normalized, Vector3.up);
                transform.localRotation = dt <= 0f ? target : Quaternion.Slerp(transform.localRotation, target, 1f - Mathf.Exp(-dt * 6f));
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            s += Speed * dt;
            Place(dt);
            // рысь: диагональные пары (ЛП+ПЗ и ПП+ЛЗ) в противофазе
            gait += dt * Speed * 0.78f * Mathf.PI * 2f;
            if (Legs != null && Legs.Length == 4)
            {
                float a = Mathf.Sin(gait) * 28f;
                Legs[0].localRotation = Quaternion.Euler(a, 0, 0);   // перед-лев
                Legs[3].localRotation = Quaternion.Euler(a, 0, 0);   // зад-прав
                Legs[1].localRotation = Quaternion.Euler(-a, 0, 0);  // перед-прав
                Legs[2].localRotation = Quaternion.Euler(-a, 0, 0);  // зад-лев
            }
            if (Body)
            {
                float bob = Mathf.Abs(Mathf.Sin(gait)) * 0.05f;
                Body.localPosition = new Vector3(Body.localPosition.x, bob, Body.localPosition.z);
            }
            if (Neck) Neck.localRotation = Quaternion.Euler(Mathf.Sin(gait * 2f) * 4f - 4f, 0, 0);
            if (Driver) Driver.transform.localPosition = new Vector3(0, 0.22f + Mathf.Abs(Mathf.Sin(gait)) * 0.015f, 0.05f);
            if (loop) loop.transform.position = transform.position + Vector3.up;
            if (Time.time > snortAt)
            {
                snortAt = Time.time + Random.Range(9f, 20f);
                if (Body) Sfx.At("snort", Body.position + Body.forward * 1.2f + Vector3.up * 1.5f, 0.5f, 0.08f, 2f);
            }
        }
    }
}

namespace Phenomenon
{
    /// <summary>Надпись в мире, которая всегда повёрнута к камере лицом (только по горизонтали).</summary>
    public class FaceCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var d = transform.position - cam.transform.position;
            d.y = 0;
            if (d.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }
    }
}
