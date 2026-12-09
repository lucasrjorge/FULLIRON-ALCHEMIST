using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Fulliron.Alchemy
{
    public class HandGripAligner : MonoBehaviour
    {
        [SerializeField] NearFarInteractor interactor;

        IXRSelectInteractable lastSelected;

        public void Configure(NearFarInteractor target)
        {
            interactor = target;
        }

        void Awake()
        {
            PrepareScene();
        }

        void LateUpdate()
        {
            if (interactor == null)
                return;

            var selected = interactor.interactablesSelected;
            if (selected.Count == 0)
            {
                lastSelected = null;
                return;
            }

            var current = selected[0];
            if (current == lastSelected)
                return;
            lastSelected = current;

            var grab = current as XRGrabInteractable;
            if (grab == null || grab.attachTransform != null)
                return;

            if (EnsureGrip(grab))
                SnapToAttach(grab);
        }

        static void PrepareScene()
        {
            foreach (var grab in Object.FindObjectsByType<XRGrabInteractable>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                EnsureGrip(grab);
            }
        }

        static bool EnsureGrip(XRGrabInteractable grab)
        {
            if (grab.attachTransform != null && !grab.attachTransform.name.StartsWith("AutoGrip"))
                return false;

            var root = grab.transform;
            if (!TryGetLocalBounds(root, out var bounds))
                return false;

            var size = bounds.size;
            int longest = size.x >= size.y && size.x >= size.z ? 0 : (size.y >= size.z ? 1 : 2);
            int smallest = size.x <= size.y && size.x <= size.z ? 0 : (size.y <= size.z ? 1 : 2);

            Vector3 forward = AxisVector(longest);
            Vector3 up = AxisVector(smallest);

            var grip = root.Find("AutoGrip");
            bool created = grip == null;
            if (created)
            {
                var go = new GameObject("AutoGrip");
                grip = go.transform;
                grip.SetParent(root, false);
            }

            grip.localPosition = bounds.center + up * (size[smallest] * 0.5f);
            grip.localRotation = Quaternion.LookRotation(forward, up);
            grip.localScale = Vector3.one;
            grab.attachTransform = grip;
            return created;
        }

        void SnapToAttach(XRGrabInteractable grab)
        {
            var attach = interactor != null ? interactor.attachTransform : null;
            var grip = grab.attachTransform;
            if (attach == null || grip == null)
                return;

            var rotation = attach.rotation * Quaternion.Inverse(grip.localRotation);
            var position = attach.position - rotation * grip.localPosition;
            grab.transform.SetPositionAndRotation(position, rotation);
        }

        static bool TryGetLocalBounds(Transform root, out Bounds bounds)
        {
            bounds = new Bounds();
            bool has = false;
            var toLocal = root.worldToLocalMatrix;

            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (collider.isTrigger)
                    continue;
                has = Encapsulate(toLocal, collider.bounds, ref bounds, has);
            }

            if (has)
                return true;

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                has = Encapsulate(toLocal, renderer.bounds, ref bounds, has);

            return has;
        }

        static bool Encapsulate(Matrix4x4 toLocal, Bounds world, ref Bounds bounds, bool has)
        {
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    (i & 1) == 0 ? world.min.x : world.max.x,
                    (i & 2) == 0 ? world.min.y : world.max.y,
                    (i & 4) == 0 ? world.min.z : world.max.z);
                var point = toLocal.MultiplyPoint3x4(corner);
                if (!has)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
            return has;
        }

        static Vector3 AxisVector(int axis)
        {
            return axis == 0 ? Vector3.right : (axis == 1 ? Vector3.up : Vector3.forward);
        }
    }
}
