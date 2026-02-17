using UnityEngine;

public class EnergyBalanceSolver : MonoBehaviour
{
    [Header("References")]
    public AxialProfileGenerator axial;

    [Header("Gas Properties")]
    public float mDotGas = 6.81e-4f;     // kg/s
    public float CpGas = 2300f;          // J/kg-K
    public float deltaHr = -165000f;     // J/mol (Sabatier)
    public float Fco2_in = 0.0131f;      // mol/s

    [Header("Cooling (Thermal Oil)")]
    public float TinOil = 25f;           // °C (slider input)
    public float UA = 3.4f;              // W/K (CALIBRATED)

    [Header("Outputs (read-only)")]
    public float Tout;    
    public float Tmax;               // °C

    public void Solve()
    {
        if (axial == null || axial.Xco2 == null || axial.Xco2.Length < 2)
            return;

        int N = axial.Xco2.Length;
        if (axial.T == null || axial.T.Length != N)
            axial.T = new float[N];
        float L = 0.3f;                  // reactor length (m)
        float dz = L / (N - 1);

        axial.T = new float[N];
        axial.T[0] = axial.Tin;

        for (int i = 0; i < N - 1; i++)
        {
            // Reaction rate from conversion gradient
            float dXdz = (axial.Xco2[i + 1] - axial.Xco2[i]) / dz;
            float rMol = Fco2_in * dXdz;                // mol/s/m

            // Heat terms (W/m)
            float qReaction = -deltaHr * rMol;
            float qRemoval = (UA / L) * (axial.T[i] - TinOil);

            // Energy balance
            float dTdz =
                (qReaction - qRemoval) / (mDotGas * CpGas);

            axial.T[i + 1] = axial.T[i] + dTdz * dz;
        }

        Tout = axial.T[N - 1];
        axial.Tout = Tout;
        Tmax = axial.T[0];
        for (int i = 0; i < axial.T.Length; i++)
        {
            if (axial.T[i] > Tmax)
                Tmax = axial.T[i];
        }

        

    }
}
