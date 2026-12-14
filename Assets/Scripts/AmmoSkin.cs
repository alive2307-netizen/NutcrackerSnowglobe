using UnityEngine;

public enum AmmoKind
{
    Snowball,
    Nut
}

/// <summary>
/// Чем бросаются в мышей: снежок в праздничном дворе, грецкий орех в сказках.
///
/// Орех собран из одной неровной оболочки и жёстких рёбер: раньше это были
/// наложенные друг на друга шары, и они читались как клякса. Шов по экватору,
/// перегородка и два пояса рёбер задают узнаваемую форму.
/// </summary>
public static class AmmoSkin
{
    private const string VisualName = "AmmoVisual";

    private static readonly Color SnowballColor = new Color(0.96f, 0.98f, 1f);
    private static readonly Color Shell = new Color(0.52f, 0.35f, 0.18f);
    private static readonly Color ShellLight = new Color(0.63f, 0.46f, 0.25f);
    private static readonly Color Ridge = new Color(0.36f, 0.22f, 0.10f);
    private static readonly Color Seam = new Color(0.28f, 0.16f, 0.06f);

    private static Mesh body;
    private static Mesh tip;
    private static Mesh belt;
    private static Mesh beltWide;

    public static AmmoKind Kind
    {
        get { return StoryTheme.At(StoryProgress.Current).Holiday ? AmmoKind.Snowball : AmmoKind.Nut; }
    }

    public static string Name
    {
        get { return Kind == AmmoKind.Snowball ? "Снежок" : "Орешек"; }
    }

    public static Color Color
    {
        get { return Kind == AmmoKind.Snowball ? SnowballColor : Shell; }
    }

    public static void PaintPickups()
    {
        Transform planet = FindPlanet();

        foreach (SnowballPickup pickup in Object.FindObjectsByType<SnowballPickup>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (pickup == null)
            {
                continue;
            }

            if (Kind == AmmoKind.Snowball)
            {
                TintAll(pickup.transform, SnowballColor);
                continue;
            }

            if (pickup.transform.Find(VisualName) != null)
            {
                continue;
            }

            HideOriginal(pickup.transform);
            BuildNut(pickup.transform, planet);
        }
    }

    private static Transform FindPlanet()
    {
        GameObject found = GameObject.Find("SnowballPlanet");

        if (found == null)
        {
            found = GameObject.Find("Planet");
        }

        return found != null ? found.transform : null;
    }

    private static void HideOriginal(Transform root)
    {
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            renderer.enabled = false;
        }

        foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
        {
            if (!collider.isTrigger)
            {
                collider.enabled = false;
            }
        }
    }

    private static void BuildNut(Transform parent, Transform planet)
    {
        GameObject visual = new GameObject(VisualName);
        visual.transform.SetParent(parent, false);

        if (planet != null)
        {
            Vector3 up = (parent.position - planet.position).normalized;
            visual.transform.rotation = Quaternion.FromToRotation(Vector3.up, up);
        }

        Quaternion basis = visual.transform.rotation;

        MeshKit.Build("Shell", visual.transform, visual.transform.position, basis,
            new Vector3(1.00f, 0.92f, 1.00f), Body(), MeshKit.Mat(Shell, 0f, 0.35f));

        MeshKit.Build("Seam", visual.transform, visual.transform.position, basis,
            Vector3.one, Belt(), MeshKit.Mat(Seam, 0f, 0.30f));

        MeshKit.Build("SeamCross", visual.transform, visual.transform.position,
            basis * Quaternion.Euler(90f, 0f, 0f), Vector3.one,
            BeltWide(), MeshKit.Mat(Ridge, 0f, 0.30f));

        MeshKit.Build("RidgeA", visual.transform, visual.transform.position,
            basis * Quaternion.Euler(32f, 0f, 0f), Vector3.one,
            Belt(), MeshKit.Mat(ShellLight, 0f, 0.35f));

        MeshKit.Build("RidgeB", visual.transform, visual.transform.position,
            basis * Quaternion.Euler(-32f, 0f, 0f), Vector3.one,
            Belt(), MeshKit.Mat(ShellLight, 0f, 0.35f));

        GameObject top = MeshKit.Build("TipTop", visual.transform, visual.transform.position,
            basis, Vector3.one, Tip(), MeshKit.Mat(Ridge, 0f, 0.30f));

        top.transform.localPosition = new Vector3(0f, 0.46f, 0f);

        GameObject bottom = MeshKit.Build("TipBottom", visual.transform, visual.transform.position,
            basis * Quaternion.Euler(180f, 0f, 0f), Vector3.one, Tip(), MeshKit.Mat(Ridge, 0f, 0.30f));

        bottom.transform.localPosition = new Vector3(0f, 0.46f, 0f);
    }

    private static Mesh Body()
    {
        if (body == null)
        {
            body = MeshKit.Blob(0.10f, 4);
        }

        return body;
    }

    private static Mesh Tip()
    {
        if (tip == null)
        {
            tip = MeshKit.Lathe(new[]
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(0.16f, 0.10f),
                new Vector2(0.12f, 0.24f),
                new Vector2(0.00f, 0.34f)
            }, 10);
        }

        return tip;
    }

    /// <summary>Тонкий тор: тело вращения окружности, вынесенной от оси.</summary>
    private static Mesh Belt()
    {
        if (belt == null)
        {
            belt = MeshKit.Lathe(TorusProfile(0.97f, 0.055f, 10), 26);
        }

        return belt;
    }

    private static Mesh BeltWide()
    {
        if (beltWide == null)
        {
            beltWide = MeshKit.Lathe(TorusProfile(0.94f, 0.075f, 10), 26);
        }

        return beltWide;
    }

    private static Vector2[] TorusProfile(float radius, float thickness, int steps)
    {
        Vector2[] points = new Vector2[steps + 1];

        for (int i = 0; i <= steps; i++)
        {
            float angle = (float)i / steps * Mathf.PI * 2f;
            points[i] = new Vector2(radius + Mathf.Cos(angle) * thickness,
                Mathf.Sin(angle) * thickness);
        }

        return points;
    }

    private static void TintAll(Transform root, Color color)
    {
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer != null)
            {
                renderer.sharedMaterial = MeshKit.Mat(color, 0f, 0.2f);
            }
        }
    }

    public static void RenameButtons()
    {
        string label = Name.ToUpperInvariant();

        foreach (UnityEngine.UI.Text text in Object.FindObjectsByType<UnityEngine.UI.Text>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text != null && LooksLikeAmmo(text.text))
            {
                text.text = label;
            }
        }

        foreach (TextMesh mesh in Object.FindObjectsByType<TextMesh>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mesh != null && LooksLikeAmmo(mesh.text))
            {
                mesh.text = label;
            }
        }
    }

    private static bool LooksLikeAmmo(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        return value.Trim().ToLowerInvariant().Replace('ё', 'е').Contains("снеж");
    }
}
