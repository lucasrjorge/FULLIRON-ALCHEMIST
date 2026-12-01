using System.Collections;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class PlayerEffectController : MonoBehaviour
    {
        [Header("Overlays")]
        [SerializeField] GameObject vignetteRoot;
        [SerializeField] Camera targetCamera;

        [Header("Cor")]
        [SerializeField] Color hallucinationColor = new Color(0.75f, 0.35f, 0.85f);
        [SerializeField, Min(0f)] float hallucinationIntensity = 0.35f;

        Coroutine routine;
        Color originalColor;
        bool captured;

        public void Apply(PlayerEffectFlags flags, float duration)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }

            routine = StartCoroutine(Run(flags, Mathf.Max(0.1f, duration)));
        }

        IEnumerator Run(PlayerEffectFlags flags, float duration)
        {
            if ((flags & PlayerEffectFlags.VignetteBlur) != 0 && vignetteRoot != null)
                vignetteRoot.SetActive(true);

            if ((flags & PlayerEffectFlags.ColorHallucination) != 0 && targetCamera != null)
            {
                if (!captured)
                {
                    originalColor = targetCamera.backgroundColor;
                    captured = true;
                }
                targetCamera.backgroundColor = Color.Lerp(originalColor, hallucinationColor, hallucinationIntensity);
            }

            yield return new WaitForSeconds(duration);

            if (vignetteRoot != null)
                vignetteRoot.SetActive(false);

            if (captured && targetCamera != null)
            {
                targetCamera.backgroundColor = originalColor;
                captured = false;
            }

            routine = null;
        }
    }
}
