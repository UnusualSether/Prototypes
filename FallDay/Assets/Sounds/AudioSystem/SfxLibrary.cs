using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SfxEntry
{
    [Tooltip("Nome usado no código: AudioManager.Play(\"footstep\")")]
    public string id;

    [Tooltip("Se tiver mais de um clip, um é sorteado a cada vez (evita som repetitivo).")]
    public AudioClip[] clips;

    [Range(0f, 1f)] public float volume = 1f;

    [Range(0.5f, 2f)] public float minPitch = 0.95f;
    [Range(0.5f, 2f)] public float maxPitch = 1.05f;

    [Tooltip("0 = som 2D (UI, jogador). 1 = 3D, diminui com a distância (explosões, inimigos).")]
    [Range(0f, 1f)] public float spatialBlend = 0f;
    public float minDistance = 2f;
    public float maxDistance = 30f;

    [Tooltip("Tempo mínimo entre duas execuções do mesmo som. Evita estourar com 20 explosões no mesmo frame.")]
    public float cooldown = 0.04f;
}


[CreateAssetMenu(menuName = "Audio/Sfx Library", fileName = "NewSfxLibrary")]
public class SfxLibrary : ScriptableObject
{
    public List<SfxEntry> entries = new List<SfxEntry>();

    // Atalhos no menu ⋮ do Inspector: criam entradas já com os valores padrão certos
    // (o botão + da lista cria entradas zeradas, com volume 0).

    [ContextMenu("Adicionar entrada (valores padrão)")]
    private void AddDefaultEntry()
    {
        entries.Add(new SfxEntry { id = "novo_som" });
        MarkDirty();
    }

    [ContextMenu("Adicionar sons de gameplay (footstep, monster_attack, player_hurt, coin)")]
    private void AddGameplayEntries()
    {
        AddIfMissing(new SfxEntry { id = "footstep", cooldown = 0.1f, minPitch = 0.92f, maxPitch = 1.08f });
        AddIfMissing(new SfxEntry { id = "monster_attack", cooldown = 0.15f });
        AddIfMissing(new SfxEntry { id = "player_hurt", cooldown = 0.3f });
        AddIfMissing(new SfxEntry { id = "coin", cooldown = 0.05f, minPitch = 0.95f, maxPitch = 1.15f });
        MarkDirty();
    }

    [ContextMenu("Adicionar sons de inimigos, mortes e transições")]
    private void AddEnemyAndTransitionEntries()
    {
        AddIfMissing(new SfxEntry { id = "zombie_footstep", cooldown = 0.03f, spatialBlend = 1f, minDistance = 3f, maxDistance = 25f, minPitch = 0.9f, maxPitch = 1.1f });
        AddIfMissing(new SfxEntry { id = "zombie_death", cooldown = 0.05f, spatialBlend = 0.8f, minDistance = 3f, maxDistance = 30f });
        AddIfMissing(new SfxEntry { id = "player_death", cooldown = 0.5f });
        AddIfMissing(new SfxEntry { id = "transition_door", cooldown = 0.2f });
        AddIfMissing(new SfxEntry { id = "transition_stairs", cooldown = 0.2f });
        MarkDirty();
    }

    [ContextMenu("Adicionar sons básicos de UI (Click, Back, Confirm, ui_click, ui_slide)")]
    private void AddBasicUiEntries()
    {
        // Click, Back e Confirm são os nomes que os painéis do menu pedem (BottomSheetPanel, TrinkedPanel, LevelPanel, TutorialPanel)
        AddIfMissing(new SfxEntry { id = "Click" });
        AddIfMissing(new SfxEntry { id = "Back" });
        AddIfMissing(new SfxEntry { id = "Confirm" });
        AddIfMissing(new SfxEntry { id = "ui_click" });
        AddIfMissing(new SfxEntry { id = "ui_slide", cooldown = 0.08f });
        MarkDirty();
    }

    [ContextMenu("Adicionar sons do menu (placa e trinkets)")]
    private void AddMenuEntries()
    {
        // Cooldown curto: o som da pedra toca a cada clique, mesmo com apertos rápidos
        AddIfMissing(new SfxEntry { id = "slab_up", cooldown = 0.05f });
        AddIfMissing(new SfxEntry { id = "slab_down", cooldown = 0.05f });
        AddIfMissing(new SfxEntry { id = "trinket_equip" });
        AddIfMissing(new SfxEntry { id = "trinket_unequip" });
        AddIfMissing(new SfxEntry { id = "trinket_equip_fail" });
        AddIfMissing(new SfxEntry { id = "trinket_unlock" });
        AddIfMissing(new SfxEntry { id = "trinket_unlock_fail" });
        MarkDirty();
    }

    private void AddIfMissing(SfxEntry entry)
    {
        if (!entries.Exists(e => e != null && e.id == entry.id)) entries.Add(entry);
    }

    private void MarkDirty()
    {
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }
}