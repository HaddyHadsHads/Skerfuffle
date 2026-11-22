
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;

public class Shooting : MonoBehaviour
{
    [FormerlySerializedAs("_Bulletprefab")]
    [SerializeField] private GameObject _bulletPrefab;

    [SerializeField] private float _bulletSpeed = 3f;
    [SerializeField] private float _fireRate = 0.2f;
    [SerializeField] private float _bulletLifetime = 3f;

    private bool _fireContinuously;
    private float _nextFireTime;

    private LobbyManager lobbyManager;

    private void Start()
    {
        lobbyManager = FindObjectOfType<LobbyManager>();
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
    }

    private void FireBullet()
    {
        GameObject bullet = Instantiate(
            _bulletPrefab,
            transform.position,
            transform.rotation
        );

        if (bullet.TryGetComponent(out Rigidbody2D rb))
        {
            rb.linearVelocity = _bulletSpeed * transform.up;
        }
        else
        {
            Debug.LogWarning("Bullet prefab is missing a Rigidbody2D!", bullet);
        }

        Destroy(bullet, _bulletLifetime);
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
