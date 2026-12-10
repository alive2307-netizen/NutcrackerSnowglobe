using UnityEngine;

/// <summary>
/// Перестраивает мир под сказку. Праздничный двор не трогается вообще — там
/// остаются ёлка, игрушки и снег. В остальных сказках зимний реквизит убирается
/// целиком: деревья, сугробы, льдины, игрушки. Вместо них строятся свои предметы,
/// свой центральный объект и монеты, а враги меняют размер, цвет и высоту.
///
/// Всё из примитивов. Сцена одна, правки в редакторе не нужны.
/// </summary>
public static class LevelDecor
{
    private const string ContainerName = "StoryDecor";
    private const int CoinCount = 12;

    public static void Apply(int index)
    {
        StoryTheme theme = StoryTheme.At(index);

        ApplySky(theme);

        if (theme.Holiday)
        {
            RenderSettings.ambientLight = Color.white;
            Debug.Log("[Щелкунчик] Праздничный двор: ёлка, игрушки и снег на месте");
            return;
        }

        // Сначала уборка и перекраска: они не зависят от того, нашлась ли планета.
        // Раньше проверка планеты стояла раньше, и при малейшей осечке зимний
        // реквизит оставался на месте — мир выглядел нетронутым.
        int trees = HideByPrefabName("Tree");
        int drifts = HideByPrefabName("Snowdrift");
        int ice = HideByPrefabName("IcePatch");
        int toys = HideToys();

        StyleEnemies(theme);

        float radius;
        Transform planet = FindPlanet(out radius);

        Debug.Log("[Щелкунчик] Мир сказки " + (index + 1) + " «" + theme.CentralName + "»: "
            + (planet != null ? "планета " + planet.name + " r=" + radius.ToString("0") : "планета НЕ найдена")
            + ", убрано деревьев " + trees + ", сугробов " + drifts
            + ", льдин " + ice + ", игрушек " + toys);

        if (planet == null)
        {
            return;
        }

        Vector3 center = planet.position;

        TintPlanet(planet, theme.Ground);

        Transform root = MakeContainer();

        // Один и тот же мир при каждом запуске: иначе место не узнать.
        Random.State saved = Random.state;
        Random.InitState(7919 + index * 131);

        int props;
        int coins;

        try
        {
            props = BuildFlora(root, center, radius, theme);
            BuildCentral(root, center, radius, theme);
            coins = SpawnCoins(root, center, radius);
        }
        finally
        {
            Random.state = saved;
        }

        Debug.Log("[Щелкунчик] Построено: предметов " + props + ", монет " + coins);
    }

    // ------------------------------------------------------------------ небо

    private static void ApplySky(StoryTheme theme)
    {
        Camera cam = Camera.main;

        if (cam == null)
        {
            Camera[] all = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            cam = all.Length > 0 ? all[0] : null;
        }

        if (cam == null)
        {
            return;
        }

        if (theme.Holiday)
        {
            cam.clearFlags = CameraClearFlags.Skybox;
            return;
        }

        // Сплошной цвет неба виден раньше всего и сразу отличает локации.
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = theme.Sky;

        RenderSettings.ambientLight = theme.Fog;
    }

    // --------------------------------------------------------------- уборка

    /// <summary>
    /// Гасит объекты по имени. Префабы в сцене называются «Tree (planet 9)»,
    /// поэтому сравниваем и точное имя, и имя с пробелом и скобкой. Так
    /// TreeIndicator и подобное не задевается.
    /// </summary>
    private static int HideByPrefabName(string prefix)
    {
        int hidden = 0;

        Transform[] all = Object.FindObjectsByType<Transform>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Transform item in all)
        {
            if (item == null || !item.gameObject.activeSelf)
            {
                continue;
            }

            string name = item.name;

            if (name != prefix && !name.StartsWith(prefix + " (", System.StringComparison.Ordinal))
            {
                continue;
            }

            item.gameObject.SetActive(false);
            hidden++;
        }

