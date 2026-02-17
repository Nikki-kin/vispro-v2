using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class SimpleAdvisor : MonoBehaviour
{
    [Header("Advisor Identity")]
    public string advisorName = "Aiden";

    [Header("Data Connection")]
    public AxialProfileGenerator profile;

    [Header("UI")]
    public Image characterImage;
    public TextMeshProUGUI diagnosisText;
    public TextMeshProUGUI recommendationText;

    [Header("Faces")]
    public Sprite helloFace;
    public Sprite happyFace;
    public Sprite thinkingFace;
    public Sprite warningFace;

    private bool introDone = false;
    private bool userStarted = false;

    [Header("Text Colors")]
    public string diagnosisColor = "#FFFFFF";   // white
    public string recommendationColor = "#4FC3F7"; // soft blue

    // Colors
    string red = "#FF3B3B";
    string green = "#2EFF71";
    string white = "#FFFFFF";
    string blue = "#00BFFF";

    void Start()
    {
        SetFace(helloFace);

        diagnosisText.text =
            $"<b>Diagnosis:</b> <color={white}>Hello, I am {advisorName}, your virtual process advisor.</color>";

        recommendationText.text =
            $"<b>Recommendation:</b> <color={blue}>I will help you achieve good CO₂ conversion in the reactor.</color>";

        StartCoroutine(IntroSequence());
    }

    IEnumerator IntroSequence()
    {
        yield return new WaitForSeconds(3f);

        diagnosisText.text =
            $"<b>Diagnosis:</b> <color={white}>System ready.</color>";

        recommendationText.text =
            $"<b>Recommendation:</b> <color={blue}>Start adjusting the sliders to activate the reactor.</color>";

        introDone = true;
    }

    void Update()
    {
        if (!introDone) return;

        if (!userStarted)
        {
            if (profile.Tin > 0f || profile.flowRate_Lmin > 0f)
                userStarted = true;
            else
                return;
        }

        Diagnose();
    }

    void Diagnose()
    {
        float Tin = profile.Tin;
        float flow = profile.flowRate_Lmin;
        float conversion = profile.Xco2_out;

        // -------- TEMPERATURE CHECK --------
        if (Tin < 300f)
        {
            SetFace(warningFace);
            diagnosisText.text =
                $"<b>Diagnosis:</b> <color={white}>Inlet temperature is too low.</color>";
            recommendationText.text =
                $"<b>Recommendation:</b> <color={blue}>Increase inlet temperature to at least 300°C.</color>";
            return;
        }

        // -------- FLOW RATE CHECK --------
        if (flow >= 5f)
        {
            SetFace(thinkingFace);
            diagnosisText.text =
                $"<b>Diagnosis:</b> <color={white}>Feed flow rate is high.</color>";
            recommendationText.text =
                $"<b>Recommendation:</b> <color={blue}>Reduce flow rate to increase residence time and conversion.</color>";
            return;
        }

        // -------- CONVERSION CHECK --------
        if (conversion < 0.4f)
        {
            SetFace(thinkingFace);
            diagnosisText.text =
                $"<b>Diagnosis:</b> <color={white}>CO₂ conversion is low.</color>";
            recommendationText.text =
                $"<b>Recommendation:</b> <color={blue}>Optimize temperature and reduce flow rate.</color>";
            return;
        }

        // -------- OPTIMAL --------
        SetFace(happyFace);
        diagnosisText.text =
            $"<b>Diagnosis:</b> <color={green}>Reactor is operating efficiently.</color>";

        recommendationText.text =
            $"<b>Recommendation:</b> <color={blue}>Good slider setup. This configuration gives high CO₂ conversion.</color>";
    }

    void SetFace(Sprite face)
    {
        if (characterImage.sprite != face)
            characterImage.sprite = face;
    }
}
