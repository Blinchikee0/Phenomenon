using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Phenomenon
{
    /// <summary>Управление героем от третьего лица: WASD, Shift — бег, E — действие.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController I;
        public CharacterController CC;
        public LowPolyCharacter Body;
        public bool CanMove;
        public float WalkSpeed = 2.4f, RunSpeed = 4.6f;
        public System.Func<Vector3, Vector3> Clamp;
        float vy;
        Vector3 vel;

        public static PlayerController Create(Look look, Transform parent, Vector3 pos, float yaw)
        {
            var body = CharacterFactory.Build("Satpayev", look, parent, pos, yaw);
            Destroy(body.GetComponent<CapsuleCollider>());
            var go = body.gameObject;
            go.layer = 2; // Ignore Raycast — камера не упирается в героя
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.3f;
            cc.center = new Vector3(0, 0.92f, 0);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 50f;
            body.IsPlayer = true;
            body.SpeakerId = "Сатпаев";
            var pc = go.AddComponent<PlayerController>();
            pc.CC = cc;
            pc.Body = body;
            I = pc;
            return pc;
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            Vector2 inp = Vector2.zero;
            bool ui = UIManager.I != null && UIManager.I.Blocking;
            if (CanMove && !ui && kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) inp.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) inp.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) inp.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) inp.x -= 1;
            }
            bool run = kb != null && kb.leftShiftKey.isPressed;
            Vector3 dir = Vector3.zero;
            if (inp.sqrMagnitude > 0.01f && CamRig.I)
            {
                var ct = CamRig.I.transform;
                Vector3 f = ct.forward; f.y = 0; f.Normalize();
                Vector3 r = ct.right; r.y = 0; r.Normalize();
                dir = (f * inp.y + r * inp.x).normalized;
            }
            Vector3 want = dir * (run ? RunSpeed : WalkSpeed);
            vel = Vector3.MoveTowards(vel, want, 16f * dt);
            if (vel.sqrMagnitude > 0.02f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(vel), 1f - Mathf.Exp(-12f * dt));
            vy = CC.isGrounded ? -2f : vy - 20f * dt;
            if (CC.enabled) CC.Move((vel + Vector3.up * vy) * dt);
            if (Clamp != null) transform.position = Clamp(transform.position);
            Body.Speed = new Vector3(vel.x, 0, vel.z).magnitude;
            UpdateInteract(ui);
        }

        Interactable focused;

        void OnDisable()
        {
            if (focused) focused.SetFocus(false);
            focused = null;
        }

        void UpdateInteract(bool ui)
        {
            Interactable best = null;
            float bd = float.MaxValue;
            if (CanMove && !ui)
            {
                foreach (var it in Interactable.All)
                {
                    if (!it.Ready) continue;
                    Vector3 d = it.transform.position - transform.position;
                    d.y = 0;
                    float dist = d.magnitude;
                    if (dist < it.Radius && dist < bd) { best = it; bd = dist; }
                }
            }
            if (UIManager.I) UIManager.I.Prompt(best ? best.Prompt : null);
            if (focused != best)
            {
                if (focused) focused.SetFocus(false);
                focused = best;
                if (focused) focused.SetFocus(true);
            }
            if (best && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) best.Use();
        }

        public void Teleport(Vector3 p, float yaw)
        {
            CC.enabled = false;
            transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            CC.enabled = true;
            vel = Vector3.zero;
        }

        public void Stop()
        {
            vel = Vector3.zero;
            Body.Speed = 0;
        }
    }

    /// <summary>Объект, с которым можно взаимодействовать клавишей E.</summary>
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();
        public string Prompt = "Осмотреть";
        public float Radius = 2.4f;
        public bool Ready = true;
        public bool Used;
        public System.Action OnUse;
        public Vector3 MarkerOffset = new Vector3(0, 2.6f, 0);
        GameObject marker;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public void Use()
        {
            Used = true;
            SetFocus(false);
            Sfx.Play(Sfx.Click, 0.6f);
            OnUse?.Invoke();
        }

        // ---------- Подсветка контуром ----------
        readonly List<GameObject> outlines = new List<GameObject>();
        bool outlinesBuilt, focusedNow;
        static readonly Color GlowA = new Color(1f, 0.78f, 0.3f), GlowB = new Color(1f, 0.95f, 0.75f);

        /// <summary>Подсветить объект золотым контуром, пока герой рядом.</summary>
        public void SetFocus(bool on)
        {
            focusedNow = on;
            if (on && !outlinesBuilt) BuildOutlines();
            foreach (var o in outlines) if (o) o.SetActive(on);
        }

        void BuildOutlines()
        {
            outlinesBuilt = true;
            foreach (var mr in GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr.GetComponentInParent<Marker>() != null || mr.name == "Outline") continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                if (mr.bounds.size.magnitude > 9f) continue; // не обводим стены и землю
                var go = new GameObject("Outline");
                go.layer = 2;
                go.transform.SetParent(mr.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = LP.OutlineMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);
                outlines.Add(go);
            }
        }

        void Update()
        {
            if (!focusedNow) return;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            LP.OutlineMat.SetColor("_Color", Color.Lerp(GlowA, GlowB, k));
        }

        void OnDestroy()
        {
            foreach (var o in outlines) if (o) Destroy(o);
        }

        public void Mark(bool on)
        {
            if (on && !marker) marker = Marker.Create(transform, MarkerOffset);
            if (!on && marker) Destroy(marker);
        }

        public static Interactable Add(GameObject go, string prompt, float radius = 2.4f, float markerHeight = 2.6f)
        {
            var it = go.AddComponent<Interactable>();
            it.Prompt = prompt;
            it.Radius = radius;
            it.MarkerOffset = new Vector3(0, markerHeight, 0);
            return it;
        }

        public static Interactable At(Transform parent, Vector3 pos, string prompt, float radius = 2.4f, float markerHeight = 2.6f)
        {
            var go = new GameObject("Spot_" + prompt);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            return Add(go, prompt, radius, markerHeight);
        }
    }

    /// <summary>Красная звезда-указатель над целью.</summary>
    public class Marker : MonoBehaviour
    {
        Vector3 basePos;
        float t;

        public static GameObject Create(Transform parent, Vector3 offset)
        {
            var go = new GameObject("Marker");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var star = LP.Part(go.transform, LP.StarMesh, LP.Glow(Pal.Red, 3f), Vector3.zero, Vector3.one * 0.6f);
            star.name = "Star";
            var m = go.AddComponent<Marker>();
            m.basePos = offset;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.3f, 0.2f);
            l.range = 3f;
            l.intensity = 1.2f;
            return go;
        }

        void Update()
        {
            t += Time.deltaTime;
            transform.localPosition = basePos + Vector3.up * Mathf.Sin(t * 2.2f) * 0.15f;
            transform.Rotate(0, 80f * Time.deltaTime, 0, Space.World);
        }
    }

    public class Spinner : MonoBehaviour
    {
        public Vector3 Axis = Vector3.up;
        public float Speed = 90f;
        void Update() => transform.Rotate(Axis, Speed * Time.deltaTime, Space.Self);
    }

    public class Bob : MonoBehaviour
    {
        public float Amp = 0.1f, Freq = 1f;
        Vector3 p0;
        float ph;
        void Start() { p0 = transform.localPosition; ph = Random.value * 6f; }
        void Update() => transform.localPosition = p0 + Vector3.up * Mathf.Sin(Time.time * Freq * 6.28f + ph) * Amp;
    }

    public class Sway : MonoBehaviour
    {
        public Vector3 Axis = Vector3.forward;
        public float Amp = 4f, Freq = 0.4f;
        Quaternion r0;
        float ph;
        void Start() { r0 = transform.localRotation; ph = Random.value * 6f; }
        void Update() => transform.localRotation = r0 * Quaternion.AngleAxis(Mathf.Sin(Time.time * Freq * 6.28f + ph) * Amp, Axis);
    }

    public class Flicker : MonoBehaviour
    {
        public Light L;
        public float Base = 1.5f, Amp = 0.5f, Speed = 8f;
        public Transform ScaleTarget;
        Vector3 s0;
        float seed;
        void Start() { seed = Random.value * 100f; if (ScaleTarget) s0 = ScaleTarget.localScale; }
        void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * Speed, seed);
            if (L) L.intensity = Base + (n - 0.5f) * 2f * Amp;
            if (ScaleTarget) ScaleTarget.localScale = s0 * (0.85f + n * 0.3f);
        }
    }

    /// <summary>Едет по прямой туда-обратно (трамвай, поезд).</summary>
    public class Shuttle : MonoBehaviour
    {
        public Vector3 From, To;
        public float Speed = 6f, Pause = 4f;
        public AudioClip Sound;
        float t, wait;
        bool forward = true;
        void Update()
        {
            if (wait > 0) { wait -= Time.deltaTime; return; }
            float len = Vector3.Distance(From, To);
            t += Time.deltaTime * Speed / len * (forward ? 1 : -1);
            if (t >= 1f || t <= 0f)
            {
                t = Mathf.Clamp01(t);
                forward = !forward;
                wait = Pause;
                if (Sound) Sfx.Play(Sound, 0.3f);
            }
            transform.localPosition = Vector3.Lerp(From, To, t);
        }
    }
}
