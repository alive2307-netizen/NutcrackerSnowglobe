using System.Collections.Generic;
using UnityEngine;

public enum TreeStyle
{
    Spruce,
    Broadleaf,
    Candy
}

/// <summary>
/// Дерево из настоящей геометрии: ствол — тело вращения с утончением,
/// корни и ветки — наклонные тела вращения, крона — неровные комки листвы.
/// Меши комков переиспользуются, поэтому двадцать деревьев не тащат
/// двадцать наборов вершин.
/// </summary>
public static class TreeBuilder
{
    private static readonly Dictionary<string, Mesh> Cached = new Dictionary<string, Mesh>();

    public static void Build(Transform parent, Vector3 position, Quaternion up, float scale,
        TreeStyle style, Color trunkColor, Color leafColor, Color snowColor, int seed)
    {
        float height;
        float trunkRadius;

        switch (style)
        {
            case TreeStyle.Spruce:
                height = 5.2f;
                trunkRadius = 0.22f;
                break;

            case TreeStyle.Candy:
                height = 4.4f;
                trunkRadius = 0.26f;
                break;

            default:
                height = 4.6f;
                trunkRadius = 0.30f;
                break;
        }

        Vector3 axis = up * Vector3.up;

        BuildTrunk(parent, position, up, axis, height * scale, trunkRadius * scale, trunkColor);

        switch (style)
        {
            case TreeStyle.Spruce:
                BuildSpruce(parent, position, up, axis, scale, leafColor, snowColor, seed);
                break;

            case TreeStyle.Candy:
                BuildCandy(parent, position, axis, scale, leafColor, snowColor, seed);
                break;

            default:
                BuildBroadleaf(parent, position, up, axis, scale, leafColor, snowColor, seed, trunkColor);
                break;
        }
    }

    private static void BuildTrunk(Transform parent, Vector3 position, Quaternion up,
        Vector3 axis, float height, float radius, Color color)
    {
        Vector2[] profile =
        {
            new Vector2(radius * 1.45f, 0f),
            new Vector2(radius * 1.05f, height * 0.18f),
            new Vector2(radius * 0.88f, height * 0.45f),
            new Vector2(radius * 0.68f, height * 0.72f),
            new Vector2(radius * 0.50f, height * 0.90f),
            new Vector2(0f, height)
        };

        Material material = MeshKit.Mat(color, 0f, 0.1f);

        // Корни: ствол не должен висеть на шаре, как палка.
        for (int i = 0; i < 3; i++)
        {
            Vector2[] root =
            {
                new Vector2(radius * 0.60f, 0f),
                new Vector2(radius * 0.32f, height * 0.09f),
                new Vector2(0f, height * 0.15f)
            };

            MeshKit.Build("Root" + i, parent, position,
                up * Quaternion.Euler(0f, i * 120f, 36f), Vector3.one,
                Lathe(root, 6), material);
        }

        MeshKit.Build("Trunk", parent, position, up, Vector3.one,
            Lathe(profile, 10), material);
    }

    private static void BuildSpruce(Transform parent, Vector3 position, Quaternion up,
        Vector3 axis, float scale, Color leaf, Color snow, int seed)
    {
        int layers = 5;

        for (int layer = 0; layer < layers; layer++)
        {
            float t = (float)layer / (layers - 1);
            float y = Mathf.Lerp(1.4f, 4.5f, t) * scale;
            float spread = Mathf.Lerp(1.55f, 0.40f, t) * scale;
            int clumps = Mathf.Max(3, 6 - layer);

            for (int i = 0; i < clumps; i++)
            {
                float angle = (i + layer * 0.5f) / clumps * Mathf.PI * 2f + seed * 0.7f;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                float size = Mathf.Lerp(1.05f, 0.55f, t) * scale;

                Blob(parent, position + axis * y + radial * (spread * 0.85f), size, leaf, seed + i + layer);

                if (layer % 2 == 0)
                {
                    Blob(parent, position + axis * (y + size * 0.55f) + radial * (spread * 0.85f),
                        size * 0.55f, snow, seed + 31 + i + layer);
                }
            }
        }
    }

