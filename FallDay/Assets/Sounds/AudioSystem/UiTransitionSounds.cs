using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;


public class UiTransitionSounds : MonoBehaviour
{
    [SerializeField] private UIDocument document;

    [Header("Sons da placa")]
    [Tooltip("Toca ao apertar um botão que abre ou troca o conteúdo da placa.")]
    [SerializeField] private string raiseId = "slab_up";
    [Tooltip("Toca ao apertar o botão que fecha a placa.")]
    [SerializeField] private string lowerId = "slab_down";

    [Header("Botões")]
    [SerializeField] private string[] openButtonNames;
    [SerializeField] private string[] closeButtonNames;

    [SerializeField] private bool debugLog = false;

    private readonly List<Button> openButtons = new List<Button>();
    private readonly List<Button> closeButtons = new List<Button>();
    private bool hooked;
    private float retryTimer;

    private void OnEnable() => TryHook();

    private void OnDisable()
    {
        foreach (var button in openButtons) button?.UnregisterCallback<ClickEvent>(OnOpenClick);
        foreach (var button in closeButtons) button?.UnregisterCallback<ClickEvent>(OnCloseClick);
        openButtons.Clear();
        closeButtons.Clear();
        hooked = false;
    }

    private void Update()
    {
        
        if (hooked) return;

        retryTimer += Time.unscaledDeltaTime;
        if (retryTimer >= 0.5f)
        {
            retryTimer = 0f;
            TryHook();
        }
    }

    private void TryHook()
    {
        if (hooked || document == null) return;

        var root = document.rootVisualElement;
        if (root == null) return;

        string[] openNames = HasNames(openButtonNames)
            ? openButtonNames
            : new[] { UINames.OpenConfig, UINames.OpenSound, UINames.OpenEvents };
        string[] closeNames = HasNames(closeButtonNames)
            ? closeButtonNames
            : new[] { UINames.CloseMenu };

        foreach (var name in openNames)
        {
            var button = root.Q<Button>(name);
            if (button == null) continue;
            button.RegisterCallback<ClickEvent>(OnOpenClick);
            openButtons.Add(button);
        }

        foreach (var name in closeNames)
        {
            var button = root.Q<Button>(name);
            if (button == null) continue;
            button.RegisterCallback<ClickEvent>(OnCloseClick);
            closeButtons.Add(button);
        }

       
        hooked = openButtons.Count + closeButtons.Count > 0;

        if (debugLog && hooked)
            Debug.Log($"[UiTransitionSounds] ligado a {openButtons.Count} botão(ões) de abrir e {closeButtons.Count} de fechar", this);
    }

    private static bool HasNames(string[] names) => names != null && names.Length > 0;

    private void OnOpenClick(ClickEvent evt)
    {
        if (debugLog) Debug.Log($"[UiTransitionSounds] botão de abrir -> '{raiseId}'", this);
        PlayStone(raiseId);
    }

    private void OnCloseClick(ClickEvent evt)
    {
        if (debugLog) Debug.Log($"[UiTransitionSounds] botão de fechar -> '{lowerId}'", this);
        PlayStone(lowerId);
    }

    private static void PlayStone(string id)
    {
        if (!string.IsNullOrEmpty(id)) AudioManager.Play(id);
    }
}