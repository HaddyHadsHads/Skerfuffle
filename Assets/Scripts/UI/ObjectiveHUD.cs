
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

        switch (objective.SelectedObjective)
        {
            case CampgroundObjective.ObjectiveType.Extermination:

                objectiveText.text =
                    "ELIMINATE ALL TARGETS\n" +
                    "ENEMIES KILLED\n" +
                    objective.EnemiesKilled + " / " + objective.TotalEnemies;

                break;

            case CampgroundObjective.ObjectiveType.Domination:

                objectiveText.text =
                    "DOMINATION\nDefend the campground.";

                break;

            case CampgroundObjective.ObjectiveType.Assassination:

                objectiveText.text =
                    "ASSASSINATION\nEliminate the target.";

                break;
        }
    }

    private void HideObjective()
    {
        objectiveText.gameObject.SetActive(false);
    }
}
