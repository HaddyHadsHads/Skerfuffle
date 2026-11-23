using TMPro;
using UnityEngine;

public class RoomCodeDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text roomCodeText;

    private void OnEnable()
    {
        UpdateRoomCode();
    }

    private void Update()
    {
        UpdateRoomCode();
    }

    private void UpdateRoomCode()
    {
        if (roomCodeText == null)
            return;

        NetworkManager networkManager = FindObjectOfType<NetworkManager>();

        if (networkManager == null)
            return;

        string newCode = networkManager.CurrentRoomCode;

        if (roomCodeText.text != newCode)
        {
            roomCodeText.text = newCode;
        }
    }
}