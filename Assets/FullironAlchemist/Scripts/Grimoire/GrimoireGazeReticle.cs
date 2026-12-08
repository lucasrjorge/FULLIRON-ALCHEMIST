using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GrimoireGazeReticle : MonoBehaviour
    {
        const int Segments = 40;

        LineRenderer ring;
        LineRenderer progress;
        Material material;
        Camera viewCamera;

        public void Build(Camera camera)
        {
            viewCamera = camera;

            var shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");

            if (shader != null)
            {
                material = new Material(shader);
                material.hideFlags = HideFlags.DontSave;
            }

            ring = CreateLine("Ring", material);
            ring.loop = true;
            ring.positionCount = Segments;
            ring.startColor = new Color(1f, 0.83f, 0.38f, 0.28f);
            ring.endColor = new Color(1f, 0.83f, 0.38f, 0.28f);

            progress = CreateLine("Progress", material);
            progress.loop = false;
            progress.startColor = new Color(1f, 0.88f, 0.45f, 1f);
            progress.endColor = new Color(1f, 0.68f, 0.18f, 1f);

            Hide();
        }

        LineRenderer CreateLine(string lineName, Material lineMaterial)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.widthMultiplier = 0.0014f;
            line.numCapVertices = 2;
            line.numCornerVertices = 1;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = lineMaterial;
            line.startColor = Color.white;
            line.endColor = Color.white;
            line.enabled = false;
            return line;
        }

        public void Show(Vector3 point, float fill, float distance)
        {
            if (viewCamera == null)
                viewCamera = Camera.main;
            if (viewCamera == null || ring == null || progress == null)
                return;

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            float radius = Mathf.Clamp(distance * 0.03f, 0.014f, 0.03f);
            float width = radius * 0.11f;
            ring.widthMultiplier = width;
            progress.widthMultiplier = width;

            Vector3 center = point + (viewCamera.transform.position - point).normalized * 0.006f;
            Vector3 right = viewCamera.transform.right;
            Vector3 up = viewCamera.transform.up;

            for (int i = 0; i < Segments; i++)
            {
                float angle = Mathf.PI * 2f * i / Segments + Mathf.PI * 0.5f;
                ring.SetPosition(i, center + right * (Mathf.Cos(angle) * radius) + up * (Mathf.Sin(angle) * radius));
            }

            ring.enabled = true;

            int count = Mathf.Clamp(Mathf.CeilToInt(Segments * Mathf.Clamp01(fill)), 1, Segments);
            progress.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.PI * 0.5f - Mathf.PI * 2f * Mathf.Clamp01(fill) * i / Mathf.Max(1, count - 1);
                progress.SetPosition(i, center + right * (Mathf.Cos(angle) * radius) + up * (Mathf.Sin(angle) * radius));
            }

            progress.enabled = fill > 0.01f && fill < 0.995f;
        }

        public void Hide()
        {
            if (ring != null)
                ring.enabled = false;
            if (progress != null)
                progress.enabled = false;
        }

        void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }
    }
}
