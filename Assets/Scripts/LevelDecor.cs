using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Перестраивает мир под сказку. Праздничный двор не трогается вообще — там
/// остаются ёлка, игрушки и снег. В остальных сказках зимний реквизит убирается
/// целиком, вместо него строятся свои предметы, свой центральный объект и монеты.
///
/// Всё из примитивов, сцена остаётся одна, правки в редакторе не нужны.
/// </summary>
public static class LevelDecor
{
    private const string ContainerName = "StoryDecor";
    private const int CoinCount = 22;

    /// <summary>
    /// Один материал на цвет, а не на объект. Иначе сотня примитивов создаёт сотню
    /// материалов, каждый со своей видеопамятью, и кадр начинает дёргаться.
    /// </summary>
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

    /// <summary>Только игрушки, гирлянды и мишура. Сугробы и льдины не входят:
    /// на них висят SpeedBoost и SlowZone, гасить их значит убрать катание.</summary>
    private static readonly string[] OldDecorPrefixes =
    {
        "Toy",
        "Garland",
        "Tinsel"
    };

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

        // Сначала уборка: она не зависит от того, нашлась ли планета.
        int trees = HideTrees();
        int decor = HideGroup("PlanetDecor");
        int props = HideByPrefixes();
        int toys = HideOldToys();
        int indicator = HideGroup("TreeIndicator");

        StyleEnemies(theme);
        StyleSurfaces(theme);

        // Боеприпас: в праздничном дворе снежки, в сказках орешки.
        AmmoSkin.PaintPickups();
        AmmoSkin.RenameButtons();

        float radius;
        Transform planet = FindPlanet(out radius);

        Debug.Log("[Щелкунчик] Мир сказки " + (index + 1) + " «" + theme.CentralName + "»: "
            + (planet != null ? "планета " + planet.name + " r=" + radius.ToString("0") : "планета НЕ найдена")
            + ", деревьев " + trees + ", декор " + decor + ", сцены " + props
            + ", игрушек " + toys + ", индикатор " + indicator);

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

        int flora;
        int coins;

        try
        {
            flora = BuildFlora(root, center, radius, theme);
            BuildCentral(root, center, radius, theme);
            BuildZones(root, center, radius, theme);
            coins = SpawnCoins(root, center, radius);
        }
        finally
        {
            Random.state = saved;
        }

