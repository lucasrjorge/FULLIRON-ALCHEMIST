using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Fulliron.Alchemy
{
    public class SymbolDrawingSurface : MonoBehaviour
    {
        [Header("Estilo e estilete")]
        [SerializeField] Transform stylusTip;
        [SerializeField] XRGrabInteractable stylusGrab;
        [SerializeField] Material strokeMaterial;
        [SerializeField, Min(0.001f)] float strokeWidth = 0.006f;

        [Header("Captura para LAYA")]
        [SerializeField, Min(32)] int captureTextureSize = 256;
        [SerializeField] Color captureColor = new Color(1f, 0.85f, 0.35f, 1f);

        [Header("Área de desenho")]
        [SerializeField] Vector2 surfaceSize = new Vector2(0.7f, 0.7f);
        [SerializeField, Min(0.001f)] float surfaceHeightTolerance = 0.35f;
        [SerializeField, Min(0f)] float surfacePenetration = 0.02f;
        [SerializeField, Min(0.0005f)] float strokeOffset = 0.002f;
        [SerializeField, Min(0.0005f)] float minPointDistance = 0.004f;
        [SerializeField, Min(2)] int maxPointsPerStroke = 512;

        [Header("Controles")]
        [SerializeField] SimpleButton clearButton;

        readonly SymbolCapture capture = new SymbolCapture();
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        readonly List<Vector3> currentWorldPoints = new List<Vector3>();

        StrokeCapture currentStroke;
        LineRenderer currentLine;
        Texture2D captureTexture;
        bool triggerHeld;

        public SymbolCapture Capture => capture;
        public bool HasDrawing => !capture.IsEmpty;

        void Awake()
        {
            if (clearButton != null)
                clearButton.OnPressed.AddListener(ClearDrawing);
            if (stylusGrab != null)
            {
                stylusGrab.activated.AddListener(OnStylusActivated);
                stylusGrab.deactivated.AddListener(OnStylusDeactivated);
            }
        }

        void OnDestroy()
        {
            if (clearButton != null)
                clearButton.OnPressed.RemoveListener(ClearDrawing);
            if (stylusGrab != null)
            {
                stylusGrab.activated.RemoveListener(OnStylusActivated);
                stylusGrab.deactivated.RemoveListener(OnStylusDeactivated);
            }
        }

        void OnStylusActivated(ActivateEventArgs args)
        {
            triggerHeld = true;
        }

        void OnStylusDeactivated(DeactivateEventArgs args)
        {
            triggerHeld = false;
        }

        void Update()
        {
            bool drawing = stylusTip != null
                && IsStylusHeld()
                && IsTriggerPressed()
                && IsInside(stylusTip.position);

            if (drawing)
                TickDrawing(stylusTip.position);
            else if (currentStroke != null)
                EndStroke();
        }

        bool IsStylusHeld()
        {
            return stylusGrab != null && stylusGrab.isSelected;
        }

        bool IsTriggerPressed()
        {
            if (stylusGrab == null || !stylusGrab.isSelected)
                return false;

            var interactor = stylusGrab.firstInteractorSelecting as XRBaseInputInteractor;
            if (interactor != null && interactor.activateInput != null)
                return interactor.activateInput.ReadIsPerformed();

            return triggerHeld;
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
            currentWorldPoints.Add(ProjectToSurface(worldPosition));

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
                RenderCaptureTexture();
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
            ClearCaptureTexture();
            PrototypeLog.Log("Superfície de desenho limpa.");
        }

        bool IsInside(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            return Mathf.Abs(local.x) <= surfaceSize.x * 0.5f
                && Mathf.Abs(local.z) <= surfaceSize.y * 0.5f
                && local.y >= -surfacePenetration
                && local.y <= surfaceHeightTolerance;
        }

        Vector3 ProjectToSurface(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            local.y = strokeOffset;
            return transform.TransformPoint(local);
        }

        Vector2 ToNormalized(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            float u = Mathf.Clamp01(local.x / surfaceSize.x + 0.5f);
            float v = Mathf.Clamp01(local.z / surfaceSize.y + 0.5f);
            return new Vector2(u, v);
        }

        Texture2D EnsureCaptureTexture()
        {
            if (captureTexture == null)
            {
                captureTexture = new Texture2D(captureTextureSize, captureTextureSize, TextureFormat.RGBA32, false);
                captureTexture.filterMode = FilterMode.Bilinear;
                captureTexture.name = "SymbolCapture";
            }

            return captureTexture;
        }

        void ClearCaptureTexture()
        {
            var texture = EnsureCaptureTexture();
            var pixels = new Color32[texture.width * texture.height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(0, 0, 0, 0);
            texture.SetPixels32(pixels);
            texture.Apply();
            capture.texture = texture;
        }

        void RenderCaptureTexture()
        {
            var texture = EnsureCaptureTexture();
            int width = texture.width;
            int height = texture.height;
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(0, 0, 0, 0);

            var color = (Color32)captureColor;

            for (int s = 0; s < capture.strokes.Count; s++)
            {
                var stroke = capture.strokes[s];
                if (stroke == null || stroke.PointCount == 0)
                    continue;

                for (int p = 0; p < stroke.points.Count; p++)
                {
                    var point = ToPixel(stroke.points[p], width, height);
                    if (p == 0)
                    {
                        Stamp(pixels, width, height, point.x, point.y, 2, color);
                        continue;
                    }

                    var previous = ToPixel(stroke.points[p - 1], width, height);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(previous, point)));
                    for (int step = 0; step <= steps; step++)
                    {
                        float t = steps > 0 ? (float)step / steps : 0f;
                        int x = Mathf.RoundToInt(Mathf.Lerp(previous.x, point.x, t));
                        int y = Mathf.RoundToInt(Mathf.Lerp(previous.y, point.y, t));
                        Stamp(pixels, width, height, x, y, 2, color);
                    }
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            capture.texture = texture;
        }

        static Vector2Int ToPixel(Vector2 normalized, int width, int height)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(normalized.x * (width - 1)), 0, width - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(normalized.y * (height - 1)), 0, height - 1);
            return new Vector2Int(x, y);
        }

        static void Stamp(Color32[] pixels, int width, int height, int centerX, int centerY, int radius, Color32 color)
        {
            for (int y = -radius; y <= radius; y++)
            {
                int py = centerY + y;
                if (py < 0 || py >= height)
                    continue;

                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y > radius * radius)
                        continue;

                    int px = centerX + x;
                    if (px < 0 || px >= width)
                        continue;

                    pixels[py * width + px] = color;
                }
            }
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
