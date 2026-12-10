using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Генераторы геометрии. Всё строится кодом: тела вращения для стволов и ножек,
/// неровные шары для листвы, капсулы для штрихов букв. Один материал на цвет.
/// </summary>
public static class MeshKit
{
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

    public static Material Mat(Color color, float emission = 0f, float smoothness = 0.2f)
    {
        string key = color.ToString("F3") + "|" + emission.ToString("F2") + "|" + smoothness.ToString("F2");
        Material material;

        if (Materials.TryGetValue(key, out material) && material != null)
        {
            return material;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        material = new Material(shader);

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", smoothness);
        }

        if (material.HasProperty("_Glossiness"))
        {
            material.SetFloat("_Glossiness", smoothness);
        }

        if (emission > 0f && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        Materials[key] = material;
        return material;
    }

    public static GameObject Build(string name, Transform parent, Vector3 position,
        Quaternion rotation, Vector3 scale, Mesh mesh, Material material)
    {
        GameObject go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.rotation = rotation;
        go.transform.localScale = scale;

        go.GetComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;

        return go;
    }

    /// <summary>
    /// Тело вращения: профиль x — радиус, y — высота, от низа кверху.
    /// Нулевой радиус на конце даёт острие, ступенька — уступ.
    /// </summary>
    public static Mesh Lathe(Vector2[] profile, int segments)
    {
        int rings = profile.Length;
        List<Vector3> verts = new List<Vector3>(rings * segments);
        List<int> tris = new List<int>((rings - 1) * segments * 6);

        for (int i = 0; i < rings; i++)
        {
            for (int s = 0; s < segments; s++)
            {
                float angle = (float)s / segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(angle) * profile[i].x, profile[i].y,
                    Mathf.Sin(angle) * profile[i].x));
            }
        }

        for (int i = 0; i < rings - 1; i++)
        {
            for (int s = 0; s < segments; s++)
            {
                int next = (s + 1) % segments;
                int a0 = i * segments + s;
                int a1 = i * segments + next;
                int b0 = (i + 1) * segments + s;
                int b1 = (i + 1) * segments + next;

                tris.Add(a0);
                tris.Add(b0);
                tris.Add(b1);
                tris.Add(a0);
                tris.Add(b1);
                tris.Add(a1);
            }
        }

        Mesh mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>
    /// Неровный шар: икосаэдр с двумя делениями и вытеснением по шуму.
    /// Из таких комков собирается крона, и она читается как масса листвы.
    /// </summary>
    public static Mesh Blob(float roughness, int seed)
    {
        string key = "blob|" + roughness.ToString("F2") + "|" + seed;
        Mesh cached;

        if (Cache.TryGetValue(key, out cached))
        {
            return cached;
        }

        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        Icosahedron(verts, tris);
        Subdivide(verts, tris);
        Subdivide(verts, tris);

        float offset = seed * 17.31f;

        for (int i = 0; i < verts.Count; i++)
        {
            Vector3 dir = verts[i].normalized;
            float noise = Mathf.PerlinNoise(dir.x * 2.1f + offset, dir.z * 2.1f + offset) * 0.6f
                + Mathf.PerlinNoise(dir.y * 4.3f + offset, dir.x * 4.3f + offset) * 0.4f;

            float radius = 1f + (noise - 0.5f) * 2f * roughness;
            verts[i] = dir * Mathf.Max(0.35f, radius);
        }

        Mesh mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        Cache[key] = mesh;
        return mesh;
    }

    private static void Icosahedron(List<Vector3> verts, List<int> tris)
    {
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;

        verts.Add(new Vector3(-1f, t, 0f).normalized);
        verts.Add(new Vector3(1f, t, 0f).normalized);
        verts.Add(new Vector3(-1f, -t, 0f).normalized);
        verts.Add(new Vector3(1f, -t, 0f).normalized);
        verts.Add(new Vector3(0f, -1f, t).normalized);
        verts.Add(new Vector3(0f, 1f, t).normalized);
        verts.Add(new Vector3(0f, -1f, -t).normalized);
        verts.Add(new Vector3(0f, 1f, -t).normalized);
        verts.Add(new Vector3(t, 0f, -1f).normalized);
        verts.Add(new Vector3(t, 0f, 1f).normalized);
        verts.Add(new Vector3(-t, 0f, -1f).normalized);
        verts.Add(new Vector3(-t, 0f, 1f).normalized);

        int[] faces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };

