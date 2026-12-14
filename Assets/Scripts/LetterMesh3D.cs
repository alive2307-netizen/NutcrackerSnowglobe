using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Объёмная буква. Контур берётся из Glyphs, каждый отрезок превращается в
/// капсулу с закруглёнными торцами.
///
/// Глубина увеличена в полтора раза, обводка сделана крупнее: буква читается как
/// литой знак, а не как плоская наклейка, и видна с любой стороны шара.
/// </summary>
public static class LetterMesh3D
{
    private const int RingSegments = 10;
    private const int CapSteps = 3;

    public static GameObject Build(char letter, Transform parent, float height, Color color)
    {
        float unit = height / Glyphs.GridHeight;

        GameObject group = new GameObject("Glyph_" + letter);
        group.transform.SetParent(parent, false);
        group.transform.localPosition = Vector3.zero;
        group.transform.localRotation = Quaternion.identity;
        group.transform.localScale = Vector3.one;

        Color shadow = Color.Lerp(color, Color.black, 0.75f);

        Mesh back = MeshFor(letter, unit, unit * 0.60f);
        Mesh face = MeshFor(letter, unit, unit * 0.46f);

        GameObject outline = MeshKit.Build("Outline", group.transform, group.transform.position,
            group.transform.rotation, Vector3.one, back, MeshKit.Mat(shadow, 0f, 0.15f));

        outline.transform.localPosition = new Vector3(0f, 0f, -unit * 0.30f);
        outline.transform.localRotation = Quaternion.identity;
        outline.transform.localScale = new Vector3(1f, 1f, 1.5f);

        GameObject front = MeshKit.Build("Face", group.transform, group.transform.position,
            group.transform.rotation, Vector3.one, face, MeshKit.Mat(color, 1.6f, 0.55f));

        front.transform.localPosition = Vector3.zero;
        front.transform.localRotation = Quaternion.identity;
        front.transform.localScale = new Vector3(1f, 1f, 1.5f);

        return group;
    }

    private static Mesh MeshFor(char letter, float unit, float radius)
    {
        List<Vector2[]> strokes = Glyphs.For(letter);
        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        foreach (Vector2[] stroke in strokes)
        {
            for (int i = 0; i + 1 < stroke.Length; i++)
            {
                MeshKit.Capsule(verts, tris, ToLocal(stroke[i], unit), ToLocal(stroke[i + 1], unit),
                    radius, RingSegments, CapSteps);
            }
        }

        return MeshKit.FromBuffer(verts, tris, "GlyphPart_" + letter);
    }

    private static Vector3 ToLocal(Vector2 point, float unit)
    {
        return new Vector3(
            (point.x - Glyphs.GridWidth * 0.5f) * unit,
            (point.y - Glyphs.GridHeight * 0.5f) * unit,
            0f);
    }
}
