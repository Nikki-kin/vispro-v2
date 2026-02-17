using UnityEngine;
using TMPro;

public class ProcessStatusPanelUI : MonoBehaviour
{
    [Header("Axial Profile Reference")]
    public AxialProfileGenerator profile;

    [Header("UI Text References")]
    public TextMeshProUGUI reactorStatusText;
    public TextMeshProUGUI temperatureText;
    public TextMeshProUGUI co2ConversionText;
    public TextMeshProUGUI ch4Text;
    public TextMeshProUGUI efficiencyText;
    public TextMeshProUGUI runtimeText;
    public SimulationParameters sim;

    float runtimeSeconds;

    void Update()
    {
        if (sim == null) return;

        switch (sim.reactorState)
        {
            case SimulationParameters.ReactorState.Idle:
                reactorStatusText.text = "Idle";
                break;

            case SimulationParameters.ReactorState.Running:
                reactorStatusText.text = "Operating";
                break;

            case SimulationParameters.ReactorState.Warning:
                reactorStatusText.text = "WARNING";
                break;
        }

        if (sim.energySolver != null)
        {
        temperatureText.text =
        sim.energySolver.Tout.ToString("0.0") + " °C";
        }
        else
        {
        temperatureText.text = "-- °C";
        }
        co2ConversionText.text =
        (sim.axialGenerator.Xco2_out * 100f).ToString("0.0") + " %";
        ch4Text.text =
        (sim.axialGenerator.CH4_out * 100f).ToString("0.0") + " %";
        efficiencyText.text = sim.efficiency.ToString("0.0") + " %";
        runtimeText.text = sim.runtimeSeconds.ToString("0.00") + " s";
    }
}

