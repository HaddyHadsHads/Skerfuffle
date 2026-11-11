using UnityEngine;

public class Spawner : MonoBehaviour{
    [SerializeField] private GameManager Manager;

    [Header("Spawner Settings")]
    [SerializeField] [Range(5,20)] private int SpawnersStock;
    [SerializeField] [Range(1,5)] private float SpawnDelay;
    [SerializeField] [Range(1,5)] private float SpawnRange;
    [SerializeField] private GameObject SpawnableEntity;
}
