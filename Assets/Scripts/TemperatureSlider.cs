using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TemperatureSlider : MonoBehaviour
{
    [Header("UI References")]
    public Slider temperatureSlider;
    public TextMeshProUGUI temperatureText;

    [Header("Temperature Settings")]
    public float minTemp = 0f;
    public float maxTemp = 300f;

    private void Start()
    {
        // Initialize slider
        temperatureSlider.minValue = minTemp;
        temperatureSlider.maxValue = maxTemp;

        UpdateTemperature(temperatureSlider.value);
        temperatureSlider.onValueChanged.AddListener(UpdateTemperature);
    }

    void UpdateTemperature(float value)
    {
        temperatureText.text = Mathf.RoundToInt(value).ToString();
    }
}
