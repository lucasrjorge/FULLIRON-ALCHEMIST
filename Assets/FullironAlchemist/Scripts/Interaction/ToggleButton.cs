using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class ToggleButton : MonoBehaviour
    {
        [Header("Estado")]
        [SerializeField] bool startOn;

        [Header("Visual")]
        [SerializeField] Transform indicator;
        [SerializeField] Renderer indicatorRenderer;
        [SerializeField] Color offColor = new Color(0.25f, 0.25f, 0.25f);
        [SerializeField] Color onColor = new Color(0.2f, 0.9f, 0.4f);

        [Header("Eventos")]
        [SerializeField] UnityEvent onTurnedOn = new UnityEvent();
        [SerializeField] UnityEvent onTurnedOff = new UnityEvent();

        XRSimpleInteractable interactable;

        public bool IsOn { get; private set; }
        public event Action<bool> Toggled;

        public UnityEvent OnTurnedOn => onTurnedOn;
        public UnityEvent OnTurnedOff => onTurnedOff;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            if (interactable == null)
                Debug.LogError($"[Fulliron] ToggleButton '{name}': XRSimpleInteractable ausente.", this);

            IsOn = startOn;
            ApplyVisual();
        }

        void OnEnable()
        {
            if (interactable != null)
                interactable.selectEntered.AddListener(OnSelectEntered);
        }

        void OnDisable()
        {
            if (interactable != null)
                interactable.selectEntered.RemoveListener(OnSelectEntered);
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            HapticFeedback.Pulse(args, 0.25f, 0.05f);
            Toggle();
        }

        public void Toggle()
        {
            SetState(!IsOn);
        }

        public void SetState(bool on)
        {
            if (IsOn == on)
            {
                ApplyVisual();
                return;
            }

            IsOn = on;
            ApplyVisual();
            Toggled?.Invoke(IsOn);

            if (IsOn)
                onTurnedOn.Invoke();
            else
                onTurnedOff.Invoke();

            PrototypeLog.Log($"Toggle '{name}': {(IsOn ? "ligado" : "desligado")}.");
        }

        void ApplyVisual()
        {
            var color = IsOn ? onColor : offColor;

            if (indicatorRenderer != null)
            {
                indicatorRenderer.material.SetColor("_BaseColor", color);
                indicatorRenderer.material.SetColor("_Color", color);
            }

            if (indicator != null)
                indicator.localRotation = Quaternion.Euler(IsOn ? -20f : 20f, 0f, 0f);
        }
    }
}
