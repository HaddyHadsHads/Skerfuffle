using System.Collections;
using Fusion;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// Photon Fusion 2 version (Shared Mode: the owning client has State Authority
// over its own player and does the shooting for it).
public class Shooting : NetworkBehaviour
{
    [Header("Bullet")]
    [FormerlySerializedAs("_Bulletprefab")]
    [SerializeField] private NetworkObject _bulletPrefab; // needs NetworkObject + NetworkBullet + NetworkTransform
    [SerializeField] private float _bulletSpeed = 3f;
    [SerializeField] private float _fireRate = 0.2f;
    [SerializeField] private float _bulletLifetime = 3f;

    [Header("Ammo")]
    [SerializeField] private int maxClipSize = 12;
    [SerializeField] private float reloadTime = 1.5f;

    [Header("Weapon Connections")]
    [SerializeField] private Transform muzzleConnection;

    private int currentClip;
    private bool isReloading;

    private bool _fireContinuously;
    private float _nextFireTime;

    private LobbyManager lobbyManager;
    private PlayerInput _playerInput;

    // Use Spawned() instead of Start() for anything that depends on network state.
    public override void Spawned()
    {
        currentClip = maxClipSize;
        lobbyManager = FindFirstObjectByType<LobbyManager>();

        // Only the local player's PlayerInput should be active. Remote copies
        // would otherwise compete for the keyboard/mouse and send input to the wrong player.
        _playerInput = GetComponent<PlayerInput>();
        if (_playerInput != null)
        {
            _playerInput.enabled = HasStateAuthority;
        }
    }

    private bool CanShoot()
    {
        if (lobbyManager == null)
        {
            lobbyManager = FindFirstObjectByType<LobbyManager>();
        }

        return lobbyManager != null && lobbyManager.CurrentState == LobbyGameState.Playing;
    }

    private void Update()
    {
        // Ignore everything unless this is the local player's own object.
        if (Object == null || !Object.IsValid || !HasStateAuthority) return;

        if (!CanShoot())
        {
            _fireContinuously = false;
            return;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            Reload();
        }

        if (_fireContinuously && Time.time >= _nextFireTime)
        {
            FireBullet();
            _nextFireTime = Time.time + _fireRate;
        }
    }

    public void Reload()
    {
        if (isReloading || currentClip == maxClipSize) return;
        StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        Debug.Log("Reloading...");

        yield return new WaitForSeconds(reloadTime);

        currentClip = maxClipSize;
        isReloading = false;
        Debug.Log($"Reload complete: {currentClip}/{maxClipSize}");
    }

    private void FireBullet()
    {
        if (isReloading) return;

        if (currentClip <= 0)
        {
            Debug.Log("Clip empty, auto-reloading");
            Reload();
            return;
        }

        // Copy to locals so the lambda doesn't capture 'this' fields mid-spawn.
        float speed = _bulletSpeed;
        float lifetime = _bulletLifetime;

        // Network spawn instead of Instantiate. onBeforeSpawned runs before the
        // bullet is replicated, so the settings are ready from the first tick.
        Quaternion bulletRotation =
        Quaternion.FromToRotation(
        Vector3.up,
        muzzleConnection.right
        );

        Runner.Spawn(
            _bulletPrefab,
            muzzleConnection.position,
            bulletRotation,
            Object.InputAuthority,
            (runner, obj) => obj.GetComponent<NetworkBullet>().Init(speed, lifetime)
        );

        currentClip--;
        Debug.Log($"Fired: {currentClip}/{maxClipSize}");
    }

    private void OnAttack(InputValue inputValue)
    {
        if (Object == null || !Object.IsValid || !HasStateAuthority) return;

        if (!CanShoot())
        {
            _fireContinuously = false;
            return;
        }

        if (inputValue.isPressed)
        {
            if (EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            _fireContinuously = true;
        }
        else
        {
            _fireContinuously = false;
        }
    }

    public float FireRate
    {
        set { _fireRate = value; }
        get { return _fireRate; }
    }
}