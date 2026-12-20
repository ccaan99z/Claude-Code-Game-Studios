using UnityEditor;
using UnityEngine;

namespace Astra
{
    /// <summary>Logs compile messages for the Astra shaders. Batch: -executeMethod Astra.AstraShaderReport.Run</summary>
    public static class AstraShaderReport
    {
        [MenuItem("AirRTS/Astra/Report Shader Errors")]
        public static void Run()
        {
            foreach (var refName in new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Particles/Unlit" })
            {
                var r = Shader.Find(refName);
                Debug.Log($"[AstraShader] reference {refName}: found={r != null} hasError={(r != null && ShaderUtil.ShaderHasError(r))} messages={(r != null ? ShaderUtil.GetShaderMessages(r).Length : -1)}");
            }
            foreach (var id in new[] { "Land", "River", "Sky", "Puff" })
            {
                var s = Resources.Load<Shader>("Astra/" + id);
                if (s == null) { Debug.LogError($"[AstraShader] {id}: missing"); continue; }
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(s), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                s = Resources.Load<Shader>("Astra/" + id);
                var msgs = ShaderUtil.GetShaderMessages(s);
                Debug.Log($"[AstraShader] {id}: hasError={ShaderUtil.ShaderHasError(s)} supported={s.isSupported} messages={msgs.Length}");
                foreach (var m in msgs)
                    Debug.Log($"[AstraShader] {id} {m.severity} line {m.line} [{m.platform}]: {m.message} {m.messageDetails}");
            }
        }
    }
}
