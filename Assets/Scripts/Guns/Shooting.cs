
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;
using System.Collections;

public class Shooting : MonoBehaviour
{
    [FormerlySerializedAs("_Bulletprefab")]

    [Header("Bullet")]
    [SerializeField] private GameObject _bulletPrefab;

    [SerializeField] private float _bulletSpeed = 3f;
    [SerializeField] private float _fireRate = 0.2f;
    [SerializeField] private float _bulletLifetime = 3f;

    [Header("Ammo")]
    [SerializeField] private int maxClipSize = 12;
    [SerializeField] private float reloadTime = 1.5f;
    private int currentClip;
    private bool isReloading;

    private bool _fireContinuously;
    private float _nextFireTime;

    private LobbyManager lobbyManager;

    private void Start()
    {
        lobbyManager = FindObjectOfType<LobbyManager>();
        currentClip = maxClipSize;
    }

    private void Update()
    {
        if (lobbyManager == null ||
            lobbyManager.CurrentState != LobbyGameState.Playing)
        {
            _fireContinuously = false;
            return;
        }

        if (_fireContinuously && Time.time >= _nextFireTime)
        {
            FireBullet();
            _nextFireTime = Time.time + _fireRate;
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            Reload();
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

        GameObject bullet = Instantiate(_bulletPrefab, transform.position, transform.rotation);

        if (bullet.TryGetComponent(out Rigidbody2D rb))
        {
            rb.linearVelocity = _bulletSpeed * transform.up;
        }
        else
        {
            Debug.LogWarning("Bullet prefab is missing a Rigidbody2D!", bullet);
        }

        Destroy(bullet, _bulletLifetime);
        currentClip--;

        Debug.Log($"Clip: {currentClip}/{maxClipSize}, Reloading: {isReloading}");
    }

    private void OnAttack(InputValue inputValue)
    {
        if (lobbyManager == null ||
            lobbyManager.CurrentState != LobbyGameState.Playing)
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

    public float FireRate{
        set {_fireRate = value;}
        get {return _fireRate;}
    }
}
