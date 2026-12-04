using UnityEngine;

namespace Fulliron.Alchemy
{
    public class HurricaneEffect : ReactionEffect
    {
        [SerializeField] Transform vortexRoot;
        [SerializeField] ParticleSystem vortexParticles;
        [SerializeField] AudioSource audioSource;
        [SerializeField] Light glow;
        [SerializeField, Min(0f)] float spinSpeed = 220f;
        [SerializeField, Min(0f)] float pulseSpeed = 2.5f;
        [SerializeField, Range(0f, 0.4f)] float pulseAmount = 0.08f;

        Vector3 baseScale;
        bool running;

        void Awake()
        {
            if (vortexRoot != null)
                baseScale = vortexRoot.localScale;
        }

        public override void PlaySuccess(ReactionEffectContext context)
        {
            running = true;
            if (vortexParticles != null)
                vortexParticles.Play();
            if (audioSource != null)
            {
                audioSource.clip = EffectAudio.Wind();
                audioSource.loop = true;
                audioSource.Play();
            }
            if (glow != null)
                glow.enabled = true;
        }

        public override void PlayFailure(ReactionEffectContext context)
        {
            running = false;
            if (vortexParticles != null)
                vortexParticles.Stop();
            if (audioSource != null)
                audioSource.Stop();
            if (glow != null)
                glow.enabled = false;
        }

        void Update()
        {
            if (!running || vortexRoot == null)
                return;

            vortexRoot.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
            vortexRoot.localScale = baseScale * pulse;
        }
    }
}
