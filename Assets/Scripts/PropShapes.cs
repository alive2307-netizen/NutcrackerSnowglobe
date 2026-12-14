using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Заготовки мешей для препятствий. Геометрия считается один раз на всё время
/// игры: шестьдесят одинаковых шипов не должны тянуть шестьдесят наборов вершин.
/// </summary>
public static class PropShapes
{
    private static Mesh shard;
    private static Mesh shardSmall;
    private static Mesh stem;
    private static Mesh cap;
    private static Mesh underside;
    private static Mesh snow;
    private static Mesh caneDark;
    private static Mesh caneLight;

    /// <summary>Главная игла: гранёный конус с уступом посередине.</summary>
    public static Mesh IceShard
    {
        get
        {
            if (shard == null)
            {
                shard = MeshKit.Lathe(new[]
                {
                    new Vector2(0.00f, 0.00f),
                    new Vector2(0.38f, 0.05f),
                    new Vector2(0.31f, 1.30f),
                    new Vector2(0.19f, 2.55f),
                    new Vector2(0.00f, 3.30f)
                }, 6);
            }

            return shard;
        }
    }

    public static Mesh IceShardSmall
    {
        get
        {
            if (shardSmall == null)
            {
                shardSmall = MeshKit.Lathe(new[]
                {
                    new Vector2(0.00f, 0.00f),
                    new Vector2(0.30f, 0.04f),
                    new Vector2(0.22f, 0.95f),
                    new Vector2(0.00f, 1.70f)
                }, 5);
            }

            return shardSmall;
        }
    }

    public static Mesh MushroomStem
    {
        get
        {
            if (stem == null)
            {
                stem = MeshKit.Lathe(new[]
                {
                    new Vector2(0.34f, 0.00f),
                    new Vector2(0.24f, 0.45f),
                    new Vector2(0.20f, 1.10f),
                    new Vector2(0.26f, 1.44f),
                    new Vector2(0.36f, 1.58f)
                }, 12);
            }

            return stem;
        }
    }

    public static Mesh MushroomCap
    {
        get
        {
            if (cap == null)
            {
                cap = MeshKit.Lathe(new[]
                {
                    new Vector2(0.40f, 1.52f),
                    new Vector2(0.92f, 1.64f),
                    new Vector2(1.12f, 1.90f),
                    new Vector2(1.00f, 2.20f),
                    new Vector2(0.58f, 2.44f),
                    new Vector2(0.00f, 2.52f)
                }, 16);
            }

            return cap;
        }
    }

    /// <summary>Тёмная нижняя сторона шляпки: читается как пластинки.</summary>
    public static Mesh MushroomUnderside
    {
        get
        {
            if (underside == null)
            {
                underside = MeshKit.Lathe(new[]
                {
                    new Vector2(0.00f, 1.48f),
                    new Vector2(0.62f, 1.52f),
                    new Vector2(0.98f, 1.62f),
                    new Vector2(0.94f, 1.66f)
                }, 14);
            }

            return underside;
        }
    }

    /// <summary>Неровный комок для снега и пятен.</summary>
    public static Mesh SnowBlob
    {
        get
        {
            if (snow == null)
            {
                snow = MeshKit.Blob(0.30f, 5);
            }

            return snow;
        }
    }

    /// <summary>Карамельная трость: спираль из капсул, окрашенная через сегмент.</summary>
    public static Mesh CaneDark
    {
        get
        {
            if (caneDark == null)
            {
                caneDark = BuildCane(true);
            }

            return caneDark;
        }
    }

    public static Mesh CaneLight
    {
        get
        {
            if (caneLight == null)
            {
                caneLight = BuildCane(false);
            }

            return caneLight;
        }
    }

    private static Mesh BuildCane(bool darkPass)
    {
        const int Segments = 18;
        const float Step = 2.3f;

        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        Vector3 previous = Vector3.zero;

        for (int i = 0; i <= Segments; i++)
        {
            float u = (float)i / Segments;
            float angle = u * Mathf.PI * Step;
            float radius = Mathf.Lerp(0.46f, 0.30f, u);

            Vector3 point = new Vector3(
                Mathf.Cos(angle) * radius,
                Mathf.Lerp(0.12f, 3.45f, u),
                Mathf.Sin(angle) * radius);

            if (i > 0 && (((i - 1) % 2 == 0) == darkPass))
            {
                MeshKit.Capsule(verts, tris, previous, point, 0.185f, 8, 2);
            }

            previous = point;
        }

        return MeshKit.FromBuffer(verts, tris, darkPass ? "CaneDark" : "CaneLight");
    }
}
