
using TMPro;
using UnityEngine;

public class RoomCodeDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text roomCodeText;

    private void Start()
    {
        NetworkManager networkManager = FindObjectOfType<NetworkManager>();

        if (networkManager == null)
        {
            Debug.LogError("NetworkManager could not be found!");
            return;
        }

        roomCodeText.text = networkManager.CurrentRoomCode;
    }
}
