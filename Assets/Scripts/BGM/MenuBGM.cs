using UnityEngine;

public class enumBGM : MonoBehaviour
{
    [SerializeField] private AudioSource bgm;

    private void Start()
    {
        bgm.loop = true;
        bgm.Play();
    }
}