        Debug.Log("[Щелкунчик] Построено: предметов " + flora + ", монет " + coins + " | LevelDecor v13");
    }

    // ------------------------------------------------------------------- небо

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

        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = theme.Sky;

        RenderSettings.ambientLight = theme.Fog;
    }

    // ---------------------------------------------------------------- уборка

    /// <summary>Прячет все деревья. TreeIndicator не трогаем: это цель, а не дерево.</summary>
    private static int HideTrees()
    {
        int hidden = 0;

        foreach (Transform item in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (item == null || !item.gameObject.activeSelf)
            {
                continue;
            }

            string name = item.name;

            if (name.StartsWith("TreeIndicator", System.StringComparison.Ordinal))
            {
                continue;
            }

            if (!name.StartsWith("Tree", System.StringComparison.Ordinal))
            {
                continue;
            }

            item.gameObject.SetActive(false);
            hidden++;
        }

        return hidden;
    }

    /// <summary>Гасит целую группу по имени: часть декора лежит внутри PlanetDecor.</summary>
    private static int HideGroup(string groupName)
    {
        GameObject group = GameObject.Find(groupName);

        if (group == null || !group.activeSelf)
        {
            return 0;
        }

        int count = group.transform.childCount + 1;
        group.SetActive(false);
        return count;
    }

    /// <summary>Игрушки, гирлянды, мишура, сугробы и льдины: всё это зимний реквизит.</summary>
    private static int HideByPrefixes()
    {
        int hidden = 0;

        foreach (Transform item in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (item == null || !item.gameObject.activeSelf)
            {
                continue;
            }

            string name = item.name;

            foreach (string prefix in OldDecorPrefixes)
            {
                if (!name.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    continue;
                }

                item.gameObject.SetActive(false);
                hidden++;
                break;
            }
        }

        return hidden;
    }

    /// <summary>
    /// Гасит старые собираемые предметы: игрушки, гирлянды, мишуру. Монеты и буквы
    /// не трогаем — они появляются позже и принадлежат новой сказке.
    /// </summary>
    /// <summary>
    /// Гасит только игрушки, гирлянды и мишуру по конкретному типу. Раньше здесь
    /// гасились все Collectible подряд — вместе с ними пропадали снежки, то есть
    /// боеприпасы, и играть становилось нечем.
    /// </summary>
    private static int HideOldToys()
    {
        int hidden = 0;

        foreach (ToyPickup toy in Object.FindObjectsByType<ToyPickup>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (toy != null && toy.gameObject.activeSelf)
            {
                toy.gameObject.SetActive(false);
                hidden++;
            }
        }

        foreach (GarlandPickup garland in Object.FindObjectsByType<GarlandPickup>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (garland != null && garland.gameObject.activeSelf)
            {
                garland.gameObject.SetActive(false);
                hidden++;
            }
        }

        foreach (TinselPickup tinsel in Object.FindObjectsByType<TinselPickup>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tinsel != null && tinsel.gameObject.activeSelf)
            {
                tinsel.gameObject.SetActive(false);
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

    // -------------------------------------------------------------- окраска

    private static Transform FindPlanet(out float radius)
    {
        radius = 30f;

        LetterSpawner spawner = Object.FindFirstObjectByType<LetterSpawner>();

        if (spawner != null && spawner.planet != null)
        {
            radius = spawner.planetRadius;
            return spawner.planet;
        }

        GameObject found = GameObject.Find("SnowballPlanet");

        if (found == null)
        {
            found = GameObject.Find("Planet");
        }

        return found != null ? found.transform : null;
    }

    private static void TintPlanet(Transform planet, Color color)
    {
        Renderer renderer = planet.GetComponent<Renderer>() ?? planet.GetComponentInChildren<Renderer>();
        Tint(renderer, color);
    }

    /// <summary>
    /// Враги отличаются цветом и размером. Высоту над поверхностью не трогаем:
    /// раньше я её поднимал, и мыши начинали летать над головой вместо укуса.
    /// </summary>
    private static void StyleEnemies(StoryTheme theme)
    {
        foreach (MouseEnemy mouse in Object.FindObjectsByType<MouseEnemy>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            Transform visual = mouse.transform.Find("Visual");

            if (visual != null)
            {
                visual.localScale = Vector3.one * theme.EnemyScale;
            }

            foreach (Renderer renderer in mouse.GetComponentsInChildren<Renderer>(true))
            {
                Tint(renderer, theme.EnemyColor);
            }
        }
    }

    /// <summary>Льдины и сугробы остаются ради катания, но перекрашиваются под
    /// сказку, чтобы не выбиваться из мира.</summary>
    private static void StyleSurfaces(StoryTheme theme)
    {
        Color ice = Color.Lerp(theme.Ground, Color.white, 0.55f);
        Color snow = Color.Lerp(theme.Ground, Color.white, 0.30f);

        foreach (Transform item in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (item == null || !item.gameObject.activeSelf)
            {
                continue;
            }

            Color color;

            if (item.name.StartsWith("IcePatch", System.StringComparison.Ordinal))
            {
                color = ice;
            }
            else if (item.name.StartsWith("Snowdrift", System.StringComparison.Ordinal))
            {
                color = snow;
            }
            else
            {
                continue;
            }

            foreach (Renderer renderer in item.GetComponentsInChildren<Renderer>(true))
            {
                Tint(renderer, color);
            }
        }
    }

    /// <summary>
    /// Невидимый коллайдер-препятствие. Живёт отдельным объектом, чтобы радиус
    /// не зависел от формы шипа или гриба.
    /// </summary>
    private static void AddObstacle(Transform root, Vector3 position, float radius)
    {
        GameObject obstacle = new GameObject("Obstacle",
            typeof(SphereCollider), typeof(ObstacleCollision));

        obstacle.transform.SetParent(root, false);
        obstacle.transform.position = position;

        obstacle.GetComponent<SphereCollider>().radius = Mathf.Max(0.35f, radius);
    }

    /// <summary>Деталь без коллайдера: только внешний вид.</summary>
    private static void MakePart(Transform parent, string name, Vector3 localPosition,
        Vector3 localScale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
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

        Tint(part.GetComponent<Renderer>(), color);
    }

    private static void Tint(Renderer renderer, Color color)
    {
        if (renderer == null)
        {
            return;
        }

        string key = color.ToString("F3");
        Material material;

        if (!Materials.TryGetValue(key, out material))
        {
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
        }

        renderer.sharedMaterial = material;
    }

    // ------------------------------------------------------- растительность

    /// <summary>Сколько предметов сажать в этой сказке.</summary>
    private static int WantedCount(StoryTheme theme)
    {
        switch (theme.Props)
        {
            case PropKind.Ice:
                return 84;

            case PropKind.Mushroom:
                return 78;

            case PropKind.Candy:
                return 72;

            default:
                return theme.PropCount;
        }
    }

    /// <summary>
    /// Растительность ровным поясом по шару.
    ///
    /// Высота считается сразу внутри нужной полосы: равные шаги по y дают равные
    /// площади на сфере, поэтому плотность одинаковая везде. Раньше точки
    /// перебирались сверху вниз и брались первые прошедшие фильтр — из-за этого
    /// все предметы сбивались в верхний пояс, а низ шара пустовал.
    /// </summary>
    private static int BuildFlora(Transform root, Vector3 center, float radius, StoryTheme theme)
    {
        const float GoldenAngle = 2.399963f;

        int wanted = WantedCount(theme);

        // Верх полосы не доходит до полюса: там стоит центральный объект.
        // Весь шар, кроме шапки под центральным объектом и узкой полосы
        // у нижнего полюса: раньше предметы стояли только в верхней половине,
        // и низ планеты пустовал.
        float yMax = Mathf.Cos(18f * Mathf.Deg2Rad);
        float yMin = -0.92f;

        for (int i = 0; i < wanted; i++)
        {
            float t = (i + 0.5f) / wanted;
            float y = Mathf.Lerp(yMax, yMin, t);
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float theta = i * GoldenAngle;

            Vector3 dir = new Vector3(Mathf.Cos(theta) * ring, y, Mathf.Sin(theta) * ring).normalized;

            Vector3 tangent = Vector3.Cross(dir, Vector3.up);

            if (tangent.sqrMagnitude < 0.001f)
            {
                tangent = Vector3.right;
            }

            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(dir, tangent).normalized;

            dir += tangent * Random.Range(-0.02f, 0.02f) + bitangent * Random.Range(-0.02f, 0.02f);
            dir.Normalize();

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

            // Коллайдер на каждый предмет: без него игрок проходит сквозь шип.
            // Радиус чуть меньше самого предмета, чтобы касание было честным.
            Vector3 up3 = up * Vector3.up;
            AddObstacle(root, position + up3 * (1.1f * scale), 0.75f * scale);
        }

        return wanted;
    }

    /// <summary>
    /// Лёд: гранёная игла, три малые иглы у основания и снежная шапка на острие.
    /// Геометрия — тело вращения с шестью гранями, поэтому шип читается как
    /// выточенный кристалл, а не как цилиндр.
    /// </summary>
    private static void IceCrystal(Transform root, Vector3 position, Quaternion up, float scale, StoryTheme theme)
    {
        Vector3 n = up * Vector3.up;

        Color ice = Color.Lerp(theme.CentralColor, Color.white, 0.10f);
        Color deep = Color.Lerp(theme.CentralColor, new Color(0.20f, 0.50f, 0.85f), 0.55f);

        MeshKit.Build("Shard", root, position, up, Vector3.one * scale,
            PropShapes.IceShard, MeshKit.Mat(ice, 0.35f, 0.85f));

        for (int i = 0; i < 3; i++)
        {
            Quaternion tilt = up * Quaternion.Euler(0f, i * 120f + 30f, 28f + i * 7f);

            MeshKit.Build("ShardSmall" + i, root, position + n * (0.04f * scale), tilt,
                Vector3.one * (scale * 0.72f), PropShapes.IceShardSmall,
                MeshKit.Mat(deep, 0.25f, 0.80f));
        }

        MeshKit.Build("SnowCap", root, position + n * (3.02f * scale), up,
            Vector3.one * (0.58f * scale), PropShapes.SnowBlob,
            MeshKit.Mat(Color.white, 0f, 0.25f));
    }

    /// <summary>
    /// Гриб: ножка с утолщением внизу, тёмные пластинки под шляпкой, выпуклая
    /// шляпка и пятна на ней. Пятна неровные, поэтому шляпка не выглядит шаром.
    /// </summary>
    private static void MushroomCluster(Transform root, Vector3 position, Quaternion up, float scale, StoryTheme theme)
    {
        Vector3 n = up * Vector3.up;

        Color capColor = theme.CentralColor;
        Color stemColor = new Color(0.95f, 0.91f, 0.82f);
        Color gillColor = new Color(0.70f, 0.60f, 0.48f);

        MeshKit.Build("Stem", root, position, up, Vector3.one * scale,
            PropShapes.MushroomStem, MeshKit.Mat(stemColor, 0f, 0.15f));

        MeshKit.Build("Gills", root, position, up, Vector3.one * scale,
            PropShapes.MushroomUnderside, MeshKit.Mat(gillColor, 0f, 0.10f));

        MeshKit.Build("Cap", root, position, up, Vector3.one * scale,
            PropShapes.MushroomCap, MeshKit.Mat(capColor, 0.18f, 0.35f));

        for (int i = 0; i < 5; i++)
        {
            float angle = i * 2.399963f;
            float radius = (0.52f + (i % 2) * 0.16f) * scale;

            Vector3 offset = up * new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            Vector3 spot = position + n * ((2.06f + (i % 3) * 0.08f) * scale) + offset;

            MeshKit.Build("Spot", root, spot, up,
                Vector3.one * (0.24f * scale), PropShapes.SnowBlob,
                MeshKit.Mat(Color.white, 0.10f, 0.20f));
        }
    }

    /// <summary>
    /// Карамель: спиральная трость из двух цветов, набранная капсулами, и шарик
    /// на конце. Полосы идут по витку, поэтому издалека читается как леденец.
    /// </summary>
    private static void CandyCane(Transform root, Vector3 position, Quaternion up, float scale, StoryTheme theme)
    {
        Vector3 n = up * Vector3.up;

        Color light = new Color(1f, 0.97f, 0.93f);
        Color dark = theme.CentralColor;

        MeshKit.Build("CaneDark", root, position, up, Vector3.one * scale,
            PropShapes.CaneDark, MeshKit.Mat(dark, 0.22f, 0.55f));

        MeshKit.Build("CaneLight", root, position, up, Vector3.one * scale,
            PropShapes.CaneLight, MeshKit.Mat(light, 0.15f, 0.55f));

        MeshKit.Build("Gem", root, position + n * (3.55f * scale), up,
            Vector3.one * (0.50f * scale), PropShapes.SnowBlob,
            MeshKit.Mat(dark, 0.30f, 0.60f));
    }

    // -------------------------------------------- катание: разгон и торможение

    /// <summary>
    /// Свои зоны под каждую сказку. В исходной сцене катание давали снег и лёд;
    /// здесь то же самое своими словами: гладкая плита разгоняет, вязкое пятно
    /// тормозит. У льда разгоняющих больше, у подвала — тормозящих.
    /// </summary>
    private static void BuildZones(Transform root, Vector3 center, float radius, StoryTheme theme)
    {
        switch (theme.Props)
        {
            case PropKind.Ice:
                PlaceZones(root, center, radius, 6, new Color(0.78f, 0.94f, 1f), 1.6f, true, 1.1f);
                PlaceZones(root, center, radius, 2, new Color(0.92f, 0.96f, 1f), 0.55f, false, 3.4f);
                break;

            case PropKind.Mushroom:
                PlaceZones(root, center, radius, 3, new Color(0.55f, 0.95f, 0.65f), 1.45f, true, 1.1f);
                PlaceZones(root, center, radius, 6, new Color(0.30f, 0.23f, 0.16f), 0.6f, false, 3.4f);
                break;

            case PropKind.Candy:
                PlaceZones(root, center, radius, 4, new Color(1f, 0.72f, 0.85f), 1.5f, true, 1.1f);
                PlaceZones(root, center, radius, 4, new Color(0.52f, 0.22f, 0.38f), 0.6f, false, 3.4f);
                break;
        }
    }

    private static void PlaceZones(Transform root, Vector3 center, float radius, int count,
        Color color, float multiplier, bool boost, float phase)
    {
        const float GoldenAngle = 2.399963f;
        float yMax = Mathf.Cos(28f * Mathf.Deg2Rad);
        float yMin = -0.10f;

        for (int i = 0; i < count; i++)
        {
            float y = Mathf.Lerp(yMax, yMin, (i + 0.5f) / count);
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float theta = phase + i * GoldenAngle;

            Vector3 dir = new Vector3(Mathf.Cos(theta) * ring, y, Mathf.Sin(theta) * ring).normalized;
            Vector3 position = center + dir * (radius + 0.18f);
            Quaternion up = Quaternion.FromToRotation(Vector3.up, dir);

            GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pad.name = boost ? "BoostPad" : "SlowPatch";
            pad.transform.SetParent(root, false);
            pad.transform.position = position;
            pad.transform.rotation = up;
            pad.transform.localScale = new Vector3(3.4f, 0.10f, 3.4f);

            Tint(pad.GetComponent<Renderer>(), color);

            Collider collider = pad.GetComponent<Collider>();

            if (collider != null)
            {
                collider.isTrigger = true;
            }

            if (boost)
            {
                SpeedBoost component = pad.AddComponent<SpeedBoost>();
                component.boostMultiplier = multiplier;
                component.duration = 8f;
            }
            else
            {
                SlowZone component = pad.AddComponent<SlowZone>();
                component.slowMultiplier = multiplier;
                component.duration = 4f;
            }
        }
    }

    // -------------------------------------------------------------- монеты

    private static int SpawnCoins(Transform root, Vector3 center, float radius)
    {
        HealthManager health = Object.FindFirstObjectByType<HealthManager>();
        float step = health != null ? health.maxHealth / CoinCount : 10f;

        for (int i = 0; i < CoinCount; i++)
        {
            float t = (i + 0.5f) / CoinCount;
            float y = Mathf.Lerp(0.90f, -0.90f, t);
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float theta = i * 2.399963f;

            Vector3 dir = new Vector3(Mathf.Cos(theta) * ring, y, Mathf.Sin(theta) * ring).normalized;
            Vector3 position = center + dir * (radius + 1.2f);
            Quaternion align = Quaternion.FromToRotation(Vector3.up, dir);

            GameObject go = new GameObject("Coin", typeof(SphereCollider), typeof(StoryCoin));
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.transform.rotation = align;
            go.transform.localScale = Vector3.one * 0.8f;

            SphereCollider trigger = go.GetComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.8f;

            // Монета: плоский диск с ободком и рельефом. Spin повёрнут на 90 градусов,
            // поэтому диск встаёт вертикально, и StoryCoin крутит его как колесо.
            GameObject spin = new GameObject("Spin");
            spin.transform.SetParent(go.transform, false);
            spin.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Color rimColor = new Color(0.78f, 0.55f, 0.14f);
            Color faceColor = new Color(1f, 0.83f, 0.30f);
            Color reliefColor = new Color(1f, 0.94f, 0.66f);

            MakePart(spin.transform, "Rim", Vector3.zero,
                new Vector3(1.16f, 0.05f, 1.16f), rimColor);

            MakePart(spin.transform, "Face", Vector3.zero,
                new Vector3(1.02f, 0.075f, 1.02f), faceColor);

            MakePart(spin.transform, "Relief", Vector3.zero,
                new Vector3(0.34f, 0.10f, 0.34f), reliefColor);

            MakePart(spin.transform, "Notch", new Vector3(0f, 0.045f, 0.30f),
                new Vector3(0.14f, 0.055f, 0.42f), rimColor);

            go.GetComponent<StoryCoin>().progressAmount = step;
        }

        return CoinCount;
    }

    // ------------------------------------------------- центральный объект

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

        // Центральный объект тоже смертелен: это главная преграда мира.
        AddObstacle(root, basePosition + Vector3.up * 4f, 4.2f);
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
                Color.Lerp(theme.CentralColor, Color.white, i * 0.18f));

            y += heights[i];
        }

        MakeSphere(root, basePosition + Vector3.up * (y + 0.6f), Quaternion.identity,
            Vector3.one * 1.3f, Color.white);
    }

    private static void BuildMushroom(Transform root, Vector3 basePosition, StoryTheme theme)
    {
        MakeCylinder(root, basePosition + Vector3.up * 3.5f, Quaternion.identity,
            new Vector3(1.5f, 3.5f, 1.5f), new Color(0.94f, 0.90f, 0.80f));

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

        // Крыша — плоская плита с выступом; поворот куба дал бы ромб.
        MakeCube(root, basePosition + Vector3.up * 7.4f, Quaternion.identity,
            new Vector3(8f, 2.8f, 8f), theme.CentralColor);

        MakeCube(root, basePosition + Vector3.up * 9.6f, Quaternion.identity,
            new Vector3(1.2f, 2f, 1.2f), new Color(0.58f, 0.34f, 0.24f));

        MakeCube(root, basePosition + Vector3.up * 1.6f + Vector3.forward * 3.55f, Quaternion.identity,
            new Vector3(1.8f, 3.2f, 0.3f), new Color(0.44f, 0.26f, 0.18f));

        MakeCube(root, basePosition + Vector3.up * 4.2f + Vector3.forward * 3.55f, Quaternion.identity,
            new Vector3(1.4f, 1.4f, 0.3f), new Color(1f, 0.93f, 0.72f));
    }

    // ------------------------------------------------------------ примитивы

    private static void MakeCylinder(Transform root, Vector3 position, Quaternion rotation,
        Vector3 scale, Color color)
    {
        Make(PrimitiveType.Cylinder, root, position, rotation, scale, color);
    }

    private static void MakeSphere(Transform root, Vector3 position, Quaternion rotation,
        Vector3 scale, Color color)
    {
        Make(PrimitiveType.Sphere, root, position, rotation, scale, color);
    }

    private static void MakeCube(Transform root, Vector3 position, Quaternion rotation,
        Vector3 scale, Color color)
    {
        Make(PrimitiveType.Cube, root, position, rotation, scale, color);
    }

    private static void Make(PrimitiveType type, Transform root, Vector3 position,
        Quaternion rotation, Vector3 scale, Color color)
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
