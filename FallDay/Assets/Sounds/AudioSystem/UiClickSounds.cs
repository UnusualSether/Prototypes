using UnityEngine;
using UnityEngine.UIElements;

public class UiClickSounds : MonoBehaviour
{
    [SerializeField] private UIDocument document;
    [SerializeField] private string clickId = "ui_click";
    [SerializeField] private string slideId = "ui_slide";
    [SerializeField] private bool debugLog = false;

    private const string SfxClassPrefix = "sfx-";
    private const string TabHeaderClass = "unity-tab__header";

    private VisualElement root;
    private float ignoreUntil;

    private void OnEnable()
    {
        root = document.rootVisualElement;

        ignoreUntil = Time.unscaledTime + 0.5f;

        root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        root.RegisterCallback<ChangeEvent<float>>(OnSlide, TrickleDown.TrickleDown);
    }

    private void OnDisable()
    {
        if (root == null) return;
        root.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        root.UnregisterCallback<ChangeEvent<float>>(OnSlide, TrickleDown.TrickleDown);
    }

    private void OnClick(ClickEvent evt)
    {
        var target = evt.target as VisualElement;

       
        for (var ve = target; ve != null && ve != root; ve = ve.parent)
        {
            if (ve.ClassListContains("no-click-sound"))
            {
                if (debugLog) Debug.Log($"[UiClickSounds] '{target.name}' bloqueado por no-click-sound (em '{ve.name}').", this);//IA Teste
                return;
            }

            string custom = FindCustomId(ve);
            if (custom != null)
            {
                Fire(custom, target);
                return;
            }

            if (ve is Button || ve is Toggle || ve.ClassListContains("click-sound") || ve.ClassListContains(TabHeaderClass))
            {
                Fire(clickId, target);
                return;
            }
        }

        if (debugLog)
            Debug.Log($"[UiClickSounds] clique em '{target?.name}' sem som: não é botão, toggle, aba, nem tem a classe click-sound.", this);//IA Teste
    }

    private void OnSlide(ChangeEvent<float> evt)
    {
        if (string.IsNullOrEmpty(slideId) || Time.unscaledTime < ignoreUntil) return;
        if (!(evt.target is Slider)) return;

        for (var ve = evt.target as VisualElement; ve != null && ve != root; ve = ve.parent)
        {
           
            if (ve is Scroller || ve.ClassListContains("no-click-sound")) return;
        }

        AudioManager.Play(slideId);
    }

    private void Fire(string id, VisualElement target)
    {
        if (debugLog) Debug.Log($"[UiClickSounds] clique em '{target?.name}' -> toca '{id}'.", this);
        AudioManager.Play(id);
    }

    private static string FindCustomId(VisualElement ve)
    {
        foreach (var cls in ve.GetClasses())
        {
            if (cls.Length > SfxClassPrefix.Length && cls.StartsWith(SfxClassPrefix))
                return cls.Substring(SfxClassPrefix.Length);
        }
        return null;
    }
}