        for (int i = 0; i < faces.Length; i++)
        {
            tris.Add(faces[i]);
        }
    }

    private static void Subdivide(List<Vector3> verts, List<int> tris)
    {
        Dictionary<long, int> midpoints = new Dictionary<long, int>();
        List<int> result = new List<int>(tris.Count * 4);

        for (int i = 0; i < tris.Count; i += 3)
        {
            int a = tris[i];
            int b = tris[i + 1];
            int c = tris[i + 2];

            int ab = Midpoint(verts, midpoints, a, b);
            int bc = Midpoint(verts, midpoints, b, c);
            int ca = Midpoint(verts, midpoints, c, a);

            result.Add(a); result.Add(ab); result.Add(ca);
            result.Add(b); result.Add(bc); result.Add(ab);
            result.Add(c); result.Add(ca); result.Add(bc);
            result.Add(ab); result.Add(bc); result.Add(ca);
        }

        tris.Clear();
        tris.AddRange(result);
    }

    private static int Midpoint(List<Vector3> verts, Dictionary<long, int> map, int a, int b)
    {
        long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
        int index;

        if (map.TryGetValue(key, out index))
        {
            return index;
        }

        verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
        index = verts.Count - 1;
        map[key] = index;
        return index;
    }

    /// <summary>
    /// Объёмный штрих между двумя точками: цилиндр с закруглёнными торцами.
    /// Буфер общий, поэтому вся буква выходит одной мешью.
    /// </summary>
    public static void Capsule(List<Vector3> verts, List<int> tris,
        Vector3 from, Vector3 to, float radius, int ring, int capSteps)
    {
        Vector3 axis = to - from;
        float length = axis.magnitude;

        if (length < 0.0001f)
        {
            return;
        }

        Vector3 direction = axis / length;
        Vector3 reference = Mathf.Abs(direction.y) > 0.9f ? Vector3.right : Vector3.up;
        Vector3 side = Vector3.Cross(direction, reference).normalized;
        Vector3 side2 = Vector3.Cross(direction, side).normalized;

        float half = length * 0.5f;
        Vector3 center = (from + to) * 0.5f;

        List<float> positions = new List<float>();
        List<float> radii = new List<float>();

        for (int i = capSteps; i >= 1; i--)
        {
            float angle = (float)i / capSteps * Mathf.PI * 0.5f;
            positions.Add(-half - Mathf.Sin(angle) * radius);
            radii.Add(Mathf.Cos(angle) * radius);
        }

        positions.Add(-half);
        radii.Add(radius);
        positions.Add(half);
        radii.Add(radius);

        for (int i = 1; i <= capSteps; i++)
        {
            float angle = (float)i / capSteps * Mathf.PI * 0.5f;
            positions.Add(half + Mathf.Sin(angle) * radius);
            radii.Add(Mathf.Cos(angle) * radius);
        }

        int start = verts.Count;

        for (int ringIndex = 0; ringIndex < positions.Count; ringIndex++)
        {
            float along = positions[ringIndex];
            float r = radii[ringIndex];

            for (int s = 0; s < ring; s++)
            {
                float angle = (float)s / ring * Mathf.PI * 2f;
                Vector3 offset = side * (Mathf.Cos(angle) * r) + side2 * (Mathf.Sin(angle) * r);
                verts.Add(center + direction * along + offset);
            }
        }

        for (int ringIndex = 0; ringIndex < positions.Count - 1; ringIndex++)
        {
            for (int s = 0; s < ring; s++)
            {
                int next = (s + 1) % ring;
                int a0 = start + ringIndex * ring + s;
                int a1 = start + ringIndex * ring + next;
                int b0 = start + (ringIndex + 1) * ring + s;
                int b1 = start + (ringIndex + 1) * ring + next;

                tris.Add(a0);
                tris.Add(b0);
                tris.Add(b1);
                tris.Add(a0);
                tris.Add(b1);
                tris.Add(a1);
            }
        }
    }

    public static Mesh FromBuffer(List<Vector3> verts, List<int> tris, string name)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
