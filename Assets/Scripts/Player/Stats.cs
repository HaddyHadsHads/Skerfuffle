using System.Collections;
using UnityEngine;

public class Stats : MonoBehaviour{
    [Header("Sister Scripts")]
    [SerializeField] protected Movement PMove;
    [SerializeField] protected Shooting PShoot;

    [Header("Stats")]
    [SerializeField] protected int maxHealth = 100;
    protected int currentHealth;
    [SerializeField] protected int KillRec;

    protected Coroutine CurrentRoutine;

    private void Start(){
        CurrentHealth = maxHealth;
    }

    protected virtual void Passive<T>(T target) where T : Stats{

    }

    protected virtual void Ultimate(){
        
    }

    public int MaxHealth => maxHealth;

    public int CurrentHealth{
        set {currentHealth = value;}
        get {return currentHealth;}
    }
}
