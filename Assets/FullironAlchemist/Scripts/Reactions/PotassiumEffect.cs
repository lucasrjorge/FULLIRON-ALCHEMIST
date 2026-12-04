using System.Collections;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class PotassiumEffect : ReactionEffect
    {
        [SerializeField] Light glow;
        [SerializeField] ParticleSystem sparks;
        [SerializeField] AudioSource audioSource;
        [SerializeField, Range(0.05f, 2f)] float minInterval = 0.16f;
        [SerializeField, Range(0.05f, 3f)] float maxInterval = 0.85f;
        [SerializeField, Range(0f, 1f)] float volume = 0.45f;

        Coroutine clickRoutine;
        bool running;

        void Awake()
        {
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();

            audioSource.spatialBlend = 1f;
            audioSource.playOnAwake = false;
            audioSource.volume = volume;
        }

        public override void PlaySuccess(ReactionEffectContext context)
        {
            StartClicks();
            if (glow != null)
                glow.enabled = true;
            if (sparks != null)
                sparks.Play();
        }

        public override void PlayFailure(ReactionEffectContext context)
        {
            StopClicks();
            if (glow != null)
                glow.enabled = false;
            if (sparks != null)
                sparks.Stop();
        }

        void StartClicks()
        {
            if (running)
                return;

            running = true;
            clickRoutine = StartCoroutine(ClickLoop());
        }

        void StopClicks()
        {
            running = false;
            if (clickRoutine != null)
            {
                StopCoroutine(clickRoutine);
                clickRoutine = null;
            }
        }

        IEnumerator ClickLoop()
        {
            while (running)
            {
                audioSource.PlayOneShot(EffectAudio.Click(), volume);
                yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
            }
        }

        void OnDisable()
        {
            StopClicks();
        }
    }
}
