using UnityEngine;

/// <summary>
/// Мышь на поверхности шара. Патрулирует по кругу, замечает игрока в пределах
/// detectAngle и начинает погоню.
///
/// Скорость погони считается от скорости игрока, а не берётся фиксированной:
/// иначе мышь не догоняет ни на льду, ни под ускорением. Укус проверяется по
/// расстоянию, поэтому контакт не зависит от формы триггеров.
/// </summary>
public class MouseEnemy : MonoBehaviour
{
    [Tooltip("Центр планеты.")]
    public Transform planet;

    [Tooltip("Радиус планеты, м.")]
    public float planetRadius = 30f;

    [Tooltip("Высота мыши над поверхностью, м.")]
    public float surfaceLift = 0.5f;

    [Tooltip("Ось патрулирования.")]
    public Vector3 orbitAxis = Vector3.right;

    [Tooltip("Скорость патрулирования, градусов в секунду.")]
    public float orbitSpeed = 20f;

    [Tooltip("Стартовый угол патрулирования, градусов.")]
    public float startAngle;

    [Tooltip("Радиус обнаружения, градусов.")]
    public float detectAngle = 25f;

    [Tooltip("Если игрок уехал дальше этого угла, погоня прекращается.")]
    public float loseAngle = 45f;

    [Tooltip("Минимальная скорость погони, градусов в секунду.")]
    public float chaseSpeed = 26f;

    [Tooltip("Во сколько раз мышь быстрее игрока в погоне.")]
    public float chaseMargin = 1.45f;

    [Tooltip("Предел скорости погони, градусов в секунду.")]
    public float maxChaseSpeed = 160f;

    [Tooltip("Сколько единиц шкалы крадёт мышь.")]
    public float stealAmount = 5f;

    [Tooltip("Пауза между укусами, секунд.")]
    public float biteCooldown = 1.2f;

    [Tooltip("Расстояние, на котором мышь кусает, м.")]
    public float biteRange = 2.4f;

    private Vector3 surfaceDir;
    private bool chasing;
    private float nextBiteTime;

    private void Start()
    {
        Vector3 axis = orbitAxis.normalized;
        Vector3 a = Vector3.Cross(axis, Vector3.up);

        if (a.sqrMagnitude < 0.0001f)
        {
            a = Vector3.Cross(axis, Vector3.forward);
        }

        a.Normalize();
        Vector3 b = Vector3.Cross(axis, a);

        float rad = startAngle * Mathf.Deg2Rad;
        surfaceDir = (a * Mathf.Cos(rad) + b * Mathf.Sin(rad)).normalized;
    }

    private void Update()
    {
        bool running = GameManager.Instance == null
            || GameManager.Instance.State == GameState.Running;

        float dt = running ? Time.deltaTime : 0f;
        Vector3 center = planet.position;
        PlayerMovement player = GameManager.Instance != null ? GameManager.Instance.player : null;

        Vector3 motion;

        if (running && player != null)
        {
            Vector3 playerDir = (player.transform.position - center).normalized;
            float toPlayer = Vector3.Angle(surfaceDir, playerDir);

            if (!chasing && toPlayer <= detectAngle)
            {
                chasing = true;
            }
            else if (chasing && toPlayer > loseAngle)
            {
                chasing = false;
            }
        }
        else
        {
            chasing = false;
        }

        if (chasing && player != null)
        {
            Vector3 playerDir = (player.transform.position - center).normalized;
            Vector3 rotAxis = Vector3.Cross(surfaceDir, playerDir);
            float angle = Vector3.Angle(surfaceDir, playerDir);

            if (rotAxis.sqrMagnitude < 0.000001f || angle < 0.01f)
            {
                motion = Vector3.zero;
            }
            else
            {
                rotAxis.Normalize();

                // Скорость привязана к игроку: мышь обязана его догнать, даже
                // когда он разогнался на льду.
                float speed = ChaseSpeed(player);
                float step = Mathf.Min(speed * dt, angle);

                surfaceDir = Quaternion.AngleAxis(step, rotAxis) * surfaceDir;
                motion = Vector3.Cross(rotAxis, surfaceDir);
            }
        }
        else
        {
            Vector3 axis = orbitAxis.normalized;
            surfaceDir = Quaternion.AngleAxis(orbitSpeed * dt, axis) * surfaceDir;
            motion = Vector3.Cross(axis, surfaceDir);
        }

        surfaceDir.Normalize();
        transform.position = center + surfaceDir * (planetRadius + surfaceLift);

        if (motion.sqrMagnitude > 0.000001f)
        {
            transform.rotation = Quaternion.LookRotation(motion.normalized, surfaceDir);
        }

        if (running && player != null && Time.time >= nextBiteTime)
        {
            if (Vector3.Distance(transform.position, player.transform.position) <= biteRange)
            {
                Bite(player);
            }
        }
    }

    /// <summary>
    /// Скорость погони в градусах в секунду. Линейная скорость игрока
    /// переводится в угловую через радиус шара и умножается на запас.
    /// </summary>
    private float ChaseSpeed(PlayerMovement player)
    {
        float speed = chaseSpeed;

        if (player != null && planetRadius > 0.01f)
        {
            float playerDegrees = player.CurrentSpeed / planetRadius * Mathf.Rad2Deg;
            speed = Mathf.Max(speed, playerDegrees * chaseMargin);
        }

        return Mathf.Min(speed, maxChaseSpeed);
    }

    private void Bite(PlayerMovement player)
    {
        HealthManager health = player.GetComponent<HealthManager>();

        if (health == null)
        {
            return;
        }

        if (health.IsInvincible)
        {
            Burst();
            return;
        }

        if (!health.Steal(stealAmount))
        {
            return;
        }

        // Укусила и сразу сбежала: иначе висит внутри игрока и списывает
        // монеты каждый кадр.
        nextBiteTime = Time.time + biteCooldown;
        Burst();
    }

    public void Burst()
    {
        AudioManager.Play(AudioManager.Sfx.Splat);
        SplatEffect.Spawn(transform.position);
        Vanish();
    }

    public void Vanish()
    {
        gameObject.SetActive(false);
        MouseRespawner.Instance.Schedule(this);
    }

    public void Respawn(Vector3 playerDirection)
    {
        Vector3 axis = orbitAxis.normalized;
        Vector3 onOrbit = Vector3.ProjectOnPlane(-playerDirection, axis);

        if (onOrbit.sqrMagnitude < 0.01f)
        {
            onOrbit = Vector3.ProjectOnPlane(Vector3.forward, axis);
        }

        surfaceDir = onOrbit.normalized;
        chasing = false;
        transform.position = planet.position + surfaceDir * (planetRadius + surfaceLift);
        gameObject.SetActive(true);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time < nextBiteTime)
        {
            return;
        }

        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

        if (player != null)
        {
            Bite(player);
        }
    }
}
