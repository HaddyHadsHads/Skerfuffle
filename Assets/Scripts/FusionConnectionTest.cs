
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FusionConnectionTest : MonoBehaviour
{
    private NetworkRunner runner;

    private async void StartConnection(GameMode mode)
    {
        if (runner != null)
            return;

        runner = gameObject.AddComponent<NetworkRunner>();
        runner.ProvideInput = true;

        var sceneManager =
            gameObject.AddComponent<NetworkSceneManagerDefault>();

        var result = await runner.StartGame(new StartGameArgs
        {
            GameMode = mode,
            SessionName = "FusionTestRoom",
            PlayerCount = 4,
            Scene = SceneRef.FromIndex(
                SceneManager.GetActiveScene().buildIndex
            ),
            SceneManager = sceneManager
        });

        if (result.Ok)
        {
            Debug.Log("Successfully connected to Photon Fusion!");
            Debug.Log("Game Mode: " + mode);
        }
        else
        {
            Debug.LogError(
                "Failed to connect: " + result.ShutdownReason
            );
        }
    }

    private void OnGUI()
    {
        if (runner == null)
        {
            if (GUI.Button(new Rect(20, 20, 150, 40), "Start Host"))
            {
                StartConnection(GameMode.Host);
            }

            if (GUI.Button(new Rect(20, 70, 150, 40), "Join Game"))
            {
                StartConnection(GameMode.Client);
            }
        }
    }
}
