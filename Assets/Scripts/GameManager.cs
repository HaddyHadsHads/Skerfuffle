using UnityEngine;

public class GameManager : MonoBehaviour{
    [Header("Game Settings")]
    [SerializeField] [Range(5,50)] private int EntityLimit;

    public int GetLimit => EntityLimit;
}
