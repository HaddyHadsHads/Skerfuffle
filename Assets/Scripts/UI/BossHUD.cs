
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossTimerHUD : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text bossNameText;
    [SerializeField] private TMP_Text bossTimerText;
    [SerializeField] private GameObject bossHealthContainer;
    [SerializeField] private Image bossHealthFill;

    [Header("Boss Settings")]
    [SerializeField] private string bossDisplayName = "THE BOSS";

    [Header("References")]
    [SerializeField] private BossSpawner bossSpawner;

    private void Update()
    {
        if (bossSpawner == null)
            bossSpawner = FindFirstObjectByType<BossSpawner>();

        if (bossSpawner == null)
            return;

        // Before the boss spawns, show the countdown.
        if (!bossSpawner.HasSpawnedBoss)
        {
            bossHealthContainer.SetActive(false);

            if (bossSpawner.IsBossSpawnFailed)
            {
                bossTimerText.text = "BOSS SPAWN FAILED";
                return;
            }

            if (!bossSpawner.IsBossTimerActive)
            {
                bossTimerText.text = "";
                return;
            }

            float remaining =
                Mathf.Max(0f, bossSpawner.BossTimeRemaining);

            int totalSeconds = Mathf.CeilToInt(remaining);

            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            bossTimerText.text =
                $"{minutes:00}:{seconds:00}";

            return;
        }

        // Boss has arrived. Hide the countdown.
        bossTimerText.text = "";

        // Boss has been defeated.
        if (bossSpawner.IsBossDefeated)
        {
            bossHealthContainer.SetActive(false);
            bossNameText.text = "BOSS DEFEATED!";
            return;
        }

        // Display boss health.
        bossHealthContainer.SetActive(true);
        bossNameText.text = bossDisplayName;

        float maxHealth = bossSpawner.BossMaxHealth;
        float currentHealth = bossSpawner.BossHealth;

        float healthPercentage = maxHealth > 0f
            ? currentHealth / maxHealth
            : 0f;

        bossHealthFill.fillAmount =
            Mathf.Clamp01(healthPercentage);
    }
}
