using UnityEngine;
using TMPro;

public class MainMenuUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_InputField roomCodeInput;

    public void HostGame()
    {
        if (NetworkManager.Instance == null)
        {
            Debug.LogError("NetworkManager instance not found!");
            return;
        }

        NetworkManager.Instance.HostGame();
    }

    public void JoinGame()
    {
        if (NetworkManager.Instance == null)
        {
            Debug.LogError("NetworkManager instance not found!");
            return;
        }

        string roomCode = roomCodeInput.text.Trim().ToUpper();

        if (string.IsNullOrEmpty(roomCode))
        {
            Debug.LogWarning("Please enter a room code.");
            return;
        }

        NetworkManager.Instance.JoinGame(roomCode);
    }
}
