
using Fusion;
using UnityEngine;
using System.Collections.Generic;

public enum WeaponFireMode
{
    StandardProjectile,
    ShotgunSpread,
    SniperHitscan
}

public class Shooting : NetworkBehaviour
{
    [Header("Bullet")]
    [SerializeField] private NetworkObject _bulletPrefab;
    [SerializeField] private float _bulletSpeed = 3f;
    [SerializeField] private float _fireRate = 0.2f;
    [SerializeField] private float _bulletLifetime = 3f;

    [Header("Ammo")]
    [SerializeField] private int maxClipSize = 12;
    [SerializeField] private float reloadTime = 1.5f;

    [Header("Damage")]
    [SerializeField] private float bulletDamage = 1f;

    [Header("Weapon Connections")]
    [SerializeField] private Transform muzzleConnection;
    public Transform MuzzleConnection => muzzleConnection;

    [Header("Weapon Firing Mode")]
    [SerializeField]
    private WeaponFireMode fireMode =
        WeaponFireMode.StandardProjectile;

    [Header("Shotgun Settings")]
    [SerializeField] private int shotgunPelletCount = 5;
    [SerializeField] private float shotgunSpreadAngle = 30f;

    [Header("Sniper Settings")]
    [SerializeField] private float sniperRange = 20f;
    [SerializeField] private float sniperBeamDuration = 0.15f;
    [SerializeField] private float sniperBeamWidth = 0.08f;

    [Networked]
    private TickTimer AttackingTimer { get; set; }

    public bool IsAttacking =>
        !AttackingTimer.ExpiredOrNotRunning(Runner);

    [Networked]
    private int CurrentClip { get; set; }

    [Networked]
    private TickTimer ReloadTimer { get; set; }

    [Networked]
    private TickTimer FireCooldown { get; set; }

    private NetworkButtons previousButtons;

    private LobbyManager lobbyManager;
    private PlayerHealth playerHealth;
    private WeaponEquip weaponEquip;

    // Sniper visual.
    private GameObject sniperBeamObject;
    private LineRenderer sniperBeamLine;
    private Material sniperBeamMaterial;
    private float sniperBeamTimer;
    private float activeBeamDuration;
    private EngineerBuildController engineerBuildController;

    public override void Spawned()
    {
        lobbyManager = FindFirstObjectByType<LobbyManager>();
        playerHealth = GetComponentInParent<PlayerHealth>();
        weaponEquip = GetComponentInParent<WeaponEquip>();
        engineerBuildController = GetComponentInParent<EngineerBuildController>();

        CreateSniperBeamRenderer();

        if (HasStateAuthority)
        {
            CurrentClip = maxClipSize;
            ReloadTimer = TickTimer.None;
            FireCooldown = TickTimer.None;
        }
    }

    private void Update()
    {
        if (sniperBeamLine == null || !sniperBeamLine.enabled)
            return;

        sniperBeamTimer -= Time.deltaTime;

        float alpha = activeBeamDuration > 0f
            ? Mathf.Clamp01(sniperBeamTimer / activeBeamDuration)
            : 0f;

        Color beamColor = new Color(1f, 1f, 1f, alpha);

        sniperBeamLine.startColor = beamColor;
        sniperBeamLine.endColor = beamColor;

        if (sniperBeamTimer <= 0f)
            sniperBeamLine.enabled = false;
    }

    private void CreateSniperBeamRenderer()
    {
        if (sniperBeamLine != null)
            return;

        sniperBeamObject = new GameObject("SniperBeamVisual");

        sniperBeamLine =
            sniperBeamObject.AddComponent<LineRenderer>();

        sniperBeamLine.useWorldSpace = true;
        sniperBeamLine.positionCount = 2;
        sniperBeamLine.sortingOrder = 100;

        Shader beamShader = Shader.Find("Sprites/Default");

        if (beamShader == null)
            beamShader = Shader.Find(
                "Universal Render Pipeline/2D/Sprite-Unlit-Default"
            );

        if (beamShader == null)
            beamShader = Shader.Find("Unlit/Color");

        if (beamShader == null)
        {
            Debug.LogError(
                "Could not find a shader for the sniper beam!"
            );
            return;
        }

        sniperBeamMaterial = new Material(beamShader);
        sniperBeamLine.material = sniperBeamMaterial;

        sniperBeamLine.startColor = Color.white;
        sniperBeamLine.endColor = Color.white;
        sniperBeamLine.enabled = false;
    }

