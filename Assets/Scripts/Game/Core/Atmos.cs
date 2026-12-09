using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Phenomenon
{
    /// <summary>Свет, небо, туман и цветокоррекция для каждого эпизода.</summary>
    public class Atmos : MonoBehaviour
    {
        public Light Sun;
        public Volume Vol;
        ColorAdjustments ca;
        Vignette vig;
        Bloom bloom;
        FilmGrain grain;
        Material sky;
        Camera cam;

        public void Init(Camera camera)
        {
            cam = camera;
            Sun = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { Sun = l; break; }
            if (Sun == null)
            {
                var go = new GameObject("Sun");
                Sun = go.AddComponent<Light>();
                Sun.type = LightType.Directional;
            }
            Sun.shadows = LightShadows.Soft;
            Sun.shadowStrength = 0.85f;

            sky = new Material(LP.SkyMat);
            RenderSettings.skybox = sky;
            RenderSettings.sun = Sun;

            var vgo = new GameObject("PostFX");
            vgo.transform.SetParent(transform, false);
            Vol = vgo.AddComponent<Volume>();
            Vol.isGlobal = true;
            Vol.priority = 50;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            ca = profile.Add<ColorAdjustments>(true);
            vig = profile.Add<Vignette>(true);
            bloom = profile.Add<Bloom>(true);
            grain = profile.Add<FilmGrain>(true);
            ca.saturation.Override(0f);
            ca.contrast.Override(8f);
            ca.postExposure.Override(0f);
            ca.colorFilter.Override(Color.white);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(Color.black);
            bloom.intensity.Override(0.6f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.6f);
            grain.type.Override(FilmGrainLookup.Medium1);
            grain.intensity.Override(0.25f);
            Vol.sharedProfile = profile;

            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.allowHDR = true;
        }

        public float Saturation
        {
            get => ca.saturation.value;
            set => ca.saturation.value = value;
        }

        public void Grade(float saturation, float contrast, Color filter, float vignette, float exposure = 0f, float grainAmt = 0.25f)
        {
            ca.saturation.value = saturation;
            ca.contrast.value = contrast;
            ca.colorFilter.value = filter;
            ca.postExposure.value = exposure;
            vig.intensity.value = vignette;
            grain.intensity.value = grainAmt;
        }

        public void Vignette(float v, Color c)
        {
            vig.intensity.value = v;
            vig.color.value = c;
        }

        public IEnumerator TweenSaturation(float to, float dur)
        {
            float from = ca.saturation.value;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                ca.saturation.value = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / dur));
                yield return null;
            }
            ca.saturation.value = to;
        }

        public IEnumerator TweenFilter(Color to, float dur)
        {
            Color from = ca.colorFilter.value;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                ca.colorFilter.value = Color.Lerp(from, to, t / dur);
                yield return null;
            }
            ca.colorFilter.value = to;
        }

        public IEnumerator TweenExposure(float to, float dur)
        {
            float from = ca.postExposure.value;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                ca.postExposure.value = Mathf.Lerp(from, to, t / dur);
                yield return null;
            }
            ca.postExposure.value = to;
        }

        public Color FilterColor => ca.colorFilter.value;

        /// <summary>Улица: солнце, процедурное небо, туман.</summary>
        public void Outdoor(Color sunColor, float sunIntensity, float sunPitch, float sunYaw,
            Color skyTint, Color groundTint, float atmosphere, float skyExposure,
            Color ambSky, Color ambEquator, Color ambGround,
            Color fog, float fogStart, float fogEnd)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            Sun.enabled = true;
            Sun.color = sunColor;
            Sun.intensity = sunIntensity;
            Sun.transform.rotation = Quaternion.Euler(sunPitch, sunYaw, 0);
            sky.SetColor("_SkyTint", skyTint);
            sky.SetColor("_GroundColor", groundTint);
            sky.SetFloat("_AtmosphereThickness", atmosphere);
            sky.SetFloat("_SunSize", 0.06f);
            // Градиентное небо (Phenomenon/GradientSky)
            sky.SetColor("_Top", skyTint);
            sky.SetColor("_Horizon", Color.Lerp(fog, sunColor, 0.35f));
            sky.SetColor("_Bottom", groundTint);
            sky.SetFloat("_HorizonWidth", Mathf.Clamp(0.15f + atmosphere * 0.15f, 0.1f, 0.8f));
            sky.SetVector("_SunDir", -Sun.transform.forward);
            sky.SetColor("_SunColor", sunColor);
            sky.SetFloat("_SunSize", 0.022f);
            sky.SetFloat("_Exposure", skyExposure);
            sky.SetFloat("_Stars", 0f);
            Clouds(0.4f, Color.Lerp(Color.white, sunColor, 0.3f), Color.Lerp(skyTint, fog, 0.5f) * 0.9f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambSky;
            RenderSettings.ambientEquatorColor = ambEquator;
            RenderSettings.ambientGroundColor = ambGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            cam.farClipPlane = Mathf.Max(400f, fogEnd + 50f);
        }

        /// <summary>Облака на градиентном небе.</summary>
        public void Clouds(float amount, Color lit, Color shadow, float scale = 1.2f, float speed = 0.01f)
        {
            sky.SetFloat("_CloudAmount", amount);
            sky.SetColor("_CloudColor", lit);
            sky.SetColor("_CloudShadow", shadow);
            sky.SetFloat("_CloudScale", scale);
            sky.SetFloat("_CloudSpeed", speed);
        }

        public void Stars(float v) => sky.SetFloat("_Stars", v);

        /// <summary>Помещение: фон-цвет, слабый «солнечный» свет из окна.</summary>
        public void Indoor(Color bg, Color ambient, float sunIntensity, Color sunColor, Vector3 sunEuler, float fogEnd = 60f)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            Sun.enabled = sunIntensity > 0.001f;
            Sun.intensity = sunIntensity;
            Sun.color = sunColor;
            Sun.transform.rotation = Quaternion.Euler(sunEuler);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = bg;
            RenderSettings.fogStartDistance = fogEnd * 0.4f;
            RenderSettings.fogEndDistance = fogEnd;
            cam.farClipPlane = 300f;
        }
    }
}
