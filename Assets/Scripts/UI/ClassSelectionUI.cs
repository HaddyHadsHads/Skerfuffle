
using Fusion;
using UnityEngine;
using UnityEngine.UI;

public class ClassSelectionUI : MonoBehaviour
{
    [Header("Lobby")]
    [SerializeField] private LobbyManager lobbyManager;

    [Header("Panels")]
    [SerializeField] private GameObject classSelectionPanel;

    [Header("Buttons")]
    [SerializeField] private Button chooseClassButton;
    [SerializeField] private Button cowboyButton;
    [SerializeField] private Button nurseButton;
    [SerializeField] private Button dynamicButton;
    [SerializeField] private Button engineerButton;

    private void Awake()
    {
        if (lobbyManager == null)
            lobbyManager = FindObjectOfType<LobbyManager>();

        // Start with the class-selection panel closed.
        classSelectionPanel.SetActive(false);

        chooseClassButton.onClick.AddListener(OpenClassSelection);

        cowboyButton.onClick.AddListener(
            () => SelectClass(PlayerClass.Cowboy));

        nurseButton.onClick.AddListener(
            () => SelectClass(PlayerClass.Nurse));

        dynamicButton.onClick.AddListener(
            () => SelectClass(PlayerClass.Dynamic));

        engineerButton.onClick.AddListener(
            () => SelectClass(PlayerClass.Engineer));
    }

    private void Update()
    {
        if (lobbyManager == null)
            lobbyManager = FindObjectOfType<LobbyManager>();

        if (lobbyManager == null || !lobbyManager.IsSpawned)
            return;

        if (lobbyManager == null || !lobbyManager.IsSpawned)
            return;

        bool canSelect = lobbyManager.CurrentState == LobbyGameState.Waiting;

        chooseClassButton.interactable = canSelect;

        cowboyButton.interactable = canSelect;
        nurseButton.interactable = canSelect;
        dynamicButton.interactable = canSelect;
        engineerButton.interactable = canSelect;

        // Close the selection panel when the countdown begins.
        if (!canSelect && classSelectionPanel.activeSelf)
            classSelectionPanel.SetActive(false);
    }

    public void OpenClassSelection()
    {
        if (lobbyManager == null || !lobbyManager.IsSpawned)
            return;

        if (lobbyManager.CurrentState != LobbyGameState.Waiting)
            return;

        classSelectionPanel.SetActive(true);
    }

    private void SelectClass(PlayerClass selectedClass)
    {
        if (lobbyManager == null || !lobbyManager.IsSpawned)
            return;

        if (lobbyManager.CurrentState != LobbyGameState.Waiting)
            return;

        NetworkRunner runner = FindObjectOfType<NetworkRunner>();

        if (runner == null)
        {
            Debug.LogError("Could not find NetworkRunner!");
            return;
        }

        if (!runner.TryGetPlayerObject(
            runner.LocalPlayer,
            out NetworkObject playerObject))
        {
            Debug.LogError("Could not find your local player object!");
            return;
        }

        Movement movement = playerObject.GetComponent<Movement>();

        if (movement == null)
        {
            Debug.LogError("Player object is missing Movement!");
            return;
        }

        if (movement.RequestClassSelection(selectedClass))
        {
            Debug.Log("Requested class selection: " + selectedClass);
            classSelectionPanel.SetActive(false);
        }
    }
}
