using AirRTS.Core;
using AirRTS.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astra
{
    /// <summary>
    /// Adds the Astra visuals to the sandbox whenever SandboxSceneBuilder rebuilds it,
    /// if the Astra prefabs exist. The sandbox builder itself does not know Astra.
    /// </summary>
    [InitializeOnLoad]
    public static class AstraSandboxHook
    {
        const string GradePath = "Assets/Art/Astra/Resources/Astra/Grade.asset";

        static AstraSandboxHook()
        {
            SandboxSceneBuilder.BeforeSave -= AddToSandbox;
            SandboxSceneBuilder.BeforeSave += AddToSandbox;
        }

        static void AddToSandbox(SandboxBootstrap bootstrap)
        {
            foreach (var id in AstraDemo.Types)
            {
                if (Resources.Load<GameObject>("Astra/" + id) == null)
                {
                    Debug.LogWarning("[Astra] Prefabs missing, sandbox built without Astra visuals. Run Tools > Astra > Create Visual Demo, then rebuild.");
                    return;
                }
            }

            var go = new GameObject("AstraVisuals");
            go.AddComponent<AstraSandboxBridge>().Configure(bootstrap);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GradePath);
            if (profile != null)
            {
                var volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
            }
            Debug.Log("[Astra] Added AstraVisuals (fighter/recon models, effects, grade volume) to the sandbox.");
        }

        /// <summary>Builds the Astra prefabs if needed, then rebuilds the sandbox with them.</summary>
        [MenuItem("AirRTS/Astra/Rebuild Sandbox With Astra Visuals")]
        public static void RebuildSandboxWithAstra()
        {
            if (Resources.Load<GameObject>("Astra/" + AstraDemo.Types[0]) == null) AstraBuilder.Build();
            SandboxSceneBuilder.BuildSandbox();
        }
    }
}
