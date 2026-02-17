using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ResetSimulationUI : MonoBehaviour
{
    [Header("Sliders to Reset")]
    public Slider inletTemperature;
    public Slider coolingJacketTemp;
    public Slider feedFlowRate;
    public Slider pressure;
    public Slider h2co2Ratio;
    public Slider reactionRate;

    [Header("Texts")]
    public TextMeshProUGUI reactorStatusText;
    public TextMeshProUGUI pressureText;
    public TextMeshProUGUI efficiencyText;
    public TextMeshProUGUI runtimeText;

    [Header("Catalyst (DO NOT RESET)")]
    public TextMeshProUGUI catalystText;

    public MoleculeVisualizer visualizer;
    public SimulationParameters sim;


    public void ResetAll()
    {
        // --- RESET SLIDERS ---
        if (inletTemperature) inletTemperature.value = 0f;
        if (coolingJacketTemp) coolingJacketTemp.value = 0f;
        if (feedFlowRate) feedFlowRate.value = 0f;
        if (pressure) pressure.value = 0f;
        if (h2co2Ratio) h2co2Ratio.value = 0f;
        if (reactionRate) reactionRate.value = 0f;

        // --- RESET TEXTS ---
        if (reactorStatusText) reactorStatusText.text = "Idle";
        if (pressureText) pressureText.text = "0 bar";
        if (efficiencyText) efficiencyText.text = "0 %";
        if (runtimeText) runtimeText.text = "0 hrs";

        // --- CATALYST REMAINS SAME ---
        // catalystText is NOT touched

        // --- STOP SIMULATION IF RUNNING ---
        if (sim != null)
        {
            
            sim.simulationRunning = false;
            sim.reactorOperating = false;
            sim.runtimeHours = 0f;
        }
        if(visualizer)
            visualizer.ResetVisuals();

        Debug.Log("Simulation Reset Complete");
        Debug.Log($"[RESET] sim = {sim}, simRunning = {sim?.simulationRunning}");
    }
}
