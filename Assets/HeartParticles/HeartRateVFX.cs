using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.VFX;

public class HeartRateVFX : MonoBehaviour
{
    public UnityAction HeartBeat;

    [SerializeField] private VisualEffect vfxGraph;
    [SerializeField] private string HeartRateVariable;
    [SerializeField] private float BPM;
    private float heartLerpValue, timeBetweenBeats;
    
    private void OnValidate()
    {
        vfxGraph ??= GetComponent<VisualEffect>();
    }

    private void Update()
    {
        UpdateHeartRateVariables();
        UpdateHeartRate();
    }

    private void UpdateHeartRate()
    {
        if (!vfxGraph.HasFloat(HeartRateVariable)) return;

        vfxGraph.SetFloat(HeartRateVariable, heartLerpValue);
    }

    private float heartTimer = 0;
    private void UpdateHeartRateVariables()
    {
        timeBetweenBeats = 60f / BPM;
        heartTimer += Time.deltaTime;
        if (heartTimer > timeBetweenBeats)
        {
            heartTimer = 0;
            vfxGraph.SendEvent("HeartBeat");
        }

        heartLerpValue = heartTimer / timeBetweenBeats;
    }
}