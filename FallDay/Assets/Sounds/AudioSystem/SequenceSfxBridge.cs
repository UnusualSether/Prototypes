using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class SequenceSfxBridge : MonoBehaviour
{
    [Tooltip("Mostra no Console o que o bridge detectou.")]
    [SerializeField] private bool debugLog = false;

    private GameHandler handler;
    private int prevCount;
    private string prevItem;
    private bool failedSinceStart;
    private bool buttonsMarked;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Hook();
    }

    private void Start() => Hook();

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unhook();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Hook();

    private void Hook()
    {
        Unhook();

        handler = FindFirstObjectByType<GameHandler>();
        prevCount = 0;
        prevItem = null;
        failedSinceStart = false;
        buttonsMarked = false;

        if (handler == null) return;

        handler.PieceConnected += OnPieceConnected;
        handler.FailedShot += OnFailedShot;
    }

    private void Unhook()
    {
        if (handler == null) return;
        handler.PieceConnected -= OnPieceConnected;
        handler.FailedShot -= OnFailedShot;
        handler = null;
    }

    private void OnPieceConnected()
    {
        var sequence = handler.readyBullets;
        if (sequence.Count == 0) return;

        string itemId = sequence[sequence.Count - 1];

        if (sequence.Count == 1) failedSinceStart = false;

        if (debugLog) Debug.Log($"[SequenceSfxBridge] seleção: '{itemId}' (peça {sequence.Count})", this);
        SequenceSfx.ItemSelected(itemId);
    }

    private void OnFailedShot()
    {
        failedSinceStart = true;
    }

    private void LateUpdate()
    {
        if (handler == null) return;

        MarkBulletButtons();

        var sequence = handler.readyBullets;
        int count = sequence.Count;

        
        if (prevCount > 0 && count == 0 && !failedSinceStart)
        {
            if (debugLog) Debug.Log($"[SequenceSfxBridge] sequência concluída: '{prevItem}'", this);
            SequenceSfx.Completed(prevItem);
        }

        prevCount = count;
        if (count > 0) prevItem = sequence[0];
    }

    
    private void MarkBulletButtons()
    {
        if (buttonsMarked) return;

        var buttons = handler.bulletButton;
        if (buttons == null || buttons.Length == 0) return;

        foreach (var button in buttons)
            button?.AddToClassList("no-click-sound");

        buttonsMarked = true;
    }
}