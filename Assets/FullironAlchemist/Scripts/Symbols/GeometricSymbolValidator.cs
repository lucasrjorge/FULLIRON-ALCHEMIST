using System.Collections.Generic;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GeometricSymbolValidator : ISymbolValidator
    {
        public bool requireAllAnchors = true;

        public SymbolValidationResult Validate(SymbolCapture capture, IReadOnlyList<SymbolTemplate> templates)
        {
            if (capture == null || capture.IsEmpty)
                return SymbolValidationResult.Fail("O desenho está vazio.");
            if (templates == null || templates.Count == 0)
                return SymbolValidationResult.Fail("Nenhum template de símbolo disponível.");

            capture.RecalculateBounds();

            for (int t = 0; t < templates.Count; t++)
            {
                var template = templates[t];
                if (template == null || template.anchors == null || template.anchorElements == null)
                    continue;

                int anchorCount = Mathf.Min(template.anchors.Length, template.anchorElements.Length);
                if (anchorCount == 0)
                    continue;

                var used = new bool[capture.strokes.Count];
                int covered = 0;

                for (int a = 0; a < anchorCount; a++)
                {
                    int best = -1;
                    float bestDistance = float.MaxValue;

                    for (int s = 0; s < capture.strokes.Count; s++)
                    {
                        if (used[s])
                            continue;

                        var stroke = capture.strokes[s];
                        if (stroke == null || stroke.PointCount < 2)
                            continue;
                        if (stroke.Size.magnitude > template.maxSigilSize)
                            continue;

                        float distance = Vector2.Distance(stroke.centroid, template.anchors[a]);
                        if (distance < bestDistance)
                        {
                            bestDistance = distance;
                            best = s;
                        }
                    }

                    if (best >= 0 && bestDistance <= template.sigilPositionTolerance)
                    {
                        used[best] = true;
                        covered++;
                    }
                }

                if (requireAllAnchors && covered < anchorCount)
                    continue;

                bool hasMain = false;
                for (int s = 0; s < capture.strokes.Count; s++)
                {
                    if (used[s])
                        continue;
                    var stroke = capture.strokes[s];
                    if (stroke != null && stroke.length >= template.minMainLength)
                    {
                        hasMain = true;
                        break;
                    }
                }

                if (!hasMain)
                    continue;

                return SymbolValidationResult.Success(template);
            }

            return SymbolValidationResult.Fail("O símbolo não corresponde a nenhum template.");
        }
    }
}
