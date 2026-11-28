using UnityEngine.UI;
using UnityEngine;

public class ClassManager : MonoBehaviour{
    private bool isChosen = false;
    private Button myButton;
    [SerializeField] private TempPSpanw spawner;
    [SerializeField] private GameManager manager;
    [SerializeField] private GameObject PlayerClass;

    public void SetSpawnPlayer(){
        myButton = GetComponent<Button>();

        manager.ModSelected = true;

        ChangeCurrent();

        myButton.interactable = false;
        spawner.SpawnPlayer(PlayerClass);
    }

    private void ChangeCurrent(){
        if(manager.ModSelectButton == null) manager.ModSelectButton = gameObject;
        else if(manager.ModSelectButton != gameObject){
            Button tempButton = manager.ModSelectButton.GetComponent<Button>();
            tempButton.interactable = true;

            manager.ModSelectButton = gameObject;
        }
    }
}
