using System.Collections;
using TMPro;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class TreeReactionEffect : ReactionEffect
    {
        [Header("Crescimento")]
        [SerializeField] Transform visualRoot;
        [SerializeField] Transform swayRoot;
        [SerializeField] Transform[] growthParts = new Transform[0];
        [SerializeField] float[] growthStarts = new float[0];
        [SerializeField] float[] growthEnds = new float[0];
        [SerializeField] float[] growthOvershoot = new float[0];
        [SerializeField, Min(0.1f)] float growDuration = 2.8f;
        [SerializeField] ParticleSystem growVfx;
        [SerializeField] AudioSource audioSource;

        [Header("Falha")]
        [SerializeField] FireHazard fire;
        [SerializeField, Min(0f)] float failureDelay = 2f;
        [SerializeField] ParticleSystem warningSmoke;
        [SerializeField] Light fireLight;
        [SerializeField, Min(0f)] float fireLightIntensity = 4f;
        [SerializeField, Min(0f)] float fireLightFlicker = 1.4f;

        [Header("Extinção")]
        [SerializeField] GameObject warningLabel;
        [SerializeField] TMP_Text warningText;
        [SerializeField] ParticleSystem extinguishSteam;
        [SerializeField] ParticleSystem leafFall;
        [SerializeField] Material charredMaterial;
        [SerializeField, Min(0f)] float messageDuration = 2.5f;

        [Header("Vento")]
        [SerializeField, Min(0f)] float swayDegrees = 0.7f;
        [SerializeField, Min(0f)] float swaySpeed = 0.65f;

        Vector3[] baseScales = new Vector3[0];
        Quaternion swayBaseRotation = Quaternion.identity;
        Coroutine routine;
        bool failureMode;
        bool grown;
        bool extinguished;

        void Awake()
        {
            swayBaseRotation = swayRoot != null ? swayRoot.localRotation : Quaternion.identity;
            CacheGrowthParts();
            SetGrowth(0f);
            SetWarningVisible(false);

            if (growVfx != null)
                growVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (warningSmoke != null)
                warningSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (extinguishSteam != null)
                extinguishSteam.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (leafFall != null)
                leafFall.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void OnEnable()
        {
            if (fire == null)
                return;

            fire.Ignited += OnFireIgnited;
            fire.Extinguished += OnFireExtinguished;
        }

        void OnDisable()
        {
            if (fire == null)
                return;

            fire.Ignited -= OnFireIgnited;
            fire.Extinguished -= OnFireExtinguished;
        }

        public override void PlaySuccess(ReactionEffectContext context)
        {
            Begin(false);
        }

        public override void PlayFailure(ReactionEffectContext context)
        {
            Begin(true);
        }

        void Begin(bool failure)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            failureMode = false;
            grown = false;
            extinguished = false;

            if (fire != null)
                fire.Extinguish();

            failureMode = failure;

            if (warningSmoke != null)
                warningSmoke.Stop();
            if (extinguishSteam != null)
                extinguishSteam.Stop();
            if (leafFall != null)
                leafFall.Stop();

            SetWarningVisible(false);
            SetGrowth(0f);

            if (growVfx != null)
                growVfx.Play();
            if (audioSource != null)
                audioSource.PlayOneShot(EffectAudio.Growth(), 0.65f);

            routine = StartCoroutine(Grow());
        }

        IEnumerator Grow()
        {
            float elapsed = 0f;
            while (elapsed < growDuration)
            {
                elapsed += Time.deltaTime;
                SetGrowth(Mathf.Clamp01(elapsed / growDuration));
                yield return null;
            }

            SetGrowth(1f);
            grown = true;

            if (growVfx != null)
                growVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            if (failureMode)
            {
                if (warningSmoke != null)
                    warningSmoke.Play();

                yield return new WaitForSeconds(failureDelay);

                if (warningSmoke != null)
                    warningSmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (fire != null)
                    fire.Ignite();
            }

            routine = null;
        }

        void Update()
        {
            if (swayRoot == null || !grown)
                return;

            float time = Time.time * swaySpeed * Mathf.PI * 2f;
            float x = Mathf.Sin(time) * swayDegrees;
            float z = Mathf.Sin(time * 0.73f + 1.7f) * swayDegrees * 0.6f;
            swayRoot.localRotation = swayBaseRotation * Quaternion.Euler(x, 0f, z);

            if (fireLight != null && fire != null && fire.IsBurning)
            {
                float noise = Mathf.PerlinNoise(Time.time * 9f, 0.37f);
                fireLight.intensity = fireLightIntensity + (noise - 0.5f) * 2f * fireLightFlicker;
            }
        }

        void OnFireIgnited(FireHazard hazard)
        {
            if (!failureMode)
                return;

            SetWarningText("FOGO! Apague com o balde d'água.", true);
        }

        void OnFireExtinguished(FireHazard hazard)
        {
            if (!failureMode || extinguished)
                return;

            extinguished = true;
            SetWarningVisible(false);
            SetCharred();

            if (extinguishSteam != null)
                extinguishSteam.Play();
            if (leafFall != null)
                leafFall.Play();

            SetWarningText("Fogo apagado. A árvore ficou carbonizada.", false);
            StartCoroutine(ShowMessageBriefly());

            PrototypeLog.Log("Árvore: fogo apagado com o balde.");
        }

        IEnumerator ShowMessageBriefly()
        {
            if (warningLabel != null)
                warningLabel.SetActive(true);

            yield return new WaitForSeconds(messageDuration);

            if (warningLabel != null)
                warningLabel.SetActive(false);
        }

        void CacheGrowthParts()
        {
            if (growthParts == null)
                growthParts = new Transform[0];

            baseScales = new Vector3[growthParts.Length];
            for (int i = 0; i < growthParts.Length; i++)
            {
                var part = growthParts[i];
                baseScales[i] = part != null ? part.localScale : Vector3.one;
            }
        }

        void SetGrowth(float progress)
        {
            if (growthParts == null)
                return;

            for (int i = 0; i < growthParts.Length; i++)
            {
                var part = growthParts[i];
                if (part == null)
                    continue;

                float start = i < growthStarts.Length ? growthStarts[i] : 0f;
                float end = i < growthEnds.Length ? growthEnds[i] : 1f;
                float overshoot = i < growthOvershoot.Length ? growthOvershoot[i] : 0f;

                float local = end > start ? Mathf.Clamp01((progress - start) / (end - start)) : progress;
                float scale = Ease(local, overshoot);
                part.localScale = baseScales[i] * Mathf.Max(0.0001f, scale);
            }
        }

        static float Ease(float value, float overshoot)
        {
            if (value <= 0f)
                return 0f;
            if (value >= 1f)
                return 1f;

            if (overshoot <= 0f)
                return 1f - Mathf.Pow(1f - value, 3f);

            const float c1 = 1.20158f;
            const float c3 = c1 + 1f;
            float p = value - 1f;
            float back = 1f + c3 * p * p * p + c1 * p * p;
            return Mathf.Lerp(back, 1f, overshoot);
        }

        void SetCharred()
        {
            if (charredMaterial == null || visualRoot == null)
                return;

            var renderers = visualRoot.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null)
                    continue;

                var materials = renderer.sharedMaterials;
                for (int j = 0; j < materials.Length; j++)
                    materials[j] = charredMaterial;
                renderer.sharedMaterials = materials;
            }
        }

        void SetWarningText(string message, bool alarm)
        {
            if (warningText != null)
            {
                warningText.text = message;
                warningText.color = alarm
                    ? new Color(1f, 0.62f, 0.16f)
                    : new Color(0.72f, 0.95f, 0.72f);
            }

            if (warningLabel != null)
                warningLabel.SetActive(true);
        }

        void SetWarningVisible(bool visible)
        {
            if (warningLabel != null)
                warningLabel.SetActive(visible);
        }
    }
}
