using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AdvisorController : MonoBehaviour
{
    [Header("Advisor Identity")]
    public string advisorName = "BoB";
    // =========================
    // REFERENCES
    // =========================
    [Header("Reactor References")]
    public SimulationParameters sim;
    public AxialProfileGenerator axial;
    public EnergyBalanceSolver energy;

    // =========================
    // UI REFERENCES
    // =========================
    [Header("UI Elements")]
    public Image faceImage;
    public TMP_Text diagnosisText;
    public TMP_Text recommendationText;

    // =========================
    // FACES
    // =========================
    [Header("Faces")]
    public Sprite helloFace;
    public Sprite happyFace;
    public Sprite thinkingFace;
    public Sprite warningFace;

    // =========================
    // TEXT COLORS (TMP)
    // =========================
    [Header("Text Colors")]
    public string diagnosisColor = "#FFFFFF";        // white
    public string recommendationColor = "#4FC3F7";  // blue

    void Update()
    {
        EvaluateAdvisor();
    }

    // =========================
    // CORE ADVISOR LOGIC
    // =========================
    void EvaluateAdvisor()
    {
        if (sim == null || axial == null)
            return;

        // =========================
        // 1️⃣ REACTOR IDLE / READY
        // =========================
        if (!sim.reactorOperating || !axial.IsActive())
        {
            SetAdvisor(
                helloFace,
                $"Hello, I am {advisorName}, your virtual process advisor. You are ready!",
                "Start adjusting the sliders to activate the reactor."
            );
            return;
        }

        // =========================
        // 2️⃣ THERMAL RUNAWAY WARNING
        // =========================
        if (energy != null &&
            energy.Tmax > 550f &&
            axial.Xco2_out > 0.5f)
        {
            SetAdvisor(
                warningFace,
                "Thermal runaway risk detected inside the reactor.",
                "Reaction heat exceeds cooling capacity. Reduce inlet temperature or flow rate, or increase cooling to stabilize operation."
            );
            return;
        }

        // =========================
        // 3️⃣ GOOD PERFORMANCE
        // (NO Tmax mentioned here)
        // =========================
        if (sim.reactorState == SimulationParameters.ReactorState.Running &&
            axial.Xco2_out > 0.7f)
        {
            SetAdvisor(
                happyFace,
                "Reactor is operating efficiently with high CO₂ conversion.",
                "Maintain current operating conditions for stable methane production."
            );
            return;
        }

        // =========================
        // 4️⃣ LOW CONVERSION – FLOW LIMITED
        // =========================
        if (axial.Xco2_out < 0.4f &&
            axial.flowRate_Lmin > 30f)
        {
            SetAdvisor(
                thinkingFace,
                "CO₂ conversion is limited by insufficient residence time.",
                "Reduce feed flow rate or improve catalyst effectiveness to increase conversion."
            );
            return;
        }

        // =========================
        // 5️⃣ SUBOPTIMAL H₂/CO₂ RATIO
        // =========================
        if (axial.h2co2Ratio < 4f)
        {
            SetAdvisor(
                thinkingFace,
                "Hydrogen supply is insufficient for complete methanation.",
                "Increase the H₂/CO₂ ratio toward the stoichiometric value of 4:1."
            );
            return;
        }

        // =========================
        // FALLBACK
        // =========================
        SetAdvisor(
            thinkingFace,
            "Reactor conditions are stable but not optimal.",
            "Fine-tune operating parameters to improve conversion efficiency."
        );
    }

    // =========================
    // UI UPDATE (FORMATTED)
    // =========================
    void SetAdvisor(Sprite face, string diagnosis, string recommendation)
    {
        if (faceImage != null)
            faceImage.sprite = face;

        if (diagnosisText != null)
        {
            diagnosisText.text =
                $"<b>DIAGNOSIS:</b> <color={diagnosisColor}>{diagnosis}</color>";
        }

        if (recommendationText != null)
        {
            recommendationText.text =
                $"<b>RECOMMENDATION:</b> <color={recommendationColor}>{recommendation}</color>";
        }
    }

}
