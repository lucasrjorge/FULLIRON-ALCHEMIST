using System.Collections.Generic;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GeometricSymbolValidator : ISymbolValidator
    {
        public bool requireAllAnchors = true;
        [Range(0.02f, 0.5f)] public float anchorConnectionTolerance = 0.16f;

        public SymbolValidationResult Validate(SymbolCapture capture, IReadOnlyList<SymbolTemplate> templates)
        {
            if (capture == null || capture.IsEmpty)
                return SymbolValidationResult.Fail("O desenho está vazio.");
            if (templates == null || templates.Count == 0)
                return SymbolValidationResult.Fail("Nenhum template de símbolo disponível.");

            capture.RecalculateBounds();

            string lastReason = "O símbolo não corresponde a nenhum template.";

            for (int t = 0; t < templates.Count; t++)
            {
                var template = templates[t];
                if (template == null || template.anchors == null || template.anchorElements == null)
                    continue;

                string reason;
                if (TryValidateTemplate(capture, template, out reason))
                    return SymbolValidationResult.Success(template);

                if (!string.IsNullOrEmpty(reason))
                    lastReason = reason;
            }

            return SymbolValidationResult.Fail(lastReason);
        }

        bool TryValidateTemplate(SymbolCapture capture, SymbolTemplate template, out string reason)
        {
            reason = null;

            int anchorCount = Mathf.Min(template.anchors.Length, template.anchorElements.Length);
            if (anchorCount == 0)
            {
                reason = "Template sem âncoras.";
                return false;
            }

            float tolerance = Mathf.Max(anchorConnectionTolerance, template.sigilPositionTolerance);
            int covered = 0;

            for (int a = 0; a < anchorCount; a++)
            {
                if (!ConnectsAnchor(capture.strokes, template.anchors[a], tolerance))
                {
                    reason = "O símbolo não conecta a âncora " + template.anchorElements[a] + ".";
                    continue;
                }

                covered++;
            }

            if (requireAllAnchors && covered < anchorCount)
            {
                if (string.IsNullOrEmpty(reason))
                    reason = "O símbolo não conecta todas as âncoras.";
                return false;
            }

            float totalLength = 0f;
            for (int s = 0; s < capture.strokes.Count; s++)
            {
                if (capture.strokes[s] != null)
                    totalLength += capture.strokes[s].length;
            }

            if (totalLength < template.minMainLength)
            {
                reason = "O símbolo é curto demais para conectar as âncoras.";
                return false;
            }

            return true;
        }

        static bool ConnectsAnchor(List<StrokeCapture> strokes, Vector2 anchor, float tolerance)
        {
            for (int s = 0; s < strokes.Count; s++)
            {
                var stroke = strokes[s];
                if (stroke == null)
                    continue;

                for (int p = 0; p < stroke.points.Count; p++)
                {
                    if (Vector2.Distance(stroke.points[p], anchor) <= tolerance)
                        return true;
                }
            }

            return false;
        }
    }
}
