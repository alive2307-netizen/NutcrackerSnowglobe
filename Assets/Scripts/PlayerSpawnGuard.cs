using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ставит Щелкунчика на свободное место.
///
/// Мир строится в GameManager.Awake, и предметы сажаются по всему шару без учёта
/// того, где оказался персонаж. Если старт попадал на шип или гриб, физика
/// выталкивала его наружу — отсюда «сдвиг» сразу после появления.
///
/// Предметы не удаляем: ищем ближайшую к экватору точку, вокруг которой в радиусе
/// нескольких метров пусто, и переносим героя туда.
/// </summary>
public static class PlayerSpawnGuard
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        GameObject host = new GameObject("PlayerSpawnGuard");
        Object.DontDestroyOnLoad(host);
        host.AddComponent<PlayerSpawnGuardRunner>();
    }
}

public class PlayerSpawnGuardRunner : MonoBehaviour
{
    private const float Clearance = 5.5f;

    private static PlayerSpawnGuardRunner instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        StartCoroutine(Place());
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(Place());
    }

    /// <summary>
    /// Ждём дольше прочих систем: к этому моменту LevelDecor уже расставил
    /// препятствия, и мы видим их все.
    /// </summary>
    private IEnumerator Place()
    {
        yield return null;
        yield return null;
        yield return new WaitForSecondsRealtime(0.45f);

        Apply();
    }

    private void Apply()
    {
        PlayerMovement player = Object.FindFirstObjectByType<PlayerMovement>();

        if (player == null)
        {
            return;
        }

        GameObject planetObject = GameObject.Find("SnowballPlanet");

        if (planetObject == null)
        {
            planetObject = GameObject.Find("Planet");
        }

        if (planetObject == null)
        {
            return;
        }

        Vector3 center = planetObject.transform.position;
        float current = Vector3.Distance(player.transform.position, center);

        LetterSpawner spawner = Object.FindFirstObjectByType<LetterSpawner>();
        float surface = spawner != null && spawner.planetRadius > 1f
            ? spawner.planetRadius + 1.2f
            : current;

        ObstacleCollision[] obstacles = Object.FindObjectsByType<ObstacleCollision>(
            FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        Vector3 position;
        bool placed = TryFind(center, surface, obstacles, out position);

        if (!placed)
        {
            position = center + new Vector3(0f, 0.16f, 1f).normalized * surface;
        }

        Rigidbody body = player.GetComponent<Rigidbody>();

        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = position;
        }

        player.transform.position = position;

        Vector3 up = (position - center).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(Vector3.forward, up).normalized;

        if (forward.sqrMagnitude < 0.01f)
        {
            forward = Vector3.ProjectOnPlane(Vector3.right, up).normalized;
        }

        player.transform.rotation = Quaternion.LookRotation(forward, up);

        Debug.Log("[Щелкунчик] Старт расчищен, радиус " + Clearance.ToString("0.0")
            + " м, препятствий рядом: " + Nearby(position, obstacles) + " | PlayerSpawnGuard v1");
    }

    /// <summary>
    /// Перебираем кольца высоты от экватора вверх и вниз. Экватор первым:
    /// оттуда лучше видно мир и центральный объект.
    /// </summary>
    private static bool TryFind(Vector3 center, float surface,
        ObstacleCollision[] obstacles, out Vector3 result)
    {
        float[] heights = { 0.16f, 0.34f, -0.06f, 0.48f, 0.62f };

        foreach (float height in heights)
        {
            for (int i = 0; i < 180; i++)
            {
                float angle = i * 2f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(angle), height, Mathf.Cos(angle)).normalized;
                Vector3 candidate = center + dir * surface;

                if (IsFree(candidate, obstacles))
                {
                    result = candidate;
                    return true;
                }
            }
        }

        result = center;
        return false;
    }

    private static bool IsFree(Vector3 position, ObstacleCollision[] obstacles)
    {
        foreach (ObstacleCollision obstacle in obstacles)
        {
            if (obstacle == null || !obstacle.gameObject.activeInHierarchy)
            {
                continue;
            }

            float radius = 1f;
            SphereCollider sphere = obstacle.GetComponent<SphereCollider>();

            if (sphere != null)
            {
                radius = sphere.radius * obstacle.transform.lossyScale.x;
            }

            if (Vector3.Distance(position, obstacle.transform.position) < Clearance + radius)
            {
                return false;
            }
        }

        return true;
    }

    private static int Nearby(Vector3 position, ObstacleCollision[] obstacles)
    {
        int count = 0;

        foreach (ObstacleCollision obstacle in obstacles)
        {
            if (obstacle != null && obstacle.gameObject.activeInHierarchy
                && Vector3.Distance(position, obstacle.transform.position) < Clearance + 4f)
            {
                count++;
            }
        }

        return count;
    }
}
