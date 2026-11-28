using UnityEngine.UI;
using UnityEngine;

public class GameManager : MonoBehaviour{
    //This is temp if you have anotehr way to signal game start.
    private bool gameBegins = false;
    private bool selected = false;

    [Header("Game Settings")]
    [SerializeField] [Range(5,50)] private int EntityLimit;
    private int CurrentEntities;

    [SerializeField] private GameObject charSelect;
    [SerializeField] private GameObject selectedButton;

    private void Start(){
        charSelect.SetActive(true);
    }

    public void StartGame(){
        if(!selected) return;

        charSelect.SetActive(false);
        gameBegins = true;
    }

    public bool begin => gameBegins;

    public bool ModSelected{
        get {return selected;}
        set {selected = value;}
    }
    
    public int GetLimit => EntityLimit;

    public int ModCurrentE{
        get {return CurrentEntities;}
        set {CurrentEntities += value;}
    }

    public GameObject ModSelectButton{
        get {return selectedButton;}
        set {selectedButton = value;}
    }
}
