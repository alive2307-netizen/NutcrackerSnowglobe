using UnityEngine;

public class LetterPickup : Collectible
{
    public PhraseProgress phrase;
    public int index;
    public TextMesh label;

    private void Update()
    {
        Camera camera = Camera.main;

        if (camera == null || label == null)
        {
            return;
        }

        Vector3 cameraPosition = camera.transform.position;
        Vector3 toCamera = (cameraPosition - transform.position).normalized;
        float distance = Vector3.Distance(cameraPosition, transform.position);

        // Размер на экране постоянный: издалека буква крупнее, вплотную меньше.
        // Без этого дальние буквы превращались в точки.
        float scale = Mathf.Clamp(distance * 0.055f, 0.9f, 5f);

        label.transform.position = transform.position + toCamera * (1.4f * scale);
        label.transform.rotation = Quaternion.LookRotation(-toCamera);
        label.transform.localScale = Vector3.one * scale;
    }

    protected override void OnCollect(PlayerMovement player)
    {
        phrase.Collect(index);
    }
}
