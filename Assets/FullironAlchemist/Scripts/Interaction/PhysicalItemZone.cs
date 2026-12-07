using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    public class PhysicalItemZone : MonoBehaviour
    {
        [SerializeField] AlchemicalElement element = AlchemicalElement.None;

        readonly List<AlchemicalItem> items = new List<AlchemicalItem>();

        public AlchemicalElement Element => element;

        public AlchemicalItem CurrentItem
        {
            get
            {
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    var item = items[i];
                    if (item == null || !item.gameObject.activeInHierarchy)
                    {
                        items.RemoveAt(i);
                        continue;
                    }

                    var grab = item.GetComponent<XRGrabInteractable>();
                    if (grab != null && grab.isSelected)
                        continue;

                    return item;
                }

                return null;
            }
        }

        public bool HasItem => CurrentItem != null;

        void OnTriggerEnter(Collider other)
        {
            Add(other);
        }

        void OnTriggerStay(Collider other)
        {
            Add(other);
        }

        void OnTriggerExit(Collider other)
        {
            var item = other.GetComponentInParent<AlchemicalItem>();
            if (item != null)
                items.Remove(item);
        }

        void Add(Collider other)
        {
            var item = other.GetComponentInParent<AlchemicalItem>();
            if (item == null || items.Contains(item))
                return;

            items.Add(item);
        }

        public void Release(Transform discardPoint = null)
        {
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                if (item == null)
                    continue;

                if (discardPoint != null)
                {
                    item.transform.SetPositionAndRotation(discardPoint.position, discardPoint.rotation);
                    if (item.TryGetComponent<Rigidbody>(out var body))
                    {
                        body.linearVelocity = Vector3.zero;
                        body.angularVelocity = Vector3.zero;
                    }
                }
            }

            items.Clear();
        }

        [ContextMenu("Debug/Log item atual")]
        void DebugLogCurrentItem()
        {
            var item = CurrentItem;
            PrototypeLog.Log($"Zona '{name}': " + (item != null ? item.DisplayName : "vazia"));
        }
    }
}
