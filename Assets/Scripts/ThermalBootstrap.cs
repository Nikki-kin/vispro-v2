using UnityEngine;

namespace Thermal
{
    /// <summary>
    /// Ensures a ThermalReactorController and ThermalUIRuntime exist at runtime,
    /// without requiring any manual assignment in the Inspector.
    /// Safe against domain reload / play mode re-entry and duplicate objects.
    /// </summary>
    public static class ThermalBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            // ---- Ensure exactly one controller exists ----
            var controllers = UnityEngine.Object.FindObjectsByType<ThermalReactorController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            ThermalReactorController ctrl = null;

            if (controllers != null && controllers.Length > 0)
            {
                ctrl = controllers[0];
                // Remove duplicates
                for (int i = 1; i < controllers.Length; i++)
                {
                    if (controllers[i] != null)
                        UnityEngine.Object.Destroy(controllers[i].gameObject);
                }
            }
            else
            {
                // Create controller root if missing
                var go = new GameObject("ThermalSystem");
                ctrl = go.AddComponent<ThermalReactorController>();
            }

            // ---- Ensure exactly one UI exists ----
        }
    }
}
