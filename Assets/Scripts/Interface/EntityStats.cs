using UnityEngine;

public interface EntityStats{
    int MaxHealth{get; set;}
    int CurrentHealth{get; set;}
    int AtkDmg {get; set;}
    float WalkSpeed {get; set;}
    float FireRate {get; set;}
}
