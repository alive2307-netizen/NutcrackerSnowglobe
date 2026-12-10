using UnityEngine;

/// <summary>
/// Одна сказка: имя, фраза из букв и числа, которые раньше были зашиты в сцене.
/// Уровень — это набор данных, а не копия сцены. Так четыре локации не требуют
/// четырёх SnowballLevel.unity, и правка баланса делается в одном месте.
/// </summary>
public sealed class StoryLevel
{
    public readonly string Name;

    /// Фраза, которую собирает игрок. Длина вместе с пробелами не должна
    /// превышать число слотов PhraseRow в сцене — сейчас их 13.
    public readonly string Phrase;

    public readonly float ChaseSpeed;
    public readonly float OrbitSpeed;
    public readonly float StealAmount;
    public readonly float MaxHealth;
    public readonly float SnowRate;
    public readonly float SnowSpeed;
    public readonly Color LightColor;

    private StoryLevel(string name, string phrase, float chaseSpeed, float orbitSpeed,
        float stealAmount, float maxHealth, float snowRate, float snowSpeed, Color lightColor)
    {
        Name = name;
        Phrase = phrase;
        ChaseSpeed = chaseSpeed;
        OrbitSpeed = orbitSpeed;
        StealAmount = stealAmount;
        MaxHealth = maxHealth;
        SnowRate = snowRate;
        SnowSpeed = snowSpeed;
        LightColor = lightColor;
    }

    public static readonly StoryLevel[] All =
    {
        new StoryLevel("Двор Щелкунчика", "С НОВЫМ ГОДОМ",
            chaseSpeed: 21f, orbitSpeed: 20f, stealAmount: 5f, maxHealth: 100f,
            snowRate: 45f, snowSpeed: 1.1f, lightColor: new Color(1f, 0.97f, 0.92f)),

        new StoryLevel("Ледяное озеро", "СНЕЖНЫЙ ВАЛЬС",
            chaseSpeed: 23f, orbitSpeed: 21f, stealAmount: 6f, maxHealth: 110f,
            snowRate: 70f, snowSpeed: 2.0f, lightColor: new Color(0.82f, 0.90f, 1f)),

        new StoryLevel("Мышиный подвал", "КОРОЛЬ МЫШЕЙ",
            chaseSpeed: 25f, orbitSpeed: 18f, stealAmount: 8f, maxHealth: 120f,
            snowRate: 10f, snowSpeed: 0.5f, lightColor: new Color(0.95f, 0.85f, 0.70f)),

        new StoryLevel("Конфетное королевство", "СЛАДКИЙ СОН",
            chaseSpeed: 22f, orbitSpeed: 24f, stealAmount: 6f, maxHealth: 130f,
            snowRate: 55f, snowSpeed: 1.2f, lightColor: new Color(1f, 0.88f, 0.92f))
    };

    public static int Count => All.Length;

    public static StoryLevel At(int index)
    {
        return All[Mathf.Clamp(index, 0, All.Length - 1)];
    }
}
