using UnityEngine;

namespace Fulliron.Alchemy
{
    public class WaterBucket : MonoBehaviour
    {
        [Header("Água")]
        [SerializeField] GameObject waterVisual;
        [SerializeField] GameObject waterSurfaceVisual;

        [Header("Respingo")]
        [SerializeField] GameObject splashPrefab;
        [SerializeField, Min(0.1f)] float splashLifetime = 1.4f;
        [SerializeField, Min(0f)] float splashCooldown = 0.25f;

        float lastSplashAt = -999f;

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
            TryExtinguish(other);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (collision == null)
                return;
            TryExtinguish(collision.collider);
        }

        void TryExtinguish(Collider other)
        {
            if (!IsFull || other == null)
                return;

            var fire = other.GetComponentInParent<FireHazard>();
            if (fire == null || !fire.IsBurning)
                return;

            Splash();
            fire.Extinguish();
            Empty();
        }

        void Splash()
        {
            if (Time.time - lastSplashAt < splashCooldown)
                return;

            lastSplashAt = Time.time;

            if (splashPrefab != null)
            {
                var splash = Instantiate(splashPrefab, transform.position, Quaternion.identity);
                Destroy(splash, splashLifetime);
            }

            AudioSource.PlayClipAtPoint(EffectAudio.Splash(), transform.position, 0.65f);
            PrototypeLog.Log($"Balde '{name}': água lançada.");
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
