using Fusion;
using UnityEngine;

public enum LobbyGameState
{
    Waiting,
    Countdown,
    Playing
}

public class LobbyManager : NetworkBehaviour, IPlayerJoined, IPlayerLeft
{
    [Header("Countdown Settings")]
    [SerializeField] private float baseCountdown = 5f;
    [SerializeField] private float extraTimePerUnreadyPlayer = 5f;

    // Stores each player's ready status.
    [Networked, Capacity(4)]
    public NetworkDictionary<PlayerRef, NetworkBool> PlayerReadiness => default;

    // Shared lobby state.
    [Networked]
    public LobbyGameState CurrentState { get; set; }

    // Shared countdown timer.
    [Networked]
    public TickTimer CountdownTimer { get; set; }
    public bool IsSpawned { get; private set; }

    public bool HasSpawned { get; private set; }

    public override void Spawned()
    {
        IsSpawned = true;

        // Only the Host initializes the shared lobby.
        if (!Object.HasStateAuthority)
            return;

        CurrentState = LobbyGameState.Waiting;
        CountdownTimer = TickTimer.None;

        // Register players who are already connected.
        foreach (PlayerRef player in Runner.ActivePlayers)
        {
            if (!PlayerReadiness.ContainsKey(player))
            {
                // Host is automatically ready.
                PlayerReadiness.Set(
                    player,
                    player == Runner.LocalPlayer
                );
            }
        }

        Debug.Log("Lobby initialized.");
    }

    // Called when a player joins the session.
    public void PlayerJoined(PlayerRef player)
    {
        if (!Object.HasStateAuthority)
            return;

        if (CurrentState != LobbyGameState.Waiting)
            return;

        // Host is automatically ready. Everyone else starts unready.
        PlayerReadiness.Set(
            player,
            player == Runner.LocalPlayer
        );

        Debug.Log("Lobby registered player: " + player);
    }

    // Called when a player leaves the session.
    public void PlayerLeft(PlayerRef player)
    {
        if (!Object.HasStateAuthority)
            return;

        PlayerReadiness.Remove(player);

        Debug.Log("Lobby removed player: " + player);
    }

    // Called by a joining player when they press Ready.
    public void SetLocalReady(bool isReady)
    {
        if (CurrentState != LobbyGameState.Waiting)
            return;

        // Host is automatically ready.
        if (Object.HasStateAuthority)
            return;

        RPC_SetReady(isReady);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_SetReady(bool isReady, RpcInfo info = default)
    {
        if (CurrentState != LobbyGameState.Waiting)
            return;

        PlayerRef requestingPlayer = info.Source;

        // Prevent the host from changing their automatic ready status.
        if (requestingPlayer == Runner.LocalPlayer)
            return;

        if (!PlayerReadiness.ContainsKey(requestingPlayer))
            return;

        PlayerReadiness.Set(requestingPlayer, isReady);

        Debug.Log(requestingPlayer + " ready status: " + isReady);
    }

    // Called by the Host when they press Start Game.
    public void StartGameCountdown()
    {
        if (!Object.HasStateAuthority)
            return;

        if (CurrentState != LobbyGameState.Waiting)
            return;

        int unreadyPlayers = GetUnreadyPlayerCount();

        float countdownDuration =
            baseCountdown +
            (extraTimePerUnreadyPlayer * unreadyPlayers);

        CurrentState = LobbyGameState.Countdown;

        CountdownTimer = TickTimer.CreateFromSeconds(
            Runner,
            countdownDuration
        );

        Debug.Log(
            "Game starting in " + countdownDuration + " seconds."
        );
    }

    // Count players who have not readied up.
    public int GetUnreadyPlayerCount()
    {
        int count = 0;

        foreach (PlayerRef player in Runner.ActivePlayers)
        {
            if (!PlayerReadiness.TryGet(player, out NetworkBool isReady))
            {
                count++;
            }
            else if (!isReady)
            {
                count++;
            }
        }

        return count;
    }

    // Check an individual player's ready status.
    public bool IsPlayerReady(PlayerRef player)
    {
        return PlayerReadiness.TryGet(
            player,
            out NetworkBool isReady
        ) && isReady;
    }

    // Get the countdown time for displaying it in the UI later.
    public float GetCountdownRemaining()
    {
        if (CurrentState != LobbyGameState.Countdown)
            return 0f;

        return CountdownTimer.RemainingTime(Runner) ?? 0f;
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        // Transition into gameplay when the countdown finishes.
        if (CurrentState == LobbyGameState.Countdown &&
            CountdownTimer.Expired(Runner))
        {
            CurrentState = LobbyGameState.Playing;
            CountdownTimer = TickTimer.None;

            Debug.Log("GAME STARTED!");
        }
    }
}