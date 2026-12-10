using UnityEngine;

/// <summary>
/// Анимация фигурки Щелкунчика поверх готовой модели: покачивание в такт бегу,
/// наклон, боковое раскачивание и сжатие при приземлении.
///
/// Работает только с локальными координатами вложенной модели NutcrackerVisual,
/// поэтому не конфликтует с PlanetGravity, который поворачивает корень персонажа.
/// </summary>
public class PlayerAnimator : MonoBehaviour
{
    public Transform visual;
    public PlayerMovement movement;

    public float bobHeight = 0.09f;
    public float bobSpeed = 9f;
    public float swayDegrees = 7f;
    public float leanDegrees = 12f;

    private Vector3 basePosition;
    private Quaternion baseRotation;
    private Vector3 baseScale;
    private float phase;
    private float squash;
    private bool wasGrounded = true;
    private bool ready;

    private void Start()
    {
        Prepare();
    }

    private void Prepare()
    {
        if (visual == null)
        {
            return;
        }

        basePosition = visual.localPosition;
        baseRotation = visual.localRotation;
        baseScale = visual.localScale;
        ready = true;
    }

    private void LateUpdate()
    {
        if (visual == null || movement == null)
        {
            return;
        }

        if (!ready)
        {
            Prepare();
        }

        bool running = GameManager.Instance == null || GameManager.Instance.State == GameState.Running;
        float speedFactor = Mathf.Clamp01(movement.CurrentSpeed / Mathf.Max(0.01f, movement.maxSpeed));

        if (running)
        {
            phase += Time.deltaTime * bobSpeed * (0.35f + speedFactor);
        }

        float bob = Mathf.Sin(phase) * bobHeight * (0.4f + speedFactor);
        float sway = Mathf.Cos(phase * 0.5f) * swayDegrees * speedFactor;
        float lean = Mathf.Sin(phase) * leanDegrees * speedFactor;

        if (movement.IsGrounded != wasGrounded)
        {
            if (movement.IsGrounded)
            {
                squash = 1f;
            }

            wasGrounded = movement.IsGrounded;
        }

        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 5f);

        float stretch = 1f + squash * 0.16f;
        float flatten = 1f - squash * 0.16f;

        visual.localPosition = basePosition + visual.up * bob;
        visual.localRotation = baseRotation * Quaternion.Euler(lean, 0f, sway);
        visual.localScale = new Vector3(
            baseScale.x * stretch,
            baseScale.y * flatten,
            baseScale.z * stretch);
    }
}
