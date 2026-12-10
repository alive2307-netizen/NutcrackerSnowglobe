using UnityEngine;

/// <summary>
/// Вращает букву вокруг вертикальной оси. Ось — локальный «верх», то есть нормаль
/// шара, поэтому буква поворачивается на месте, как вывеска, и не уезжает с поверхности.
/// </summary>
public class LetterSpin : MonoBehaviour
{
    public float speed = 45f;
    public float bobAmplitude = 0.18f;
    public float bobSpeed = 1.6f;

    private Vector3 basePosition;

    private void Start()
    {
        basePosition = transform.position;
    }

    private void Update()
    {
        transform.Rotate(Vector3.up * (speed * Time.deltaTime), Space.Self);

        float bob = Mathf.Sin(Time.time * bobSpeed + basePosition.x) * bobAmplitude;
        transform.position = basePosition + transform.up * bob;
    }
}
