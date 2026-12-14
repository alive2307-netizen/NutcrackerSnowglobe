using UnityEngine;

public enum AmmoKind
{
    Snowball,
    Nut
}

/// <summary>
/// Чем бросаются в мышей: снежок в праздничном дворе, грецкий орех в сказках.
///
/// Орех собран из неровной оболочки и жёстких рёбер: шов по экватору,
/// перегородка, два пояса рёбер и заострённые кончики.
///
/// Каждый заряд обведён светящимся кольцом и покачивается — иначе его
/// не отличить от препятствия на расстоянии.
/// </summary>
public static class AmmoSkin
{
    private const string VisualName = "AmmoVisual";

    private static readonly Color SnowballColor = new Color(0.96f, 0.98f, 1f);
    private static readonly Color SnowballGlow = new Color(0.55f, 0.90f, 1f);
    private static readonly Color Shell = new Color(0.52f, 0.35f, 0.18f);
    private static readonly Color ShellLight = new Color(0.63f, 0.46f, 0.25f);
    private static readonly Color Ridge = new Color(0.36f, 0.22f, 0.10f);
    private static readonly Color Seam = new Color(0.28f, 0.16f, 0.06f);
    private static readonly Color NutGlow = new Color(1f, 0.72f, 0.22f);

    private static Mesh body;
    private static Mesh tip;
    private static Mesh belt;
    private static Mesh beltWide;
    private static Mesh halo;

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
                DressSnowball(pickup.transform, planet);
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

    private static Quaternion Align(Transform parent, Transform planet)
    {
        if (planet == null)
        {
            return Quaternion.identity;
        }

        Vector3 up = (parent.position - planet.position).normalized;
        return Quaternion.FromToRotation(Vector3.up, up);
    }

    private static void DressSnowball(Transform parent, Transform planet)
    {
        TintAll(parent, SnowballColor);

        if (parent.Find(VisualName) != null)
        {
            return;
        }

        AddHalo(parent, Align(parent, planet), SnowballGlow);
    }

    private static void BuildNut(Transform parent, Transform planet)
    {
        GameObject visual = new GameObject(VisualName);
        visual.transform.SetParent(parent, false);
        visual.transform.rotation = Align(parent, planet);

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

        AddHalo(visual.transform, basis, NutGlow);
    }

    /// <summary>Светящееся кольцо: главный признак «это можно взять».</summary>
    private static void AddHalo(Transform parent, Quaternion basis, Color color)
    {
        GameObject ring = MeshKit.Build("Halo", parent, parent.position, basis,
            Vector3.one, Halo(), MeshKit.Mat(color, 3.2f, 0.6f));

        AmmoGlow glow = parent.gameObject.GetComponent<AmmoGlow>();

        if (glow == null)
        {
            glow = parent.gameObject.AddComponent<AmmoGlow>();
        }

        glow.ring = ring.transform;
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

    private static Mesh Halo()
    {
        if (halo == null)
        {
            halo = MeshKit.Lathe(TorusProfile(1.55f, 0.045f, 8), 32);
        }

        return halo;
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
