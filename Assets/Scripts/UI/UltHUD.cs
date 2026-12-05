using Fusion;
using TMPro;
using UnityEngine;

public class UltimateHUD : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text ultimateText;   // "ULT 5/20"
    [SerializeField] private TMP_Text ultimateNeed;   // "PRESS Z" when ready

    [Header("Text")]
    [SerializeField] private string readyMessage = "PRESS Z";
    [SerializeField] private Color chargingColor = Color.white;
    [SerializeField] private Color readyColor = Color.yellow;

    private ClassAbilityController localAbilityController;
    private Movement localMovement;
    private PlayerHealth localHealth;

    private void Update()
    {
        FindLocalPlayer();

        if (localAbilityController == null ||
            localMovement == null)
        {
            ultimateText.text = "ULT: --";
            SetNeedText("");
            return;
        }

        // Engineer uses shared team materials.
        if (localMovement.SelectedClass == PlayerClass.Engineer)
        {
            EngineerResourceManager resourceManager =
                EngineerResourceManager.Instance;

            ultimateText.text = resourceManager == null
                ? ""
                : "Materials: " + resourceManager.TeamMats;

            SetNeedText("");
            return;
        }

        // Other classes use normal ultimate charge.
        int required = localAbilityController.UltimateChargeRequired;

        if (required <= 0)
        {
            ultimateText.text = "";
            SetNeedText("");
            return;
        }

        int charge = Mathf.Min(
            localAbilityController.UltimateCharge,
            required
        );

        // Always show current / needed for this class.
        ultimateText.text = "Ult: " + charge + "/" + required;

        bool downed = localHealth != null && localHealth.IsDowned;

        if (localAbilityController.IsUltimateReady && !downed)
        {
            ultimateText.color = readyColor;
            ultimateText.text = "Ult: " + charge + "/" + required + "  " + readyMessage;
            SetNeedText("");
        }
        else
        {
            ultimateText.color = chargingColor;
            SetNeedText("");
        }
    }

    private void SetNeedText(string message)
    {
        SetNeedText(message, chargingColor);
    }

    private void SetNeedText(string message, Color color)
    {
        if (ultimateNeed == null)
            return;

        ultimateNeed.text = message;
        ultimateNeed.color = color;
    }

    private void FindLocalPlayer()
    {
        if (localAbilityController != null &&
            localAbilityController.Object != null &&
            localAbilityController.Object.IsValid)
            return;

        localAbilityController = null;
        localMovement = null;
        localHealth = null;

        ClassAbilityController[] players =
            FindObjectsByType<ClassAbilityController>(
                FindObjectsSortMode.None
            );

        foreach (ClassAbilityController player in players)
        {
            if (player.Object == null ||
                !player.Object.IsValid)
                continue;

            if (!player.Object.HasInputAuthority)
                continue;

            localAbilityController = player;
            localMovement = player.GetComponent<Movement>();
            localHealth = player.GetComponent<PlayerHealth>();

            break;
        }
    }
}