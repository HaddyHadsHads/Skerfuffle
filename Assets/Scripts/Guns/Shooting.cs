using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;

public class Shooting : MonoBehaviour
{
    [FormerlySerializedAs("_Bulletprefab")]
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private float _bulletSpeed = 3f;
    [SerializeField] private float _fireRate = 0.2f;     // seconds between shots
    [SerializeField] private float _bulletLifetime = 3f; // seconds before bullet is destroyed

    private bool _fireContinuously;
    private float _nextFireTime;

    void Update()
    {
        if (_fireContinuously && Time.time >= _nextFireTime)
        {
            FireBullet();
            _nextFireTime = Time.time + _fireRate;
        }
    }

    private void FireBullet()
    {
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
    }

    // Called by PlayerInput (Send Messages) for an action named "Fire"
    private void OnAttack(InputValue inputValue)
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        _fireContinuously = inputValue.isPressed;
    }
}
