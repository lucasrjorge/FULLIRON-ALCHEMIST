using System.Collections.Generic;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class LayaSymbolValidator : ISymbolValidator
    {
        readonly GeometricSymbolValidator fallback = new GeometricSymbolValidator();

        [Range(16, 128)] public int resolution = 64;
        [Range(0f, 1f)] public float threshold = 0.45f;
        [Range(0, 12)] public int searchRadius = 4;
        [Range(0, 4)] public int dilation = 1;

        public SymbolValidationResult Validate(SymbolCapture capture, IReadOnlyList<SymbolTemplate> templates)
        {
            if (capture == null || capture.IsEmpty || templates == null || templates.Count == 0)
                return fallback.Validate(capture, templates);

            if (capture.texture == null)
                return fallback.Validate(capture, templates);

            bool anyReference = false;
            float bestScore = 0f;
            SymbolTemplate bestTemplate = null;

            for (int t = 0; t < templates.Count; t++)
            {
                var template = templates[t];
                if (template == null || template.referenceImage == null)
                    continue;

                if (!template.referenceImage.isReadable)
                {
                    Debug.LogWarning($"[Fulliron] LAYA: a imagem de referência de '{template.id}' precisa de Read/Write habilitado.");
                    continue;
                }

                anyReference = true;
                float score = Compare(capture.texture, template.referenceImage);
                PrototypeLog.Log($"LAYA: similaridade {score:0.00} com '{template.id}'.");
                if (score > bestScore)
                {
                    bestScore = score;
                    bestTemplate = template;
                }
            }

            if (!anyReference)
                return fallback.Validate(capture, templates);

            if (bestTemplate != null && bestScore >= threshold)
                return SymbolValidationResult.Success(bestTemplate);

            return SymbolValidationResult.Fail($"O desenho não corresponde à referência (similaridade {bestScore:0.00}).");
        }

        float Compare(Texture2D captured, Texture2D reference)
        {
            int res = Mathf.Clamp(resolution, 16, 128);
            bool[] capturedMask = Dilate(BuildMask(captured, res, true), res, dilation);

            bool[] bestReference = null;
            float bestScore = 0f;

            for (int flip = 0; flip < 4; flip++)
            {
                bool[] referenceMask = Dilate(BuildMask(reference, res, false), res, dilation);
                ApplyFlips(referenceMask, res, flip);

                float score = BestIou(capturedMask, referenceMask, res);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestReference = referenceMask;
                }
            }

            return bestReference != null ? bestScore : 0f;
        }

        float BestIou(bool[] captured, bool[] reference, int res)
        {
            float best = 0f;
            int radius = Mathf.Clamp(searchRadius, 0, 12);

            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int intersection = 0;
                    int union = 0;

                    for (int y = 0; y < res; y++)
                    {
                        int ry = y - dy;
                        for (int x = 0; x < res; x++)
                        {
                            bool a = captured[y * res + x];
                            int rx = x - dx;
                            bool b = rx >= 0 && rx < res && ry >= 0 && ry < res && reference[ry * res + rx];

                            if (!a && !b)
                                continue;

                            union++;
                            if (a && b)
                                intersection++;
                        }
                    }

                    if (union == 0)
                        continue;

                    float score = (float)intersection / union;
                    if (score > best)
                        best = score;
                }
            }

            return best;
        }

        static bool[] BuildMask(Texture2D texture, int res, bool captured)
        {
            var mask = new bool[res * res];
            if (texture == null)
                return mask;

            var pixels = texture.GetPixels32();
            int width = texture.width;
            int height = texture.height;
            if (width <= 0 || height <= 0)
                return mask;

            for (int y = 0; y < res; y++)
            {
                int sy = Mathf.Clamp(Mathf.RoundToInt((float)y / (res - 1) * (height - 1)), 0, height - 1);
                for (int x = 0; x < res; x++)
                {
                    int sx = Mathf.Clamp(Mathf.RoundToInt((float)x / (res - 1) * (width - 1)), 0, width - 1);
                    var c = pixels[sy * width + sx];
                    mask[y * res + x] = captured ? c.a > 32 : IsInk(c);
                }
            }

            return mask;
        }

        static bool IsInk(Color32 c)
        {
            if (c.a <= 32)
                return false;

            int luminance = (c.r + c.g + c.b) / 3;
            return c.a < 240 || luminance < 220;
        }

        static bool[] Dilate(bool[] mask, int res, int radius)
        {
            if (radius <= 0)
                return mask;

            var dilated = new bool[mask.Length];
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    if (!mask[y * res + x])
                        continue;

                    for (int oy = -radius; oy <= radius; oy++)
                    {
                        int ny = y + oy;
                        if (ny < 0 || ny >= res)
                            continue;
                        for (int ox = -radius; ox <= radius; ox++)
                        {
                            int nx = x + ox;
                            if (nx < 0 || nx >= res)
                                continue;
                            dilated[ny * res + nx] = true;
                        }
                    }
                }
            }

            return dilated;
        }

        static void ApplyFlips(bool[] mask, int res, int flip)
        {
            if (flip == 0)
                return;

            var copy = (bool[])mask.Clone();
            bool flipX = (flip & 1) != 0;
            bool flipY = (flip & 2) != 0;

            for (int y = 0; y < res; y++)
            {
                int sy = flipY ? res - 1 - y : y;
                for (int x = 0; x < res; x++)
                {
                    int sx = flipX ? res - 1 - x : x;
                    mask[y * res + x] = copy[sy * res + sx];
                }
            }
        }
    }
}
