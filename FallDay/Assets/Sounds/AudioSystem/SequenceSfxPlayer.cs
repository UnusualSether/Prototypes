using System.Collections.Generic;
using UnityEngine;


public class SequenceSfxPlayer : MonoBehaviour
{
    public static SequenceSfxPlayer Instance { get; private set; }

    [SerializeField] private SequenceSfxMap map;
    [Tooltip("Mostra no Console qual item")]
    [SerializeField] private bool debugLog = false;

    private string lastItemId;
    private int lastItemFrame = -1;
    private string lastCompleteContext;
    private int lastCompleteFrame = -1;
    private readonly HashSet<string> warned = new HashSet<string>();

    private void OnEnable()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[SequenceSfx] Já existe outro SequenceSfxPlayer ativo.", this);
            return;
        }

        Instance = this;

        // Se o mapa assume os sons, os sons antigos do AudioManager ficam desligados (evita som duplo)
        AudioManager.LegacyConnectSfxEnabled = map == null || !map.replaceLegacyConnectSound;
        AudioManager.LegacyCompleteSfxEnabled = map == null || !map.replaceLegacyCompleteSound;
    }

    private void OnDisable()
    {
        if (Instance != this) return;
        Instance = null;
        AudioManager.LegacyConnectSfxEnabled = true;
        AudioManager.LegacyCompleteSfxEnabled = true;
    }

    public void PlayItem(string itemId)
    {
        if (map == null || string.IsNullOrEmpty(itemId)) return;

        // Mesma chamada repetida no mesmo frame (por dois caminhos diferentes): ignora
        if (itemId == lastItemId && Time.frameCount == lastItemFrame) return;
        lastItemId = itemId;
        lastItemFrame = Time.frameCount;

        var entry = map.GetItem(itemId);
        if (entry == null || entry.clips == null || entry.clips.Length == 0)
        {
            if (warned.Add(itemId))
                Debug.LogWarning($"[SequenceSfx] Item '{itemId}' sem som no mapa (confira o Id).", map);
            return;
        }

        if (debugLog) Debug.Log($"[SequenceSfx] seleção: '{itemId}'", this);
        AudioManager.PlayEntry(entry, "item:" + itemId);
    }

    public void PlayComplete(string context)
    {
        if (map == null) return;

        if (context == lastCompleteContext && Time.frameCount == lastCompleteFrame) return;
        lastCompleteContext = context;
        lastCompleteFrame = Time.frameCount;

        var entry = map.GetComplete(context);
        if (entry == null || entry.clips == null || entry.clips.Length == 0)
        {
            if (debugLog) Debug.Log($"[SequenceSfx] conclusão '{context}' sem som no mapa.", this);
            return;
        }

        if (debugLog) Debug.Log($"[SequenceSfx] conclusão: '{context ?? "padrão"}'", this);
        AudioManager.PlayEntry(entry, "complete:" + context);
    }
}

public static class SequenceSfx
{
    public static void ItemSelected(object item)
    {
        var player = SequenceSfxPlayer.Instance;
        if (player != null) player.PlayItem(IdOf(item));
    }

    public static void Completed(string context = null)
    {
        var player = SequenceSfxPlayer.Instance;
        if (player != null) player.PlayComplete(context);
    }

    private static string IdOf(object item)
    {
        if (item == null) return null;
        if (item is UnityEngine.Object obj) return obj.name; 
        return item.ToString();                               
    }
}