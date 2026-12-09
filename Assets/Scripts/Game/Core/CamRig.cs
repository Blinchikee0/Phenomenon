using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Phenomenon
{
    /// <summary>Камера от третьего лица + режиссёрские планы для катсцен.</summary>
    public class CamRig : MonoBehaviour
    {
        public static CamRig I;
        public Camera Cam;
        public Transform Target;
        public Vector3 TargetOffset = new Vector3(0, 1.55f, 0);
        public float Distance = 4.2f, Yaw, Pitch = 12f, Sens = 0.12f, Shoulder = 0.45f;
        public bool Cinematic = true;
        public bool AllowLook = true;
        public float MinPitch = -15f, MaxPitch = 60f;

        Transform camT;
        float shakeAmp, shakeTime, shakeDur;
        float curDist;

        public static CamRig Create(Camera cam)
        {
            var go = new GameObject("CamRig");
            var rig = go.AddComponent<CamRig>();
            rig.Cam = cam;
            go.transform.SetPositionAndRotation(cam.transform.position, cam.transform.rotation);
            cam.transform.SetParent(go.transform, false);
            cam.transform.localPosition = Vector3.zero;
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = 0.08f;
            cam.fieldOfView = 55f;
            rig.camT = cam.transform;
            I = rig;
            return rig;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!Cinematic && Target)
            {
                if (AllowLook && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
                {
                    var d = Mouse.current.delta.ReadValue();
                    Yaw += d.x * Sens;
                    Pitch = Mathf.Clamp(Pitch - d.y * Sens, MinPitch, MaxPitch);
                }
                var rot = Quaternion.Euler(Pitch, Yaw, 0);
                Vector3 pivot = Target.position + TargetOffset;
                Vector3 dir = rot * Vector3.back;
                Vector3 side = rot * Vector3.right * Shoulder;
                float want = Distance;
                if (Physics.SphereCast(pivot + side, 0.22f, dir, out var hit, Distance, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    want = Mathf.Max(1.1f, hit.distance - 0.1f);
                curDist = want < curDist ? want : Mathf.Lerp(curDist, want, 1f - Mathf.Exp(-6f * dt));
                Vector3 wantPos = pivot + side + dir * curDist;
                transform.position = Vector3.Lerp(transform.position, wantPos, 1f - Mathf.Exp(-16f * dt));
                transform.rotation = rot;
            }

            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                float k = shakeAmp * Mathf.Clamp01(shakeTime / shakeDur);
                camT.localPosition = new Vector3(Mathf.PerlinNoise(Time.time * 30f, 0) - 0.5f, Mathf.PerlinNoise(0, Time.time * 30f) - 0.5f, 0) * k;
            }
            else camT.localPosition = Vector3.zero;
        }

        public void Shake(float amp, float dur)
        {
            shakeAmp = amp;
            shakeDur = dur;
            shakeTime = dur;
        }

        /// <summary>Вернуть управление камерой игроку.</summary>
        public void Follow(Transform t, bool snap = true)
        {
            Target = t;
            Cinematic = false;
            Yaw = t.eulerAngles.y;
            Pitch = 12f;
            curDist = Distance;
            if (snap)
            {
                var rot = Quaternion.Euler(Pitch, Yaw, 0);
                transform.position = t.position + TargetOffset + rot * Vector3.right * Shoulder + rot * Vector3.back * Distance;
                transform.rotation = rot;
            }
        }

        /// <summary>Мягко вернуть камеру за спину игрока.</summary>
        public IEnumerator Return(float dur = 0.8f)
        {
            if (!Target) yield break;
            float yaw = Target.eulerAngles.y;
            var rot = Quaternion.Euler(12f, yaw, 0);
            Vector3 pos = Target.position + TargetOffset + rot * Vector3.right * Shoulder + rot * Vector3.back * Distance;
            yield return MoveRot(pos, rot, dur);
            Yaw = yaw;
            Pitch = 12f;
            curDist = Distance;
            Cinematic = false;
        }

        public void Shot(Vector3 pos, Vector3 look)
        {
            Cinematic = true;
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(look - pos);
        }

        public IEnumerator Move(Vector3 pos, Vector3 look, float dur)
        {
            yield return MoveRot(pos, Quaternion.LookRotation(look - pos), dur);
        }

        public IEnumerator MoveRot(Vector3 pos, Quaternion rot, float dur)
        {
            Cinematic = true;
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / dur);
                transform.position = Vector3.Lerp(p0, pos, k);
                transform.rotation = Quaternion.Slerp(r0, rot, k);
                yield return null;
            }
            transform.position = pos;
            transform.rotation = rot;
        }

        /// <summary>Медленный наезд/дрейф камеры (для фона и титров).</summary>
        public IEnumerator Drift(Vector3 from, Vector3 to, Vector3 look, float dur)
        {
            Cinematic = true;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                var p = Vector3.Lerp(from, to, t / dur);
                transform.position = p;
                transform.rotation = Quaternion.LookRotation(look - p);
                yield return null;
            }
        }

        /// <summary>«Восьмёрка» — общий план разговора двух персонажей.</summary>
        public IEnumerator TwoShot(Transform a, Transform b, float dur = 0.7f)
        {
            Vector3 mid = (a.position + b.position) * 0.5f + Vector3.up * 1.45f;
            Vector3 ab = b.position - a.position;
            ab.y = 0;
            if (ab.sqrMagnitude < 0.01f) ab = a.forward;
            float d = Mathf.Max(1.5f, ab.magnitude);
            Vector3 side = Vector3.Cross(ab.normalized, Vector3.up);
            float want = 1.4f + d * 0.8f;
            Vector3 best = mid + side * want;
            float bestScore = -1f;
            // Выбираем сторону, где больше места; при равенстве — ту, где уже стоит камера (не «прыгаем через ось»).
            foreach (var s in new[] { side, -side })
            {
                Vector3 dir = s * want - ab.normalized * 0.6f + Vector3.up * 0.15f;
                float len = dir.magnitude;
                dir /= len;
                float free = len;
                if (Physics.SphereCast(mid, 0.25f, dir, out var hit, len, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    free = Mathf.Max(0.6f, hit.distance - 0.15f);
                float score = free + (Vector3.Dot(s, transform.position - mid) > 0 ? 0.4f : 0f);
                if (score > bestScore) { bestScore = score; best = mid + dir * free; }
            }
            yield return Move(best, mid, dur);
        }
    }
}
