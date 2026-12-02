using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class UiSoundOverride
{
    [Tooltip("Nome do botão no UI Builder (campo Name do elemento). Maiúsculas e minúsculas não importam.")]
    public string elementName;

    [Tooltip("Id do som a tocar (lista do UISoundManager ou SfxLibrary). Vazio = esse botão fica sem som.")]
    public string soundId;
}

[CreateAssetMenu(menuName = "Audio/UI Sound Overrides", fileName = "UiSoundOverrides")]
public class UiSoundOverrides : ScriptableObject
{
    public List<UiSoundOverride> overrides = new List<UiSoundOverride>();

    private Dictionary<string, string> lookup;

    private void OnEnable() => lookup = null;
    private void OnValidate() => lookup = null;

    public bool TryGet(string elementName, out string soundId)
    {
        soundId = null;
        if (string.IsNullOrEmpty(elementName)) return false;

        if (lookup == null)
        {
            lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var o in overrides)
            {
                if (o != null && !string.IsNullOrEmpty(o.elementName))
                    lookup[o.elementName] = o.soundId;
            }
        }

        return lookup.TryGetValue(elementName, out soundId);
    }
}