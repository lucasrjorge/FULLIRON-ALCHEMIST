using UnityEngine;

namespace Fulliron.Alchemy
{
    public class StationAlert : MonoBehaviour
    {
        [Header("Limiar")]
        [SerializeField, Range(0f, 1f)] float warningThreshold = 0.75f;

        [Header("Visual")]
        [SerializeField] Light alertLight;
        [SerializeField] Renderer alertRenderer;
        [SerializeField] Color calmColor = new Color(0.2f, 0.8f, 0.4f);
        [SerializeField] Color warningColor = new Color(1f, 0.35f, 0.1f);
        [SerializeField] Transform pulseTarget;
        [SerializeField, Min(0f)] float pulseAmplitude = 0.01f;
        [SerializeField, Min(0f)] float pulseSpeed = 6f;

        [Header("Áudio")]
        [SerializeField] AudioSource audioSource;

        Vector3 restPosition;
        bool warning;

        public bool IsWarning => warning;

        void Awake()
        {
            if (pulseTarget != null)
                restPosition = pulseTarget.localPosition;
        }

        public void SetLevel(float normalized)
        {
            bool shouldWarn = normalized >= warningThreshold;
            if (shouldWarn == warning)
            {
                AnimatePulse();
                return;
            }

            warning = shouldWarn;
            Apply();
        }

        void Apply()
        {
            var color = warning ? warningColor : calmColor;

            if (alertLight != null)
            {
                alertLight.enabled = true;
                alertLight.color = color;
                alertLight.intensity = warning ? 2.5f : 0.6f;
            }

            if (alertRenderer != null)
            {
                alertRenderer.material.SetColor("_BaseColor", color);
                alertRenderer.material.SetColor("_Color", color);
            }

            if (audioSource != null)
            {
                if (warning)
                {
                    if (!audioSource.isPlaying)
                        audioSource.Play();
                }
                else
                {
                    audioSource.Stop();
                }
            }
        }

        void AnimatePulse()
        {
            if (!warning || pulseTarget == null)
                return;

            float offset = Mathf.Sin(Time.time * pulseSpeed) * pulseAmplitude;
            pulseTarget.localPosition = restPosition + Vector3.up * offset;
        }
    }
}
