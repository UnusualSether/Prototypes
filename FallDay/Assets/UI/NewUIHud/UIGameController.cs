using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class UIGameController : MonoBehaviour
{
    [Header("Transições")]
    [Tooltip("Tempo de transição do painel.")]
    [SerializeField] private long closeDelayMs = 250;

    //botão de pause em jogo
    private Button _pauseButton;

    //botões do menu pause
    private Button _resumeButton;
    private Button _setting;
    private Button _quit;

    private Button _returnPause;

    //ScreenSet

    private VisualElement _pausePanel;

    private VisualElement _screenButton;
    private VisualElement _screenSetting;

    
    // se o jogador abrir de novo antes dele acontecer.
    private readonly Dictionary<VisualElement, IVisualElementScheduledItem> _timers =
        new Dictionary<VisualElement, IVisualElementScheduledItem>();

    void Start()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        BindElements(root);
        SetInitialState();
        RegisterCallbacks();


    }
    //
    void OnEnable()
    {
        ThreeDGameHandler.EncounterStarted += HidePauseButton;
        ThreeDGameHandler.EncounterEnded += ShowPauseButton;
    }

    void OnDisable()
    {
        ThreeDGameHandler.EncounterStarted -= HidePauseButton;
        ThreeDGameHandler.EncounterEnded -= ShowPauseButton;
    }

    private void HidePauseButton()
    {
        _pauseButton.style.display = DisplayStyle.Flex;
    }

    private void ShowPauseButton()
    {
        _pauseButton.style.display = DisplayStyle.None;
    }
    //
    #region Setup - Busca dos elementos visuais (bind com a UXML)
    private void BindElements(VisualElement root)
    {
        _pauseButton = root.Q<Button>("PauseButton");


        _pausePanel = root.Q<VisualElement>("PausePanel");

        _screenButton = root.Q<VisualElement>("ScreenButton");

        _resumeButton = root.Q<Button>("ReturnGame");
        _setting = root.Q<Button>("Setting");
        //sair do jogo
        _quit = root.Q<Button>("Quit");

        //retornar para o pause 
        _screenSetting = root.Q<VisualElement>("ScreenSetting");
        _returnPause = root.Q<Button>("ReturnPause");

    }
    #endregion
    #region Setup - Estado inicial da UI
    private void SetInitialState()
    {
        // Pause fechado, submenu de áudio fechado e menu principal do pause pronto
        SetVisibleInstant(_pausePanel, false, "pause_panel_on", "pause_panel_off");
        SetVisibleInstant(_screenSetting, false, "screen_setting_on", "screen_setting_off");
        SetVisibleInstant(_screenButton, true, "screen_button_on", "screen_button_off");
    }
    #endregion



    #region Setup - Registro de callbacks de clique
    private void RegisterCallbacks()
    {
        //Abrir e fechar pause
        _pauseButton.RegisterCallback<ClickEvent>(OnPauseButtonClicker);
        _resumeButton.RegisterCallback<ClickEvent>(Return);

        //sair do jogo
        _quit.RegisterCallback<ClickEvent>(QuitGame);


        //PauseSetting
        _setting.RegisterCallback<ClickEvent>(OnSettingButtonClicker);
        _returnPause.RegisterCallback<ClickEvent>(ReturnPause);

        
    }
    #endregion

    #region Helpers de mostrar/esconder (fade por classe USS + display por código)

    
    private void ShowElement(VisualElement ve, string onClass, string offClass)
    {
        CancelPending(ve);
        ve.style.display = DisplayStyle.Flex;

        _timers[ve] = ve.schedule.Execute(() =>
        {
            ve.RemoveFromClassList(offClass);
            ve.AddToClassList(onClass);
        });
    }

    private void HideElement(VisualElement ve, string onClass, string offClass)
    {
        CancelPending(ve);
        ve.RemoveFromClassList(onClass);
        ve.AddToClassList(offClass);

        _timers[ve] = ve.schedule.Execute(() => ve.style.display = DisplayStyle.None).StartingIn(closeDelayMs);
    }

    private void SetVisibleInstant(VisualElement ve, bool visible, string onClass, string offClass)
    {
        CancelPending(ve);
        ve.RemoveFromClassList(visible ? offClass : onClass);
        ve.AddToClassList(visible ? onClass : offClass);
        ve.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void CancelPending(VisualElement ve)
    {
        if (_timers.TryGetValue(ve, out var timer))
        {
            timer.Pause();
            _timers.Remove(ve);
        }
    }

    #endregion

    

    #region Janela pause
    
    private void OnPauseButtonClicker(ClickEvent evt)
    {
        
        SetVisibleInstant(_screenSetting, false, "screen_setting_on", "screen_setting_off");
        SetVisibleInstant(_screenButton, true, "screen_button_on", "screen_button_off");

        ShowElement(_pausePanel, "pause_panel_on", "pause_panel_off");
        Time.timeScale = 0.0000000000001f;

    }

    // Dispara a animação de saída da janela pause 
    private void Return(ClickEvent evnt)
    {
        Time.timeScale = 1;
        HideElement(_pausePanel, "pause_panel_on", "pause_panel_off");

    }
    #endregion


    #region Setting menu
    private void OnSettingButtonClicker(ClickEvent evt)
    {
        ShowElement(_screenSetting, "screen_setting_on", "screen_setting_off");
        HideElement(_screenButton, "screen_button_on", "screen_button_off");
    }

    
    private void ReturnPause(ClickEvent evnt)
    {
        ShowElement(_screenButton, "screen_button_on", "screen_button_off");
        HideElement(_screenSetting, "screen_setting_on", "screen_setting_off");
    }
    #endregion






    
    private void QuitGame(ClickEvent evt)
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("Levels/MainMenu");
    }

}
