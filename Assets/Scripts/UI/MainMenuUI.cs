
using UnityEngine;
using TMPro;

public class MainMenuUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NetworkManager networkManager;
    [SerializeField] private TMP_InputField roomCodeInput;

    public void HostGame()
    {
        networkManager.HostGame();
    }

    public void JoinGame()
    {
        string roomCode = roomCodeInput.text.Trim().ToUpper();

        if (string.IsNullOrEmpty(roomCode))
        {
            Debug.LogWarning("Please enter a room code.");
            return;
        }

        networkManager.JoinGame(roomCode);
    }
}
