using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ставит Щелкунчика на свободное место ещё до первого нарисованного кадра.
///
/// Раньше поиск шёл через 0.45 секунды после старта, и игрок успевал увидеть,
/// как персонаж возникает в одном месте и прыгает в другое. Теперь модель
/// скрыта и управление выключено с момента загрузки, точка ищется сразу,
/// а показывается герой только на своём месте.
///
/// Точка выбирается так, чтобы вокруг неё было пусто: старт не должен совпадать
/// ни с шипом, ни с грибом.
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
    [Tooltip("Радиус свободного места вокруг точки старта, м.")]
    public float clearance = 5.5f;

    private static PlayerSpawnGuardRunner instance;

    private Transform model;
    private PlayerMovement player;
    private bool hidden;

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
        Begin();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Begin();
    }

    /// <summary>Скрывает героя и сразу освобождает место: показать прыжок не успеем.</summary>
    private void Begin()
    {
        player = Object.FindFirstObjectByType<PlayerMovement>();

        if (player == null)
        {
            StartCoroutine(Retry(0f));
            return;
        }

        model = player.transform.Find("NutcrackerVisual");

        if (model == null)
        {
            model = player.transform;
        }

        Hide(true);

        if (Place())
        {
            Hide(false);
            return;
        }

        // Мир ещё не построен: ждём его с закрытой моделью.
        StartCoroutine(Retry(0.15f));
    }

    private IEnumerator Retry(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);

        if (player == null)
        {
            player = Object.FindFirstObjectByType<PlayerMovement>();
        }

        if (player != null && model == null)
        {
            model = player.transform.Find("NutcrackerVisual");

            if (model == null)
            {
                model = player.transform;
            }

            Hide(true);
        }

        for (int attempt = 0; attempt < 4; attempt++)
        {
            if (Place())
            {
                Hide(false);
                yield break;
            }

            yield return null;
        }

        Hide(false);
    }

    private void Hide(bool value)
    {
        hidden = value;

        if (model != null)
        {
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer != null)
                {
                    renderer.enabled = !value;
                }
            }
        }

        if (player != null)
        {
            player.canMove = !value;
        }
    }

    /// <summary>Ищет свободную точку и переносит туда персонажа. true — получилось.</summary>
    private bool Place()
    {
        if (player == null)
        {
            return false;
        }

        GameObject planetObject = GameObject.Find("SnowballPlanet");

        if (planetObject == null)
        {
            planetObject = GameObject.Find("Planet");
        }

        if (planetObject == null)
        {
            return false;
        }

        Vector3 center = planetObject.transform.position;

        LetterSpawner spawner = Object.FindFirstObjectByType<LetterSpawner>();
        float surface = spawner != null && spawner.planetRadius > 1f
            ? spawner.planetRadius + 1.2f
            : Vector3.Distance(player.transform.position, center);

        ObstacleCollision[] obstacles = Object.FindObjectsByType<ObstacleCollision>(
            FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        // Пока мир не построен, переносить бессмысленно.
        if (obstacles.Length == 0 && spawner == null)
        {
            return false;
        }

        Vector3 position = FindFree(center, surface, obstacles);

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

        Debug.Log("[Щелкунчик] Старт: свободно на " + clearance.ToString("0.0")
            + " м, препятствий рядом " + Nearby(position, obstacles)
            + " | PlayerSpawnGuard v2");

        return true;
    }

    private Vector3 FindFree(Vector3 center, float surface, ObstacleCollision[] obstacles)
    {
        float[] heights = { 0.20f, 0.36f, 0.02f, 0.52f, 0.66f };

        foreach (float height in heights)
        {
            for (int i = 0; i < 240; i++)
            {
                float angle = i * 1.5f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(angle), height, Mathf.Cos(angle)).normalized;

                if (IsFar(center + dir * surface, obstacles))
                {
                    return center + dir * surface;
                }
            }
        }

        return center + new Vector3(0f, 0.20f, 1f).normalized * surface;
    }

    private bool IsFar(Vector3 position, ObstacleCollision[] obstacles)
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

            if (Vector3.Distance(position, obstacle.transform.position) < clearance + radius)
            {
                return false;
            }
        }

        return true;
    }

    private int Nearby(Vector3 position, ObstacleCollision[] obstacles)
    {
        int count = 0;

        foreach (ObstacleCollision obstacle in obstacles)
        {
            if (obstacle != null && obstacle.gameObject.activeInHierarchy
                && Vector3.Distance(position, obstacle.transform.position) < clearance + 4f)
            {
                count++;
            }
        }

        return count;
    }
}
