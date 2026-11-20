
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LobbyManager lobbyManager;
    [SerializeField] private NetworkManager networkManager;

    [Header("Main Button")]
    [SerializeField] private Button mainButton;
    [SerializeField] private TMP_Text mainButtonText;

    [Header("Leave Button")]
    [SerializeField] private Button leaveButton;

    private void Start()
    {
        if (networkManager == null)
            networkManager = FindObjectOfType<NetworkManager>();

        mainButton.onClick.AddListener(OnMainButtonClicked);
        leaveButton.onClick.AddListener(OnLeaveButtonClicked);
    }

    private void Update()
    {
        if (lobbyManager == null || lobbyManager.Runner == null)
            return;

        UpdateMainButton();
    }

    private void UpdateMainButton()
    {
        bool isHost = lobbyManager.Runner.IsServer;

        switch (lobbyManager.CurrentState)
        {
            case LobbyGameState.Waiting:

                mainButton.interactable = true;

                if (isHost)
                {
                    mainButtonText.text = "START GAME";
                }
                else
                {
                    bool isReady = lobbyManager.IsPlayerReady(
                        lobbyManager.Runner.LocalPlayer
                    );

                    mainButtonText.text = isReady ? "UNREADY" : "READY UP";
                }

                break;

            case LobbyGameState.Countdown:

                mainButton.interactable = false;

                int remainingTime = Mathf.CeilToInt(
                    lobbyManager.GetCountdownRemaining()
                );

                mainButtonText.text = "STARTING IN " + remainingTime;

                break;

            case LobbyGameState.Playing:

                mainButton.interactable = false;
                mainButtonText.text = "GAME STARTED";

                break;
        }
    }

    private void OnMainButtonClicked()
    {
        if (lobbyManager == null)
            return;

        if (lobbyManager.CurrentState != LobbyGameState.Waiting)
            return;

        if (lobbyManager.Runner.IsServer)
        {
            lobbyManager.StartGameCountdown();
        }
        else
        {
            bool isReady = lobbyManager.IsPlayerReady(
                lobbyManager.Runner.LocalPlayer
            );

            lobbyManager.SetLocalReady(!isReady);
        }
    }

    private void OnLeaveButtonClicked()
    {
        if (networkManager != null)
        {
            networkManager.LeaveGame();
        }
    }

    private void OnDestroy()
    {
        if (mainButton != null)
            mainButton.onClick.RemoveListener(OnMainButtonClicked);

        if (leaveButton != null)
            leaveButton.onClick.RemoveListener(OnLeaveButtonClicked);
    }
}
