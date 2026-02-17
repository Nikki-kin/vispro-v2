using UnityEngine;

public enum MoleculeType
{
    H2,
    CO2,
    CH4,
    H2O
}

public class LegendMoleculeIcon : MonoBehaviour
{
    public MoleculeType moleculeType;

    void Start()
    {
        Build();
    }

    void Build()
    {
        switch (moleculeType)
        {
            case MoleculeType.H2:
                CreateAtom(new Vector3(-0.25f, 0, 0), Color.cyan, 0.15f);
                CreateAtom(new Vector3( 0.25f, 0, 0), Color.cyan, 0.15f);
                break;

            case MoleculeType.CO2:
                CreateAtom(Vector3.zero, Color.black, 0.18f);
                CreateAtom(new Vector3(-0.45f, 0, 0), Color.red, 0.16f);
                CreateAtom(new Vector3( 0.45f, 0, 0), Color.red, 0.16f);
                break;

            case MoleculeType.CH4:
                CreateAtom(Vector3.zero, Color.gray, 0.2f);
                CreateAtom(new Vector3(0, 0.40f, 0), Color.white, 0.14f);
                break;

            case MoleculeType.H2O:
                CreateAtom(Vector3.zero, Color.blue, 0.18f);
                CreateAtom(new Vector3(-0.30f, -0.2f, 0), Color.white, 0.14f);
                CreateAtom(new Vector3( 0.30f, -0.2f, 0), Color.white, 0.14f);
                break;
        }
        transform.localRotation = Quaternion.identity;
        // transform.localScale = Vector3.one;
    }

    void CreateAtom(Vector3 pos, Color color, float size)
    {
        GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s.transform.SetParent(transform);
        s.transform.localPosition = pos;
        s.transform.localScale = Vector3.one;

        var r = s.GetComponent<Renderer>();
        r.material = new Material(Shader.Find("Unlit/Color"));
        r.material.color = color;

        Destroy(s.GetComponent<Collider>());
    }

    void Bond(Vector3 a, Vector3 b, float radius)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.transform.SetParent(transform);

        Vector3 mid = (a + b) * 0.5f;
        g.transform.localPosition = mid;

        Vector3 dir = b - a;
        g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);

        var r = g.GetComponent<Renderer>();
        r.material = new Material(Shader.Find("Unlit/Color"));
        r.material.color = Color.gray;

        Destroy(g.GetComponent<Collider>());
    }
}