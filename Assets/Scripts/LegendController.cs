using UnityEngine;

public class LegendModeController : MonoBehaviour
{
    [Header("Legend Panels")]
    public GameObject particleLegend;
    public GameObject thermalLegend;

    public void ShowParticleLegend()
    {
        particleLegend.SetActive(true);
        thermalLegend.SetActive(false);
    }

    public void ShowThermalLegend()
    {
        particleLegend.SetActive(false);
        thermalLegend.SetActive(true);
    }
}