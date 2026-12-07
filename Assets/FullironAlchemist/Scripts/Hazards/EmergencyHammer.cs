using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class EmergencyHammer : MonoBehaviour
    {
        [SerializeField, Min(0f)] float minimumSpeed = 0.35f;
        [SerializeField, Min(0f)] float strikeCooldown = 0.35f;

        XRGrabInteractable grab;
        Vector3 lastPosition;
        float speed;
        float nextStrikeTime;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            lastPosition = transform.position;
        }

        void Update()
        {
            float delta = Time.deltaTime;
            if (delta <= 0f)
                return;

            speed = (transform.position - lastPosition).magnitude / delta;
            lastPosition = transform.position;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.collider == null)
                return;

            if (collision.relativeVelocity.magnitude < minimumSpeed)
                return;

            Strike(collision.collider);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other == null)
                return;

            Strike(other);
        }

        void OnTriggerStay(Collider other)
        {
            if (other == null)
                return;

            if (grab != null && !grab.isSelected)
                return;

            if (speed < minimumSpeed)
                return;

            Strike(other);
        }

        void Strike(Collider other)
        {
            if (Time.time < nextStrikeTime)
                return;

            var zone = other.GetComponentInParent<BreakableGlassStrikeZone>();
            if (zone != null)
            {
                if (zone.TryStrike())
                    nextStrikeTime = Time.time + strikeCooldown;
                return;
            }

            var breakable = other.GetComponentInParent<BreakableGlassCase>();
            if (breakable == null || breakable.IsBroken)
                return;

            if (grab != null && !grab.isSelected && speed < minimumSpeed)
                return;

            breakable.Break();
            nextStrikeTime = Time.time + strikeCooldown;
        }
    }
}
