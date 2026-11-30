
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WeaponSelectionUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject selectionPanel;

    [Header("Weapon Options")]
    [SerializeField] private Button[] optionButtons;
    [SerializeField] private TMP_Text[] weaponNames;
    [SerializeField] private Image[] weaponThumbnails;
    [SerializeField] private TMP_Text[] passiveDescriptions;

    public static bool IsOpen { get; private set; }

    private Action<int> selectionCallback;
    private bool hasSelected;

    private void Awake()
    {
        for (int i = 0; i < optionButtons.Length; i++)
        {
            int optionIndex = i;

            optionButtons[i].onClick.AddListener(
                () => SelectOption(optionIndex)
            );
        }

        CloseSelection();
    }

    public void DisplayOptions(
        CacheWeaponData[] weapons,
        CachePassiveData[] passives,
        Action<int> onSelected)
    {
        if (weapons == null || passives == null ||
            weapons.Length < 3 || passives.Length < 3)
            return;

        if (weaponNames.Length < 3 ||
            weaponThumbnails.Length < 3 ||
            passiveDescriptions.Length < 3)
            return;

        for (int i = 0; i < 3; i++)
        {
            weaponNames[i].text = weapons[i].weaponName;
            weaponThumbnails[i].sprite = weapons[i].weaponThumbnail;
            passiveDescriptions[i].text =
                passives[i].passiveName + "\n" +
                passives[i].description;
        }

        selectionCallback = onSelected;
        OpenSelection();
    }

    public void OpenSelection()
    {
        if (selectionPanel == null)
            return;

        hasSelected = false;
        selectionPanel.SetActive(true);
        IsOpen = true;
    }

    public void CloseSelection()
    {
        if (selectionPanel != null)
            selectionPanel.SetActive(false);

        IsOpen = false;
        selectionCallback = null;
    }

    private void SelectOption(int index)
    {
        if (!IsOpen || hasSelected)
            return;

        if (index < 0 || index >= 3)
            return;

        hasSelected = true;

        Action<int> callback = selectionCallback;

        CloseSelection();

        callback?.Invoke(index);
    }

    private void OnDisable()
    {
        IsOpen = false;
        selectionCallback = null;
    }
}
