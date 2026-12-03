using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PumpHandle : MonoBehaviour
    {
        [SerializeField] Vector3 localAxis = Vector3.down;
        [SerializeField, Min(0.01f)] float triggerDistance = 0.08f;

        [SerializeField] UnityEvent onPumped = new UnityEvent();

        XRGrabInteractable grab;
        IXRSelectInteractor interactor;
        Vector3 restLocalPosition;
        bool latched;

        public UnityEvent OnPumped => onPumped;

        public float Compression01
        {
            get
            {
                float displacement = Vector3.Dot(transform.localPosition - restLocalPosition,
                    localAxis.normalized);
                return Mathf.Clamp01(displacement / Mathf.Max(0.0001f, triggerDistance));
            }
        }

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            if (grab == null)
                Debug.LogError($"[Fulliron] PumpHandle '{name}': XRGrabInteractable ausente.", this);

            restLocalPosition = transform.localPosition;
        }

        void OnEnable()
        {
            if (grab == null)
                grab = GetComponent<XRGrabInteractable>();
            if (grab == null)
                return;

            grab.selectEntered.AddListener(OnSelected);
            grab.selectExited.AddListener(OnDeselected);
        }

        void OnDisable()
        {
            if (grab == null)
                return;

            grab.selectEntered.RemoveListener(OnSelected);
            grab.selectExited.RemoveListener(OnDeselected);
            interactor = null;
        }

        void OnSelected(SelectEnterEventArgs args)
        {
            interactor = args.interactorObject;
        }

        void OnDeselected(SelectExitEventArgs args)
        {
            interactor = null;
        }

        void Update()
        {
            Vector3 axis = localAxis.normalized;
            float displacement = Vector3.Dot(transform.localPosition - restLocalPosition, axis);

            if (!latched && displacement >= triggerDistance)
            {
                latched = true;
                onPumped.Invoke();
                HapticFeedback.Pulse(interactor, 0.35f, 0.05f);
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
