using UnityEngine;


public class LevelMusic : MonoBehaviour
{
    [SerializeField] private MusicPlaylist playlist;
    [SerializeField] private bool playOnStart = true;

    private void Start()
    {
        if (playOnStart) Play();
    }

    public void Play() => AudioManager.PlayMusic(playlist);
}
