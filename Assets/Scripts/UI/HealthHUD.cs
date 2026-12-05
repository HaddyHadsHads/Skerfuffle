
using Fusion;
using TMPro;
using UnityEngine;

public class HealthHUD : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text healthText;

    private PlayerHealth localPlayerHealth;

    private void Update()
    {
        FindLocalPlayer();

        if (localPlayerHealth == null)
        {
            healthText.text = "";
            return;
        }

        healthText.text =
           "Health: " + localPlayerHealth.CurrentHealth +
            "";
    }

    private void FindLocalPlayer()
    {
        if (localPlayerHealth != null &&
            localPlayerHealth.Object != null &&
            localPlayerHealth.Object.IsValid)
            return;

        localPlayerHealth = null;

        PlayerHealth[] players =
            FindObjectsByType<PlayerHealth>(
                FindObjectsSortMode.None
            );

        foreach (PlayerHealth player in players)
        {
            if (player.Object == null ||
                !player.Object.IsValid)
                continue;

            if (!player.Object.HasInputAuthority)
                continue;

            localPlayerHealth = player;
            break;
        }
    }
}