        return hidden;
    }

    private static int HideToys()
    {
        int hidden = 0;

        foreach (ToyPickup toy in Object.FindObjectsByType<ToyPickup>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (toy.gameObject.activeSelf)
            {
                toy.gameObject.SetActive(false);
                hidden++;
            }
        }

        return hidden;
    }

    private static Transform MakeContainer()
    {
        GameObject existing = GameObject.Find(ContainerName);

        if (existing != null)
        {
            Object.Destroy(existing);
        }

        return new GameObject(ContainerName).transform;
    }

    // ------------------------------------------------------------- окраска

    private static Transform FindPlanet(out float radius)
    {
        radius = 30f;

        LetterSpawner spawner = Object.FindFirstObjectByType<LetterSpawner>();

        if (spawner != null && spawner.planet != null)
        {
            radius = spawner.planetRadius;
            return spawner.planet;
        }

        GameObject found = GameObject.Find("SnowballPlanet") ?? GameObject.Find("Planet");
        return found != null ? found.transform : null;
    }

    private static void TintPlanet(Transform planet, Color color)
    {
        Renderer renderer = planet.GetComponent<Renderer>() ?? planet.GetComponentInChildren<Renderer>();
        Tint(renderer, color);
    }

    /// <summary>
    /// Враги отличаются не только цветом: у ос меньше размер и высота полёта,
    /// у кротов крупное низкое тело, у гномов мелкое.
    /// </summary>
    private static void StyleEnemies(StoryTheme theme)
    {
        foreach (MouseEnemy mouse in Object.FindObjectsByType<MouseEnemy>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            mouse.surfaceLift = theme.EnemyLift;

            Transform visual = mouse.transform.Find("Visual") ?? mouse.transform.Find("Body");

            if (visual != null)
            {
                visual.localScale = Vector3.one * theme.EnemyScale;
            }
            else
            {
                mouse.transform.localScale = Vector3.one * theme.EnemyScale;
            }

            foreach (Renderer renderer in mouse.GetComponentsInChildren<Renderer>(true))
            {
                Tint(renderer, theme.EnemyColor);
            }
        }
    }

    private static void Tint(Renderer renderer, Color color)
    {
        if (renderer == null)
        {
            return;
        }

        Material material = renderer.material;

        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Color"))
        {
            material.SetColor("_Color", color);
        }
    }

    // -------------------------------------------------- растительность мира

    private static int BuildFlora(Transform root, Vector3 center, float radius, StoryTheme theme)
    {
        int placed = 0;
        int attempts = 0;

        while (placed < theme.PropCount && attempts < theme.PropCount * 40)
        {
            attempts++;

            Vector3 dir = Random.onUnitSphere;

            // Полюс занят центральным объектом, низ — дорогой игрока.
            if (Vector3.Angle(dir, Vector3.up) < 24f || dir.y < -0.25f)
            {
                continue;
            }

            Vector3 position = center + dir * (radius + 0.05f);
            Quaternion up = Quaternion.FromToRotation(Vector3.up, dir);
            float scale = 0.8f + Random.value * 0.7f;

            switch (theme.Props)
            {
                case PropKind.Ice:
                    IceCrystal(root, position, up, scale, theme);
                    break;

                case PropKind.Mushroom:
                    MushroomCluster(root, position, up, scale, theme);
                    break;

                case PropKind.Candy:
                    CandyCane(root, position, up, scale, theme);
                    break;
            }

            placed++;
        }

        return placed;
    }

    /// <summary>Лёд: гранёная игла с белой макушкой.</summary>
    private static void IceCrystal(Transform root, Vector3 position, Quaternion up, float scale, StoryTheme theme)
    {
        // up — кватернион поворота, поэтому направление получаем поворотом вектора вверх.
        Vector3 n = up * Vector3.up;

        MakeCylinder(root, position + n * (1.6f * scale), up,
            new Vector3(0.30f * scale, 1.6f * scale, 0.30f * scale),
            Color.Lerp(theme.CentralColor, Color.white, 0.35f), 6);

        MakeCylinder(root, position + n * (3.5f * scale), up * Quaternion.Euler(0f, 20f, 6f),
            new Vector3(0.14f * scale, 0.6f * scale, 0.14f * scale), Color.white, 6);
    }

    /// <summary>Гриб: ножка и шляпка, иногда пара мелких рядом.</summary>
    private static void MushroomCluster(Transform root, Vector3 position, Quaternion up, float scale, StoryTheme theme)
    {
        Vector3 n = up * Vector3.up;
        float stem = 0.75f * scale;

        MakeCylinder(root, position + n * stem, up,
            new Vector3(0.20f * scale, stem, 0.20f * scale), new Color(0.92f, 0.88f, 0.76f), 8);

        MakeSphere(root, position + n * (stem * 2f + 0.12f * scale), up,
            new Vector3(0.78f * scale, 0.44f * scale, 0.78f * scale),
            Random.value > 0.5f ? theme.CentralColor : new Color(0.86f, 0.72f, 0.45f));
    }

    /// <summary>Карамель: полосатый столбик с загнутым верхом и шариком.</summary>
    private static void CandyCane(Transform root, Vector3 position, Quaternion up, float scale, StoryTheme theme)
    {
        Vector3 n = up * Vector3.up;
        float[] heights = { 0.5f, 0.5f, 0.5f, 0.5f };
        float y = 0f;

        for (int i = 0; i < heights.Length; i++)
        {
            Color stripe = i % 2 == 0 ? Color.white : theme.CentralColor;
            MakeCylinder(root, position + n * (y + heights[i] * 0.5f), up,
                new Vector3(0.17f * scale, heights[i] * 0.5f * scale, 0.17f * scale), stripe, 10);
            y += heights[i] * scale;
        }

        MakeSphere(root, position + n * (y + 0.25f * scale), up,
            new Vector3(0.42f * scale, 0.42f * scale, 0.20f * scale), theme.CentralColor);
    }

    // ---------------------------------------------------------- монеты

    private static int SpawnCoins(Transform root, Vector3 center, float radius)
    {
        HealthManager health = Object.FindFirstObjectByType<HealthManager>();
        float step = health != null ? health.maxHealth / CoinCount : 10f;

        for (int i = 0; i < CoinCount; i++)
        {
            Vector3 dir = Random.onUnitSphere;

            if (Vector3.Angle(dir, Vector3.up) < 18f)
            {
                dir = new Vector3(dir.x, Mathf.Abs(dir.y) + 0.4f, dir.z).normalized;
            }

            Vector3 position = center + dir * (radius + 1.2f);
            Quaternion align = Quaternion.FromToRotation(Vector3.up, dir);

            GameObject go = new GameObject("Coin", typeof(SphereCollider), typeof(StoryCoin));
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.transform.rotation = align * Quaternion.Euler(90f, 0f, 0f);

            SphereCollider trigger = go.GetComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.8f;

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.transform.SetParent(go.transform, false);
            disc.transform.localPosition = Vector3.zero;
            disc.transform.localRotation = Quaternion.identity;
            disc.transform.localScale = new Vector3(1.2f, 0.07f, 1.2f);

            Object.Destroy(disc.GetComponent<Collider>());
            Tint(disc.GetComponent<Renderer>(), new Color(1f, 0.84f, 0.28f));

            go.GetComponent<StoryCoin>().progressAmount = step;
        }

        return CoinCount;
    }

    // ------------------------------------------------------ центральный объект

    private static void BuildCentral(Transform root, Vector3 center, float radius, StoryTheme theme)
    {
        Vector3 basePosition = center + Vector3.up * radius;

        switch (theme.Central)
        {
            case CentralKind.IceSpire:
                BuildSpire(root, basePosition, theme);
                break;

            case CentralKind.GiantMushroom:
                BuildMushroom(root, basePosition, theme);
                break;

            case CentralKind.GingerbreadHouse:
                BuildHouse(root, basePosition, theme);
                break;
        }
    }

    private static void BuildSpire(Transform root, Vector3 basePosition, StoryTheme theme)
    {
        float[] widths = { 4.2f, 3.0f, 2.0f, 1.1f };
        float[] heights = { 3.2f, 2.6f, 2.0f, 2.6f };
        float y = 0f;

        for (int i = 0; i < widths.Length; i++)
        {
            float half = heights[i] * 0.5f;
            MakeCylinder(root, basePosition + Vector3.up * (y + half), Quaternion.Euler(0f, i * 24f, 0f),
                new Vector3(widths[i], half, widths[i]),
                Color.Lerp(theme.CentralColor, Color.white, i * 0.18f), 8);
            y += heights[i];
        }

        MakeSphere(root, basePosition + Vector3.up * (y + 0.6f), Quaternion.identity,
            Vector3.one * 1.3f, Color.white);
    }

    private static void BuildMushroom(Transform root, Vector3 basePosition, StoryTheme theme)
    {
        MakeCylinder(root, basePosition + Vector3.up * 3.5f, Quaternion.identity,
            new Vector3(1.5f, 3.5f, 1.5f), new Color(0.94f, 0.90f, 0.80f), 12);

        MakeSphere(root, basePosition + Vector3.up * 7.6f, Quaternion.identity,
            new Vector3(6.2f, 2.6f, 6.2f), theme.CentralColor);

        for (int i = 0; i < 7; i++)
        {
            float angle = i * (360f / 7f) * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle) * 3.6f, 8.2f, Mathf.Sin(angle) * 3.6f);
            MakeSphere(root, basePosition + offset, Quaternion.identity,
                new Vector3(0.7f, 0.25f, 0.7f), Color.white);
        }
    }

    private static void BuildHouse(Transform root, Vector3 basePosition, StoryTheme theme)
    {
        MakeCube(root, basePosition + Vector3.up * 3f, Quaternion.identity,
            new Vector3(7f, 6f, 7f), new Color(0.90f, 0.72f, 0.50f));

        // Крыша: плоская плита с выступом и труба. Поворот куба дал бы ромб.
        MakeCube(root, basePosition + Vector3.up * 7.4f, Quaternion.identity,
            new Vector3(8f, 2.8f, 8f), theme.CentralColor);

        MakeCube(root, basePosition + Vector3.up * 9.6f, Quaternion.identity,
            new Vector3(1.2f, 2f, 1.2f), new Color(0.58f, 0.34f, 0.24f));

        MakeCube(root, basePosition + Vector3.up * 1.6f + Vector3.forward * 3.55f, Quaternion.identity,
            new Vector3(1.8f, 3.2f, 0.3f), new Color(0.44f, 0.26f, 0.18f));

        MakeCube(root, basePosition + Vector3.up * 4.2f + Vector3.forward * 3.55f, Quaternion.identity,
            new Vector3(1.4f, 1.4f, 0.3f), new Color(1f, 0.93f, 0.72f));
    }

    // ------------------------------------------------------------- примитивы

    private static void MakeCylinder(Transform root, Vector3 position, Quaternion rotation,
        Vector3 scale, Color color, int sides = 12)
    {
        Make(PrimitiveType.Cylinder, root, position, rotation, scale, color, sides);
    }

    private static void MakeSphere(Transform root, Vector3 position, Quaternion rotation,
        Vector3 scale, Color color)
    {
        Make(PrimitiveType.Sphere, root, position, rotation, scale, color, 0);
    }

    private static void MakeCube(Transform root, Vector3 position, Quaternion rotation,
        Vector3 scale, Color color)
    {
        Make(PrimitiveType.Cube, root, position, rotation, scale, color, 0);
    }

    private static void Make(PrimitiveType type, Transform root, Vector3 position,
        Quaternion rotation, Vector3 scale, Color color, int sides)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.transform.SetParent(root, false);
        go.transform.position = position;
        go.transform.rotation = rotation;
        go.transform.localScale = scale;

        Collider collider = go.GetComponent<Collider>();

        if (collider != null)
        {
            Object.Destroy(collider);
        }

        Tint(go.GetComponent<Renderer>(), color);
    }
}
