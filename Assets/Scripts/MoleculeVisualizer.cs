
using UnityEngine;
using System.Collections.Generic;

public class MoleculeVisualizer : MonoBehaviour
{


    [Header("1. Major Path Connections")]
    public Transform mainFeedInlet;
    public Transform inletPlenum;
    public Transform outletPlenum;
    public Transform mainProductOutlet;

    [Header("2. Tube Configuration")]
    public Transform tubeBundleParent;

    [Tooltip("Length of the reactor in meters")]
    public float fixedTubeLength = 3.0f;

    [Header("3. Calibration & Tuning")]
    [Range(0.8f, 1.2f)] public float lengthMultiplier = 1.0f;
    public Vector3 positionOffset = Vector3.zero;

    [Header("AXIAL CHEMISTRY SOURCE")]
    public AxialProfileGenerator axial;

    [Header("4. Visual Controls")]
    [Range(1f, 100f)] public float slowMotionFactor = 60f;
    [Range(0.001f, 0.02f)] public float particleSize = 0.005f;
    [Range(0.001f, 0.01f)] public float streamWidth = 0.002f;
    
    public bool showDebugLines = true;

    public SimulationParameters sim;

    // ---------------- INTERNAL ----------------

    private ParticleSystem inletStreamPS;
    private ParticleSystem outletStreamPS;

    private List<ParticleSystem> reactantsSystems = new List<ParticleSystem>();
    private List<ParticleSystem> productsSystems = new List<ParticleSystem>();

    private List<ParticleSystem> preTubeSystems = new List<ParticleSystem>();
    private List<ParticleSystem> postTubeSystems = new List<ParticleSystem>();
    private List<ParticleSystem> prePlenumSystems = new List<ParticleSystem>();

    private Mesh meshCO2, meshH2, meshCH4, meshH2O;
    private Vector3 globalFlowDirection;
    private float flowStartTime = -1f;

    private class TubePath
    {
        public Vector3 startPos;
        public Vector3 endPos;
    }

    private List<TubePath> calculatedPaths = new List<TubePath>();

    // ===================== START =====================

    void Start()
    {
        BuildMoleculeMeshes();


        CalculatePaths();

        if (mainFeedInlet && inletPlenum)
        {
            inletStreamPS = CreateSystem("Stream_Inlet", new Mesh[] { meshCO2, meshH2 });
            SetupSingleStream(inletStreamPS, mainFeedInlet.position, inletPlenum.position);
        }

        if (outletPlenum && mainProductOutlet)
        {
            outletStreamPS = CreateSystem("Stream_Outlet", new Mesh[] { meshCH4, meshH2O });
            SetupSingleStream(outletStreamPS, outletPlenum.position, mainProductOutlet.position);
        }

        for (int i = 0; i < calculatedPaths.Count; i++)
        {
            reactantsSystems.Add(CreateSystem($"Tube_R_{i}", new Mesh[] { meshCO2, meshH2 }));
            productsSystems.Add(CreateSystem($"Tube_P_{i}", new Mesh[] { meshCH4, meshH2O }));
            preTubeSystems.Add(CreateSystem($"PreTube_{i}", new Mesh[] { meshCO2, meshH2 }));
            postTubeSystems.Add(CreateSystem($"PreTube_{i}", new Mesh[] { meshCH4, meshH2O }));
            prePlenumSystems.Add(CreateSystem($"PrePlenum_{i}",new Mesh[] {meshCO2, meshH2}));

        }
    }

    // ===================== PATHS =====================

