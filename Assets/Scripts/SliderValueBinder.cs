using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SliderValueBinder : MonoBehaviour
{
    public enum DisplayMode
    {
        Number,
        Ratio
    }

    [Header("UI")]
    public Slider slider;
    public TextMeshProUGUI valueText;

    [Header("Parameter")]
    public string parameterName;
    public DisplayMode displayMode = DisplayMode.Number;

    [Header("Manager")]
    public SimulationParameters simulationParameters;

    private void Start()
    {
        if (slider == null || simulationParameters == null)
        {
            Debug.LogError("SliderValueBinder not configured on " + gameObject.name);
            return;
        }
        slider.value = 0f;
        UpdateValue(0f);
        slider.onValueChanged.AddListener(UpdateValue);
    }

    private void UpdateValue(float value)
    {
        // DISPLAY
        if (valueText != null)
        {
            if (displayMode == DisplayMode.Ratio)
            {
                valueText.text = value.ToString("0.#") + ":1";
            }
            else
            {
                valueText.text = slider.wholeNumbers
                    ? value.ToString("0")
                    : value.ToString("0.0");
            }
        }

        // SEND TO CENTRAL MANAGER
        simulationParameters.SetParameter(parameterName, value);
    }
}