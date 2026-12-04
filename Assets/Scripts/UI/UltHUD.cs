
using Fusion;
using TMPro;
using UnityEngine;

public class UltimateHUD : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text ultimateText;

    private ClassAbilityController localAbilityController;
    private Movement localMovement;

    private void Update()
    {
        FindLocalPlayer();

        if (localAbilityController == null ||
            localMovement == null)
        {
            ultimateText.text = "ULT: --";
            return;
        }

        // Engineer uses shared team materials.
        if (localMovement.SelectedClass == PlayerClass.Engineer)
        {
            EngineerResourceManager resourceManager =
                EngineerResourceManager.Instance;

            if (resourceManager == null)
            {
                ultimateText.text = "";
                return;
            }

            ultimateText.text =
                "" + resourceManager.TeamMats;

            return;
        }

        // Other classes use normal ultimate charge.
        int required =
            localAbilityController.UltimateChargeRequired;

        if (required <= 0)
        {
            ultimateText.text = "";
            return;
        }

        ultimateText.text =
            localAbilityController.UltimateCharge +
            "";
    }

    private void FindLocalPlayer()
    {
        if (localAbilityController != null &&
            localAbilityController.Object != null &&
            localAbilityController.Object.IsValid)
            return;

        localAbilityController = null;
        localMovement = null;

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

            break;
        }
    }
}
