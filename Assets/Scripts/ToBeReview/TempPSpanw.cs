using System.Collections;
using UnityEngine;

public class TempPSpanw : MonoBehaviour{
    [SerializeField] private GameManager Manager;

    public void SpawnPlayer(GameObject temp) => StartCoroutine(StartSpawn(temp));

    private IEnumerator StartSpawn(GameObject Player){
        yield return new WaitUntil(() => Manager.begin);

        Instantiate(Player, transform.position, Quaternion.identity);

        Debug.Log("Who Spawned: " + Player.name);
    }
}
