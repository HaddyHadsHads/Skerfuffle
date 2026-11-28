using System.Collections;
using UnityEngine;

public class TempPSpanw : MonoBehaviour{
    [SerializeField] private GameManager Manager;
    private GameObject setClass;

    private void OnEnable(){
        StartCoroutine(StartSpawn());
    }

    private IEnumerator StartSpawn(){
        yield return new WaitUntil(() => Manager.begin);

        Instantiate(setClass, transform.position, Quaternion.identity);

        Debug.Log("Who Spawned: " + setClass.name);
    }

    public GameObject ModClass{
        get{return setClass;}
        set{setClass = value;}
    }
}
