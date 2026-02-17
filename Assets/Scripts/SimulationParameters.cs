using UnityEngine;

public class SimulationParameters : MonoBehaviour
{
    [Header("Reactor Parameters")]
    public float inletTemp;          // 0 – 600 °C
    public float coolingTemp;        // 0 – 350 °C
    public float flowRate;           // 0 – 100 L/min  // 0 – 100 %
    public float pressure;           // 0 – 50 bar
    public float h2coRatio;          // 0 – 6

    [Header("Process Status Outputs")]
    public bool reactorOperating;
    public float efficiency;         // %
    public float runtimeHours;       // hrs

    public float runtimeSeconds;

    public bool simulationRunning = false;

    [Header("Process Status UI")]
    public TMPro.TextMeshProUGUI temperatureText;
    public TMPro.TextMeshProUGUI co2ConversionText;
    public TMPro.TextMeshProUGUI ch4ConcentrationText;

    [Header("Graph References")]
    public TemperatureGraphController temperatureGraph;
    public CO2ConversionGraphController co2ConversionGraph;
    public CH4ConcentrationGraphController ch4Graph;
    public AxialProfileGenerator axialGenerator;
    public EnergyBalanceSolver energySolver;


    [Header("Thermal Visualization")]
    public Thermal.ThermalReactorController thermalController;

    [Header("Transparent Visualization")]
    public TransparentReactorController transparentController;

    public enum ReactorState
    {
        Idle,
        Running,
        Warning
    }

    public ReactorState reactorState;

    public enum ViewMode
    {
        Transparent,
        Thermal
    }

    public ViewMode currentView = ViewMode.Transparent;


    // ==============================
    // CALLED BY SLIDERS
    // ==============================
    public void SetParameter(string name, float value)
    {
        switch (name)
        {
            case "InletTemp":
            inletTemp = value;

            if (axialGenerator != null)
                axialGenerator.Tin = value;

            if (thermalController != null)
                thermalController.InletTemperature_C = value;

            if (transparentController != null)
                transparentController.SetInletTemperature(value);


            break;

            case "FlowRate":
            flowRate = value;

            if (axialGenerator != null)
                axialGenerator.flowRate_Lmin = value;

            if (thermalController != null)
                thermalController.FeedFlowRate_kgph = value * 0.75f;

            if (transparentController != null)
                transparentController.SetFlowRate(value);

            break;
            case "Pressure":
                pressure = value;
                if (axialGenerator!= null)
                    axialGenerator.pressure_bar = value;
                if (transparentController != null)
                    transparentController.SetPressure(value);
                if (thermalController != null)
                    thermalController.Pressure_bar = value;
                break;
            case "H2CORatio":
                h2coRatio = value;

                if (axialGenerator != null)
                    axialGenerator.h2co2Ratio = value;

                if (thermalController != null)
                    thermalController.H2_CO2_Ratio = value;

                if (transparentController != null)
                    transparentController.SetH2CORatio(value);
                break;
            case "CoolingTemp":
                coolingTemp = value;

                if (energySolver != null)
                    energySolver.TinOil = value;

                if (thermalController != null)
                    thermalController.CoolantTemperature_C = value;

                if (transparentController != null)
                    transparentController.SetCoolingTemperature(value);
                break;
        }

        CalculateReactorOperating();
        CalculateEfficiency();
        if (simulationRunning)
        {
            UpdateAllGraphs();
        }


        //UpdateAllGraphs(); -- i dont want live system.
    }

