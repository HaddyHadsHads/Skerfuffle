
using Fusion;
using UnityEngine;

public class MinionStats : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 10;

    [Networked]
    public int CurrentHealth { get; private set; }

    [Header("Combat")]
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackCooldown = 1f;
    [SerializeField] private int maxTargetsPerAttack = 1;

    public int MaxHealth => maxHealth;
    public int AttackDamage => attackDamage;
    public float AttackRange => attackRange;
    public float AttackCooldown => attackCooldown;
    public int MaxTargetsPerAttack => maxTargetsPerAttack;

    public override void Spawned()
    {
        if (!HasStateAuthority)
            return;

        CurrentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (!HasStateAuthority || CurrentHealth <= 0)
            return;

        CurrentHealth -= damage;

        if (CurrentHealth <= 0)
        {
            CurrentHealth = 0;

            // MinionManager will handle stock reduction
            // and replacement spawning.
            MinionManager manager =
            FindObjectOfType<MinionManager>();

            if (manager != null)
            {
                manager.MinionDied(Object);
            }
        }
    }
}