using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PumpHandle : MonoBehaviour
    {
        [SerializeField] Vector3 localAxis = Vector3.down;
        [SerializeField, Min(0.01f)] float triggerDistance = 0.08f;

        [SerializeField] UnityEvent onPumped = new UnityEvent();

        XRGrabInteractable grab;
        Vector3 restLocalPosition;
        bool latched;

        public UnityEvent OnPumped => onPumped;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            if (grab == null)
                Debug.LogError($"[Fulliron] PumpHandle '{name}': XRGrabInteractable ausente.", this);

            restLocalPosition = transform.localPosition;
        }

        void Update()
        {
            Vector3 axis = localAxis.normalized;
            float displacement = Vector3.Dot(transform.localPosition - restLocalPosition, axis);

            if (!latched && displacement >= triggerDistance)
            {
                latched = true;
                onPumped.Invoke();
                PrototypeLog.Log($"Pump '{name}': bombeada.");
            }
            else if (latched && displacement < triggerDistance * 0.5f)
            {
                latched = false;
            }
        }

        [ContextMenu("Debug/Capturar posição de repouso")]
        void CaptureRestPosition()
        {
            restLocalPosition = transform.localPosition;
        }
    }
}
