
using TMPro;
using UnityEngine;

public class ObjectiveHUD : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text objectiveText;

    private void Update()
    {
        Movement[] players =
            FindObjectsByType<Movement>(FindObjectsSortMode.None);

        Movement localPlayer = null;

        // Find this client's own player.
        foreach (Movement player in players)
        {
            if (player.Object != null &&
                player.Object.HasInputAuthority)
            {
                localPlayer = player;
                break;
            }
        }

        if (localPlayer == null)
        {
            HideObjective();
            return;
        }

        CampgroundObjective[] campgrounds =
            FindObjectsByType<CampgroundObjective>(
                FindObjectsSortMode.None
            );

        CampgroundObjective closest = null;
        float closestDistance = float.MaxValue;

        MapWrapManager map = MapWrapManager.Instance;

        foreach (CampgroundObjective campground in campgrounds)
        {
            if (campground == null ||
                !campground.HasSpawned ||
                campground.Object == null ||
                !campground.Object.IsValid ||
                !campground.ObjectiveSelected)
                continue;

            float distance;

            if (map != null)
            {
                float dx = Mathf.Abs(
                    localPlayer.transform.position.x -
                    campground.transform.position.x
                ) % (map.Right - map.Left);

                float dy = Mathf.Abs(
                    localPlayer.transform.position.y -
                    campground.transform.position.y
                ) % (map.Top - map.Bottom);

                dx = Mathf.Min(dx, (map.Right - map.Left) - dx);
                dy = Mathf.Min(dy, (map.Top - map.Bottom) - dy);

                distance = new Vector2(dx, dy).magnitude;
            }
            else
            {
                distance = Vector2.Distance(
                    localPlayer.transform.position,
                    campground.transform.position
                );
            }

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = campground;
            }
        }

        if (closest == null)
        {
            HideObjective();
            return;
        }

        DisplayObjective(closest);
    }

    private void DisplayObjective(CampgroundObjective objective)
    {
        objectiveText.gameObject.SetActive(true);

        if (objective.IsCompleted)
        {
            objectiveText.text =
                "CAMPGROUND SECURED!\nObjective completed.";
            return;
        }

        if (objective.IsFailed)
        {
            objectiveText.text =
                "CAMPGROUND LOST!\nObjective failed.";
            return;
        }

        switch (objective.SelectedObjective)
        {
            case CampgroundObjective.ObjectiveType.Extermination:

                objectiveText.text =
                    "ELIMINATE ALL TARGETS\n" +
                    "ENEMIES KILLED\n" +
                    objective.EnemiesKilled + " / " +
                    objective.TotalEnemies;

                break;

            case CampgroundObjective.ObjectiveType.Domination:

                DisplayDominationObjective(objective);
                break;

            case CampgroundObjective.ObjectiveType.Assassination:

                objectiveText.text =
                    "ASSASSINATION\nEliminate the target.";

                break;
        }
    }

    private void DisplayDominationObjective(
        CampgroundObjective objective)
    {
        switch (objective.CurrentDominationPhase)
        {
            case CampgroundObjective.DominationPhase.InitialGuards:

                objectiveText.text =
                    "DOMINATION\n" +
                    "ELIMINATE CURRENT TARGETS";

                break;

            case CampgroundObjective.DominationPhase.WaitingForWave:

                objectiveText.text =
                    "DOMINATION\n" +
                    "NEXT WAVE IN " +
                    Mathf.CeilToInt(objective.NextWaveCountdown);

                break;

            case CampgroundObjective.DominationPhase.WaveActive:

                objectiveText.text =
                    "DOMINATION\n" +
                    "Wave " + objective.CurrentWave + "\n" +
                    "DEFENSE OBJECTIVE: " +
                    objective.CampgroundHealth + "%";

                break;

            case CampgroundObjective.DominationPhase.Completed:

                objectiveText.text =
                    "CAMPGROUND SECURED!\nAll waves defeated.";

                break;

            case CampgroundObjective.DominationPhase.Failed:

                objectiveText.text =
                    "CAMPGROUND LOST!\nCampground destroyed.";

                break;

            default:

                objectiveText.text =
                    "DOMINATION\nPrepare to defend the campground.";

                break;
        }
    }

    private void HideObjective()
    {
        objectiveText.gameObject.SetActive(false);
    }
}
