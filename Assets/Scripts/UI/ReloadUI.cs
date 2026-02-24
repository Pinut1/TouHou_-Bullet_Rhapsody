using UnityEngine;
using UnityEngine.UI;

public class ReloadUI : MonoBehaviour
{
    [Header("References")]
    public WeaponController weaponController;
    public GameObject reloadGaugeObj;
    public Image fillImage;

    [Header("Reload Frames")]
    public Sprite[] reloadFrames;

    void Start()
    {
        reloadGaugeObj.SetActive(false);
    }

    void Update()
    {
        if (weaponController == null) return;

        if (weaponController.isReloading)
        {
            reloadGaugeObj.SetActive(true);
            UpdateFrame();
        }
        else
        {
            reloadGaugeObj.SetActive(false);
        }
    }

    void UpdateFrame()
    {
        if (fillImage == null || reloadFrames == null || reloadFrames.Length == 0) return;

        int index = Mathf.Clamp(
            Mathf.FloorToInt(weaponController.reloadProgress * reloadFrames.Length),
            0, reloadFrames.Length - 1
        );

        fillImage.sprite = reloadFrames[index];
    }
}