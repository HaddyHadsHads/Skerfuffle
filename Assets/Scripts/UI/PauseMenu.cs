
using UnityEngine;

public class PauseMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LobbyManager lobbyManager;
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject readyUpButton;
    [SerializeField] private GameObject pauseButton;
    public static bool IsPaused { get; private set; }

    private bool isPaused;

    private void Start()
    {
        isPaused = false;
        IsPaused = false;
        UpdateUI();
    }

    private void Update()
    {
        if (lobbyManager == null ||
            lobbyManager.Object == null ||
            !lobbyManager.Object.IsValid)
            return;

        // Escape only opens the pause menu during gameplay.
        if (lobbyManager.CurrentState == LobbyGameState.Playing && !WeaponSelectionUI.IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }

        UpdateUI();
    }

    public void TogglePause()
    {
        if (lobbyManager == null)
            return;

        // Don't allow pausing before the game starts.
        if (lobbyManager.CurrentState != LobbyGameState.Playing)
            return;

        isPaused = !isPaused;
        IsPaused = isPaused;

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (lobbyManager == null ||
            lobbyManager.Object == null ||
            !lobbyManager.Object.IsValid)
            return;

        bool isPlaying =
            lobbyManager.CurrentState == LobbyGameState.Playing;

        menuPanel.SetActive(!isPlaying || isPaused);
        readyUpButton.SetActive(!isPlaying);
        pauseButton.SetActive(isPlaying);

    // Lobby menu is visible before the game starts.
    // During gameplay, it is only visible when paused.
    menuPanel.SetActive(!isPlaying || isPaused);

        // Ready Up is only available in the lobby.
        readyUpButton.SetActive(!isPlaying);

        // Pause button only appears during gameplay.
        pauseButton.SetActive(isPlaying);
    }
}
