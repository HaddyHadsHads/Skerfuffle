using UnityEngine;

public interface EntityStats{
    bool IsAlly{get;}
    bool IsMinion{get;}
    bool IsEnemy{get;}
    int MaxHealth{get; set;}
    int CurrentHealth{get; set;}
    int AtkDmg {get; set;}
    float WalkSpeed {get; set;}
    float FireRate {get; set;}
}
