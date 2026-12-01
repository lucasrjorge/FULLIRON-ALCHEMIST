using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class CrankWheel : MonoBehaviour
    {
        [Header("Pivô e eixo")]
        [Tooltip("Centro fixo da manivela. Se vazio, usa o próprio transform.")]
        [SerializeField] Transform center;
        [SerializeField] Vector3 localAxis = Vector3.up;
        [SerializeField, Min(1f)] float degreesForFullTurn = 360f;

        [Header("Eventos")]
        [SerializeField] UnityEvent onCranked = new UnityEvent();
        [SerializeField] UnityEvent<float> onProgress = new UnityEvent<float>();

        XRGrabInteractable grab;
        Transform hand;
        Vector3 previousDirection;
        bool tracking;

        public float NetDegrees { get; private set; }
        public float Progress01 => Mathf.Clamp01(Mathf.Abs(NetDegrees) / degreesForFullTurn);
        public Transform Pivot => center != null ? center : transform;

        public event Action<float> Cranked;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            if (grab == null)
                Debug.LogError($"[Fulliron] CrankWheel '{name}': XRGrabInteractable ausente.", this);
        }

        void OnEnable()
        {
            if (grab == null)
                grab = GetComponent<XRGrabInteractable>();

            if (grab != null)
            {
                grab.selectEntered.AddListener(OnSelectEntered);
                grab.selectExited.AddListener(OnSelectExited);
            }
        }

        void OnDisable()
        {
            if (grab != null)
            {
                grab.selectEntered.RemoveListener(OnSelectEntered);
                grab.selectExited.RemoveListener(OnSelectExited);
            }

            hand = null;
            tracking = false;
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            hand = args.interactorObject.transform;
            BeginTracking();
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            hand = null;
            tracking = false;
        }

        void BeginTracking()
        {
            if (hand == null)
                return;

            var pivot = Pivot;
            Vector3 axis = pivot.TransformDirection(localAxis.normalized);
            Vector3 toHand = Vector3.ProjectOnPlane(hand.position - pivot.position, axis);
            if (toHand.sqrMagnitude < 0.0001f)
            {
                tracking = false;
                return;
            }

            previousDirection = toHand.normalized;
            tracking = true;
        }

        void Update()
        {
            if (hand == null)
                return;

            if (!tracking)
            {
                BeginTracking();
                if (!tracking)
                    return;
            }

            var pivot = Pivot;
            Vector3 axis = pivot.TransformDirection(localAxis.normalized);
            Vector3 toHand = Vector3.ProjectOnPlane(hand.position - pivot.position, axis);
            if (toHand.sqrMagnitude < 0.0001f)
                return;

            Vector3 direction = toHand.normalized;
            float delta = Vector3.SignedAngle(previousDirection, direction, axis);
            previousDirection = direction;

            if (Mathf.Abs(delta) < 0.0001f)
                return;

            NetDegrees += delta;
            onCranked.Invoke();
            onProgress.Invoke(Progress01);
            Cranked?.Invoke(Progress01);
        }

        public void ResetCrank()
        {
            NetDegrees = 0f;
            if (hand != null)
                BeginTracking();
            onProgress.Invoke(Progress01);
            Cranked?.Invoke(Progress01);
        }
    }
}
