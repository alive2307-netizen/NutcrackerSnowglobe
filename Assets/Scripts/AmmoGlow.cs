using UnityEngine;

/// <summary>
/// Подсветка заряда: орех не должен сливаться с препятствиями.
///
/// Вокруг него висит светящееся кольцо, оно пульсирует и вращается, а сам заряд
/// покачивается. Кольцо — тело вращения, поэтому без граней и швов.
/// </summary>
public class AmmoGlow : MonoBehaviour
{
    public Transform ring;
    public float pulseSpeed = 2.4f;
    public float minScale = 0.90f;
    public float maxScale = 1.26f;
    public float spinSpeed = 40f;
    public float bobHeight = 0.06f;

    private float phase;
    private Vector3 ringStart;
    private Vector3 startPosition;

    private void Start()
    {
        phase = Random.value * 6.28f;
        startPosition = transform.localPosition;

        if (ring != null)
        {
            ringStart = ring.localScale;
        }
    }

    private void Update()
    {
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed + phase);

        if (ring != null)
        {
            ring.localScale = ringStart * Mathf.Lerp(minScale, maxScale, wave);
            ring.Rotate(Vector3.up * (spinSpeed * Time.deltaTime), Space.Self);
        }

        transform.localPosition = startPosition
            + Vector3.up * (Mathf.Sin(Time.time * 1.7f + phase) * bobHeight);
    }
}
