using Fusion;
using UnityEngine;

public static class DynamicUltimateMovement
{
    public static Vector2 Apply(
        NetworkRunner runner,
        Vector2 enemyPosition,
        Vector2 currentVelocity)
    {
        if (runner == null)
            return currentVelocity;

        ClassAbilityController closestDynamic = null;
        Vector2 closestDirection = Vector2.zero;
        float closestDistance = float.MaxValue;

        foreach (PlayerRef player in runner.ActivePlayers)
        {
            if (!runner.TryGetPlayerObject(
                player, out NetworkObject playerObject))
                continue;

            if (playerObject == null || !playerObject.IsValid)
                continue;

            ClassAbilityController controller =
                playerObject.GetComponent<ClassAbilityController>();

            if (controller == null ||
                !controller.IsDynamicPullActive)
                continue;

            Vector2 dynamicPosition = playerObject.transform.position;

            Vector2 direction = GetWrappedDirection(
                enemyPosition,
                dynamicPosition
            );

            float distanceSquared = direction.sqrMagnitude;
            float radius = controller.DynamicUltimatePullRadius;

            if (distanceSquared > radius * radius)
                continue;

            if (distanceSquared < closestDistance)
            {
                closestDistance = distanceSquared;
                closestDirection = direction;
                closestDynamic = controller;
            }
        }

        // No Dynamic ultimate is affecting this enemy.
        if (closestDynamic == null)
            return currentVelocity;

        // Slow the enemy's normal movement.
        Vector2 slowedVelocity =
            currentVelocity *
            closestDynamic.DynamicUltimateSlowMultiplier;

        // Pull the enemy toward Dynamic.
        if (closestDirection.sqrMagnitude > 0.001f)
        {
            Vector2 pullVelocity =
                closestDirection.normalized *
                closestDynamic.DynamicUltimatePullStrength;

            slowedVelocity += pullVelocity;
        }

        return slowedVelocity;
    }

    private static Vector2 GetWrappedDirection(
        Vector2 from,
        Vector2 to)
    {
        Vector2 direction = to - from;

        MapWrapManager map = MapWrapManager.Instance;

        if (map == null)
            return direction;

        float width = map.Right - map.Left;
        float height = map.Top - map.Bottom;

        if (Mathf.Abs(direction.x) > width / 2f)
            direction.x -= Mathf.Sign(direction.x) * width;

        if (Mathf.Abs(direction.y) > height / 2f)
            direction.y -= Mathf.Sign(direction.y) * height;

        return direction;
    }
}