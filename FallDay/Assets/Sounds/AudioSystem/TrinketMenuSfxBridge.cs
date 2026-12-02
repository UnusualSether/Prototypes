using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class TrinketMenuSfxBridge : MonoBehaviour
{
    [Header("Sons")]
    [SerializeField] private string equipId = "trinket_equip";
    [SerializeField] private string unequipId = "trinket_unequip";
    [SerializeField] private string equipFailId = "trinket_equip_fail";
    [SerializeField] private string unlockId = "trinket_unlock";
    [SerializeField] private string unlockFailId = "trinket_unlock_fail";

    [Header("Nomes dos elementos")]
    [SerializeField] private string toggleName = "trinket_toggle";
    [SerializeField] private string buyButtonName = "buy_button";

    [SerializeField] private bool debugLog = false;

    private MenuTrinketEquipping menu;
    private VisualElement root;
    private float retryTimer;

    private bool pending;
    private bool pendingIsBuy;
    private int pendingFrame;
    private int countBefore;
    private double coinsBefore;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Hook();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unhook();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Unhook();
        Hook();
    }

    private void Hook()
    {
        if (root != null) return;

        menu = FindFirstObjectByType<MenuTrinketEquipping>();
        if (menu == null || menu.doc == null) return;

        root = menu.doc.rootVisualElement;
        if (root == null) return;

        root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        if (debugLog) Debug.Log("[TrinketMenuSfx] menu de trinkets encontrado", this);
    }

    private void Unhook()
    {
        root?.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        root = null;
        menu = null;
        pending = false;
    }

    private void Update()
    {
    
        if (root != null && menu == null) Unhook();

        if (root == null)
        {
            retryTimer += Time.unscaledDeltaTime;
            if (retryTimer >= 1f)
            {
                retryTimer = 0f;
                Hook();
            }
        }
    }

   
    private void OnClick(ClickEvent evt)
    {
        if (pending) return;

        for (var ve = evt.target as VisualElement; ve != null && ve != root; ve = ve.parent)
        {
            bool isToggle = !string.IsNullOrEmpty(toggleName) &&
                            string.Equals(ve.name, toggleName, System.StringComparison.OrdinalIgnoreCase);
            bool isBuy = !string.IsNullOrEmpty(buyButtonName) &&
                         string.Equals(ve.name, buyButtonName, System.StringComparison.OrdinalIgnoreCase);

            if (!isToggle && !isBuy) continue;

            pending = true;
            pendingIsBuy = isBuy;
            pendingFrame = Time.frameCount + 1; 
            countBefore = GlobalTrinketHolder.player_chosen_trinkets.Count;
            coinsBefore = MoneyHolder.total_soft_currency.total;
            return;
        }
    }

    private void LateUpdate()
    {
        if (!pending || Time.frameCount < pendingFrame) return;
        pending = false;

        string id;

        if (pendingIsBuy)
        {
            double coinsNow = MoneyHolder.total_soft_currency.total;
            bool bought = coinsNow < coinsBefore;
            id = bought ? unlockId : unlockFailId;
            if (debugLog) Debug.Log($"[TrinketMenuSfx] compra: moedas {coinsBefore} -> {coinsNow} ({(bought ? "desbloqueou" : "falhou")})", this);
        }
        else
        {
            int countNow = GlobalTrinketHolder.player_chosen_trinkets.Count;
            if (countNow > countBefore) id = equipId;
            else if (countNow < countBefore) id = unequipId;
            else id = equipFailId;

            if (debugLog) Debug.Log($"[TrinketMenuSfx] trinkets equipados {countBefore} -> {countNow}", this);
        }

        if (!string.IsNullOrEmpty(id)) AudioManager.Play(id);
    }
}