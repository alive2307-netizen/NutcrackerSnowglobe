using UnityEngine;
using UnityEngine.UI;

public class AmmoWidget : MonoBehaviour
{
    public SnowballShooter shooter;
    public Image[] slots;

    private void Update()
    {
        if (shooter == null || slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            bool loaded = i < shooter.Ammo;
            slots[i].sprite = loaded ? HudSprites.Disc : HudSprites.Ring;
            slots[i].color = loaded ? AmmoSkin.Color : new Color(1f, 1f, 1f, 0.30f);
        }
    }
}
