using UnityEngine;

namespace Fulliron.Alchemy
{
    public class ResidueTravel : MonoBehaviour
    {
        Vector3 start;
        Vector3 end;
        float duration = 1.2f;
        float arc = 0.12f;
        float elapsed;
        Rigidbody body;

        public void Configure(Vector3 from, Vector3 to, float travelDuration, float arcHeight)
        {
            start = from;
            end = to;
            duration = Mathf.Max(0.01f, travelDuration);
            arc = Mathf.Max(0f, arcHeight);
            elapsed = 0f;
        }

        void Start()
        {
            if (start == Vector3.zero && end == Vector3.zero)
                start = transform.position;

            body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            transform.position = start;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            transform.position = Vector3.Lerp(start, end, eased) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * arc);

            if (t >= 1f)
            {
                if (body != null)
                {
                    body.isKinematic = true;
                    body.useGravity = false;
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                enabled = false;
            }
        }
    }
}
