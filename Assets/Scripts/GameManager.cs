using UnityEngine;

public class GameManager : MonoBehaviour{
    [Header("Game Settings")]
    [SerializeField] [Range(5,50)] private int EntityLimit;
    private int CurrentEntities;

    public int GetLimit => EntityLimit;

    public int ModCurrentE{
        get {return CurrentEntities;}
        set {CurrentEntities += value;}
    }
}
