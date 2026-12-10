using UnityEngine;

/// <summary>
/// Расставляет деревья по шару. Вид зависит от сказки: у льда промёрзшая ель,
/// в подвале раскидистое дерево с ветками, в карамельном царстве закрученное.
///
/// Коллайдеров нет: это украшение. Имена начинаются на «Foliage_», чтобы уборка
/// в LevelDecor не погасила их вместе с ёлками.
/// </summary>
public static class Foliage
{
    private const string ContainerName = "StoryFoliage";

    public static void Apply()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        StoryTheme theme = StoryTheme.At(StoryProgress.Current);

        if (theme.Holiday)
        {
            return;
        }

        GameObject planet = GameObject.Find("SnowballPlanet");

        if (planet == null)
        {
            return;
        }

        GameObject existing = GameObject.Find(ContainerName);

        if (existing != null)
        {
            Object.Destroy(existing);
        }

        Transform root = new GameObject(ContainerName).transform;
        float radius = 30f;

        LetterSpawner spawner = Object.FindFirstObjectByType<LetterSpawner>();

        if (spawner != null)
        {
            radius = spawner.planetRadius;
        }

        Vector3 center = planet.transform.position;
        TreeStyle style = Style(theme.Props);
        Color trunk = TrunkColor(theme);
        Color leaf = LeafColor(theme);
        Color snow = Color.Lerp(Color.white, leaf, 0.22f);

        int count = 14;
        float yMax = Mathf.Cos(16f * Mathf.Deg2Rad);
        float yMin = 0.24f;

        for (int i = 0; i < count; i++)
        {
            float y = Mathf.Lerp(yMax, yMin, (i + 0.5f) / count);
            float ring = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float theta = i * 2.399963f;

            Vector3 dir = new Vector3(Mathf.Cos(theta) * ring, y, Mathf.Sin(theta) * ring).normalized;
            Vector3 position = center + dir * (radius + 0.02f);
            Quaternion up = Quaternion.FromToRotation(Vector3.up, dir);

            float scale = 0.8f + (i % 4) * 0.13f;

            TreeBuilder.Build(root, position, up, scale, style, trunk, leaf, snow, i * 7 + 3);
        }

        Debug.Log("[Щелкунчик] Деревьев посажено: " + count + " | Foliage v2");
    }

    private static TreeStyle Style(PropKind props)
    {
        switch (props)
        {
            case PropKind.Ice:
                return TreeStyle.Spruce;

            case PropKind.Candy:
                return TreeStyle.Candy;

            default:
                return TreeStyle.Broadleaf;
        }
    }

    private static Color TrunkColor(StoryTheme theme)
    {
        switch (theme.Props)
        {
            case PropKind.Ice:
                return new Color(0.30f, 0.32f, 0.38f);

            case PropKind.Candy:
                return new Color(0.62f, 0.42f, 0.30f);

            default:
                return new Color(0.28f, 0.20f, 0.13f);
        }
    }

    private static Color LeafColor(StoryTheme theme)
    {
        switch (theme.Props)
        {
            case PropKind.Ice:
                return new Color(0.60f, 0.84f, 0.96f);

            case PropKind.Mushroom:
                return new Color(0.20f, 0.36f, 0.20f);

            case PropKind.Candy:
                return new Color(0.78f, 0.26f, 0.44f);

            default:
                return new Color(0.16f, 0.46f, 0.24f);
        }
    }
}
