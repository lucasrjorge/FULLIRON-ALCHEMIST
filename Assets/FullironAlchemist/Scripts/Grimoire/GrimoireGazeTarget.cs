using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    public enum GrimoireGazeAction
    {
        NextPage,
        PreviousPage,
        GoToPage,
        Summary
    }

    [RequireComponent(typeof(Collider))]
    public class GrimoireGazeTarget : MonoBehaviour
    {
        [SerializeField] GrimoireBook book;
        [SerializeField] GrimoireGazeAction action = GrimoireGazeAction.NextPage;
        [SerializeField] int pageIndex;

        XRSimpleInteractable interactable;

        public GrimoireBook Book => book;
        public GrimoireGazeAction Action => action;
        public int PageIndex => pageIndex;

        public void Configure(GrimoireBook owner, GrimoireGazeAction targetAction, int targetPage = 0)
        {
            book = owner;
            action = targetAction;
            pageIndex = targetPage;
            Hook();
        }

        void Awake()
        {
            Hook();
        }

        void OnEnable()
        {
            Hook();
        }

        void OnDisable()
        {
            if (interactable != null)
                interactable.selectEntered.RemoveListener(OnSelected);
        }

        void Hook()
        {
            if (interactable == null)
                interactable = GetComponent<XRSimpleInteractable>();
            if (interactable == null)
                return;

            interactable.selectEntered.RemoveListener(OnSelected);
            interactable.selectEntered.AddListener(OnSelected);
        }

        void OnSelected(SelectEnterEventArgs args)
        {
            HapticFeedback.Pulse(args, 0.2f, 0.04f);
            Activate();
        }

        public void Activate()
        {
            if (book != null)
                book.PerformGazeAction(this);
        }
    }
}
