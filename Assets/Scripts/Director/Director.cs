using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.InputSystem;

// Controls the overall flow and progression of the application through different stages.
// This singleton class manages stage transitions, user input for skipping, and ensures
// proper sequencing of content.
public class Director : MonoBehaviour
{
    public List<Stage> Stages;
    public static Director Instance;

    public int CurrentStage;
    public int StartStage;
    
    public InputActionAsset InputAction;

    private ScriptManager scriptManager;
    private InputAction skipAction;

    public void Awake()
    {
        // Ensure only one Director exists
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            scriptManager = gameObject.GetComponentInChildren<ScriptManager>();
        }
    }

    public void Start()
    {
        // Setup input handling for stage skipping
        Assert.IsNotNull(InputAction);
        skipAction = InputAction.FindAction("Skip");
        skipAction.Enable();
        skipAction.performed += SkipActionOnPerformed;
        
        Reset(StartStage);
        AdvanceStage(CurrentStage);
    }
    
    public void AdvanceStage(int advanceFrom)
    {
        if (CurrentStage != advanceFrom)
        {
            Debug.Log("Skipped!");
            return;
        }
        
        if (CurrentStage >= 0) Stages[CurrentStage].EndStage();
        
        if (CurrentStage <= Stages.Count - 1)
        {
            CurrentStage++;
            scriptManager.SetStageID(CurrentStage);
            Stages[CurrentStage].StartStage();
        }
    }
    
    public void AdvanceStage(string stageName)
    {
        var stage = Stages.FindIndex(s => s.StageName == stageName);
        if (stage < 0) return;
        Debug.Log($"Advancing to stage {stageName} from {CurrentStage.ToString()}. New stage index: {stage.ToString()}");
        AdvanceStage(stage);
    }

    private void Reset(int stage = -1)
    {
        CurrentStage = stage;
    }

    // Immediately advances to the next stage, stopping any current scripts
    public void SkipAhead()
    {
        scriptManager.Stop();
        AdvanceStage(CurrentStage);
    }

    // Handles user input for skipping to next stage
    private void SkipActionOnPerformed(InputAction.CallbackContext obj)
    {
        if (CurrentStage >= Stages.Count - 1) return;
        SkipAhead();
    }
}
