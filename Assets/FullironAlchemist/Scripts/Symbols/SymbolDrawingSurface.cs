using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Fulliron.Alchemy
{
    public class SymbolDrawingSurface : MonoBehaviour
    {
        [Header("Estilo e estilete")]
        [SerializeField] Transform stylusTip;
        [SerializeField] XRGrabInteractable stylusGrab;
        [SerializeField] Material strokeMaterial;
        [SerializeField, Min(0.001f)] float strokeWidth = 0.006f;

        [Header("Área de desenho")]
        [SerializeField] Vector2 surfaceSize = new Vector2(0.7f, 0.7f);
        [SerializeField, Min(0.0005f)] float minPointDistance = 0.004f;
        [SerializeField, Min(2)] int maxPointsPerStroke = 512;

        [Header("Controles")]
        [SerializeField] SimpleButton clearButton;

        readonly SymbolCapture capture = new SymbolCapture();
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        readonly List<Vector3> currentWorldPoints = new List<Vector3>();

        StrokeCapture currentStroke;
        LineRenderer currentLine;

        public SymbolCapture Capture => capture;
        public bool HasDrawing => !capture.IsEmpty;

        void Awake()
        {
            if (clearButton != null)
                clearButton.OnPressed.AddListener(ClearDrawing);
        }

        void OnDestroy()
        {
            if (clearButton != null)
                clearButton.OnPressed.RemoveListener(ClearDrawing);
        }

        void Update()
        {
            bool drawing = stylusGrab != null
                && stylusGrab.isSelected
                && stylusTip != null
                && IsInside(stylusTip.position);

            if (drawing)
                TickDrawing(stylusTip.position);
            else if (currentStroke != null)
                EndStroke();
        }

        void TickDrawing(Vector3 worldPosition)
        {
            if (currentStroke == null)
                StartStroke();

            Vector2 point = ToNormalized(worldPosition);
            if (currentStroke.points.Count > 0)
            {
                var last = currentStroke.points[currentStroke.points.Count - 1];
                if (Vector2.Distance(last, point) < minPointDistance)
                    return;
            }

            currentStroke.points.Add(point);
            currentWorldPoints.Add(worldPosition + Vector3.up * 0.003f);

            if (currentLine != null)
            {
                currentLine.positionCount = currentWorldPoints.Count;
                currentLine.SetPositions(currentWorldPoints.ToArray());
            }

            if (currentStroke.points.Count >= maxPointsPerStroke)
                EndStroke();
        }

        void StartStroke()
        {
            currentStroke = new StrokeCapture();
            currentWorldPoints.Clear();

            var lineObject = new GameObject("Stroke_" + lines.Count);
            lineObject.transform.SetParent(transform, false);

            currentLine = lineObject.AddComponent<LineRenderer>();
            currentLine.useWorldSpace = true;
            currentLine.widthMultiplier = strokeWidth;
            currentLine.numCapVertices = 2;
            currentLine.numCornerVertices = 2;
            currentLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            currentLine.receiveShadows = false;
            currentLine.sharedMaterial = ResolveMaterial();
        }

        void EndStroke()
        {
            if (currentStroke != null && currentStroke.points.Count >= 2)
            {
                currentStroke.Recalculate();
                capture.strokes.Add(currentStroke);
                if (currentLine != null)
                    lines.Add(currentLine);
            }
            else if (currentLine != null)
            {
                Destroy(currentLine.gameObject);
            }

            currentStroke = null;
            currentLine = null;
            currentWorldPoints.Clear();
        }

        public void ClearDrawing()
        {
            EndStroke();

            for (int i = 0; i < lines.Count; i++)
            {
                if (lines[i] != null)
                    Destroy(lines[i].gameObject);
            }

            lines.Clear();
            capture.Clear();
            PrototypeLog.Log("Superfície de desenho limpa.");
        }

        bool IsInside(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            return Mathf.Abs(local.x) <= surfaceSize.x * 0.5f
                && Mathf.Abs(local.z) <= surfaceSize.y * 0.5f;
        }

        Vector2 ToNormalized(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            float u = Mathf.Clamp01(local.x / surfaceSize.x + 0.5f);
            float v = Mathf.Clamp01(local.z / surfaceSize.y + 0.5f);
            return new Vector2(u, v);
        }

        Material ResolveMaterial()
        {
            if (strokeMaterial != null)
                return strokeMaterial;

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", new Color(0.95f, 0.78f, 0.3f));
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", new Color(0.95f, 0.78f, 0.3f));
            return material;
        }
    }
}
