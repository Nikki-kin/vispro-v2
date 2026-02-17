using UnityEngine;

public class TemperatureController : MonoBehaviour
{
    [Header("Temperature Value")]
    public float inletTemperature = 250f;

    public void SetTemperature(float value)
    {
        inletTemperature = value;
    }
}
