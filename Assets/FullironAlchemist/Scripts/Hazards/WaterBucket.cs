using UnityEngine;

namespace Fulliron.Alchemy
{
    public class WaterBucket : MonoBehaviour
    {
        [SerializeField] GameObject waterVisual;
        [SerializeField] GameObject waterSurfaceVisual;

        public bool IsFull { get; private set; }

        void Awake()
        {
            ApplyVisual();
        }

        public void ResetBucket()
        {
            IsFull = false;
            ApplyVisual();
        }

        public void Fill()
        {
            if (IsFull)
                return;

            IsFull = true;
            ApplyVisual();
            PrototypeLog.Log($"Balde '{name}': cheio.");
        }

        public void Empty()
        {
            if (!IsFull)
                return;

            IsFull = false;
            ApplyVisual();
            PrototypeLog.Log($"Balde '{name}': vazio.");
        }

        void OnTriggerEnter(Collider other)
        {
            if (!IsFull || other == null)
                return;

            var fire = other.GetComponentInParent<FireHazard>();
            if (fire == null)
                return;

            fire.Extinguish();
            Empty();
        }

        void ApplyVisual()
        {
            if (waterVisual != null)
                waterVisual.SetActive(IsFull);
            if (waterSurfaceVisual != null)
                waterSurfaceVisual.SetActive(IsFull);
        }
    }
}
