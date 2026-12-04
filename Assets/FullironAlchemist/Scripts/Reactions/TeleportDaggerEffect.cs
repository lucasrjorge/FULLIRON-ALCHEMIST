using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class TeleportDaggerEffect : ReactionEffect
    {
        [Header("Arremesso")]
        [SerializeField] Rigidbody body;
        [SerializeField, Min(0.1f)] float minThrowSpeed = 2f;
        [SerializeField, Min(0.1f)] float throwWindow = 5f;
        [SerializeField, Min(0f)] float groundProbeHeight = 2f;
        [SerializeField] LayerMask groundMask = ~0;

        [Header("Visual")]
        [SerializeField] ParticleSystem teleportVfx;
        [SerializeField] Light flash;
        [SerializeField] AudioSource audioSource;

        XRGrabInteractable grab;
        float releasedAt;
        bool released;
        bool armed;
        bool teleported;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            if (body == null)
                body = GetComponent<Rigidbody>();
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
            armed = false;
            released = false;
            teleported = false;
        }

        public override void PlayFailure(ReactionEffectContext context)
        {
            gameObject.SetActive(false);
        }

        void OnSelected(SelectEnterEventArgs args)
        {
            released = false;
            armed = false;
            teleported = false;
        }

        void OnReleased(SelectExitEventArgs args)
        {
            released = true;
            releasedAt = Time.time;
        }

        void Update()
        {
            if (!released || armed || teleported || body == null || body.isKinematic)
                return;
            if (Time.time - releasedAt > throwWindow)
                return;
            if (body.linearVelocity.magnitude >= minThrowSpeed)
                armed = true;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!armed || teleported || collision.collider == null)
                return;
            if (collision.collider.GetComponentInParent<XROrigin>() != null)
                return;

            var contact = collision.GetContact(0);
            Vector3 target = contact.point;
            if (Physics.Raycast(contact.point + Vector3.up * 0.2f, Vector3.down,
                    out var groundHit, groundProbeHeight, groundMask, QueryTriggerInteraction.Ignore))
                target = groundHit.point;

            Teleport(target);
        }

        void Teleport(Vector3 target)
        {
            var origin = Object.FindAnyObjectByType<XROrigin>();
            if (origin == null || origin.Camera == null)
                return;

            teleported = true;
            armed = false;
            released = false;

            float eyeHeight = origin.Camera.transform.position.y - origin.transform.position.y;
            Vector3 cameraTarget = target + Vector3.up * Mathf.Max(0.2f, eyeHeight);
            Vector3 delta = cameraTarget - origin.Camera.transform.position;
            origin.transform.position += delta;

            if (teleportVfx != null)
            {
                teleportVfx.transform.position = target + Vector3.up * 0.1f;
                teleportVfx.Play();
            }

            if (audioSource != null)
                audioSource.PlayOneShot(EffectAudio.Teleport(), 0.8f);

            if (flash != null)
            {
                flash.transform.position = target + Vector3.up * 0.5f;
                flash.enabled = true;
                CancelInvoke(nameof(DisableFlash));
                Invoke(nameof(DisableFlash), 0.15f);
            }

            PrototypeLog.Log("Adaga: jogador teletransportado.");
        }

        void DisableFlash()
        {
            if (flash != null)
                flash.enabled = false;
        }
    }
}
