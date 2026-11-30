
using Fusion;
using UnityEngine;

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

    [Header("Weapon Connections")]
    [SerializeField] private Transform muzzleConnection;

    // Networked ammunition and timers.
    [Networked]
    private int CurrentClip { get; set; }

    [Networked]
    private TickTimer ReloadTimer { get; set; }

    [Networked]
    private TickTimer FireCooldown { get; set; }

    // Tracks previous buttons to detect individual button presses.
    private NetworkButtons previousButtons;

    private LobbyManager lobbyManager;

    private PlayerHealth playerHealth;

    public override void Spawned()
    {
        lobbyManager = FindFirstObjectByType<LobbyManager>();
        playerHealth = GetComponent<PlayerHealth>();

        // Only the State Authority initializes ammunition.
        if (HasStateAuthority)
        {
            CurrentClip = maxClipSize;
            ReloadTimer = TickTimer.None;
            FireCooldown = TickTimer.None;
        }
    }

    public override void FixedUpdateNetwork()
    {
        // Only the host processes shooting.
        if (!HasStateAuthority)
            return;

        if (playerHealth != null && playerHealth.IsDowned)
            return;
            
        if (!GetInput(out NetworkInputData inputData))
            return;

        // Check which buttons were newly pressed this tick.
        NetworkButtons pressedButtons =
            inputData.Buttons.GetPressed(previousButtons);

        previousButtons = inputData.Buttons;

        // Prevent shooting during the lobby or countdown.
        if (lobbyManager == null)
            lobbyManager = FindFirstObjectByType<LobbyManager>();

        if (lobbyManager == null ||
            lobbyManager.CurrentState != LobbyGameState.Playing)
            return;

        // Finish reloading when the timer expires.
        if (ReloadTimer.Expired(Runner))
        {
            CurrentClip = maxClipSize;
            ReloadTimer = TickTimer.None;

            Debug.Log($"Reload complete: {CurrentClip}/{maxClipSize}");
        }

        // Manual reload: only trigger once per button press.
        if (pressedButtons.IsSet((int)PlayerButtons.Reload))
        {
            StartReload();
        }

        // Don't shoot while reloading.
        if (ReloadTimer.IsRunning)
            return;

        // Automatic reload when the magazine is empty.
        if (CurrentClip <= 0)
        {
            StartReload();
            return;
        }

        // Hold left-click to fire continuously.
        if (inputData.Buttons.IsSet((int)PlayerButtons.Attack))
        {
            if (FireCooldown.ExpiredOrNotRunning(Runner))
            {
                FireBullet();

                FireCooldown =
                    TickTimer.CreateFromSeconds(Runner, _fireRate);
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

    private void FireBullet()
    {
        if (_bulletPrefab == null || muzzleConnection == null)
        {
            Debug.LogError("Bullet prefab or muzzle connection is missing!");
            return;
        }

        float speed = _bulletSpeed;
        float lifetime = _bulletLifetime;

        Quaternion bulletRotation =
            Quaternion.FromToRotation(
                Vector3.up,
                muzzleConnection.right
            );

        // Host spawns the bullet for the player who fired it.
        Runner.Spawn(
            _bulletPrefab,
            muzzleConnection.position,
            bulletRotation,
            Object.InputAuthority,
            (runner, obj) =>
            {
                obj.GetComponent<NetworkBullet>().Init(
                    speed,
                    lifetime,
                    Object.InputAuthority
                );
            }
        );

        CurrentClip--;

        Debug.Log($"Fired: {CurrentClip}/{maxClipSize}");
    }

    public float FireRate
    {
        set { _fireRate = value; }
        get { return _fireRate; }
    }

    public int Ammo => CurrentClip;
}
