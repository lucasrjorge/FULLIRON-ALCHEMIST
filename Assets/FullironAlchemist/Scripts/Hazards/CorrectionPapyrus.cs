using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class CorrectionPapyrus : MonoBehaviour
    {
        [SerializeField] GravityInversion gravity;
        [SerializeField] bool hideAfterUse = true;

        XRSimpleInteractable interactable;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            if (gravity == null)
                gravity = Object.FindAnyObjectByType<GravityInversion>();
        }

        void OnEnable()
        {
            if (interactable == null)
                interactable = GetComponent<XRSimpleInteractable>();
            if (interactable != null)
                interactable.selectEntered.AddListener(OnSelected);
        }

        void OnDisable()
        {
            if (interactable != null)
                interactable.selectEntered.RemoveListener(OnSelected);
        }

        void OnSelected(SelectEnterEventArgs args)
        {
            Use();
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
