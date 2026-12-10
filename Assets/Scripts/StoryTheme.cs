using UnityEngine;

public enum PropKind
{
    None,
    Ice,
    Mushroom,
    Candy
}

public enum CentralKind
{
    Tree,
    IceSpire,
    GiantMushroom,
    GingerbreadHouse
}

/// <summary>
/// Из чего сложен мир сказки: цвета, растительность, враги, центральный объект.
/// Праздничный режим — первая сказка, там остаётся исходный зимний двор.
/// </summary>
public sealed class StoryTheme
{
    public readonly bool Holiday;

    public readonly Color Sky;
    public readonly Color Ground;
    public readonly Color Fog;

    public readonly PropKind Props;
    public readonly int PropCount;

    public readonly CentralKind Central;
    public readonly string CentralName;
    public readonly Color CentralColor;

    public readonly string EnemyName;
    public readonly Color EnemyColor;
    public readonly float EnemyScale;
    public readonly float EnemyLift;

    public readonly string ProgressName;
    public readonly string WinReason;
    public readonly string StealReason;

    private StoryTheme(bool holiday, Color sky, Color ground, Color fog,
        PropKind props, int propCount, CentralKind central, string centralName, Color centralColor,
        string enemyName, Color enemyColor, float enemyScale, float enemyLift,
        string progressName, string winReason, string stealReason)
    {
        Holiday = holiday;
        Sky = sky;
        Ground = ground;
        Fog = fog;
        Props = props;
        PropCount = propCount;
        Central = central;
        CentralName = centralName;
        CentralColor = centralColor;
        EnemyName = enemyName;
        EnemyColor = enemyColor;
        EnemyScale = enemyScale;
        EnemyLift = enemyLift;
        ProgressName = progressName;
        WinReason = winReason;
        StealReason = stealReason;
    }

    public static readonly StoryTheme[] All =
    {
        // Праздничный двор: ничего не трогаем, остаётся ёлка и игрушки.
        new StoryTheme(true, new Color(0.05f, 0.07f, 0.15f), new Color(0.95f, 0.97f, 1f), new Color(0.75f, 0.84f, 0.95f),
            PropKind.None, 0, CentralKind.Tree, "Ёлка", new Color(0.10f, 0.45f, 0.20f),
            "Мыши", new Color(0.62f, 0.62f, 0.66f), 1f, 0.5f,
            "Ёлка", "Фраза собрана и ёлка украшена", "Мыши украли больше игрушек, чем вы собрали"),

        // Ледяное озеро: снега нет, лёд, ледяные иглы, осы парят выше поверхности.
        new StoryTheme(false, new Color(0.62f, 0.83f, 1f), new Color(0.80f, 0.92f, 1f), new Color(0.68f, 0.85f, 1f),
            PropKind.Ice, 34, CentralKind.IceSpire, "Ледяная горка", new Color(0.72f, 0.94f, 1f),
            "Снежные осы", new Color(0.88f, 0.95f, 1f), 0.55f, 2.2f,
            "Копилка", "Фраза собрана и горка сияет", "Снежные осы растащили монеты"),

        // Мышиный подвал: темно, земля, грибы, кроты крупные и низкие.
        new StoryTheme(false, new Color(0.13f, 0.10f, 0.07f), new Color(0.42f, 0.34f, 0.24f), new Color(0.18f, 0.13f, 0.09f),
            PropKind.Mushroom, 30, CentralKind.GiantMushroom, "Гриб-великан", new Color(0.82f, 0.24f, 0.18f),
            "Кроты", new Color(0.30f, 0.24f, 0.20f), 1.45f, 0.1f,
            "Копилка", "Фраза собрана и гриб вырос", "Кроты утащили монеты в норы"),

        // Конфетное королевство: розовое, карамель, гномы мелкие.
        new StoryTheme(false, new Color(1f, 0.72f, 0.82f), new Color(0.98f, 0.86f, 0.90f), new Color(1f, 0.80f, 0.88f),
            PropKind.Candy, 28, CentralKind.GingerbreadHouse, "Пряничный домик", new Color(0.90f, 0.38f, 0.50f),
            "Конфетные гномы", new Color(0.98f, 0.60f, 0.74f), 0.80f, 0.3f,
            "Копилка", "Фраза собрана и домик украшен", "Конфетные гномы съели монеты")
    };

    public static StoryTheme At(int index)
    {
        return All[Mathf.Clamp(index, 0, All.Length - 1)];
    }
}
