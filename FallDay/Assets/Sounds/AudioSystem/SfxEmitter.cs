using UnityEngine;


public class SfxEmitter : MonoBehaviour
{
    [SerializeField] private string defaultId;

    public void Play(string id) => AudioManager.Play(id);                              // 2D
    public void PlayHere(string id) => AudioManager.PlayAt(id, transform.position);    // 3D 
    public void PlayDefault() => AudioManager.Play(defaultId);
}
