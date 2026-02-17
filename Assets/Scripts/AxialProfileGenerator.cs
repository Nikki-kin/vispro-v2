using UnityEngine;

public class AxialProfileGenerator : MonoBehaviour
{
    [Header("Discretization")]
    public int axialPoints = 200;

    [Header("Inlet / Outlet (set ONLY by sliders)")]
    public float Tin = 0f;
    public float Tout = 0f;

    public float Xco2_out = 0f;
    public float CH4_out = 0f;
    [Header("Operating Conditions (from sliders)")]
    public float flowRate_Lmin = 0f;   
    public float pressure_bar;     // Feed flow rate (L/min)
    [Header("Catalyst (assumed constant)")]
    [Tooltip("Fresh catalyst assumption")]
    [Range(0f, 1f)]
    public float catalystActivity = 0.9f;

    [Header("Operating Conditions")]
    public float h2co2Ratio;

    [Header ("Kinetic Parmeters")]
    public float k0  = 1.2f;
    public float pref = 10f;

    
    [Header("Generated Profiles")]
    public float[] T;
    public float[] Xco2;
    public float[] CH4;

    // ---------------- CORE STATE ----------------

    public bool IsActive()
    {
        // return Tin > 0f
        //     && Tout >= Tin
        //     && Xco2_out > 0f
        //     && CH4_out > 0f;
        //     && CH4_out > 0f;
        return flowRate_Lmin > 0f & Tin >0f;
    }

    // ---------------- PROFILE GENERATION ----------------

    public void GenerateProfiles()
    {
        if (!IsActive())
        {
            GenerateZeroProfiles();
            return;
        }
        // --- Residence time based conversion ---
        float flow_m3s = flowRate_Lmin / 1000f / 60f; // convert L/min → m³/s
        float tau = 4.68e-5f / Mathf.Max(flow_m3s, 1e-6f);

        // effective rate constant (tunable, depends on catalyst activity)
        float k = 1.2f * catalystActivity;
        float kEff = k * (pressure_bar / pref);

        Xco2_out = 1f - Mathf.Exp(-kEff * tau);
        Xco2_out = Mathf.Clamp01(Xco2_out);

        float ratioFactor = Mathf.Clamp01(h2co2Ratio / 4f);
        Xco2_out *= ratioFactor;

        // stoichiometry
        CH4_out = Xco2_out;
        Xco2 = new float[axialPoints];
        CH4 = new float[axialPoints];
        T = new float[axialPoints];

        for (int i = 0; i < axialPoints; i++)
        {
            float z = i / (float)(axialPoints - 1);

            // // Temperature: monotonic hotspot, NO reversal
            // float hotspot = Mathf.Sin(Mathf.PI * z);
            // T[i] = Tin + (Tout - Tin) * hotspot;

            float conversion = 1f - Mathf.Exp(-3f * z);
            Xco2[i] = Xco2_out * conversion;
            CH4[i] = CH4_out * conversion;
        }
    }

    public void GenerateZeroProfiles()
    {
        T = new float[axialPoints];
        Xco2 = new float[axialPoints];
        CH4 = new float[axialPoints];
    }
}
