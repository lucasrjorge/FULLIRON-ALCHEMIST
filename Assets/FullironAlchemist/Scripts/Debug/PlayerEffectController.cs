using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fulliron.Alchemy
{
    public class PlayerEffectController : MonoBehaviour
    {
        [Header("Overlays")]
        [SerializeField] GameObject vignetteRoot;
        [SerializeField] Camera targetCamera;

        [Header("Volume URP (opcional)")]
        [SerializeField] Volume effectsVolume;
        [SerializeField, Range(0f, 1f)] float vignetteIntensity = 0.45f;
        [SerializeField, Range(0.01f, 1f)] float vignetteSmoothness = 0.4f;

        [Header("Cor")]
        [SerializeField] Color hallucinationColor = new Color(0.75f, 0.35f, 0.85f);
        [SerializeField, Range(-100f, 100f)] float hallucinationSaturation = 40f;

        [Header("Radiação")]
        [SerializeField, Range(0f, 1f)] float chromaticIntensity = 0.85f;
        [SerializeField, Min(0.01f)] float blurFocusDistance = 0.12f;
        [SerializeField, Range(1f, 32f)] float blurAperture = 22f;
        [SerializeField, Range(1f, 300f)] float blurFocalLength = 50f;

        Vignette vignette;
        ColorAdjustments colorAdjustments;
        DepthOfField depthOfField;
        ChromaticAberration chromaticAberration;
        Coroutine routine;

        void Awake()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;
            if (targetCamera == null)
            {
                var origin = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
                if (origin != null)
                    targetCamera = origin.Camera;
            }

            if (targetCamera != null)
            {
                var cameraData = targetCamera.GetUniversalAdditionalCameraData();
                if (cameraData != null)
                    cameraData.renderPostProcessing = true;
            }
        }

        public void Apply(PlayerEffectFlags flags, float duration)
        {
            if (routine != null)
                StopCoroutine(routine);

            routine = StartCoroutine(Run(flags, Mathf.Max(0.1f, duration)));
        }

        IEnumerator Run(PlayerEffectFlags flags, float duration)
        {
            bool useVignette = (flags & PlayerEffectFlags.VignetteBlur) != 0;
            bool useColor = (flags & PlayerEffectFlags.ColorHallucination) != 0;
            bool useBlur = (flags & PlayerEffectFlags.Blur) != 0;
            bool useChromatic = (flags & PlayerEffectFlags.ChromaticAberration) != 0;

            if (useVignette && vignetteRoot != null)
                vignetteRoot.SetActive(true);

            EnsureVolume();

            if (effectsVolume != null)
            {
                if (vignette != null)
                {
                    vignette.intensity.overrideState = true;
                    vignette.intensity.value = useVignette ? vignetteIntensity : 0f;
                    vignette.smoothness.overrideState = true;
                    vignette.smoothness.value = vignetteSmoothness;
                }

                if (colorAdjustments != null)
                {
                    colorAdjustments.colorFilter.overrideState = true;
                    colorAdjustments.colorFilter.value = useColor ? hallucinationColor : Color.white;
                    colorAdjustments.saturation.overrideState = true;
                    colorAdjustments.saturation.value = useColor ? hallucinationSaturation : 0f;
                }

                if (depthOfField != null)
                {
                    depthOfField.active = useBlur;
                    depthOfField.mode.overrideState = true;
                    depthOfField.mode.value = DepthOfFieldMode.Bokeh;
                    depthOfField.focusDistance.overrideState = true;
                    depthOfField.focusDistance.value = blurFocusDistance;
                    depthOfField.aperture.overrideState = true;
                    depthOfField.aperture.value = blurAperture;
                    depthOfField.focalLength.overrideState = true;
                    depthOfField.focalLength.value = blurFocalLength;
                }

                if (chromaticAberration != null)
                {
                    chromaticAberration.intensity.overrideState = true;
                    chromaticAberration.intensity.value = useChromatic ? chromaticIntensity : 0f;
                }

                effectsVolume.weight = 1f;
            }

            yield return new WaitForSeconds(duration);

            if (effectsVolume != null)
                effectsVolume.weight = 0f;
            if (depthOfField != null)
                depthOfField.active = false;
            if (chromaticAberration != null)
                chromaticAberration.intensity.value = 0f;

            if (vignetteRoot != null)
                vignetteRoot.SetActive(false);

            routine = null;
        }

        [ContextMenu("Debug/Vinheta")]
        void DebugVignette()
        {
            Apply(PlayerEffectFlags.VignetteBlur, 2f);
        }

        [ContextMenu("Debug/Cor")]
        void DebugColor()
        {
            Apply(PlayerEffectFlags.ColorHallucination, 2f);
        }

        [ContextMenu("Debug/Radiação")]
        void DebugRadiation()
        {
            Apply(PlayerEffectFlags.Blur | PlayerEffectFlags.ChromaticAberration, 5f);
        }

        void EnsureVolume()
        {
            if (effectsVolume != null && effectsVolume.profile != null)
            {
                if (vignette == null)
                    effectsVolume.profile.TryGet(out vignette);
                if (colorAdjustments == null)
                    effectsVolume.profile.TryGet(out colorAdjustments);
                if (depthOfField == null)
                    effectsVolume.profile.TryGet(out depthOfField);
                if (chromaticAberration == null)
                    effectsVolume.profile.TryGet(out chromaticAberration);
                if (depthOfField == null)
                    depthOfField = effectsVolume.profile.Add<DepthOfField>(true);
                if (chromaticAberration == null)
                    chromaticAberration = effectsVolume.profile.Add<ChromaticAberration>(true);
                return;
            }

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            vignette = profile.Add<Vignette>(true);
            vignette.intensity.overrideState = true;
            vignette.smoothness.overrideState = true;
            vignette.color.overrideState = true;
            vignette.color.value = Color.black;

            colorAdjustments = profile.Add<ColorAdjustments>(true);
            colorAdjustments.colorFilter.overrideState = true;
            colorAdjustments.saturation.overrideState = true;

            depthOfField = profile.Add<DepthOfField>(true);
            depthOfField.active = false;
            depthOfField.mode.overrideState = true;
            depthOfField.mode.value = DepthOfFieldMode.Bokeh;

            chromaticAberration = profile.Add<ChromaticAberration>(true);
            chromaticAberration.intensity.overrideState = true;
            chromaticAberration.intensity.value = 0f;

            var volumeObject = new GameObject("PlayerEffectsVolume");
            volumeObject.transform.SetParent(transform, false);
            effectsVolume = volumeObject.AddComponent<Volume>();
            effectsVolume.isGlobal = true;
            effectsVolume.priority = 1000f;
            effectsVolume.weight = 0f;
            effectsVolume.profile = profile;
        }
    }
}
