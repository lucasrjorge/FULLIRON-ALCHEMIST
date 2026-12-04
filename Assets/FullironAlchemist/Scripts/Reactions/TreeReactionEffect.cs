using System.Collections;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class TreeReactionEffect : ReactionEffect
    {
        [SerializeField] Transform roots;
        [SerializeField] Transform trunk;
        [SerializeField] Transform canopy;
        [SerializeField] FireHazard fire;
        [SerializeField] ParticleSystem growVfx;
        [SerializeField, Min(0.1f)] float growDuration = 2.8f;
        [SerializeField, Min(0f)] float failureDelay = 2f;
        [SerializeField] AudioSource audioSource;

        Vector3 rootsScale;
        Vector3 trunkScale;
        Vector3 canopyScale;
        Coroutine routine;

        void Awake()
        {
            rootsScale = roots != null ? roots.localScale : Vector3.one;
            trunkScale = trunk != null ? trunk.localScale : Vector3.one;
            canopyScale = canopy != null ? canopy.localScale : Vector3.one;
            SetGrowth(0f, 0f, 0f);
        }

        public override void PlaySuccess(ReactionEffectContext context)
        {
            Begin(false, context);
        }

        public override void PlayFailure(ReactionEffectContext context)
        {
            Begin(true, context);
        }

        void Begin(bool failure, ReactionEffectContext context)
        {
            if (routine != null)
                StopCoroutine(routine);

            if (fire != null)
                fire.Extinguish();

            SetGrowth(0f, 0f, 0f);
            if (growVfx != null)
                growVfx.Play();
            if (audioSource != null)
                audioSource.Play();

            routine = StartCoroutine(Grow(failure));
        }

        IEnumerator Grow(bool failure)
        {
            float elapsed = 0f;
            while (elapsed < growDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / growDuration);
                float rootProgress = Mathf.Clamp01(progress * 1.8f);
                float trunkProgress = Mathf.Clamp01((progress - 0.18f) * 1.55f);
                float canopyProgress = Mathf.Clamp01((progress - 0.48f) * 1.9f);
                SetGrowth(rootProgress, trunkProgress, canopyProgress);
                yield return null;
            }

            SetGrowth(1f, 1f, 1f);
            if (growVfx != null)
                growVfx.Stop();

            if (failure)
            {
                yield return new WaitForSeconds(failureDelay);
                if (fire != null)
                    fire.Ignite();
            }

            routine = null;
        }

        void SetGrowth(float rootProgress, float trunkProgress, float canopyProgress)
        {
            if (roots != null)
                roots.localScale = rootsScale * Mathf.Max(0.001f, rootProgress);
            if (trunk != null)
                trunk.localScale = trunkScale * Mathf.Max(0.001f, trunkProgress);
            if (canopy != null)
                canopy.localScale = canopyScale * Mathf.Max(0.001f, canopyProgress);
        }
    }
}
