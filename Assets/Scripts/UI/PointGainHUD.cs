
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PointGainHUD : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text totalPointsText;
    [SerializeField] private TMP_Text pointGainText;
    [SerializeField] private Image pointTierImage;

    [Header("Point Tier Images")]
    [SerializeField] private Sprite lowPointsSprite;
    [SerializeField] private Sprite mediumPointsSprite;
    [SerializeField] private Sprite highPointsSprite;

    [Header("Point Thresholds")]
    [SerializeField] private int mediumThreshold = 100;
    [SerializeField] private int highThreshold = 500;

    [Header("Display")]
    [SerializeField] private float displayDuration = 1.5f;

    private Coroutine displayCoroutine;

    private void Awake()
    {
        if (pointGainText != null)
            pointGainText.text = "";
    }

    public void UpdatePoints(int points)
    {
        if (totalPointsText != null)
            totalPointsText.text = points.ToString();

        if (pointTierImage == null)
            return;

        if (points >= highThreshold)
            pointTierImage.sprite = highPointsSprite;
        else if (points >= mediumThreshold)
            pointTierImage.sprite = mediumPointsSprite;
        else
            pointTierImage.sprite = lowPointsSprite;
    }

    public void ShowPoints(int amount)
    {
        if (pointGainText == null || amount <= 0)
            return;

        pointGainText.text = "+" + amount;

        if (displayCoroutine != null)
            StopCoroutine(displayCoroutine);

        displayCoroutine = StartCoroutine(ClearAfterDelay());
    }

    private IEnumerator ClearAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);

        pointGainText.text = "";
        displayCoroutine = null;
    }
}
