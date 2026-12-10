using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Объёмная буква из настоящих штрихов. Контур берётся из Glyphs, каждый
/// отрезок превращается в капсулу с закруглёнными торцами, вся буква — одна
/// мешь. Спереди она чуть сплющена, поэтому читается как типографика с фаской.
/// </summary>
public static class LetterMesh3D
{
    private const int RingSegments = 10;
    private const int CapSteps = 3;

    public static GameObject Build(char letter, Transform parent, float height, Color color)
    {
        List<Vector2[]> strokes = Glyphs.For(letter);

        float unit = height / Glyphs.GridHeight;
        float radius = unit * 0.44f;

        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        foreach (Vector2[] stroke in strokes)
        {
            for (int i = 0; i + 1 < stroke.Length; i++)
            {
                Vector3 from = ToLocal(stroke[i], unit);
                Vector3 to = ToLocal(stroke[i + 1], unit);

                MeshKit.Capsule(verts, tris, from, to, radius, RingSegments, CapSteps);
            }
        }

        Mesh mesh = MeshKit.FromBuffer(verts, tris, "Glyph_" + letter);

        GameObject go = MeshKit.Build("Glyph_" + letter, parent, parent.position,
            parent.rotation, Vector3.one, mesh, MeshKit.Mat(color, 1.2f, 0.45f));

        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = new Vector3(1f, 1f, 0.62f);

        return go;
    }

    private static Vector3 ToLocal(Vector2 point, float unit)
    {
        return new Vector3(
            (point.x - Glyphs.GridWidth * 0.5f) * unit,
            (point.y - Glyphs.GridHeight * 0.5f) * unit,
            0f);
    }
}
