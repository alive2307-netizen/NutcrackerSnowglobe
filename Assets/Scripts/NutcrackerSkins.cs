using UnityEngine;

/// <summary>
/// Скины Щелкунчика: цвет одежды, цена и покупка.
///
/// Красится только кафтан. Лицо и руки остаются деревянными: у фигурки есть
/// отдельный материал NutcrackerWoodMat, а у носа NoseMat. Раньше скин
/// подмешивал цвет во все рендеры подряд, и герой становился целиком красным,
/// будто получил неуязвимость.
///
/// Материалы белый, чёрный и золотой не трогаются никогда: это пуговицы, сапоги
/// и отделка, они должны читаться на любом цвете.
/// </summary>
public static class NutcrackerSkins
{
    private const string OwnedKey = "skin_owned_";
    private const string EquippedKey = "skin_equipped";

    private static readonly string[] Names =
    {
        "Классика", "Алый", "Лазурный", "Изумруд", "Золотой"
    };

    private static readonly Color[] Tints =
    {
        new Color(1f, 1f, 1f),
        new Color(0.92f, 0.24f, 0.24f),
        new Color(0.26f, 0.48f, 0.96f),
        new Color(0.26f, 0.80f, 0.42f),
        new Color(1f, 0.82f, 0.24f)
    };

    private static readonly int[] Prices =
    {
        0, 40, 60, 80, 120
    };

    private static readonly string[] ModelNames =
    {
        "NutcrackerVisual", "Visual", "Model", "Mesh", "Body", "Nutcracker"
    };

    /// <summary>Материалы, которые задают цвет одежды.</summary>
    private static readonly string[] Cloth =
    {
        "coat", "jacket", "cloth", "uniform", "shirt"
    };

    /// <summary>Материалы, которые обязаны остаться как есть: кожа, нос, отделка.</summary>
    private static readonly string[] Preserved =
    {
        "wood", "nose", "skin", "face", "white", "black", "gold", "brass"
    };

    /// <summary>Части, которые не одежда, даже если материал не опознан.</summary>
    private static readonly string[] NotClothParts =
    {
        "head", "face", "nose", "hand", "cheek", "eye"
    };

    public static int Count => Names.Length;
    public static string Name(int index) => Names[Mathf.Clamp(index, 0, Count - 1)];
    public static Color Tint(int index) => Tints[Mathf.Clamp(index, 0, Count - 1)];
    public static int Price(int index) => Prices[Mathf.Clamp(index, 0, Count - 1)];

    public static int Equipped => Mathf.Clamp(PlayerPrefs.GetInt(EquippedKey, 0), 0, Count - 1);

    public static bool IsOwned(int index)
    {
        if (index == 0)
        {
            return true;
        }

        return PlayerPrefs.GetInt(OwnedKey + index, 0) == 1;
    }

    public static bool Buy(int index)
    {
        if (index <= 0 || index >= Count || IsOwned(index))
        {
            return false;
        }

        if (!CoinWallet.TrySpend(Price(index)))
        {
            return false;
        }

        PlayerPrefs.SetInt(OwnedKey + index, 1);
        PlayerPrefs.Save();

        Debug.Log("[Щелкунчик] Скин куплен: " + Name(index));
        return true;
    }

    public static bool Equip(int index)
    {
        if (index < 0 || index >= Count || !IsOwned(index))
        {
            return false;
        }

        PlayerPrefs.SetInt(EquippedKey, index);
        PlayerPrefs.Save();

        Apply();

        Debug.Log("[Щелкунчик] Скин выбран: " + Name(index));
        return true;
    }

    /// <summary>Красит одежду модели текущим скином, оставляя дерево и отделку.</summary>
    public static void Apply()
    {
        Transform visual = FindVisual();

        if (visual == null)
        {
            return;
        }

        int skin = Equipped;

        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null)
            {
                continue;
            }

            // Классика — это исходный вид, никаких подмешиваний.
            if (skin == 0)
            {
                renderer.SetPropertyBlock(null);
                continue;
            }

            if (!IsCloth(renderer))
            {
                renderer.SetPropertyBlock(null);
                continue;
            }

            Color baseColor = BaseColor(renderer);
            Color result = Color.Lerp(baseColor, Tint(skin), 0.78f);

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", result);
            block.SetColor("_Color", result);
            renderer.SetPropertyBlock(block);
        }
    }

    /// <summary>
    /// Одежда определяется по материалу, а если он не опознан — по имени части.
    /// Так шляпа и кафтан красятся, а голова, руки и нос — нет.
    /// </summary>
    private static bool IsCloth(Renderer renderer)
    {
        string material = renderer.sharedMaterial != null
            ? renderer.sharedMaterial.name.ToLowerInvariant()
            : "";

        foreach (string preserved in Preserved)
        {
            if (material.Contains(preserved))
            {
                return false;
            }
        }

        foreach (string cloth in Cloth)
        {
            if (material.Contains(cloth))
            {
                return true;
            }
        }

        string part = renderer.gameObject.name.ToLowerInvariant();

        foreach (string excluded in NotClothParts)
        {
            if (part.Contains(excluded))
            {
                return false;
            }
        }

        // Неизвестное имя материала, но часть явно не голова и не рука.
        return material.Length == 0 || material.Contains("player") || material.Contains("mat");
    }

    private static Color BaseColor(Renderer renderer)
    {
        Material shared = renderer.sharedMaterial;

        if (shared == null)
        {
            return Color.white;
        }

        if (shared.HasProperty("_BaseColor"))
        {
            return shared.GetColor("_BaseColor");
        }

        if (shared.HasProperty("_Color"))
        {
            return shared.GetColor("_Color");
        }

        return Color.white;
    }

    private static Transform FindVisual()
    {
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();

        if (player == null)
        {
            return null;
        }

        foreach (string name in ModelNames)
        {
            Transform found = player.transform.Find(name);

            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
