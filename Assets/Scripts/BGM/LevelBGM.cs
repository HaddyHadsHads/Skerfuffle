using UnityEngine;

public class LobbyBGM : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LobbyManager lobbyManager;
    [SerializeField] private AudioSource bgm;

    private void Update()
    {
        if (lobbyManager.CurrentState == LobbyGameState.Playing)
        {
            if (!bgm.isPlaying)
                bgm.Play();
        }
        else
        {
            if (bgm.isPlaying)
                bgm.Stop();
        }
    }
}
