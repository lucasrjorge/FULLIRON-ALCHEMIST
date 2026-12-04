using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GolemController : MonoBehaviour
    {
        [Header("Movimento")]
        [SerializeField] Transform visual;
        [SerializeField, Min(0f)] float moveSpeed = 1.2f;
        [SerializeField, Min(0f)] float wanderRadius = 2.5f;
        [SerializeField, Min(0f)] float lifetime = 30f;

        [Header("Empurrar objetos")]
        [SerializeField, Min(0f)] float pushRadius = 0.7f;
        [SerializeField, Min(0f)] float pushForce = 1.5f;
        [SerializeField, Min(0f)] float tossUpward = 0f;

        Vector3 origin;
        Vector3 target;
        Vector3 baseScale;
        float elapsed;
        bool active;

        public bool IsActive => active;

        void Awake()
        {
            origin = transform.position;
            baseScale = transform.localScale;
        }

        public void SetScaleMultiplier(float multiplier)
        {
            transform.localScale = baseScale * Mathf.Max(0.01f, multiplier);
        }

        public void SetPush(float radius, float force, float upward)
        {
            pushRadius = Mathf.Max(0f, radius);
            pushForce = Mathf.Max(0f, force);
            tossUpward = Mathf.Max(0f, upward);
        }

        public void Begin(float duration = 0f)
        {
            origin = transform.position;
            elapsed = 0f;
            active = true;

            if (duration > 0f)
                lifetime = duration;

            PickTarget();
        }

        void Update()
        {
            if (!active)
                return;

            elapsed += Time.deltaTime;
            if (elapsed >= lifetime)
            {
                Defeat();
                return;
            }

            Vector3 flatTarget = new Vector3(target.x, transform.position.y, target.z);
            transform.position = Vector3.MoveTowards(transform.position, flatTarget, moveSpeed * Time.deltaTime);

            if ((transform.position - flatTarget).sqrMagnitude < 0.01f)
                PickTarget();

            PushNearby();
        }

        void PickTarget()
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            target = origin + new Vector3(offset.x, 0f, offset.y);
        }

        void PushNearby()
        {
            var hits = Physics.OverlapSphere(transform.position, pushRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                var body = hits[i] != null ? hits[i].attachedRigidbody : null;
                if (body == null || body.isKinematic)
                    continue;
                if (body.transform.IsChildOf(transform))
                    continue;

                Vector3 direction = body.worldCenterOfMass - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.0001f)
                    continue;

                Vector3 force = direction.normalized * pushForce + Vector3.up * tossUpward;
                body.AddForce(force, ForceMode.VelocityChange);
            }
        }

        public void Defeat()
        {
            if (!active)
                return;

            active = false;

            if (visual != null)
                visual.gameObject.SetActive(false);

            PrototypeLog.Log("Golem contido.");
            Destroy(gameObject, 0.1f);
        }
    }
}
