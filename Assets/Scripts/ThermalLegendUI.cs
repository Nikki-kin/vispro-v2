using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Thermal;

public class ThermalLegendUI : MonoBehaviour
{
    [Header("UI")]
    public RawImage colorBar;
    public TextMeshProUGUI minText;
    public TextMeshProUGUI maxText;
    public float legendMinTemp = 0f;

    public float legendMaxTemp = 600f;

    [Header("Data")]
    public AxialProfileGenerator axial;

    [Header("LUT")]
    public int lutWidth = 256;

    Texture2D lutTexture;

    void OnEnable()
    {
        if(lutTexture == null)
        {
            var gradient = ThermalLUTGenerator.DefaultThermalGradient();
            lutTexture = ThermalLUTGenerator.CreateLUT(gradient, 256);  
        }
        colorBar.texture = lutTexture;
    }

    void Update()
    {
        if (axial == null || axial.T == null || axial.T.Length == 0)
            return;

        minText.text = $"{legendMinTemp:0} °C";
        maxText.text = $"{legendMaxTemp:0} °C";
    }
}