    private void RegisterSuccessfulShot()
    {
        AttackingTimer = TickTimer.CreateFromSeconds(
            Runner,
            2f
        );
    }

    private float GetFinalBulletDamage()
    {
        float finalDamage = bulletDamage;

        ClassAbilityController controller =
            GetComponentInParent<ClassAbilityController>();

        if (controller != null &&
            controller.IsDynamicDamageBoosted)
        {
            finalDamage *= 1.15f;
        }

        return finalDamage;
    }

    public override void FixedUpdateNetwork()
    {
        ClassAbilityController controller = GetComponentInParent<ClassAbilityController>();

        if (!HasStateAuthority)
            return;

        if (playerHealth != null && playerHealth.IsDowned)
            return;

        if (controller != null &&
            controller.IsDynamicUltimateActive)
        {
            return;
        }

        if (!GetInput(out NetworkInputData inputData))
            return;

        if (engineerBuildController != null &&
            engineerBuildController.IsBuildMenuOpen)
        return;

        NetworkButtons pressedButtons =
            inputData.Buttons.GetPressed(previousButtons);

        previousButtons = inputData.Buttons;

        if (lobbyManager == null)
            lobbyManager = FindFirstObjectByType<LobbyManager>();

        if (lobbyManager == null || !lobbyManager.IsSpawned)
            return;

        if (lobbyManager.CurrentState != LobbyGameState.Playing)
            return;

        if (ReloadTimer.Expired(Runner))
        {
            CurrentClip = maxClipSize;
            ReloadTimer = TickTimer.None;

            Debug.Log($"Reload complete: {CurrentClip}/{maxClipSize}");
        }

        if (pressedButtons.IsSet((int)PlayerButtons.Reload))
            StartReload();

        if (ReloadTimer.IsRunning)
            return;

        if (CurrentClip <= 0)
        {
            StartReload();
            return;
        }

        if (inputData.Buttons.IsSet((int)PlayerButtons.Attack))
        {
            if (FireCooldown.ExpiredOrNotRunning(Runner))
            {

                if (controller == null)
                {
                    Debug.LogError(
                        "Could not find ClassAbilityController!"
                    );
                    return;
                }

                int shotId = controller.GetNextShotId();

                if (shotId < 0)
                    return;

                int previousAmmo = CurrentClip;

                FireBullet(shotId);

                if (CurrentClip < previousAmmo)
                {
                    RegisterSuccessfulShot();
                }

                FireCooldown = TickTimer.CreateFromSeconds(
                    Runner,
                    _fireRate
                );
            }
        }
    }

    private void StartReload()
    {
        if (ReloadTimer.IsRunning)
            return;

        if (CurrentClip >= maxClipSize)
            return;

        ReloadTimer =
            TickTimer.CreateFromSeconds(Runner, reloadTime);

        Debug.Log("Reloading...");
    }

    private void FireBullet(int shotId)
    {
        if (muzzleConnection == null)
        {
            Debug.LogError("Muzzle connection is missing!");
            return;
        }

        Debug.Log("CURRENT FIRING MODE: " + fireMode);

        switch (fireMode)
        {
            case WeaponFireMode.StandardProjectile:
                FireStandardProjectile(shotId);
                break;

            case WeaponFireMode.ShotgunSpread:
                FireShotgun(shotId);
                break;

            case WeaponFireMode.SniperHitscan:
                FireSniper(shotId);
                break;
        }
    }

    // Pistol and Rifle.
    private void FireStandardProjectile(int shotId)
    {
        if (_bulletPrefab == null)
        {
            Debug.LogError("Bullet prefab is missing!");
            return;
        }

        float finalDamage = GetFinalBulletDamage();

        SpawnProjectile(
            muzzleConnection.right,
            shotId,
            finalDamage
        );

        CurrentClip--;

        Debug.Log($"Fired: {CurrentClip}/{maxClipSize}");
    }