    void CalculatePaths()
    {
        calculatedPaths.Clear();
        if (!tubeBundleParent || !inletPlenum || !outletPlenum) return;

        globalFlowDirection =
            (outletPlenum.position - inletPlenum.position).normalized;

        int count = 0;

        foreach (Transform child in tubeBundleParent)
        {
            if (count >= 400) break;

            string n = child.name.ToLower();
            if (!n.Contains("tube") && !n.Contains("prototype")) continue;
            if (n.Contains("sheet")) continue;

            Vector3 center = child.position;
            Renderer r = child.GetComponent<Renderer>();
            if (r) center = r.bounds.center;

            center += positionOffset;

            float halfLen = (fixedTubeLength * lengthMultiplier) * 0.5f;
            Vector3 start = center - globalFlowDirection * halfLen;
            Vector3 end = center + globalFlowDirection * halfLen;

            calculatedPaths.Add(new TubePath { startPos = start, endPos = end });
            count++;
        }
    }

    // ===================== UPDATE =====================

    void Update()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            CalculatePaths();
            return;
        }
#endif
        Debug.Log("SIM REF: " + sim);
        Debug.Log("SIM RUNNING: " + (sim != null ? sim.simulationRunning.ToString() : "NULL"));

        if (sim == null || !sim.simulationRunning)
        {
            flowStartTime = -1f;

            if (inletStreamPS) { inletStreamPS.Stop(); inletStreamPS.Clear(); }
            if (outletStreamPS) { outletStreamPS.Stop(); outletStreamPS.Clear(); }

            foreach (var ps in prePlenumSystems) { if (ps) { ps.Stop(); ps.Clear(); } }
            foreach (var ps in preTubeSystems) { if (ps) { ps.Stop(); ps.Clear(); } }
            foreach (var ps in reactantsSystems) { if (ps) { ps.Stop(); ps.Clear(); } }
            foreach (var ps in productsSystems) { if (ps) { ps.Stop(); ps.Clear(); } }
            foreach (var ps in postTubeSystems) { if (ps) { ps.Stop(); ps.Clear(); } }

            return;
        }
        if (flowStartTime < 0f)
        {
            flowStartTime = Time.time;
        }
        Debug.Log($"[VIS] sim = {sim}, simRunning = {sim?.simulationRunning}");

        float visualSpeed = 1.2f;

        if (inletStreamPS)
            UpdateStreamSpeed(inletStreamPS, mainFeedInlet.position, inletPlenum.position, visualSpeed);

        if (outletStreamPS)
            UpdateStreamSpeed(outletStreamPS, outletPlenum.position, mainProductOutlet.position, visualSpeed);

        if (calculatedPaths.Count == 0) CalculatePaths();
        Debug.Log("PATH COUNT: " + calculatedPaths.Count);
        Debug.Log("REACTANT SYSTEMS: " + reactantsSystems.Count);


        for (int i = 0; i < calculatedPaths.Count; i++)
        {

            if (i >= reactantsSystems.Count) break;

            Vector3 start = calculatedPaths[i].startPos;
            Vector3 end = calculatedPaths[i].endPos;

            float totalDist = Vector3.Distance(start, end);
            if (totalDist < 0.01f) continue;

            Vector3 plenumPos = inletPlenum.position;
            Vector3 tubeStart = calculatedPaths[i].startPos;

            float preDist = Vector3.Distance(plenumPos, tubeStart);

            Vector3 outletPos = outletPlenum.position;
            Vector3 tubeEnd = calculatedPaths[i].endPos;

            float postDist = Vector3.Distance(tubeEnd, outletPos);



            // -------- AXIAL CHEMISTRY --------

            float conversion = 0f;

            if (axial && axial.Xco2 != null && axial.Xco2.Length > 0)
            {
                int axialIndex = Mathf.RoundToInt(
                    (i / (float)(calculatedPaths.Count - 1)) * (axial.axialPoints - 1)
                );
                axialIndex = Mathf.Clamp(axialIndex, 0, axial.axialPoints - 1);
                conversion = axial.Xco2[axialIndex];
            }

            float splitFraction = Mathf.Clamp(conversion, 0.05f, 1f);
            float splitDistance = totalDist * splitFraction;
            Vector3 splitPoint = start + globalFlowDirection * splitDistance;

            float timeToReachSplit = splitDistance / visualSpeed;
            bool hasGasArrived =
                (Time.time - flowStartTime) > timeToReachSplit
                && sim.simulationRunning;
            float timeToReachTubeStart = preDist / visualSpeed;
            bool hasReachedTubeStart = (Time.time - flowStartTime) > timeToReachTubeStart && sim.simulationRunning;
            float timeToReachTubeEnd = totalDist / visualSpeed;
            Debug.Log("TubeStartReached: " + hasReachedTubeStart);

            bool hasReachedTubeEnd =
            (Time.time - flowStartTime) > timeToReachTubeEnd
            && sim.simulationRunning;
            UpdateSystemPhysics(
                prePlenumSystems[i],
                mainFeedInlet.position,
                inletPlenum.position,
                Vector3.Distance(mainFeedInlet.position, inletPlenum.position),
                visualSpeed,
                true
            );

            UpdateSystemPhysics(
                preTubeSystems[i],
                plenumPos,
                tubeStart,
                preDist,
                visualSpeed,
                hasGasArrived
            );
            UpdateSystemPhysics(
                postTubeSystems[i],
                tubeEnd,
                outletPos,
                postDist,
                visualSpeed,
                hasReachedTubeEnd
            );


            // -------- VISUAL STREAMS --------

            UpdateSystemPhysics(
                reactantsSystems[i],
                start,
                splitPoint,
                splitDistance,
                visualSpeed,
                hasReachedTubeStart
            );

            UpdateSystemPhysics(
                productsSystems[i],
                splitPoint,
                end,
                totalDist - splitDistance,
                visualSpeed,
                hasGasArrived
            );
        }
    }

    // ===================== PARTICLES =====================

    void UpdateSystemPhysics(
        ParticleSystem ps,
        Vector3 startPos,
        Vector3 targetPos,
        float distance,
        float speed,
        bool enableEmission)
    {
        if (!ps) return;

        if (distance < 0.001f)
        {
            ps.Stop(); ps.Clear(); return;
        }

        ps.transform.position = startPos;
        ps.transform.LookAt(targetPos);

        var main = ps.main;
        main.startLifetime = distance / speed;
        main.startSpeed = speed;
        main.startSize = particleSize;

        var shape = ps.shape;
        shape.radius = streamWidth;

        var emission = ps.emission;
        emission.enabled = enableEmission;
        emission.rateOverTime = enableEmission ? 10f : 0f;

        if (enableEmission && !ps.isPlaying) ps.Play();
        if (!enableEmission && ps.isPlaying) { ps.Stop(); ps.Clear(); }
    }

    ParticleSystem CreateSystem(string name, Mesh[] meshes)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
    
        main.startSize = particleSize;

        var emission = ps.emission;
        emission.rateOverTime = 0;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 0f;
        shape.radius = streamWidth;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.SetMeshes(meshes);
        r.material = new Material(Shader.Find("Particles/Standard Unlit"));

        return ps;
    }

    void SetupSingleStream(ParticleSystem ps, Vector3 start, Vector3 end)
    {
        ps.transform.position = start;
        ps.transform.LookAt(end);

        var shape = ps.shape;
        shape.radius = streamWidth * 5f;
    }


    void UpdateStreamSpeed(ParticleSystem ps, Vector3 start, Vector3 end, float speed)
    {
        float dist = Vector3.Distance(start, end);
        if (dist < 0.001f) { ps.Stop(); return; }

        ps.transform.position = start;
        ps.transform.LookAt(end);

        var main = ps.main;
        main.startLifetime = dist / speed;
        main.startSpeed = speed;

        var emission = ps.emission;
        emission.enabled = sim.simulationRunning;
        emission.rateOverTime = sim.simulationRunning ? 15f : 0f;

        if (sim.simulationRunning && !ps.isPlaying)
            ps.Play();

        if (!sim.simulationRunning && ps.isPlaying)
        {
            ps.Stop();
            ps.Clear();
        }
    }

    // ===================== DEBUG =====================

    void OnDrawGizmos()
    {
        if (!showDebugLines) return;
        CalculatePaths();

        Gizmos.color = Color.yellow;
        foreach (var p in calculatedPaths)
            Gizmos.DrawLine(p.startPos, p.endPos);
    }

    // ===================== MESHES =====================

    void BuildMoleculeMeshes()
    {
        meshH2 = CreateMesh(
            new Vector3(-0.2f, 0, 0), Color.cyan, 0.5f,
            new Vector3(0.2f, 0, 0), Color.cyan, 0.5f);

        meshCO2 = CreateMesh(
            Vector3.zero, Color.black, 0.7f,
            new Vector3(-0.6f, 0, 0), Color.red, 0.6f,
            new Vector3(0.6f, 0, 0), Color.red, 0.6f);

        meshCH4 = CreateMesh(
            Vector3.zero, Color.gray, 0.8f,
            new Vector3(0, 0.5f, 0), Color.white, 0.5f);

        meshH2O = CreateMesh(
            Vector3.zero, Color.blue, 0.7f,
            new Vector3(-0.5f, -0.3f, 0), Color.white, 0.5f,
            new Vector3(0.5f, -0.3f, 0), Color.white, 0.5f);
    }

    Mesh CreateMesh(params object[] data)
    {
        GameObject t = new GameObject();
        for (int i = 0; i < data.Length; i += 3)
        {
            GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.transform.SetParent(t.transform);
            s.transform.localPosition = (Vector3)data[i];
            s.transform.localScale = Vector3.one * (float)data[i + 2];
            Mesh m = s.GetComponent<MeshFilter>().mesh;
            Color[] c = new Color[m.vertices.Length];
            for (int k = 0; k < c.Length; k++) c[k] = (Color)data[i + 1];
            m.colors = c;
        }

        MeshFilter[] f = t.GetComponentsInChildren<MeshFilter>();
        CombineInstance[] cb = new CombineInstance[f.Length];
        for (int i = 0; i < f.Length; i++)
        {
            cb[i].mesh = f[i].sharedMesh;
            cb[i].transform = f[i].transform.localToWorldMatrix;
        }

        Mesh res = new Mesh();
        res.CombineMeshes(cb);
        Destroy(t);
        return res;
    }

    public void ResetVisuals()
    {
        flowStartTime = -1f;

        if (inletStreamPS) { inletStreamPS.Stop(); inletStreamPS.Clear(); }
        if (outletStreamPS) { outletStreamPS.Stop(); outletStreamPS.Clear(); }

        foreach (var ps in reactantsSystems) { if (ps) { ps.Stop(); ps.Clear(); } }
        foreach (var ps in productsSystems) { if (ps) { ps.Stop(); ps.Clear(); } }
        foreach (var ps in preTubeSystems) { if (ps) { ps.Stop(); ps.Clear(); } }
        foreach (var ps in postTubeSystems) { if (ps) { ps.Stop(); ps.Clear(); } }
    }

    public void ForceStopAllParticles()
    {
        flowStartTime = -1f;

        // Kill ALL child particle systems
        ParticleSystem[] allPS =
            GetComponentsInChildren<ParticleSystem>(true);

        foreach (var ps in allPS)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Clear(true);

            var emission = ps.emission;
            emission.enabled = false;
        }

        // 🔴 EXPLICITLY stop inlet/outlet streams
        if (inletStreamPS)
        {
            inletStreamPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            inletStreamPS.Clear(true);
            var em = inletStreamPS.emission;
            em.enabled = false;
        }

        if (outletStreamPS)
        {
            outletStreamPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            outletStreamPS.Clear(true);
            var em = outletStreamPS.emission;
            em.enabled = false;
        }

        Debug.Log("[VIS] ForceStopAllParticles: EVERYTHING stopped");
    }


}