    private static void BuildBroadleaf(Transform parent, Vector3 position, Quaternion up,
        Vector3 axis, float scale, Color leaf, Color snow, int seed, Color trunkColor)
    {
        Material material = MeshKit.Mat(trunkColor, 0f, 0.1f);

        for (int i = 0; i < 3; i++)
        {
            Vector2[] branch =
            {
                new Vector2(0.16f, 0f),
                new Vector2(0.10f, 1.1f),
                new Vector2(0f, 2.0f)
            };

            MeshKit.Build("Branch" + i, parent, position + axis * (2.1f * scale),
                up * Quaternion.Euler(0f, i * 120f + 25f, 32f), Vector3.one,
                Lathe(branch, 6), material);
        }

        int clumps = 8;

        for (int i = 0; i < clumps; i++)
        {
            float angle = (float)i / clumps * Mathf.PI * 2f;
            float radius = (i % 3 == 0) ? 0.4f : 1.15f;

            Vector3 offset = new Vector3(Mathf.Cos(angle) * radius, 0f,
                Mathf.Sin(angle) * radius) * scale;

            float y = (3.8f + (i % 4) * 0.32f) * scale;
            float size = (1.15f + (i % 3) * 0.16f) * scale;

            Blob(parent, position + axis * y + offset, size, leaf, seed + i);

            if (i % 2 == 0)
            {
                Blob(parent, position + axis * (y + size * 0.62f) + offset * 0.9f,
                    size * 0.6f, snow, seed + 17 + i);
            }
        }
    }

    private static void BuildCandy(Transform parent, Vector3 position, Vector3 axis,
        float scale, Color leaf, Color snow, int seed)
    {
        int turns = 7;

        for (int i = 0; i < turns; i++)
        {
            float t = (float)i / turns;
            float angle = t * Mathf.PI * 4.4f;
            float y = Mathf.Lerp(1.3f, 4.2f, t) * scale;
            float spread = Mathf.Lerp(1.45f, 0.32f, t) * scale;

            Vector3 offset = new Vector3(Mathf.Cos(angle) * spread, 0f,
                Mathf.Sin(angle) * spread);

            float size = Mathf.Lerp(0.95f, 0.45f, t) * scale;

            Blob(parent, position + axis * y + offset, size,
                i % 2 == 0 ? leaf : snow, seed + i);
        }
    }

    private static void Blob(Transform parent, Vector3 position, float size, Color color, int seed)
    {
        MeshKit.Build("Leaf", parent, position,
            Quaternion.Euler(seed * 13f % 360f, seed * 29f % 360f, seed * 7f % 360f),
            Vector3.one * size, MeshFor(seed), MeshKit.Mat(color, 0f, 0.06f));
    }

    private static Mesh MeshFor(int seed)
    {
        int variant = Mathf.Abs(seed) % 6;
        string key = "blob" + variant;
        Mesh mesh;

        if (Cached.TryGetValue(key, out mesh))
        {
            return mesh;
        }

        mesh = MeshKit.Blob(0.42f, variant);
        Cached[key] = mesh;
        return mesh;
    }

    private static Mesh Lathe(Vector2[] profile, int segments)
    {
        string key = "lathe|" + profile.Length + "|" + segments + "|"
            + profile[0].x.ToString("F3") + "|" + profile[0].y.ToString("F3") + "|"
            + profile[profile.Length - 1].y.ToString("F3");

        Mesh mesh;

        if (Cached.TryGetValue(key, out mesh))
        {
            return mesh;
        }

        mesh = MeshKit.Lathe(profile, segments);
        Cached[key] = mesh;
        return mesh;
    }
}
