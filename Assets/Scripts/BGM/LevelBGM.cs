using UnityEngine;

public class LobbyBGM : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LobbyManager lobbyManager;
    [SerializeField] private AudioSource bgm;

    private void Update()
    {
        if (!lobbyManager.IsSpawned)
        return;

        bool shouldPlay = lobbyManager.CurrentState == LobbyGameState.Playing;

        if (shouldPlay && !bgm.isPlaying)
            bgm.Play();
        else if (!shouldPlay && bgm.isPlaying)
            bgm.Stop();
    }
}