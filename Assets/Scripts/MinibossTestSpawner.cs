
using Fusion;
using UnityEngine;

public class MinibossTestSpawner : MonoBehaviour
{
    [SerializeField] private NetworkObject minibossPrefab;
    [SerializeField] private KeyCode spawnKey = KeyCode.B;

    private NetworkRunner runner;

    private void Update()
    {
        if (!Input.GetKeyDown(spawnKey))
            return;

        if (runner == null)
            runner = FindFirstObjectByType<NetworkRunner>();

        if (runner == null || !runner.IsRunning || !runner.IsServer)
        {
            Debug.LogWarning("You must start a Fusion Host first!");
            return;
        }

        if (minibossPrefab == null)
        {
            Debug.LogError("Miniboss prefab is not assigned!");
            return;
        }

        runner.Spawn(
            minibossPrefab,
            Vector3.zero,
            Quaternion.identity
        );

        Debug.Log("Miniboss spawned!");
    }
}
