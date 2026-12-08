using UnityEngine;

namespace Fulliron.Alchemy
{
    public class VfxDebris : MonoBehaviour
    {
        Vector3 start;
        Vector3 control;
        Vector3 end;
        Vector3 initialScale;
        Vector3 spinAxis;
        float duration = 0.6f;
        float height = 0.15f;
        float linger = 6f;
        float spin = 240f;
        float age;
        bool settled;

        public void Configure(Vector3 from, Vector3 to, float arcHeight, float flightTime,
            float lingerTime, float spinSpeed)
        {
            start = from;
            end = to;
            height = Mathf.Max(0f, arcHeight);
            duration = Mathf.Max(0.05f, flightTime);
            linger = Mathf.Max(0f, lingerTime);
            spin = spinSpeed;
            control = (from + to) * 0.5f + Vector3.up * height;
            initialScale = transform.localScale;
            spinAxis = Random.onUnitSphere;
            transform.position = from;
        }

        void Update()
        {
            if (settled)
            {
                linger -= Time.deltaTime;
                if (linger <= 0f)
                    Destroy(gameObject);
                return;
            }

            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / duration);
            var a = Vector3.Lerp(start, control, t);
            var b = Vector3.Lerp(control, end, t);
            transform.position = Vector3.Lerp(a, b, t);
            transform.Rotate(spinAxis, spin * Time.deltaTime, Space.World);
            transform.localScale = Vector3.Lerp(initialScale, initialScale * 0.72f, t);

            if (t >= 1f)
            {
                transform.position = end;
                settled = true;
            }
        }
    }
}
