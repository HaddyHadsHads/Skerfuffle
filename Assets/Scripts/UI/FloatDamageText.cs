
using TMPro;
using UnityEngine;

public class FloatingDamageNumber : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float floatSpeed = 1.5f;
    [SerializeField] private float lifetime = 0.8f;

    private TMP_Text damageText;
    private float elapsed;
    private Color startingColor;

    private void Awake()
    {
        damageText = GetComponentInChildren<TMP_Text>();

        if (damageText != null)
            startingColor = damageText.color;
    }

    public void Initialize(float damage)
    {
        if (damageText == null)
            damageText = GetComponentInChildren<TMP_Text>();

        if (damageText != null)
        {
            damageText.text = Mathf.RoundToInt(damage).ToString();
            startingColor = damageText.color;
        }
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        transform.position += Vector3.up * floatSpeed * Time.deltaTime;

        float alpha = Mathf.Clamp01(1f - elapsed / lifetime);

        if (damageText != null)
        {
            Color color = startingColor;
            color.a = alpha;
            damageText.color = color;
        }

        if (elapsed >= lifetime)
            Destroy(gameObject);
    }
}
