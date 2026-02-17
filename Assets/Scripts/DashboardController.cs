using UnityEngine;

public class DashboardController : MonoBehaviour
{
    public AxialProfileGenerator profile;

    [Header("Operating Conditions (from sliders)")]
    [Tooltip("Inlet temperature (°C)")]
    public float inletTemp;      // °C
    [Tooltip("Feed flow rate (L/min)")]
    public float flowRate;       // L/min
    [Tooltip("Operating pressure (bar)")]
    public float pressure;       // bar
    [Tooltip("H₂/CO₂ molar ratio (-)")]
    public float h2coRatio;
    [Tooltip("Cooling jacket temperature (°C)")]
    public float coolingTemp;

    public void OnInletTempChanged(float v)
    {
        inletTemp = v;
        UpdateProcess();
    }

    public void OnFlowRateChanged(float v)
    {
        flowRate = v;
        UpdateProcess();
    }

    public void OnPressureChanged(float v)
    {
        pressure = v;
        UpdateProcess();
    }

    public void OnH2CORatioChanged(float v)
    {
        h2coRatio = v;
        UpdateProcess();
    }

    public void OnCoolingTemp (float v)
    {
        coolingTemp = v;
        UpdateProcess();
    }
    void UpdateProcess()
    {
        if (profile == null) return;

        // Forward inputs ONLY
        profile.Tin = inletTemp;
        profile.flowRate_Lmin = flowRate;
        profile.pressure_bar = pressure;
        profile.h2co2Ratio = h2coRatio;

        // Chemistry + energy handled elsewhere
        profile.GenerateProfiles();
    }
}
