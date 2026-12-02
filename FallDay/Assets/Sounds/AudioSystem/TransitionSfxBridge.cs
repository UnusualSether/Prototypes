using System.Collections;
using BetterSceneManagement;
using UnityEngine;


public class TransitionSfxBridge : MonoBehaviour
{
    [Header("Início da transição (id da SfxLibrary)")]
    [SerializeField] private string doorId = "transition_door";
    [SerializeField] private string stairsId = "transition_stairs";
    [SerializeField] private string deathId = "";

    [Header("Revelar a nova cena (opcional)")]
    [Tooltip("Som quando a animação de saída (revelar a cena) começa. Vazio = sem som.")]
    [SerializeField] private string revealId = "";
    [Tooltip("O GeneralAnimator espera 1 segundo antes de revelar a cena. Mantenha igual.")]
    [SerializeField] private float revealDelaySeconds = 1f;

    [SerializeField] private bool debugLog = false;

    private void OnEnable()
    {
        BetterSceneManager.StartTransition += OnStartTransition;
        BetterSceneManager.DoneLoading += OnDoneLoading;

        if (debugLog) Debug.Log("[TransitionSfx] ativo: escutando BetterSceneManager.StartTransition", this);
    }

    private void OnDisable()
    {
        BetterSceneManager.StartTransition -= OnStartTransition;
        BetterSceneManager.DoneLoading -= OnDoneLoading;
    }

    private void OnStartTransition(AnimationType type)
    {
        string id = null;
        switch (type)
        {
            case AnimationType.Door: id = doorId; break;
            case AnimationType.Stairs: id = stairsId; break;
            case AnimationType.Death: id = deathId; break;
        }

        if (debugLog) Debug.Log($"[TransitionSfx] início da transição: {type} -> '{id}'", this);
        if (!string.IsNullOrEmpty(id)) AudioManager.Play(id);
    }

    // Teste: toca o som sem depender da transição (menu ⋮ do componente, com o jogo rodando).
    // Se tocar aqui e não tocar na transição real, o problema é o evento; se não tocar, é o id ou o clip.
    [ContextMenu("Testar: som da porta")]
    private void TestDoor() => AudioManager.Play(doorId);

    [ContextMenu("Testar: som das escadas")]
    private void TestStairs() => AudioManager.Play(stairsId);

    private void OnDoneLoading()
    {
        if (string.IsNullOrEmpty(revealId)) return;
        StartCoroutine(PlayRevealAfterDelay());
    }

    private IEnumerator PlayRevealAfterDelay()
    {
        yield return new WaitForSecondsRealtime(revealDelaySeconds);

        if (debugLog) Debug.Log($"[TransitionSfx] revelando a cena -> '{revealId}'", this);
        AudioManager.Play(revealId);
    }
}
