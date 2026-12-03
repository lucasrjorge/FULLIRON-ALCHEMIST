using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class CorrectionPapyrus : MonoBehaviour
    {
        [SerializeField] GravityInversion gravity;
        [SerializeField, Min(0.05f)] float drawDistance = 0.35f;
        [SerializeField] bool hideAfterUse = true;

        XRGrabInteractable grab;
        Transform hand;
        Vector3 lastHandPosition;
        float drawnDistance;
        bool armed;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            if (gravity == null)
                gravity = Object.FindAnyObjectByType<GravityInversion>();
        }

        void OnEnable()
        {
            if (grab == null)
                grab = GetComponent<XRGrabInteractable>();
            if (grab == null)
                return;

            grab.selectEntered.AddListener(OnSelected);
            grab.selectExited.AddListener(OnDeselected);
            grab.activated.AddListener(OnActivated);
        }

        void OnDisable()
        {
            if (grab == null)
                return;

            grab.selectEntered.RemoveListener(OnSelected);
            grab.selectExited.RemoveListener(OnDeselected);
            grab.activated.RemoveListener(OnActivated);
        }

        void OnSelected(SelectEnterEventArgs args)
        {
            hand = args.interactorObject.transform;
            lastHandPosition = hand.position;
            drawnDistance = 0f;
            armed = false;
            PrototypeLog.Log("Papiro: desenhe um símbolo rápido no ar e aperte o gatilho.");
        }

        void OnDeselected(SelectExitEventArgs args)
        {
            hand = null;
        }

        void Update()
        {
            if (hand == null)
                return;

            drawnDistance += Vector3.Distance(hand.position, lastHandPosition);
            lastHandPosition = hand.position;

            if (!armed && drawnDistance >= drawDistance)
            {
                armed = true;
                PrototypeLog.Log("Papiro: correção carregada. Aperte o gatilho para usar.");
            }
        }

        void OnActivated(ActivateEventArgs args)
        {
            if (!armed)
            {
                PrototypeLog.Log("Papiro: desenhe um símbolo rápido antes de usar.");
                return;
            }

            Use();
        }

        public void ResetPapyrus()
        {
            hand = null;
            drawnDistance = 0f;
            armed = false;
            gameObject.SetActive(true);
        }

        public void Use()
        {
            if (gravity == null)
                gravity = Object.FindAnyObjectByType<GravityInversion>();

            if (gravity == null || !gravity.IsActive)
            {
                PrototypeLog.Log("Papiro: nada para corrigir.");
                return;
            }

            gravity.End();
            PrototypeLog.Log("Papiro: correção aplicada.");

            if (hideAfterUse)
                gameObject.SetActive(false);
        }
    }
}
