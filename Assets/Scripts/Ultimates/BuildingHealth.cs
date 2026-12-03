
using Fusion;
using UnityEngine;

public class BuildingHealth : NetworkBehaviour
{
    [Header("Building Health")]
    [SerializeField] private int maxHealth = 33;

    [Networked]
    public int CurrentHealth { get; private set; }

    public int MaxHealth => maxHealth;

    public bool IsDestroyed => CurrentHealth <= 0;

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        CurrentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (!HasStateAuthority)
            return;

        if (damage <= 0 || IsDestroyed)
            return;

        CurrentHealth = Mathf.Max(
            0,
            CurrentHealth - damage
        );

        Debug.Log(
            gameObject.name + " took " + damage +
            " damage. HP: " + CurrentHealth + "/" + maxHealth
        );

        if (CurrentHealth <= 0)
        {
            DestroyBuilding();
        }
    }

    private void DestroyBuilding()
    {
        if (!HasStateAuthority)
            return;

        Debug.Log(gameObject.name + " was destroyed!");

        Runner.Despawn(Object);
    }
}
