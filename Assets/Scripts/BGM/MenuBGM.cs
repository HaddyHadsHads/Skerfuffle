using UnityEngine;

public class enuBGM : MonoBehaviour
{
    [SerializeField] private AudioSource bgm;

    private void Start()
    {
        bgm.loop = true;
        bgm.Play();
    }
}