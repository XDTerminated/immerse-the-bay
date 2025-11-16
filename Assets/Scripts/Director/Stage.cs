using System;
using UnityEngine.Events;

// Represents a single stage in the sequence.
[Serializable]
public class Stage
{
    public string StageName;
    
    public UnityEvent OnStart;
    public UnityEvent OnFinish;
    
    // The director calls this when the stage begins.
    public void StartStage()
    {
        OnStart?.Invoke();
    }
    
    // The director calls this just before switching to the next stage. 
    public void EndStage()
    {
        OnFinish?.Invoke();
    }
}
