using System;
using UnityEngine;
using TMPro;
using UnityEngine.Assertions;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Manages the UI overlay system for the spectator view.
public class OverlayController : MonoBehaviour
{
    public TMP_Text SectionLabel;
    public TMP_Text TimeLabel;
    
    public GameObject ConfirmRestartPanel;
    public GameObject ConfirmExitPanel;
    public GameObject CreditsPanel;
    public GameObject SettingsPanel;
    public GameObject ShortcutsPanel;
    
    public InputActionAsset InputAction;
    
    private InputAction confirm;
    private InputAction dataAction;
    private InputAction creditsAction;
    private InputAction restartAction;
    private InputAction exitAction;
    private InputAction skipAction;
    private InputAction settingsAction;
    private InputAction shortcutsAction;
    
    private float timer;
    private TimeSpan span;

    private void Start()
    {
        SetStageDisplay("Introduction");
        timer = 0;
        
        Assert.IsNotNull(InputAction);
        
        confirm = InputAction.FindAction("Confirm");
        confirm.Enable();
        confirm.performed += ConfirmActionOnPerformed;
        
        dataAction = InputAction.FindAction("Data");
        dataAction.Enable();
        
        creditsAction = InputAction.FindAction("Credits");
        creditsAction.Enable();
        creditsAction.performed += CreditActionOnPerformed;
        
        restartAction = InputAction.FindAction("Restart");
        restartAction.Enable();
        restartAction.performed += RestartActionOnPerformed;
        
        exitAction = InputAction.FindAction("Exit");
        exitAction.Enable();
        exitAction.performed += ExitActionOnPerformed;
        
        settingsAction = InputAction.FindAction("Settings");
        settingsAction.Enable();
        settingsAction.performed += SettingsActionOnPerformed;
        
        shortcutsAction = InputAction.FindAction("Shortcuts");
        shortcutsAction.Enable();
        shortcutsAction.performed += ShortcutsActionOnPerformed;
        
    }

    private void Update()
    {
        timer += Time.deltaTime;
        span = TimeSpan.FromSeconds(timer);
        TimeLabel.text = "<size=20><color=#22ACDD>Time:</color></size>\n" + span.ToString(@"h\:mm\:ss");
    }

    public void SetStageDisplay(string stage)
    {
        SectionLabel.text = "<size=20><color=#22ACDD>Section:</color></size>\n" + stage;
    }

    private void RestartActionOnPerformed(InputAction.CallbackContext obj)
    {
        RestartButton();
    }

    public void RestartButton()
    {
        CloseAllOtherPanels(ConfirmRestartPanel);
        ConfirmRestartPanel.SetActive(!ConfirmRestartPanel.activeSelf);
    }

    public void ConfirmRestart()
    {
        SceneManager.LoadScene(0);
    }

    public void CancelRestart()
    {
        // Turn off restart confirmation panel
        ConfirmRestartPanel.SetActive(false);
    }

    private void SettingsActionOnPerformed(InputAction.CallbackContext obj)
    {
        SettingsButton();
    }
    
    public void SettingsButton()
    {
        CloseAllOtherPanels(SettingsPanel);
        SettingsPanel.SetActive(!SettingsPanel.activeSelf);
    }
    
    private void ExitActionOnPerformed(InputAction.CallbackContext obj)
    {
        ExitButton();
    }

    public void ExitButton()
    {
        CloseAllOtherPanels(ConfirmExitPanel);
        ConfirmExitPanel.SetActive(!ConfirmExitPanel.activeSelf);
    }

    public void ConfirmExit()
    {
        Application.Quit();
    }

    public void CancelExit()
    {
        ConfirmExitPanel.SetActive(false);
    }

    private void CreditActionOnPerformed(InputAction.CallbackContext obj)
    {
        CreditsButton();
    }
    
    public void CreditsButton()
    {
        CloseAllOtherPanels(CreditsPanel);
        CreditsPanel.SetActive(!CreditsPanel.activeSelf);
    }

    private void ShortcutsActionOnPerformed(InputAction.CallbackContext obj)
    {
        ShortcutsButton();
    }
    
    public void ShortcutsButton()
    {
        CloseAllOtherPanels(ShortcutsPanel);
        ShortcutsPanel.SetActive(!ShortcutsPanel.activeSelf);
    }
    
    private void ConfirmActionOnPerformed(InputAction.CallbackContext obj)
    {
        // Confirm restart or exit depending on which panel is active using keyboard shortcut
        if(ConfirmRestartPanel.activeSelf) ConfirmRestart();
        else if(ConfirmExitPanel.activeSelf) ConfirmExit();
    }
    
    private void CloseAllOtherPanels(GameObject panel)
    {
        switch (panel.name)
        {
            case "Restart Confirm":
                ConfirmExitPanel.SetActive(false);
                CreditsPanel.SetActive(false);
                SettingsPanel.SetActive(false);
                ShortcutsPanel.SetActive(false);
                break;
            case "Exit Confirm":
                ConfirmRestartPanel.SetActive(false);
                CreditsPanel.SetActive(false);
                SettingsPanel.SetActive(false);
                ShortcutsPanel.SetActive(false);
                break;
            case "Credits Panel":
                ConfirmRestartPanel.SetActive(false);
                ConfirmExitPanel.SetActive(false);
                SettingsPanel.SetActive(false);
                ShortcutsPanel.SetActive(false);
                break;
            case "Settings Panel":
                ConfirmRestartPanel.SetActive(false);
                ConfirmExitPanel.SetActive(false);
                CreditsPanel.SetActive(false);
                ShortcutsPanel.SetActive(false);
                break;
            case "Shortcuts Panel":
                ConfirmRestartPanel.SetActive(false);
                ConfirmExitPanel.SetActive(false);
                CreditsPanel.SetActive(false);
                SettingsPanel.SetActive(false);
                break;
        }
    }
}