    // Shotgun.
    private void FireShotgun(int shotId)
    {
        if (_bulletPrefab == null)
        {
            Debug.LogError("Bullet prefab is missing!");
            return;
        }

        int pelletCount = Mathf.Max(1, shotgunPelletCount);
        float finalDamage = GetFinalBulletDamage();

        float startingAngle = -shotgunSpreadAngle / 2f;

        for (int i = 0; i < pelletCount; i++)
        {
            float angle;

            if (pelletCount == 1)
            {
                angle = 0f;
            }
            else
            {
                angle = startingAngle +
                    (shotgunSpreadAngle / (pelletCount - 1)) * i;
            }

            Vector2 pelletDirection =
                Quaternion.Euler(0f, 0f, angle) *
                muzzleConnection.right;

            SpawnProjectile(
                pelletDirection,
                shotId,
                finalDamage
            );

            Debug.Log(
                "SHOTGUN PELLET " + (i + 1) +
                " | DIRECTION: " + pelletDirection
            );
        }

        CurrentClip--;

        Debug.Log(
            "SHOTGUN FIRED: " + pelletCount +
            " pellets | Ammo: " + CurrentClip + "/" + maxClipSize
        );
    }

    private void SpawnProjectile(
    Vector2 direction,
    int shotId,
    float damage)
    {
        Quaternion bulletRotation =
            Quaternion.FromToRotation(
                Vector3.up,
                direction
            );

        Runner.Spawn(
            _bulletPrefab,
            muzzleConnection.position,
            bulletRotation,
            Object.InputAuthority,
            (runner, obj) =>
            {
                obj.GetComponent<NetworkBullet>().Init(
                    _bulletSpeed,
                    _bulletLifetime,
                    Object.InputAuthority,
                    damage,
                    shotId
                );
            }
        );
    }

    // Sniper.
    private void FireSniper(int shotId)
    {
        Vector2 origin = muzzleConnection.position;
        Vector2 direction = muzzleConnection.right.normalized;
        float finalDamage = GetFinalBulletDamage();

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            origin,
            direction,
            sniperRange
        );

        HashSet<DummyEnemy> damagedEnemies =
            new HashSet<DummyEnemy>();

        foreach (RaycastHit2D hit in hits)
        {
            DummyEnemy enemy =
                hit.collider.GetComponentInParent<DummyEnemy>();

            if (enemy == null)
                continue;

            if (!damagedEnemies.Add(enemy))
                continue;

            if (enemy.CurrentHealth > 0 && finalDamage > 0f)
            {
                enemy.TakeDamage(
                    Object.InputAuthority,
                    finalDamage
                );

                RegisterCowboyHit(shotId);
            }

            Debug.Log(
                "SNIPER HIT: " + enemy.name +
                " | Damage: " + finalDamage
            );
        }

        Vector2 beamEnd =
            origin + direction * sniperRange;

        RPC_ShowSniperBeam(
            origin,
            beamEnd,
            sniperBeamWidth,
            sniperBeamDuration
        );

        CurrentClip--;

        Debug.Log(
            "SNIPER FIRED: Ammo " +
            CurrentClip + "/" + maxClipSize
        );
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_ShowSniperBeam(
        Vector3 start,
        Vector3 end,
        float width,
        float duration)
    {
        if (sniperBeamLine == null)
            CreateSniperBeamRenderer();

        if (sniperBeamLine == null)
            return;

        sniperBeamLine.SetPosition(0, start);
        sniperBeamLine.SetPosition(1, end);

        sniperBeamLine.startWidth = width;
        sniperBeamLine.endWidth = width;

        activeBeamDuration = Mathf.Max(0.01f, duration);
        sniperBeamTimer = activeBeamDuration;

        sniperBeamLine.startColor = Color.white;
        sniperBeamLine.endColor = Color.white;

        sniperBeamLine.enabled = true;
    }

    private void RegisterCowboyHit(int shotId)
    {
        ClassAbilityController controller =
            GetComponentInParent<ClassAbilityController>();

        if (controller != null)
            controller.RegisterCowboyShotHit(shotId);
    }

    private void OnDestroy()
    {
        if (sniperBeamObject != null)
            Destroy(sniperBeamObject);

        if (sniperBeamMaterial != null)
            Destroy(sniperBeamMaterial);
    }

    public float FireRate
    {
        set { _fireRate = value; }
        get { return _fireRate; }
    }

    public int Ammo => CurrentClip;
}
