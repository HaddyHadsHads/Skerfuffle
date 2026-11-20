
using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Lobby,
    Starting,
    Playing
}

public class NetworkManager : MonoBehaviour, INetworkRunnerCallbacks
{
    [Header("Scene Settings")]
    [SerializeField] private int gameSceneBuildIndex = 2;

    [Header("Room Settings")]
    [SerializeField] private int maxPlayers = 4;

    private NetworkRunner runner;

    private HashSet<PlayerRef> connectedPlayers = new HashSet<PlayerRef>();

    public string CurrentRoomCode { get; private set; }

    public GameState CurrentGameState { get; private set; }

    public int ConnectedPlayerCount => connectedPlayers.Count;

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    public async void HostGame()
    {
        if (runner != null) return;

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

        // Register networking callbacks.
        runner.AddCallbacks(this);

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
            CurrentGameState = GameState.Lobby;

            Debug.Log("Successfully connected to room: " + roomCode);
            Debug.Log("Current Game State: " + CurrentGameState);
        }
        else
        {
            Debug.LogError("Failed to connect: " + result.ShutdownReason);

            Destroy(runner);
            runner = null;
        }
    }

    // Called whenever a player joins.
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        connectedPlayers.Add(player);

        Debug.Log("Player joined: " + player);
        Debug.Log("Total players connected: " + ConnectedPlayerCount);
    }

    // Called whenever a player leaves.
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        connectedPlayers.Remove(player);

        Debug.Log("Player left: " + player);
        Debug.Log("Total players connected: " + ConnectedPlayerCount);
    }

    private string GenerateRoomCode()
    {
        const string characters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        string code = "";

        for (int i = 0; i < 6; i++)
        {
            code += characters[UnityEngine.Random.Range(0, characters.Length)];
        }

        return code;
    }

    // Required Fusion callbacks (currently unused).

    public void OnInput(NetworkRunner runner, NetworkInput input) { }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }

    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }

    public void OnConnectedToServer(NetworkRunner runner) { }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }

    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }

    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }

    public void OnSceneLoadDone(NetworkRunner runner) { }

    public void OnSceneLoadStart(NetworkRunner runner) { }

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
}
