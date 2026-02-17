using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Thermal
{
    public class ThermalReactorController : MonoBehaviour
    {
        [Header("Geometry / Discretization")]
        public float ReactorLength_m = 3f;
        public int AxialCells = 200;
        public int TubeCount = 19;

        [Header("Geometry")]
        public float TextureTilingX = 1.0f;
        public float TextureOffsetX = 0.0f;

        [Header("Feed / Operating (User Inputs)")]
        public float InletTemperature_C = 300f;
        public float CoolantTemperature_C = 220f;
        public float CoolantFlowRate_Lmin = 25f;
        public float FeedFlowRate_kgph = 6f;
        public float Pressure_bar = 10f;
        public float H2_CO2_Ratio = 4f;

        [Header("Catalyst (User Input)")]
        [Range(0f, 150f)] public float CatalystActivity_pct = 100f;

        [Header("Heat Transfer")]
        [Range(0.1f, 2.0f)] public float CatalystActivity = 1.0f; 
        public float UA_per_m = 1200f;                               
        public float ThermalInertia = 1.0f;                          

        [Header("Thermal Range (mapping)")]
        public float VizTmin_C = 250f;
        public float VizTmax_C = 600f;

        [Header("Thermal Look")]
        [Range(0.8f, 3.5f)] public float Contrast = 3.0f;
        [Range(0.35f, 1.2f)] public float Gamma = 0.78f;
        [Range(0f, 1.2f)] public float Patchiness = 0.75f;
        [Range(0f, 2.0f)] public float HotspotStrength = 1.35f;
        [Range(0.7f, 2.0f)] public float ThermalGlow = 1.25f;

        [Header("Render / UX")]
        public bool ShellSolid = true;
        [Range(0.03f, 0.55f)] public float ShellAlpha = 0.22f;
        [Range(0.10f, 1.00f)] public float PipesAlpha = 0.95f;
        [Range(0.03f, 0.45f)] public float CoolantVolumeAlpha = 0.12f;
        public bool ForceThermalMaterials = true;

        [Header("Runtime toggles")]
        public bool ThermalOverlayEnabled = true;
        public bool ShellVisible = true;
        public bool InternalsVisible = true;
        public bool PipesVisible = true;

        // Outputs
        [SerializeField] private float _OutletTemperature_C;
        [SerializeField] private float _MaxTemperature_C;
        public float OutletTemperature_C => _OutletTemperature_C;

        public EnergyBalanceSolver energy;
        public SimulationParameters sim;

        // Internal state
        private float[] T; 
        private bool initialized;
        private Texture2D tempTex;
        private Color[] tempPixels;
        private int texH = 192;

        private readonly Dictionary<Renderer, Material> _runtimeMats = new Dictionary<Renderer, Material>();
        private readonly Dictionary<Renderer, Vector4> _uvST = new Dictionary<Renderer, Vector4>();
        private readonly Dictionary<Renderer, Material[]> _originalMats = new Dictionary<Renderer, Material[]>();

        private readonly List<Renderer> _shell = new List<Renderer>();
        private readonly List<Renderer> _tubeBundle = new List<Renderer>();
        private readonly List<Renderer> _catalyst = new List<Renderer>();
        private readonly List<Renderer> _plenumIn = new List<Renderer>();
        private readonly List<Renderer> _plenumOut = new List<Renderer>();
        private readonly List<Renderer> _tubesheets = new List<Renderer>();
        private readonly List<Renderer> _retainers = new List<Renderer>();
        private readonly List<Renderer> _pipesFeed = new List<Renderer>();
        private readonly List<Renderer> _pipesProd = new List<Renderer>();
        private readonly List<Renderer> _pipesCool = new List<Renderer>();
        private readonly List<Renderer> _coolantVol = new List<Renderer>();

        private Shader _urpUnlit;
        private Shader _builtinUnlit;
        private float _noiseT;
        private bool _thermalApplied;

        void SetIdleThermalField()
        {
            float idleTemp = CoolantTemperature_C > 0f ? CoolantTemperature_C : InletTemperature_C;
            idleTemp = Mathf.Clamp(idleTemp, VizTmin_C, VizTmax_C);
            for (int i = 0; i < T.Length; i++) T[i] = idleTemp;
        }

        private void Awake()
        {
            if (sim == null) sim = FindFirstObjectByType<SimulationParameters>();
            _urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            _builtinUnlit = Shader.Find("Unlit/Texture");

            EnsureState();
            EnsureTexture();
            AutoCollectRenderers();
        }

        private void OnEnable()
        {
            EnsureState();
            EnsureTexture();
            AutoCollectRenderers();
            _thermalApplied = false;
        }

        private void OnDisable()
        {
            // 🔴 THE FIX: Put the original materials back before the script turns off
            RestoreOriginalMaterials();
        }

        private void OnDestroy()
        {
            // Double check restoration just in case
            RestoreOriginalMaterials();

            foreach (var kv in _runtimeMats) 
                if (kv.Value != null) Destroy(kv.Value);

            _runtimeMats.Clear();
            _uvST.Clear();
            _originalMats.Clear();

            if (tempTex != null) Destroy(tempTex);
        }

        private void EnsureState()
        {
            if (initialized && T != null && T.Length == AxialCells) return;
            AxialCells = Mathf.Clamp(AxialCells, 40, 500);
            T = new float[AxialCells];
            initialized = true;
            for (int i = 0; i < AxialCells; i++) T[i] = InletTemperature_C;
        }

        private void CopyTemperatureFromEnergySolver()
        {
            if (energy == null || energy.axial == null || energy.axial.T == null) return;

            float[] src = energy.axial.T;
            int srcN = src.Length;
            float dt = Time.deltaTime;
            float tau = Mathf.Max(0.05f, ThermalInertia);
            float alpha = 1f - Mathf.Exp(-dt / tau);

            for (int i = 0; i < AxialCells; i++)
            {
                float z01 = i / (float)(AxialCells - 1);
                int j = Mathf.Clamp(Mathf.RoundToInt(z01 * (srcN - 1)), 0, srcN - 1);
                float Ttarget = src[j];

                // Safeguard against NaN explosions killing the renderer
                if (float.IsNaN(Ttarget) || float.IsInfinity(Ttarget)) Ttarget = VizTmax_C; 
                
                T[i] = Mathf.Lerp(T[i], Ttarget, alpha);
            }

            _OutletTemperature_C = T[AxialCells - 1];
            _MaxTemperature_C = T[0];
            for (int i = 1; i < T.Length; i++) if (T[i] > _MaxTemperature_C) _MaxTemperature_C = T[i];
        }

        private void Update()
        {
            if (sim == null) return; // Prevent NullReferenceException crash

            if (_shell.Count == 0) AutoCollectRenderers();

            // Force apply materials immediately
            if (ForceThermalMaterials && ThermalOverlayEnabled && !_thermalApplied)
            {
                ApplyRuntimeThermalMaterials();
                _thermalApplied = true;
            }

            if (!sim.simulationRunning)
            {
                SetIdleThermalField();
                UpdateThermalTexture2D();
                if (ThermalOverlayEnabled) PushThermalToAllParts();
                ApplyVisibility();
                return;
            }

            if (energy == null || energy.axial == null || energy.axial.T == null) return;

            CatalystActivity = Mathf.Clamp(CatalystActivity_pct / 100f, 0.05f, 2.0f);
            energy.Solve();
            CopyTemperatureFromEnergySolver();

            _noiseT += Time.deltaTime * 0.33f;
            UpdateThermalTexture2D();

            if (ForceThermalMaterials && ThermalOverlayEnabled)
            {
                PushThermalToAllParts();
            }

            ApplyVisibility();
        }

        // --- BULLETPROOF HIERARCHY SEARCH ---
        private void AutoCollectRenderers()
        {
            ClearGroups();

            Transform root = this.transform; // Fix: Searches the object this is attached to, not "thermal"

            AddRenderersByPrefix(root, "Shell_Outer", _shell);
            AddRenderersByPrefix(root, "TubeBundle", _tubeBundle);
            AddRenderersByPrefix(root, "Catalyst", _catalyst);
            AddRenderersByPrefix(root, "TubeSheet", _tubesheets);
            AddRenderersByPrefix(root, "Retainer", _retainers);
            AddRenderersByPrefix(root, "Inlet_Plenum", _plenumIn);
            AddRenderersByPrefix(root, "Outlet_Plenum", _plenumOut);
            AddRenderersByPrefix(root, "Feed", _pipesFeed);
            AddRenderersByPrefix(root, "Product", _pipesProd);
            AddRenderersByPrefix(root, "Coolant", _pipesCool);

            RememberOriginalsForAllGroups();
        }

        private void AddRenderersByPrefix(Transform root, string prefix, List<Renderer> list)
        {
            var allTransforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var t in allTransforms)
            {
                if (t.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    var rs = t.GetComponentsInChildren<Renderer>(true);
                    foreach (var r in rs) if (r != null && !list.Contains(r)) list.Add(r);
                }
            }
        }

        public void SetThermalOverlayEnabled(bool enabled)
        {
            if (ThermalOverlayEnabled == enabled) return;
            ThermalOverlayEnabled = enabled;
            
            if (enabled) {
                _thermalApplied = false; // Forces re-application in Update
            } else {
                RestoreOriginalMaterials();
                _thermalApplied = false;
            }
        }

        public void SetShellVisible(bool visible) => ShellVisible = visible;
        public void SetInternalsVisible(bool visible) => InternalsVisible = visible;
        public void SetPipesVisible(bool visible) => PipesVisible = visible;

        private void ApplyVisibility()
        {
            foreach (var r in _shell) if (r != null) r.enabled = ShellVisible;
            foreach (var r in _tubeBundle) if (r != null) r.enabled = InternalsVisible;
            foreach (var r in _catalyst) if (r != null) r.enabled = InternalsVisible;
            foreach (var r in _plenumIn) if (r != null) r.enabled = InternalsVisible;
            foreach (var r in _plenumOut) if (r != null) r.enabled = InternalsVisible;
            foreach (var r in _tubesheets) if (r != null) r.enabled = InternalsVisible;
            foreach (var r in _retainers) if (r != null) r.enabled = InternalsVisible;
            foreach (var r in _pipesFeed) if (r != null) r.enabled = PipesVisible;
            foreach (var r in _pipesProd) if (r != null) r.enabled = PipesVisible;
            foreach (var r in _pipesCool) if (r != null) r.enabled = PipesVisible;
        }

        // ---------------- State / Texture ----------------
        private void EnsureTexture()
        {
            if (tempTex == null || tempTex.width != AxialCells || tempTex.height != texH)
            {
                if (tempTex != null) Destroy(tempTex);
                tempTex = new Texture2D(AxialCells, texH, TextureFormat.RGBA32, false, true);
                tempTex.wrapMode = TextureWrapMode.Clamp;
                tempTex.filterMode = FilterMode.Bilinear;
                tempPixels = new Color[AxialCells * texH];
            }
        }

        private void UpdateThermalTexture2D()
        {
            float tMin = VizTmin_C;
            float tMax = VizTmax_C;
            float inv = 1f / Mathf.Max(1e-6f, (tMax - tMin));

            for (int y = 0; y < texH; y++)
            {
                float v = y / Mathf.Max(1f, (texH - 1f));
                float radial = 1f - 0.18f * Mathf.Pow(Mathf.Abs(v - 0.5f) * 2f, 1.25f);

                for (int x = 0; x < AxialCells; x++)
                {
                    float z01 = x / Mathf.Max(1f, (AxialCells - 1f));
                    float baseT = T[x];
                    float inletProtection = Mathf.SmoothStep(0.0f, 0.15f, z01);

                    float blob1 = Mathf.Exp(-Mathf.Pow((z01 - 0.38f) / 0.10f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.60f) / 0.22f, 2f));
                    float blob2 = Mathf.Exp(-Mathf.Pow((z01 - 0.55f) / 0.14f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.35f) / 0.26f, 2f));
                    float island = ((0.90f * blob1 + 0.75f * blob2) * HotspotStrength) * inletProtection;

                    float n = (Mathf.PerlinNoise(z01 * 7.5f + _noiseT, v * 6.2f + 2.1f) - 0.5f) * 2f;
                    float patch = (Patchiness * 30f * n) * inletProtection;

                    float Tvis = (z01 < 0.05f) ? baseT : (baseT * radial + island * 180f + patch);
                    float tn = Mathf.Clamp01((Tvis - tMin) * inv);
                    tn = ApplyContrastGamma(tn, Contrast, Gamma);

                    Color c = IronbowThermal(tn);
                    c.r = Mathf.Clamp01(c.r * ThermalGlow);
                    c.g = Mathf.Clamp01(c.g * ThermalGlow);
                    c.b = Mathf.Clamp01(c.b * ThermalGlow);
                    c.a = 1f;

                    tempPixels[y * AxialCells + x] = c;
                }
            }
            tempTex.SetPixels(tempPixels);
            tempTex.Apply(false, false);
        }

        private void RememberOriginalsForAllGroups()
        {
            RememberOriginalGroup(_shell);
            RememberOriginalGroup(_tubeBundle);
            RememberOriginalGroup(_catalyst);
            RememberOriginalGroup(_plenumIn);
            RememberOriginalGroup(_plenumOut);
            RememberOriginalGroup(_tubesheets);
            RememberOriginalGroup(_retainers);
            RememberOriginalGroup(_pipesFeed);
            RememberOriginalGroup(_pipesProd);
            RememberOriginalGroup(_pipesCool);
        }

        private void RememberOriginalGroup(List<Renderer> group)
        {
            foreach (var r in group)
            {
                if (r != null && !_originalMats.ContainsKey(r)) 
                    _originalMats[r] = r.sharedMaterials;
            }
        }

        private void RestoreOriginalMaterials()
        {
            foreach (var kv in _originalMats)
                if (kv.Key != null && kv.Value != null) kv.Key.sharedMaterials = kv.Value;
        }

        private void ClearGroups()
        {
            _shell.Clear(); _tubeBundle.Clear(); _catalyst.Clear();
            _plenumIn.Clear(); _plenumOut.Clear(); _tubesheets.Clear();
            _retainers.Clear(); _pipesFeed.Clear(); _pipesProd.Clear(); _pipesCool.Clear();
        }

        private void ApplyRuntimeThermalMaterials()
        {
            foreach (var r in _shell) SetupThermalSurface(r, ShellSolid ? SurfaceMode.SolidThermal : SurfaceMode.CoolantVolume);
            foreach (var r in _tubeBundle) SetupThermalSurface(r, SurfaceMode.SolidThermal);
            foreach (var r in _catalyst) SetupThermalSurface(r, SurfaceMode.SolidThermal);
            foreach (var r in _tubesheets) SetupThermalSurface(r, SurfaceMode.SolidThermal);
            foreach (var r in _retainers) SetupThermalSurface(r, SurfaceMode.SolidThermal);
            foreach (var r in _plenumIn) SetupThermalSurface(r, SurfaceMode.SolidThermal);
            foreach (var r in _plenumOut) SetupThermalSurface(r, SurfaceMode.SolidThermal);
            foreach (var r in _pipesFeed) SetupThermalSurface(r, SurfaceMode.SolidThermal);
            foreach (var r in _pipesProd) SetupThermalSurface(r, SurfaceMode.SolidThermal);
            foreach (var r in _pipesCool) SetupThermalSurface(r, SurfaceMode.SolidThermal);
        }

        private enum SurfaceMode { SolidThermal, CoolantVolume }

        private void SetupThermalSurface(Renderer r, SurfaceMode mode)
        {
            if (r == null) return;
            var mat = GetOrCreateRuntimeMaterial(r, mode);
            if (mat == null) return;

            bool transparent = (mode == SurfaceMode.CoolantVolume);
            float alpha = transparent ? ShellAlpha : 1f;

            SetTexture(mat, tempTex);
            ApplyBlendAndQueue(mat, transparent, alpha);
        }

        private Material GetOrCreateRuntimeMaterial(Renderer r, SurfaceMode mode)
        {
            if (_runtimeMats.TryGetValue(r, out var existing) && existing != null) return existing;

            Shader sh = (_urpUnlit != null) ? _urpUnlit : _builtinUnlit;
            if (sh == null) return r.sharedMaterial;

            var mat = new Material(sh);
            mat.name = "Runtime_Thermal_" + mode.ToString();
            
            // 🔴 THE FIX: Use .materials instead of .sharedMaterial. 
            // This forces Unity to create an instance and prevents it from permanently wiping the asset when you hit Stop.
            // We also force at least 1 slot just in case the prefab is already corrupted.
            int matCount = Mathf.Max(1, r.sharedMaterials.Length);
            Material[] newMats = new Material[matCount];
            for (int i = 0; i < matCount; i++) newMats[i] = mat;
            
            r.materials = newMats; 

            _runtimeMats[r] = mat;
            return mat;
        }

        private static void SetTexture(Material m, Texture2D tex)
        {
            if (m == null || tex == null) return;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        }

        private static void ApplyBlendAndQueue(Material m, bool transparent, float alpha)
        {
            if (m == null) return;
            Color tint = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Color")) m.SetColor("_Color", tint);

            if (!transparent)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 1f);
                m.SetOverrideTag("RenderType", "Opaque");
                m.renderQueue = (int)RenderQueue.Geometry;
            }
            else
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent + 100;
            }
        }

        private void PushThermalToAllParts()
        {
            Vector4 st = new Vector4(TextureTilingX, 1f, TextureOffsetX, 0f);
            foreach (var kv in _runtimeMats)
            {
                Material m = kv.Value;
                if (m != null)
                {
                    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tempTex);
                    if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tempTex);
                    if (m.HasProperty("_BaseMap_ST")) m.SetVector("_BaseMap_ST", st);
                    if (m.HasProperty("_MainTex_ST")) m.SetVector("_MainTex_ST", st);
                }
            }

            ApplyGroupThermal(_shell, InletTemperature_C, _MaxTemperature_C, OutletTemperature_C, false);
            ApplyGroupThermal(_tubeBundle, InletTemperature_C, _MaxTemperature_C, OutletTemperature_C, true);
            ApplyGroupThermal(_catalyst, InletTemperature_C, _MaxTemperature_C, OutletTemperature_C, true);
        }

        private void ApplyGroupThermal(List<Renderer> group, float Tin, float Thot, float Tend, bool isCore)
        {
            foreach (var r in group)
            {
                // 🔴 THE FIX: Read directly from our dictionary (_runtimeMats), completely bypassing 
                // Unity's potentially corrupted Renderer state.
                if (r == null || !_runtimeMats.TryGetValue(r, out Material m) || m == null) continue;

                float t = isCore ? Thot : Mathf.Lerp(Tin, Tend, 0.55f);
                Color c = ThermalColorFromTemp(t, 1f);
                float mix = isCore ? 0.30f : 0.18f;

                Color current = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                Color tint = new Color(Mathf.Lerp(1f, c.r, mix), Mathf.Lerp(1f, c.g, mix), Mathf.Lerp(1f, c.b, mix), current.a);

                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
                if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
            }
        }
        private Color ThermalColorFromTemp(float tempC, float alpha)
        {
            float tn = Mathf.Clamp01((tempC - VizTmin_C) / Mathf.Max(1e-6f, (VizTmax_C - VizTmin_C)));
            tn = ApplyContrastGamma(tn, Contrast, Gamma);
            Color c = IronbowThermal(tn);
            c.r = Mathf.Clamp01(c.r * ThermalGlow);
            c.g = Mathf.Clamp01(c.g * ThermalGlow);
            c.b = Mathf.Clamp01(c.b * ThermalGlow);
            c.a = alpha;
            return c;
        }

        private static float ApplyContrastGamma(float t, float contrast, float gamma)
        {
            t = Mathf.Clamp01((t - 0.5f) * contrast + 0.5f);
            return Mathf.Clamp01(Mathf.Pow(t, Mathf.Max(0.001f, gamma)));
        }

        private static Color IronbowThermal(float t)
        {
            t = Mathf.Clamp01(t);
            Color c0 = new Color(0.02f, 0.02f, 0.08f);
            Color c1 = new Color(0.10f, 0.05f, 0.35f);
            Color c2 = new Color(0.03f, 0.35f, 0.85f);
            Color c3 = new Color(0.00f, 0.90f, 0.90f);
            Color c4 = new Color(0.10f, 0.90f, 0.20f);
            Color c5 = new Color(0.98f, 0.95f, 0.12f);
            Color c6 = new Color(0.98f, 0.45f, 0.05f);
            Color c7 = new Color(1.00f, 0.98f, 0.95f);

            if (t < 0.12f) return Color.Lerp(c0, c1, t / 0.12f);
            if (t < 0.28f) return Color.Lerp(c1, c2, (t - 0.12f) / 0.16f);
            if (t < 0.45f) return Color.Lerp(c2, c3, (t - 0.28f) / 0.17f);
            if (t < 0.62f) return Color.Lerp(c3, c4, (t - 0.45f) / 0.17f);
            if (t < 0.78f) return Color.Lerp(c4, c5, (t - 0.62f) / 0.16f);
            if (t < 0.92f) return Color.Lerp(c5, c6, (t - 0.78f) / 0.14f);
            return Color.Lerp(c6, c7, (t - 0.92f) / 0.08f);
        }
    }
}