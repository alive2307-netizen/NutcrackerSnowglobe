using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Буквы как контуры. Каждый знак — набор ломаных в сетке x 0..4, y 0..6.
/// Кривые (О, С, В, Р, Ь, Ы, З, Б) заданы дугами из десятков точек, поэтому
/// выходят округлыми. Штрихи получаются объёмными капсулами.
/// </summary>
public static class Glyphs
{
    public const float GridWidth = 4f;
    public const float GridHeight = 6f;

    private static readonly Dictionary<char, List<Vector2[]>> Set = Build();

    public static List<Vector2[]> For(char letter)
    {
        char key = char.ToUpperInvariant(letter);
        List<Vector2[]> strokes;

        if (Set.TryGetValue(key, out strokes))
        {
            return strokes;
        }

        return new List<Vector2[]>
        {
            new[] { new Vector2(2f, 0f), new Vector2(3.2f, 3f), new Vector2(2f, 6f), new Vector2(0.8f, 3f), new Vector2(2f, 0f) }
        };
    }

    private static Vector2[] Arc(float cx, float cy, float rx, float ry, float start, float end, int steps)
    {
        Vector2[] points = new Vector2[steps + 1];

        for (int i = 0; i <= steps; i++)
        {
            float t = (float)i / steps;
            float angle = Mathf.Lerp(start, end, t) * Mathf.Deg2Rad;
            points[i] = new Vector2(cx + Mathf.Cos(angle) * rx, cy + Mathf.Sin(angle) * ry);
        }

        return points;
    }

    private static Vector2[] Line(float x1, float y1, float x2, float y2)
    {
        return new[] { new Vector2(x1, y1), new Vector2(x2, y2) };
    }

