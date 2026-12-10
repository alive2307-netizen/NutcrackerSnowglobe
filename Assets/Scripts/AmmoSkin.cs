using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum AmmoKind
{
    Snowball,
    Nut
}

/// <summary>
/// Чем бросаются в мышей. Щелкунчик колет орехи, поэтому в сказках это орешки;
/// снежки остаются только в исходном праздничном дворе.
///
/// Класс SnowballPickup не переименован намеренно: префаб в сцене ссылается на
/// это имя, и переименование сломало бы ссылку. Внешний вид орешка собирается
/// здесь из примитивов.
/// </summary>
public static class AmmoSkin
{
    private const string VisualName = "AmmoVisual";

    private static readonly Color SnowballColor = new Color(0.96f, 0.98f, 1f);
    private static readonly Color ShellColor = new Color(0.64f, 0.40f, 0.19f);
    private static readonly Color CapColor = new Color(0.36f, 0.21f, 0.09f);
    private static readonly Color TipColor = new Color(0.28f, 0.16f, 0.07f);

    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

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
        get { return Kind == AmmoKind.Snowball ? SnowballColor : ShellColor; }
    }

    /// <summary>
    /// В сказках каждый заряд получает вид орешка: скорлупа, шапочка и хвостик.
    /// Старые рендеры гасим, чтобы белый шар не просвечивал сквозь скорлупу.
    /// </summary>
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
            // Триггер подбора оставляем: иначе заряд нельзя взять.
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

        MakeSphere(visual.transform, "Shell", Vector3.zero,
            new Vector3(0.86f, 1f, 0.86f), ShellColor);

        MakeSphere(visual.transform, "Cap", new Vector3(0f, 0.46f, 0f),
            new Vector3(0.92f, 0.42f, 0.92f), CapColor);

        MakeCylinder(visual.transform, "Stem", new Vector3(0f, 0.74f, 0f),
            new Vector3(0.12f, 0.10f, 0.12f), TipColor);

        MakeCylinder(visual.transform, "Tip", new Vector3(0f, -0.82f, 0f),
            new Vector3(0.16f, 0.14f, 0.16f), TipColor);
    }

    private static void MakeSphere(Transform parent, string name, Vector3 localPosition,
        Vector3 localScale, Color color)
    {
        Make(PrimitiveType.Sphere, parent, name, localPosition, localScale, color);
    }

    private static void MakeCylinder(Transform parent, string name, Vector3 localPosition,
        Vector3 localScale, Color color)
    {
        Make(PrimitiveType.Cylinder, parent, name, localPosition, localScale, color);
    }

    private static void Make(PrimitiveType type, Transform parent, string name,
        Vector3 localPosition, Vector3 localScale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = localScale;

        Collider collider = part.GetComponent<Collider>();

        if (collider != null)
        {
            Object.Destroy(collider);
        }

        part.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
    }

    private static Material MaterialFor(Color color)
    {
        string key = color.ToString("F3");
        Material material;

        if (Materials.TryGetValue(key, out material))
        {
            return material;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        material = new Material(shader);

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }

        Materials[key] = material;
        return material;
    }

    private static void TintAll(Transform root, Color color)
    {
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer != null)
            {
                renderer.sharedMaterial = MaterialFor(color);
            }
        }
    }

    /// <summary>
    /// Переименовывает надписи на кнопках: «СНЕЖОК» превращается в «ОРЕШЕК».
    /// </summary>
    public static void RenameButtons()
    {
        string label = Name.ToUpperInvariant();

        foreach (Text text in Object.FindObjectsByType<Text>(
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
