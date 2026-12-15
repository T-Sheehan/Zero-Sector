using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealthUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image healthFill;
    [SerializeField] private TMP_Text healthText;

    [Header("Sprites")]
    [SerializeField] private Sprite normalFill;
    [SerializeField] private Sprite criticalFill;

    [Header("Settings")]
    [SerializeField, Range(0f, 1f)]
    private float criticalThreshold = 0.25f;

    public void SetHealth(float currentHealth, float maxHealth)
    {
        float percentage = maxHealth > 0f
            ? Mathf.Clamp01(currentHealth / maxHealth)
            : 0f;

        if (healthFill != null)
        {
            healthFill.fillAmount = percentage;

            Sprite selectedSprite =
                percentage <= criticalThreshold
                    ? criticalFill
                    : normalFill;

            if (selectedSprite != null)
                healthFill.sprite = selectedSprite;
        }

        if (healthText != null)
        {
            healthText.text =
                $"{Mathf.CeilToInt(currentHealth)} / " +
                $"{Mathf.CeilToInt(maxHealth)}";
        }
    }
}