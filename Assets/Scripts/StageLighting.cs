using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Свет и атмосфера под сказку: направленный свет с мягкими тенями, вторая
/// заполняющая лампа, градиентный ambient и туман в цвет неба. Без теней
/// объёмная геометрия выглядит плоско — именно они дают глубину.
/// </summary>
public static class StageLighting
{
    private const string FillName = "StageFill";

    public static void Apply()
    {
        StoryTheme theme = StoryTheme.At(StoryProgress.Current);

        ConfigureSun(theme);
        ConfigureFill(theme);
        ConfigureAmbient(theme);
        ConfigureFog(theme);

        QualitySettings.shadowDistance = 120f;
        QualitySettings.shadowCascades = 4;
    }

    private static void ConfigureSun(StoryTheme theme)
    {
        Light sun = null;

        foreach (Light light in Object.FindObjectsByType<Light>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional)
            {
                sun = light;
                break;
            }
        }

        if (sun == null)
        {
            GameObject go = new GameObject("StageSun");
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
        }

        sun.transform.rotation = Quaternion.Euler(48f, 34f, 0f);

        if (theme.Holiday)
        {
            sun.color = new Color(1f, 0.96f, 0.90f);
            sun.intensity = 1.15f;
            sun.shadowStrength = 0.62f;
        }
        else
        {
            sun.color = Color.Lerp(theme.Sky, Color.white, 0.55f);
            sun.intensity = theme.Props == PropKind.Mushroom ? 0.85f : 1.25f;
            sun.shadowStrength = theme.Props == PropKind.Mushroom ? 0.85f : 0.55f;
        }

        sun.shadows = LightShadows.Soft;
    }

    private static void ConfigureFill(StoryTheme theme)
    {
        GameObject existing = GameObject.Find(FillName);
        Light fill;

        if (existing == null)
        {
            existing = new GameObject(FillName);
            fill = existing.AddComponent<Light>();
            fill.type = LightType.Directional;
        }
        else
        {
            fill = existing.GetComponent<Light>();
        }

        if (fill == null)
        {
            return;
        }

        existing.transform.rotation = Quaternion.Euler(18f, -150f, 0f);
        fill.color = Color.Lerp(theme.Fog, Color.white, 0.30f);
        fill.intensity = theme.Holiday ? 0.35f : 0.45f;
        fill.shadows = LightShadows.None;
    }

    private static void ConfigureAmbient(StoryTheme theme)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;

        if (theme.Holiday)
        {
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.46f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.22f, 0.28f);
            return;
        }

        RenderSettings.ambientSkyColor = Color.Lerp(theme.Sky, Color.white, 0.25f);
        RenderSettings.ambientEquatorColor = theme.Fog;
        RenderSettings.ambientGroundColor = Color.Lerp(theme.Ground, Color.black, 0.45f);
    }

    private static void ConfigureFog(StoryTheme theme)
    {
        if (theme.Holiday)
        {
            RenderSettings.fog = false;
            return;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = theme.Fog;
        RenderSettings.fogDensity = theme.Props == PropKind.Mushroom ? 0.020f : 0.011f;
    }
}
