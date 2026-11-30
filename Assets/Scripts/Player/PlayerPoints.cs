
using Fusion;
using UnityEngine;

public class PlayerPoints : NetworkBehaviour
{
    [Networked, OnChangedRender(nameof(OnPointsChanged))]
    public int Points { get; private set; }

    private int previousPoints;
    private PointGainHUD pointGainHUD;

    public override void Spawned()
    {
        previousPoints = Points;

        if (Object.HasInputAuthority)
        {
            pointGainHUD = FindObjectOfType<PointGainHUD>();

            if (pointGainHUD != null)
                pointGainHUD.UpdatePoints(Points);
        }
    }

    public void AwardPoints(int amount)
    {
        if (!HasStateAuthority || amount <= 0)
            return;

        Points += amount;

        Debug.Log(
            "Player " + Object.InputAuthority +
            " received " + amount +
            " points. Total: " + Points
        );
    }

    private void OnPointsChanged()
    {
        int gained = Points - previousPoints;
        previousPoints = Points;

        if (!Object.HasInputAuthority)
            return;

        if (pointGainHUD == null)
            pointGainHUD = FindObjectOfType<PointGainHUD>();

        if (pointGainHUD != null)
        {
            pointGainHUD.UpdatePoints(Points);

            if (gained > 0)
                pointGainHUD.ShowPoints(gained);
        }
    }

    public bool TrySpendPoints(int amount)
    {
        if (!HasStateAuthority || amount <= 0)
            return false;

        if (Points < amount)
            return false;

        Points -= amount;

        Debug.Log("Spent " + amount + " points. Remaining: " + Points);

        return true;
    }

}