    // ==============================
    // GRAPH UPDATES
    // ==============================
void UpdateAllGraphs()
{

    if (axialGenerator != null)
        axialGenerator.GenerateProfiles();

    if (energySolver != null)
        energySolver.Solve();

    UpdateReactorState(); 

    if (temperatureGraph != null)
        temperatureGraph.UpdateGraph();

    if (co2ConversionGraph != null)
        co2ConversionGraph.UpdateGraph();

    if (ch4Graph != null)
        ch4Graph.UpdateGraph();
}


public void SetTransparentView()
{
    currentView = ViewMode.Transparent;
}

public void SetThermalView()
{
    currentView = ViewMode.Thermal;
}

void UpdateProcessStatusValues()
{
    if (!reactorOperating)
    {
        if (temperatureText != null)
            temperatureText.text = "Temperature: -- °C";

        if (co2ConversionText != null)
            co2ConversionText.text = "CO₂ Conversion: -- %";

        if (ch4ConcentrationText != null)
            ch4ConcentrationText.text = "CH₄: -- %";

        return;
    }

    // 1️⃣ Outlet Temperature
    if (energySolver != null && temperatureText != null)
    {
        temperatureText.text = $"Temperature: {energySolver.Tout:0.0} °C";
    }

    // 2️⃣ CO2 Conversion
    if (axialGenerator != null && co2ConversionText != null)
    {
        co2ConversionText.text = $"CO₂ Conversion: {axialGenerator.Xco2_out * 100f:0.0} %";
    }

    // 3️⃣ CH4 Concentration
    if (axialGenerator != null && ch4ConcentrationText != null)
    {
        ch4ConcentrationText.text = $"CH₄: {axialGenerator.CH4_out * 100f:0.0} %";
    }
}

    void UpdateReactorState()
    {
        if (flowRate <= 0 || pressure <= 0 || axialGenerator == null || axialGenerator.Xco2_out <= 0)
        {
            reactorState = ReactorState.Idle;
            reactorOperating = false;
            return;
        }

        reactorOperating = true;

        // Safety check
        if (energySolver != null && energySolver.Tmax > 550f)
            reactorState = ReactorState.Warning;
        else
            reactorState = ReactorState.Running;
    }



    // ==============================
    // REACTOR OPERATING LOGIC
    // ==============================
    void CalculateReactorOperating()
    {
        reactorOperating =
            flowRate > 0 &&
            pressure > 0;
    }

    // ==============================
    // EFFICIENCY CALCULATION
    // ==============================
    void CalculateEfficiency()
    {
        if (!reactorOperating)
        {
            efficiency = 0f;
            return;
        }

        efficiency = axialGenerator.Xco2_out * 100f;
    }


    // ==============================
    // RUNTIME CALCULATION
    // ==============================
    void Update()
    {
        if (!simulationRunning)
           return;
        if (reactorOperating)
            runtimeSeconds += Time.deltaTime;

        runtimeHours = runtimeSeconds / 3600f;
    }
    public void RunSimulation()
    {
        simulationRunning = true;
        runtimeSeconds = 0f;
        UpdateAllGraphs();

        if (axialGenerator != null)
            axialGenerator.GenerateProfiles();

        if (energySolver != null)
            energySolver.Solve();
        CalculateReactorOperating();
        UpdateReactorState();

        if (temperatureGraph != null)
            temperatureGraph.UpdateGraph();

        if (co2ConversionGraph != null)
            co2ConversionGraph.UpdateGraph();

        if (ch4Graph != null)
            ch4Graph.UpdateGraph();

        UpdateProcessStatusValues();    
    }

    public void ResetSimulation()
    {
        // ---- STOP EVERYTHING ----
        simulationRunning = false;
        reactorOperating = false;
        reactorState = ReactorState.Idle;

        // ---- RESET TIME ----
        runtimeSeconds = 0f;
        runtimeHours = 0f;

        // ---- RESET PERFORMANCE ----
        efficiency = 0f;

        // ---- RESET PARAMETERS ----
        inletTemp = 0f;
        flowRate = 0f;
        pressure = 0f;
        h2coRatio = 0f;
        coolingTemp = 0f;

        // ---- RESET AXIAL DATA ----
        if (axialGenerator != null)
        {
            axialGenerator.Tin = 0f;
            axialGenerator.Tout = 0f;
            axialGenerator.Xco2_out = 0f;
            axialGenerator.CH4_out = 0f;
            axialGenerator.flowRate_Lmin = 0f;
            axialGenerator.h2co2Ratio = 0f;

            axialGenerator.GenerateProfiles();
        }

        // ---- RESET ENERGY ----
        if (energySolver != null)
        {
            energySolver.Tout = 0f;
            energySolver.Tmax = 0f;
            energySolver.TinOil = 0f;
            energySolver.Solve(); 
        }

        // ---- FORCE UI REFRESH ----
        if (temperatureGraph != null)
            temperatureGraph.UpdateGraph();

        if (co2ConversionGraph != null)
            co2ConversionGraph.UpdateGraph();

        if (ch4Graph != null)
            ch4Graph.UpdateGraph();

        UpdateProcessStatusValues();
    }
}
