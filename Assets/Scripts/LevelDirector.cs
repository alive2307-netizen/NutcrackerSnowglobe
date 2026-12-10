using UnityEngine;

/// <summary>
/// Применяет параметры сказки к объектам сцены. Вызывается из GameManager.Awake,
/// до того как мыши и снег начнут работать, поэтому значения успевают подхватиться.
/// Сцена при этом не меняется: правится только то, что уже стоит на ней.
/// </summary>
public static class LevelDirector
{
    public static void Apply(int index)
    {
        StoryLevel level = StoryLevel.At(index);

        HealthManager health = UnityEngine.Object.FindFirstObjectByType<HealthManager>();

        if (health != null)
        {
            health.maxHealth = level.MaxHealth;
        }

        foreach (MouseEnemy mouse in UnityEngine.Object.FindObjectsByType<MouseEnemy>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            mouse.chaseSpeed = level.ChaseSpeed;
            mouse.orbitSpeed = level.OrbitSpeed;
            mouse.stealAmount = level.StealAmount;
        }

        SnowFall snow = UnityEngine.Object.FindFirstObjectByType<SnowFall>();

        if (snow != null)
        {
            snow.rate = level.SnowRate;
            snow.fallSpeed = level.SnowSpeed;
            snow.Configure();
        }

        Light sun = FindSun();

        if (sun != null)
        {
            sun.color = level.LightColor;
        }

        Debug.Log("[Щелкунчик] Сказка " + (index + 1) + " из " + StoryLevel.Count
            + ": " + level.Name + ", фраза «" + level.Phrase + "»");
    }

    private static Light FindSun()
    {
        foreach (Light light in UnityEngine.Object.FindObjectsByType<Light>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional)
            {
                return light;
            }
        }

        return null;
    }
}
