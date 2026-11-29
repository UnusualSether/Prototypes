using UnityEngine;


[RequireComponent(typeof(Collider2D))]
public class MusicZone : MonoBehaviour
{
    [SerializeField] private MusicPlaylist playlist;
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private bool restoreOnExit = true;

    private MusicPlaylist previous;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;

        if (AudioManager.CurrentPlaylist != playlist)
            previous = AudioManager.CurrentPlaylist;

        AudioManager.PlayMusic(playlist);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag) || !restoreOnExit) return;

       
        if (previous != null && AudioManager.CurrentPlaylist == playlist)
            AudioManager.PlayMusic(previous);
    }
}
