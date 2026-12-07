using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class StationLever : MonoBehaviour
    {
        [Header("Eixo e curso")]
        [SerializeField] Vector3 localAxis = Vector3.right;
        [SerializeField] Vector3 handleRestDirection = Vector3.forward;
        [SerializeField] bool useRestLocalRotation;
        [SerializeField] Quaternion restLocalRotation = Quaternion.identity;
        [SerializeField] float minAngle;
        [SerializeField, Min(0f)] float maxAngle = 30f;
        [SerializeField] float onAngle = 10f;
        [SerializeField] float angleSign = 1f;

        [Header("Estado")]
        [SerializeField] bool startOn;
        [SerializeField, Min(0f)] float returnSpeed = 150f;

        XRGrabInteractable grab;
        IXRSelectInteractor interactor;
        Transform hand;
        Quaternion restRotation;
        Vector3 hingeWorld;
        Vector3 referenceWorld;
        float angle;
        float grabOffset;
        float targetAngle;

        public bool IsOn { get; private set; }
        public float Angle => angle;
        public event Action<bool> Toggled;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            restRotation = useRestLocalRotation ? restLocalRotation : transform.localRotation;
            var parentRotation = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
            hingeWorld = parentRotation * (restRotation * localAxis.normalized);
            referenceWorld = parentRotation * (restRotation * handleRestDirection.normalized);
            IsOn = startOn;
            angle = startOn ? maxAngle : minAngle;
            targetAngle = angle;
            ApplyAngle();
            if (grab != null)
            {
                grab.trackPosition = false;
                grab.trackRotation = false;
            }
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
            interactor = null;
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            interactor = args.interactorObject;
            hand = args.interactorObject.transform;
            grabOffset = angle - HandAngle();
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (interactor == args.interactorObject)
            {
                hand = null;
                interactor = null;
            }
            IsOn = angle > onAngle;
            targetAngle = IsOn ? maxAngle : minAngle;
        }

        void Update()
        {
            if (hand != null)
            {
                angle = Mathf.Clamp(HandAngle() + grabOffset, minAngle, maxAngle);
                ApplyAngle();
                UpdateState();
                return;
            }

            if (Mathf.Abs(angle - targetAngle) < 0.05f)
            {
                angle = targetAngle;
                ApplyAngle();
                return;
            }

            angle = Mathf.MoveTowards(angle, targetAngle, returnSpeed * Time.deltaTime);
            ApplyAngle();
            UpdateState();
        }

        float HandAngle()
        {
            if (hand == null)
                return angle;

            Vector3 toHand = hand.position - transform.position;
            toHand = Vector3.ProjectOnPlane(toHand, hingeWorld);
            if (toHand.sqrMagnitude < 0.0001f)
                return angle;

            return Vector3.SignedAngle(referenceWorld, toHand.normalized, hingeWorld) * angleSign;
        }

        void UpdateState()
        {
            bool on = angle > onAngle;
            if (on == IsOn)
                return;

            IsOn = on;
            Toggled?.Invoke(IsOn);
        }

        void ApplyAngle()
        {
            transform.localRotation = restRotation * Quaternion.AngleAxis(angle, localAxis.normalized);
        }

        public void SetState(bool on)
        {
            IsOn = on;
            angle = on ? maxAngle : minAngle;
            targetAngle = angle;
            ApplyAngle();
        }
    }
}
