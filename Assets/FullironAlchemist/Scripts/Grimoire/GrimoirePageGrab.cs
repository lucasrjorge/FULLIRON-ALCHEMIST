using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class GrimoirePageGrab : MonoBehaviour
    {
        [SerializeField] GrimoireBook book;
        [SerializeField] bool previous;
        [SerializeField, Min(0.01f)] float pullDistance = 0.10f;

        XRSimpleInteractable interactable;
        Transform hand;
        Vector3 startLocal;
        bool dragging;

        public void Configure(GrimoireBook owner, bool isPrevious)
        {
            book = owner;
            previous = isPrevious;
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
            {
                interactable.selectEntered.RemoveListener(OnSelectEntered);
                interactable.selectExited.RemoveListener(OnSelectExited);
            }

            if (dragging && book != null)
                book.ReleasePagePull(previous, false);
            dragging = false;
            hand = null;
        }

        void Hook()
        {
            if (interactable == null)
                interactable = GetComponent<XRSimpleInteractable>();
            if (interactable == null)
                return;

            interactable.selectEntered.RemoveListener(OnSelectEntered);
            interactable.selectExited.RemoveListener(OnSelectExited);
            interactable.selectEntered.AddListener(OnSelectEntered);
            interactable.selectExited.AddListener(OnSelectExited);
        }

        void OnSelectEntered(SelectEnterEventArgs args)
        {
            if (book == null || book.IsPageTurning)
                return;

            HapticFeedback.Pulse(args, 0.25f, 0.05f);
            dragging = true;
            hand = args.interactorObject.GetAttachTransform(args.interactableObject);
            if (hand == null)
                hand = args.interactorObject.transform;
            startLocal = book.transform.InverseTransformPoint(hand.position);
        }

        void OnSelectExited(SelectExitEventArgs args)
        {
            if (!dragging)
                return;

            dragging = false;
            hand = null;
            if (book != null)
                book.ReleasePagePull(previous, false);
        }

        void Update()
        {
            if (!dragging || book == null || hand == null)
                return;

            if (book.IsPageTurning)
            {
                dragging = false;
                hand = null;
                return;
            }

            Vector3 local = book.transform.InverseTransformPoint(hand.position);
            float drag = previous ? local.x - startLocal.x : startLocal.x - local.x;
            float pull = Mathf.Clamp01(drag / pullDistance);
            book.SetPagePull(previous, pull);

            if (pull >= 1f)
            {
                dragging = false;
                hand = null;
                book.ReleasePagePull(previous, true);
            }
        }
    }
}
