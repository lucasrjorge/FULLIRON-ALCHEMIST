using System.Collections;
using UnityEngine;
using UnityEngine.VFX;

namespace Fulliron.Alchemy
{
    public class ComponentStateVfx : MonoBehaviour
    {
        const string PulseResourcePath = "VFX/Comp_StatePulse";

        [SerializeField, Min(0.05f)] float pulseDuration = 0.6f;
        [SerializeField, Min(0f)] float pulseScale = 0.75f;

        AlchemicalItem item;
        VisualEffect effect;
        AlchemicalComponent lastComponent;
        ComponentState lastState;
        Coroutine pulseRoutine;
        bool skippedInitialShelfState;
        static bool warnedMissingAsset;

        void Awake()
        {
            item = GetComponent<AlchemicalItem>();
            if (item != null)
            {
                lastComponent = item.Component;
                lastState = item.State;
            }

            EnsureEffect();
            if (effect != null)
            {
                effect.gameObject.SetActive(false);
                effect.Stop();
            }
        }

        void OnEnable()
        {
            if (item == null)
                item = GetComponent<AlchemicalItem>();
            if (item != null)
                item.Changed += OnItemChanged;
        }

        void OnDisable()
        {
            if (item != null)
                item.Changed -= OnItemChanged;
            StopPulse();
        }

        void OnItemChanged(AlchemicalItem changed)
        {
            if (changed == null)
                return;

            if (changed.Component == lastComponent && changed.State == lastState)
                return;

            if (!skippedInitialShelfState && GetComponent<ShelfItem>() != null)
            {
                skippedInitialShelfState = true;
                lastComponent = changed.Component;
                lastState = changed.State;
                return;
            }

            lastComponent = changed.Component;
            lastState = changed.State;
            PlayPulse();
        }

        public void PlayPulse()
        {
            EnsureEffect();
            if (effect == null)
                return;

            if (pulseRoutine != null)
                StopCoroutine(pulseRoutine);

            effect.gameObject.SetActive(true);
            effect.pause = false;
            effect.Reinit();
            effect.Play();
            pulseRoutine = StartCoroutine(StopAfterPulse());
        }

        IEnumerator StopAfterPulse()
        {
            yield return new WaitForSeconds(pulseDuration);
            if (effect != null)
                effect.Stop();
            pulseRoutine = null;
        }

        void EnsureEffect()
        {
            if (effect != null)
                return;

            var asset = Resources.Load<VisualEffectAsset>(PulseResourcePath);
            if (asset == null)
            {
                if (!warnedMissingAsset)
                {
                    warnedMissingAsset = true;
                    Debug.LogWarning($"[Fulliron] VFX de estado não encontrado em Resources/{PulseResourcePath}.");
                }
                return;
            }

            var visual = new GameObject("StatePulseVfx");
            visual.SetActive(false);
            visual.transform.SetParent(transform, false);

            var bounds = GetVisualBounds();
            visual.transform.localPosition = transform.InverseTransformPoint(bounds.center);
            float size = Mathf.Clamp(bounds.size.magnitude * pulseScale, 0.35f, 1.4f);
            visual.transform.localScale = Vector3.one * size;

            effect = visual.AddComponent<VisualEffect>();
            effect.visualEffectAsset = asset;
        }

        Bounds GetVisualBounds()
        {
            bool hasBounds = false;
            var bounds = new Bounds(transform.position, Vector3.one * 0.1f);
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || renderer.GetComponent<VisualEffect>() != null
                    || renderer.transform.name == "Label")
                    continue;

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return bounds;
        }

        void StopPulse()
        {
            if (pulseRoutine != null)
            {
                StopCoroutine(pulseRoutine);
                pulseRoutine = null;
            }

            if (effect != null)
            {
                effect.Stop();
            }
        }
    }
}
