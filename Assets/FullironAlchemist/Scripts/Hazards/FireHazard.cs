using System;
using System.Collections;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class FireHazard : MonoBehaviour
    {
        [Header("Visual")]
        [SerializeField] GameObject fireRoot;
        [SerializeField] Light fireLight;
        [SerializeField] ParticleSystem fireParticles;
        [SerializeField] AudioSource fireAudio;

        [Header("Ajustes")]
        [SerializeField, Min(0f)] float autoExtinguishAfter;

        Coroutine autoRoutine;

        public event Action<FireHazard> Ignited;
        public event Action<FireHazard> Extinguished;

        public bool IsBurning { get; private set; }

        void Awake()
        {
            if (fireAudio != null)
            {
                fireAudio.playOnAwake = false;
                fireAudio.loop = true;
                if (fireAudio.clip == null)
                    fireAudio.clip = EffectAudio.Fire();
            }

            SetBurning(false);
        }

        public void Ignite(float duration = 0f)
        {
            if (autoRoutine != null)
            {
                StopCoroutine(autoRoutine);
                autoRoutine = null;
            }

            SetBurning(true);

            float wait = duration > 0f ? duration : autoExtinguishAfter;
            if (wait > 0f)
                autoRoutine = StartCoroutine(AutoExtinguish(wait));

            PrototypeLog.Log($"Fogo aceso em '{name}'.");
        }

        public void Extinguish()
        {
            if (autoRoutine != null)
            {
                StopCoroutine(autoRoutine);
                autoRoutine = null;
            }

            if (!IsBurning)
                return;

            SetBurning(false);
            PrototypeLog.Log($"Fogo apagado em '{name}'.");
        }

        IEnumerator AutoExtinguish(float duration)
        {
            yield return new WaitForSeconds(duration);
            Extinguish();
            autoRoutine = null;
        }

        void SetBurning(bool burning)
        {
            bool changed = IsBurning != burning;
            IsBurning = burning;

            if (fireRoot != null)
                fireRoot.SetActive(burning);

            if (fireLight != null)
                fireLight.enabled = burning;

            if (fireParticles != null)
            {
                if (burning)
                    fireParticles.Play();
                else
                    fireParticles.Stop();
            }

            if (fireAudio != null)
            {
                if (burning)
                {
                    if (!fireAudio.isPlaying)
                        fireAudio.Play();
                }
                else
                {
                    fireAudio.Stop();
                }
            }

            if (!changed)
                return;

            if (burning)
                Ignited?.Invoke(this);
            else
                Extinguished?.Invoke(this);
        }
    }
}
