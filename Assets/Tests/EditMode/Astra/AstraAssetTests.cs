using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Astra.Tests
{
    /// <summary>Checks the assets Tools &gt; Astra &gt; Create Visual Demo generates and the shaders it ships.</summary>
    public class AstraAssetTests
    {
        static readonly string[] Shaders = { "Land", "River", "Sky", "Puff" };

        static int Triangles(Renderer[] renderers)
        {
            int n = 0;
            foreach (var r in renderers)
                if (r is MeshRenderer && r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
                    for (int s = 0; s < f.sharedMesh.subMeshCount; s++)
                        n += (int)f.sharedMesh.GetIndexCount(s) / 3;
            return n;
        }

        [Test]
        public void Prefabs_EachHasThreeLodsWithFewerTrianglesPerLevel()
        {
            foreach (var id in AstraDemo.Types)
            {
                var prefab = Resources.Load<GameObject>("Astra/" + id);
                Assert.IsNotNull(prefab, $"Resources/Astra/{id} missing");
                Assert.IsTrue(prefab.TryGetComponent(out LODGroup group), $"{id} has no LODGroup");
                var lods = group.GetLODs();
                Assert.AreEqual(3, lods.Length, $"{id} LOD count");
                int previous = int.MaxValue;
                for (int k = 0; k < lods.Length; k++)
                {
                    Assert.IsNotEmpty(lods[k].renderers, $"{id} LOD{k} has no renderers");
                    int tris = Triangles(lods[k].renderers);
                    Assert.Greater(tris, 0, $"{id} LOD{k} empty mesh");
                    Assert.Less(tris, previous, $"{id} LOD{k} not lighter than LOD{k - 1}");
                    previous = tris;
                }
            }
        }

        [Test]
        public void Shaders_LoadCompileAndAreSupported()
        {
            foreach (var id in Shaders)
            {
                var shader = Resources.Load<Shader>("Astra/" + id);
                Assert.IsNotNull(shader, $"Resources/Astra/{id} shader missing");
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), $"{id} shader has compile errors");
                Assert.IsTrue(shader.isSupported, $"{id} shader not supported on this GPU");
            }
        }

        [Test]
        public void GradeProfile_HasBloomVignetteAndColorAdjustments()
        {
            var profile = Resources.Load<VolumeProfile>("Astra/Grade");
            Assert.IsNotNull(profile, "Resources/Astra/Grade missing");
            Assert.IsTrue(profile.Has<Bloom>());
            Assert.IsTrue(profile.Has<Vignette>());
            Assert.IsTrue(profile.Has<ColorAdjustments>());
        }

        [Test]
        public void UnitCatalog_SahinIsFighterKuzgunIsReconOthersUnused()
        {
            Assert.AreEqual("air_fighter", AstraUnitCatalog.GddUnitId(0));
            Assert.IsNull(AstraUnitCatalog.GddUnitId(1));
            Assert.AreEqual("air_recon", AstraUnitCatalog.GddUnitId(2));
            Assert.IsNull(AstraUnitCatalog.GddUnitId(3));
            Assert.IsNull(AstraUnitCatalog.GddUnitId(-1));
            Assert.IsNull(AstraUnitCatalog.GddUnitId(99));
        }
    }
}
