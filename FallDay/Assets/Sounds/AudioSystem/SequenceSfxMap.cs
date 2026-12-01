using System;
using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(menuName = "Audio/Sequence Sfx Map", fileName = "SequenceSfxMap")]
public class SequenceSfxMap : ScriptableObject
{
    [Header("Selecao de item")]
    [Tooltip("Um som por item. O campo Id de cada entrada é o id do item no jogo.")]
    public List<SfxEntry> itemSelect = new List<SfxEntry>();

    [Tooltip("Toca para itens que nao estao na lista. Sem clips = itens sem som ficam em silencio.")]
    public SfxEntry itemFallback = new SfxEntry { id = "fallback" };

    [Header("Conclusao da sequancia")]
    [Tooltip("Som de conclusao padrao.")]
    public SfxEntry completeDefault = new SfxEntry { id = "complete" };

    [Tooltip("Sons por contexto. Se nao achar, usa o padrao.")]
    public List<SfxEntry> completeByContext = new List<SfxEntry>();

    [Header("Sons antigos do AudioManager")]
    [Tooltip("Desliga o linkClick antigo ao conectar uma peça ")]
    public bool replaceLegacyConnectSound = true;

    [Tooltip("Desliga o shootSucess antigo  ")]
    public bool replaceLegacyCompleteSound = true;

    private Dictionary<string, SfxEntry> items;
    private Dictionary<string, SfxEntry> contexts;

    private void OnEnable() => Invalidate();
    private void OnValidate() => Invalidate();

    private void Invalidate()
    {
        items = null;
        contexts = null;
    }

    public bool HasItem(string itemId)
    {
        if (items == null) items = Build(itemSelect);
        return items.ContainsKey(itemId);
    }

    public SfxEntry GetItem(string itemId)
    {
        if (items == null) items = Build(itemSelect);
        return items.TryGetValue(itemId, out var entry) ? entry : itemFallback;
    }

    public SfxEntry GetComplete(string context)
    {
        if (!string.IsNullOrEmpty(context))
        {
            if (contexts == null) contexts = Build(completeByContext);
            if (contexts.TryGetValue(context, out var entry)) return entry;
        }
        return completeDefault;
    }

    private static Dictionary<string, SfxEntry> Build(List<SfxEntry> list)
    {
        var dict = new Dictionary<string, SfxEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in list)
        {
            if (e == null || string.IsNullOrEmpty(e.id)) continue;
            dict[e.id] = e;
        }
        return dict;
    }

    // ----------Atalho de criação para leigos ----------

    [ContextMenu("Criar os 5 itens iniciais")]
    private void CreateInitialItems()
    {
        string[] ids = { "bullet_1", "bullet_2", "bullet_3", "heal", "run" };
        foreach (var id in ids)
        {
            if (itemSelect.Exists(e => e != null && e.id == id)) continue;
            itemSelect.Add(new SfxEntry { id = id });
        }
        MarkDirty();
    }

    [ContextMenu("Adicionar item ")]
    private void AddItem()
    {
        itemSelect.Add(new SfxEntry { id = "novo_item" });
        MarkDirty();
    }

    [ContextMenu("Adicionar contexto de conclusao")]
    private void AddCompleteContext()
    {
        completeByContext.Add(new SfxEntry { id = "novo_contexto" });
        MarkDirty();
    }

    private void MarkDirty()
    {
        Invalidate();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}