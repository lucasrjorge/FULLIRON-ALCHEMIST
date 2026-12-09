using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    public class StylusDock : MonoBehaviour
    {
        [SerializeField] Transform home;
        [SerializeField] XRGrabInteractable grab;
        [SerializeField] Rigidbody body;
        [SerializeField] float floorHeight = 0.15f;
        [SerializeField, Min(0.1f)] float returnDelay = 10f;

        float floorTime;

        void Awake()
        {
            if (grab == null)
                grab = GetComponent<XRGrabInteractable>();
            if (body == null)
                body = GetComponent<Rigidbody>();
        }

        void Update()
        {
            bool held = grab != null && grab.isSelected;
            bool onFloor = !held && transform.position.y <= floorHeight;

            if (!onFloor)
            {
                floorTime = 0f;
                return;
            }

            floorTime += Time.deltaTime;
            if (floorTime >= returnDelay)
                ReturnHome();
        }

        public void ReturnHome()
        {
            floorTime = 0f;
            if (home == null)
                return;

            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            transform.SetPositionAndRotation(home.position, home.rotation);
            PrototypeLog.Log("Estilete devolvido ao apoio.");
        }
    }
}
