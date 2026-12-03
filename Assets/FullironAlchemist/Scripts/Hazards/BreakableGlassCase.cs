using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    public class BreakableGlassCase : MonoBehaviour
    {
        [SerializeField] GameObject glass;
        [SerializeField] Collider glassCollider;
        [SerializeField] XRGrabInteractable contentsGrab;
        [SerializeField] Transform contents;
        [SerializeField] ParticleSystem shatterVfx;
        [SerializeField, Min(0f)] float requiredImpact = 0.4f;

        Vector3 contentsRestPosition;
        Quaternion contentsRestRotation;

        public bool IsBroken { get; private set; }
        public Transform Contents => contents;

        void Awake()
        {
            if (contents != null)
            {
                contentsRestPosition = contents.position;
                contentsRestRotation = contents.rotation;
            }

            if (contentsGrab != null)
                contentsGrab.enabled = false;
        }

        public void ResetCase()
        {
            SetBrokenState(false);

            if (contents != null)
            {
                contents.SetPositionAndRotation(contentsRestPosition, contentsRestRotation);
                if (contents.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }

            PrototypeLog.Log("Vitrine restaurada.");
        }

        public void SetBrokenState(bool broken)
        {
            IsBroken = broken;

            if (glassCollider != null)
                glassCollider.enabled = !broken;
            if (glass != null)
                glass.SetActive(!broken);
            if (contentsGrab != null)
                contentsGrab.enabled = broken;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (IsBroken || collision.collider == null)
                return;

            var hammer = collision.collider.GetComponentInParent<EmergencyHammer>();
            if (hammer == null)
                return;

            if (collision.relativeVelocity.magnitude < requiredImpact)
                return;

            Break();
        }

        public void Break()
        {
            if (IsBroken)
                return;

            SetBrokenState(true);

            if (shatterVfx != null)
                shatterVfx.Play();

            PrototypeLog.Log("Vitrine quebrada: arma liberada.");
        }
    }
}
