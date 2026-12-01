using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fulliron.Alchemy
{
    [Serializable]
    public class SymbolCapture
    {
        public List<StrokeCapture> strokes = new List<StrokeCapture>();
        public Vector2 min = Vector2.zero;
        public Vector2 max = Vector2.one;
        public Texture2D texture;

        public bool IsEmpty => strokes == null || strokes.Count == 0;

        public void Clear()
        {
            if (strokes == null)
                strokes = new List<StrokeCapture>();
            strokes.Clear();
            min = Vector2.zero;
            max = Vector2.one;
        }

        public void RecalculateBounds()
        {
            if (IsEmpty)
            {
                min = Vector2.zero;
                max = Vector2.one;
                return;
            }

            bool first = true;
            for (int i = 0; i < strokes.Count; i++)
            {
                var stroke = strokes[i];
                if (stroke == null || stroke.PointCount == 0)
                    continue;

                if (first)
                {
                    min = stroke.min;
                    max = stroke.max;
                    first = false;
                }
                else
                {
                    min = Vector2.Min(min, stroke.min);
                    max = Vector2.Max(max, stroke.max);
                }
            }
        }
    }
}
