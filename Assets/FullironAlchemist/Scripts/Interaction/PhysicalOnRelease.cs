using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    public class PhysicalOnRelease : MonoBehaviour
    {
        XRGrabInteractable grab;
        Rigidbody body;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();

            if (grab != null)
                grab.selectExited.AddListener(OnSelectExited);
        }

        void OnDestroy()
        {
            if (grab != null)
                grab.selectExited.RemoveListener(OnSelectExited);
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (body == null)
                return;

            body.isKinematic = false;
            body.useGravity = true;
            body.WakeUp();
        }
    }
}
