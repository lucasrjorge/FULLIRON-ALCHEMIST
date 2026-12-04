using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class FireballEffect : ReactionEffect
    {
        [Header("Arremesso")]
        [SerializeField] Rigidbody body;
        [SerializeField, Min(0.1f)] float minThrowSpeed = 1.5f;
        [SerializeField, Min(0.1f)] float throwWindow = 5f;
        [SerializeField] GameObject scorchPrefab;
        [SerializeField, Min(0f)] float scorchLift = 0.01f;

        [Header("Falha")]
        [SerializeField, Min(0.1f)] float growDuration = 3.5f;
        [SerializeField, Min(0f)] float growScale = 3f;
        [SerializeField, Min(0f)] float explosionRadius = 2.5f;
        [SerializeField] GameObject labFirePrefab;
        [SerializeField] Vector3[] labFireOffsets =
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(1.8f, 0f, 1.2f),
            new Vector3(-1.8f, 0f, 1.2f)
        };

        [Header("Visual")]
        [SerializeField] Transform visualRoot;
        [SerializeField] Light glow;
        [SerializeField] ParticleSystem flames;
        [SerializeField] ParticleSystem embers;
        [SerializeField] AudioSource audioSource;

        XRGrabInteractable grab;
        Vector3 baseScale;
        float releasedAt;
        bool released;
        bool armed;
        bool failureMode;
        bool spent;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            if (body == null)
                body = GetComponent<Rigidbody>();
            if (visualRoot == null)
                visualRoot = transform;
            baseScale = visualRoot.localScale;
        }

        void OnEnable()
        {
            if (grab == null)
                grab = GetComponent<XRGrabInteractable>();
            if (grab != null)
            {
                grab.selectEntered.AddListener(OnSelected);
                grab.selectExited.AddListener(OnReleased);
            }
        }

        void OnDisable()
        {
            if (grab != null)
            {
                grab.selectEntered.RemoveListener(OnSelected);
                grab.selectExited.RemoveListener(OnReleased);
            }
        }

        public override void PlaySuccess(ReactionEffectContext context)
        {
            failureMode = false;
            spent = false;
            armed = false;
            released = false;
            visualRoot.localScale = baseScale;
            if (glow != null)
                glow.enabled = true;
            if (flames != null)
                flames.Play();
        }

        public override void PlayFailure(ReactionEffectContext context)
        {
            failureMode = true;
            spent = false;
            armed = false;
            released = false;
            if (grab != null)
                grab.enabled = false;
            if (body != null)
                body.isKinematic = true;

            var colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;

            StartCoroutine(GrowAndExplode(context));
        }

        void OnSelected(SelectEnterEventArgs args)
        {
            released = false;
            armed = false;
        }

        void OnReleased(SelectExitEventArgs args)
        {
            released = true;
            releasedAt = Time.time;
        }

        void Update()
        {
            if (failureMode || spent || !released || armed || body == null || body.isKinematic)
                return;
            if (Time.time - releasedAt > throwWindow)
                return;
            if (body.linearVelocity.magnitude >= minThrowSpeed)
                armed = true;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (failureMode || spent || !armed || collision.collider == null)
                return;

            spent = true;
            armed = false;
            released = false;

            var contact = collision.GetContact(0);
            if (scorchPrefab != null)
            {
                var rotation = Quaternion.FromToRotation(Vector3.up, contact.normal);
                Instantiate(scorchPrefab, contact.point + contact.normal * scorchLift, rotation);
            }

            if (embers != null)
            {
                embers.transform.position = contact.point + contact.normal * 0.05f;
                embers.Play();
            }

            if (glow != null)
                glow.enabled = false;
            if (flames != null)
                flames.Stop();

            if (audioSource != null)
                audioSource.PlayOneShot(EffectAudio.Whoosh(), 0.4f);

            Destroy(gameObject, 0.35f);
        }

        IEnumerator GrowAndExplode(ReactionEffectContext context)
        {
            if (audioSource != null)
                audioSource.PlayOneShot(EffectAudio.Fire(), 0.7f);

            float elapsed = 0f;
            while (elapsed < growDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / growDuration);
                float scale = Mathf.Lerp(1f, growScale, progress * progress);
                visualRoot.localScale = baseScale * scale;

                if (glow != null)
                    glow.intensity = Mathf.Lerp(3f, 10f, progress);
                if (flames != null)
                    flames.transform.localScale = Vector3.one * scale;

                yield return null;
            }

            if (audioSource != null)
                audioSource.PlayOneShot(EffectAudio.Explosion(), 1f);

            Vector3 origin = transform.position;
            for (int i = 0; i < labFireOffsets.Length; i++)
            {
                Vector3 position = origin + labFireOffsets[i];
                if (labFirePrefab != null)
                {
                    var fire = Instantiate(labFirePrefab, position, Quaternion.identity);
                    fire.GetComponent<FireHazard>()?.Ignite();
                }
            }

            if (context != null && context.labFire != null)
                context.labFire.Ignite();

            var hits = Physics.OverlapSphere(origin, explosionRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                var hitBody = hits[i] != null ? hits[i].attachedRigidbody : null;
                if (hitBody == null || hitBody.isKinematic)
                    continue;
                if (hitBody.transform.IsChildOf(transform))
                    continue;

                Vector3 direction = hitBody.worldCenterOfMass - origin;
                direction.y = Mathf.Abs(direction.y) + 0.2f;
                hitBody.AddForce(direction.normalized * 5f, ForceMode.VelocityChange);
            }

            Destroy(gameObject, 0.15f);
        }
    }
}
