using System.Collections;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class RadiationBurstEffect : ReactionEffect
    {
        [SerializeField] Light flash;
        [SerializeField] ParticleSystem burst;
        [SerializeField] ParticleSystem fallout;
        [SerializeField] AudioSource audioSource;
        [SerializeField, Min(0.1f)] float duration = 3.5f;
        [SerializeField, Min(0f)] float pushRadius = 2.2f;
        [SerializeField, Min(0f)] float pushForce = 4f;
        [SerializeField] LayerMask affectedLayers = ~0;

        public override void PlaySuccess(ReactionEffectContext context)
        {
            gameObject.SetActive(false);
        }

        public override void PlayFailure(ReactionEffectContext context)
        {
            if (burst != null)
                burst.Play();
            if (fallout != null)
                fallout.Play();
            if (audioSource != null)
                audioSource.PlayOneShot(EffectAudio.Explosion(), 0.9f);

            PushNearby();
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                if (flash != null)
                {
                    flash.enabled = true;
                    flash.intensity = Mathf.Lerp(14f, 0f, progress);
                }
                yield return null;
            }

            if (flash != null)
                flash.enabled = false;

            Destroy(gameObject, 0.1f);
        }

        void PushNearby()
        {
            var hits = Physics.OverlapSphere(transform.position, pushRadius, affectedLayers);
            for (int i = 0; i < hits.Length; i++)
            {
                var body = hits[i] != null ? hits[i].attachedRigidbody : null;
                if (body == null || body.isKinematic)
                    continue;
                if (body.transform.IsChildOf(transform))
                    continue;

                Vector3 direction = body.worldCenterOfMass - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.0001f)
                    continue;

                body.AddForce(direction.normalized * pushForce, ForceMode.VelocityChange);
            }
        }
    }
}