    private static Vector2[] Poly(params float[] xy)
    {
        Vector2[] points = new Vector2[xy.Length / 2];

        for (int i = 0; i < points.Length; i++)
        {
            points[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
        }

        return points;
    }

    private static Dictionary<char, List<Vector2[]>> Build()
    {
        Dictionary<char, List<Vector2[]>> set = new Dictionary<char, List<Vector2[]>>();

        set['А'] = new List<Vector2[]>
        {
            Poly(0.2f, 0f, 2f, 6f, 3.8f, 0f),
            Line(0.85f, 2.1f, 3.15f, 2.1f)
        };

        set['Б'] = new List<Vector2[]>
        {
            Poly(3.6f, 6f, 0.2f, 6f, 0.2f, 0f),
            Line(0.2f, 3.3f, 2.3f, 3.3f),
            Arc(2.3f, 1.65f, 1.5f, 1.65f, 90f, -90f, 16),
            Line(0.2f, 3.3f, 0.2f, 0f)
        };

        set['В'] = new List<Vector2[]>
        {
            Line(0.2f, 0f, 0.2f, 6f),
            Arc(2.3f, 4.55f, 1.4f, 1.45f, 90f, -90f, 16),
            Poly(0.2f, 6f, 2.3f, 6f),
            Line(0.2f, 3.1f, 2.3f, 3.1f),
            Arc(2.3f, 1.55f, 1.5f, 1.55f, 90f, -90f, 16),
            Line(0.2f, 0f, 2.3f, 0f)
        };

        set['Г'] = new List<Vector2[]>
        {
            Poly(0.3f, 0f, 0.3f, 6f, 3.7f, 6f)
        };

        set['Д'] = new List<Vector2[]>
        {
            Poly(0.9f, 6f, 0.9f, 1f, 0.1f, 1f, 0.1f, 0f),
            Poly(3.1f, 6f, 3.1f, 1f, 3.9f, 1f, 3.9f, 0f),
            Line(0.9f, 6f, 3.1f, 6f),
            Line(0.9f, 1f, 3.1f, 1f)
        };

        set['Е'] = new List<Vector2[]>
        {
            Poly(3.7f, 6f, 0.3f, 6f, 0.3f, 0f, 3.7f, 0f),
            Line(0.3f, 3f, 2.9f, 3f)
        };

        set['Ж'] = new List<Vector2[]>
        {
            Line(2f, 0f, 2f, 6f),
            Line(0.2f, 6f, 2f, 2.6f),
            Line(0.2f, 0f, 2f, 3.4f),
            Line(3.8f, 6f, 2f, 2.6f),
            Line(3.8f, 0f, 2f, 3.4f)
        };

        set['З'] = new List<Vector2[]>
        {
            Poly(0.4f, 5.4f, 1.2f, 6f, 2.2f, 6f),
            Arc(2.2f, 4.6f, 1.5f, 1.4f, 90f, -90f, 16),
            Arc(2.2f, 1.6f, 1.6f, 1.6f, 90f, -90f, 16),
            Poly(0.4f, 0.6f, 1.2f, 0f, 2.2f, 0f)
        };

        set['И'] = new List<Vector2[]>
        {
            Line(0.3f, 0f, 0.3f, 6f),
            Line(3.7f, 0f, 3.7f, 6f),
            Poly(3.7f, 0f, 0.3f, 6f)
        };

        set['Й'] = new List<Vector2[]>
        {
            Line(0.3f, 0f, 0.3f, 5.4f),
            Line(3.7f, 0f, 3.7f, 5.4f),
            Poly(3.7f, 0f, 0.3f, 5.4f),
            Arc(2f, 5.9f, 0.9f, 0.45f, 180f, 0f, 10)
        };

        set['К'] = new List<Vector2[]>
        {
            Line(0.25f, 0f, 0.25f, 6f),
            Line(3.8f, 6f, 0.25f, 2.6f),
            Line(1.3f, 3.4f, 3.8f, 0f)
        };

        set['Л'] = new List<Vector2[]>
        {
            Poly(0.1f, 0f, 1.1f, 6f, 3.8f, 6f, 3.8f, 0f)
        };

        set['М'] = new List<Vector2[]>
        {
            Poly(0.2f, 0f, 0.2f, 6f, 2f, 2.2f, 3.8f, 6f, 3.8f, 0f)
        };

        set['Н'] = new List<Vector2[]>
        {
            Line(0.3f, 0f, 0.3f, 6f),
            Line(3.7f, 0f, 3.7f, 6f),
            Line(0.3f, 3f, 3.7f, 3f)
        };

        set['О'] = new List<Vector2[]>
        {
            Arc(2f, 3f, 1.85f, 3f, 90f, 450f, 40)
        };

        set['П'] = new List<Vector2[]>
        {
            Poly(0.3f, 0f, 0.3f, 6f, 3.7f, 6f, 3.7f, 0f)
        };

        set['Р'] = new List<Vector2[]>
        {
            Line(0.25f, 0f, 0.25f, 6f),
            Line(0.25f, 6f, 2.2f, 6f),
            Arc(2.2f, 4.5f, 1.5f, 1.5f, 90f, -90f, 16),
            Line(0.25f, 3f, 2.2f, 3f)
        };

        set['С'] = new List<Vector2[]>
        {
            Arc(2f, 3f, 1.85f, 3f, 55f, 305f, 36)
        };

        set['Т'] = new List<Vector2[]>
        {
            Line(0.1f, 6f, 3.9f, 6f),
            Line(2f, 6f, 2f, 0f)
        };

        set['У'] = new List<Vector2[]>
        {
            Poly(0.2f, 6f, 2f, 2.4f, 3.8f, 6f),
            Poly(3.8f, 6f, 2f, 0f)
        };

        set['Ш'] = new List<Vector2[]>
        {
            Line(0.2f, 0f, 0.2f, 6f),
            Line(2f, 0f, 2f, 6f),
            Line(3.8f, 0f, 3.8f, 6f),
            Line(0.2f, 0f, 3.8f, 0f)
        };

        set['Ы'] = new List<Vector2[]>
        {
            Line(0.2f, 0f, 0.2f, 6f),
            Line(0.2f, 3.2f, 2f, 3.2f),
            Arc(2f, 1.6f, 1.15f, 1.6f, 90f, -90f, 14),
            Line(0.2f, 3.2f, 0.2f, 0f),
            Line(3.7f, 0f, 3.7f, 6f)
        };

        set['Ь'] = new List<Vector2[]>
        {
            Line(0.3f, 0f, 0.3f, 6f),
            Line(0.3f, 3.2f, 2.2f, 3.2f),
            Arc(2.2f, 1.6f, 1.3f, 1.6f, 90f, -90f, 14),
            Line(0.3f, 3.2f, 0.3f, 0f)
        };

        set['Э'] = new List<Vector2[]>
        {
            Arc(2f, 3f, 1.85f, 3f, 125f, -125f, 36),
            Line(2f, 3f, 3.6f, 3f)
        };

        return set;
    }
}
