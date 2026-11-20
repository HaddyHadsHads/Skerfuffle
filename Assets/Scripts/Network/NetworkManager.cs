using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

public struct NetworkInputData : INetworkInput
{
    public Vector2 MoveDirection;
}

public class NetworkManager : MonoBehaviour, INetworkRunnerCallbacks
{
    [Header("Scene Settings")]
    [SerializeField] private int gameSceneBuildIndex = 2;

    [Header("Room Settings")]
    [SerializeField] private int maxPlayers = 4;

    [Header("Lobby UI")]
    [SerializeField] private TMP_Text roomCodeText;

    private NetworkRunner runner;

    public string CurrentRoomCode { get; private set; }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    public async void HostGame()
    {
        if (runner != null) return;

        CurrentRoomCode = GenerateRoomCode();

        if (roomCodeText != null)
            roomCodeText.text = CurrentRoomCode;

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

        // Register this script to receive Fusion callbacks.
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
            code += characters[UnityEngine.Random.Range(0, characters.Length)];
        }

        return code;
    }

    // Collect local player movement input.
    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        Vector2 moveDirection = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        ).normalized;

        NetworkInputData inputData = new NetworkInputData
        {
            MoveDirection = moveDirection
        };

        input.Set(inputData);
    }

    // Required Fusion callbacks.
    // PlayerSpawner already handles player spawning and despawning.

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }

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

    public void OnSceneLoadDone(NetworkRunner runner) { }

    public void OnSceneLoadStart(NetworkRunner runner) { }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }

    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
}