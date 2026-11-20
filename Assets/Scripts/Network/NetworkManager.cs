
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;

public class NetworkManager : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private int gameSceneBuildIndex = 2;

    [Header("Room Settings")]
    [SerializeField] private int maxPlayers = 4;

    private NetworkRunner runner;

    public string CurrentRoomCode { get; private set; }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    public async void HostGame()
    {
        if (runner != null) return;

        // Generate a six-character room code.
        CurrentRoomCode = GenerateRoomCode();

        await StartSession(GameMode.Host, CurrentRoomCode);
    }

    public async void JoinGame(string roomCode)
    {
        if (runner != null) return;

        CurrentRoomCode = roomCode.Trim().ToUpper();

        await StartSession(GameMode.Client, CurrentRoomCode);
    }

    private async Task StartSession(GameMode mode, string roomCode)
    {
        runner = gameObject.AddComponent<NetworkRunner>();
        runner.ProvideInput = true;

        NetworkSceneManagerDefault sceneManager =
            gameObject.AddComponent<NetworkSceneManagerDefault>();

        var result = await runner.StartGame(new StartGameArgs
        {
            GameMode = mode,
            SessionName = roomCode,
            PlayerCount = maxPlayers,
            Scene = SceneRef.FromIndex(gameSceneBuildIndex),
            SceneManager = sceneManager
        });

        if (result.Ok)
        {
            Debug.Log("Successfully connected to room: " + roomCode);
        }
        else
        {
            Debug.LogError("Failed to connect: " + result.ShutdownReason);
            Destroy(runner);
            runner = null;
        }
    }

    private string GenerateRoomCode()
    {
        const string characters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        string code = "";

        for (int i = 0; i < 6; i++)
        {
            code += characters[Random.Range(0, characters.Length)];
        }

        return code;
    }
}
