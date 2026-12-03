using UnityEngine;

namespace Fulliron.Alchemy
{
    public abstract class StationAnimatorBase : MonoBehaviour
    {
        [SerializeField] protected Transform artRoot;

        protected AlchemicalItem watchedItem;
        AlchemicalComponent lastComponent;

        protected Transform FindPart(string partName)
        {
            if (artRoot == null)
                return null;

            foreach (var child in artRoot.GetComponentsInChildren<Transform>(true))
                if (child.name == partName)
                    return child;

            return null;
        }

        protected void WatchItem(AlchemicalItem item)
        {
            if (watchedItem == item)
                return;

            if (watchedItem != null)
                watchedItem.Changed -= OnWatchedItemChanged;

            watchedItem = item;
            lastComponent = item != null ? item.Component : null;

            if (watchedItem != null)
                watchedItem.Changed += OnWatchedItemChanged;
        }

        void OnWatchedItemChanged(AlchemicalItem item)
        {
            if (lastComponent != null && item.Component != lastComponent)
                OnComponentSwapped(item, lastComponent);

            lastComponent = item.Component;
        }

        protected virtual void OnComponentSwapped(AlchemicalItem item, AlchemicalComponent previous)
        {
            PlayBurst(item.transform.position + Vector3.up * 0.08f,
                item.Component != null ? item.Component.Tint : Color.white);
        }

        protected void PlayBurst(Vector3 position, Color color, float size = 1f)
        {
            StationVfx.Burst(position, color, size);
        }

        protected static Vector3 HorizontalFront(Transform station)
        {
            var direction = Vector3.ProjectOnPlane(-station.position, Vector3.up);
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector3.ProjectOnPlane(station.forward, Vector3.up);
            return direction.normalized;
        }

        protected static Quaternion Angle(Quaternion rest, float degrees, Vector3 localAxis)
        {
            return rest * Quaternion.AngleAxis(degrees, localAxis);
        }

        protected static void MoveLocal(Transform target, Vector3 rest, Vector3 offset, float speed)
        {
            if (target == null)
                return;
            target.localPosition = Vector3.MoveTowards(target.localPosition, rest + offset,
                speed * Time.deltaTime);
        }

        protected static void RotateLocal(Transform target, Quaternion targetRotation, float degreesPerSecond)
        {
            if (target == null)
                return;
            target.localRotation = Quaternion.RotateTowards(target.localRotation, targetRotation,
                degreesPerSecond * Time.deltaTime);
        }

        protected static void ScaleLocal(Transform target, Vector3 rest, float factor, float speed)
        {
            if (target == null)
                return;
            target.localScale = Vector3.MoveTowards(target.localScale, rest * factor,
                speed * Time.deltaTime);
        }
    }
}
