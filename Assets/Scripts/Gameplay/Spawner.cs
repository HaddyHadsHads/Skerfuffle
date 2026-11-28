using System.Collections;
using UnityEngine;

public class Spawner : MonoBehaviour{
    [SerializeField] private GameManager Manager;

    [Header("Spawner Settings")]
    [SerializeField] private bool CanSpawn = true;

    [SerializeField] [Range(5,20)] private int SpawnersStock;
    private int CurrentStoock;

    [SerializeField] [Range(0,5)] private float SpawnDelay;

    [SerializeField] private GameObject SpawnableEntity;

    private void OnEnable(){
        CurrentStoock = SpawnersStock;

        if(SpawnableEntity == null) Debug.LogError("No entity set to spawn.");
        else StartCoroutine(StartSpawn());
    }

    private IEnumerator StartSpawn(){
        yield return new WaitUntil(() => Manager.begin);

        while(CanSpawn){
            yield return new WaitForSeconds(SpawnDelay);

            if(Manager.ModCurrentE >= Manager.GetLimit) continue;

            Instantiate(SpawnableEntity, transform.position, Quaternion.identity);
            Manager.ModCurrentE = 1;

            Debug.Log("Current Entities: " + Manager.ModCurrentE);

            CurrentStoock--;

            Debug.Log("Current Camp Stock: " + CurrentStoock);

            if(CurrentStoock <= 0) CanSpawn = false;
        }
    }
}
