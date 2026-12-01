using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fulliron.Alchemy
{
    [Serializable]
    public class StrokeCapture
    {
        public List<Vector2> points = new List<Vector2>();
        public Vector2 min;
        public Vector2 max;
        public Vector2 centroid;
        public float length;

        public Vector2 Size => max - min;
        public Vector2 Center => (min + max) * 0.5f;
        public int PointCount => points.Count;

        public void Add(Vector2 point)
        {
            points.Add(point);
        }

        public void Recalculate()
        {
            if (points.Count == 0)
            {
                min = max = centroid = Vector2.zero;
                length = 0f;
                return;
            }

            min = points[0];
            max = points[0];
            centroid = Vector2.zero;

            for (int i = 0; i < points.Count; i++)
            {
                var p = points[i];
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
                centroid += p;
            }

            centroid /= points.Count;

            length = 0f;
            for (int i = 1; i < points.Count; i++)
                length += Vector2.Distance(points[i - 1], points[i]);
        }
    }
}
