using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Astra {
public static class AstraBuilder {
    const string Root="Assets/Art/Astra/";
    const string Out=Root+"Resources/Astra/";
    [MenuItem("Tools/Astra/Create Visual Demo")]
    public static void Build(){
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!shader) throw new System.Exception("URP Lit shader missing");
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        string[] labels={"Hull","Glass","Steel","Stripe","Heat"};
        Color[] colors={new Color(.47f,.55f,.63f),new Color(.04f,.18f,.23f),new Color(.13f,.16f,.2f),Color.cyan,new Color(1,.46f,.12f)};
        var mats=new Material[5];
        for(int j=0;j<5;j++){
            string path=Out+labels[j]+".mat";
            mats[j]=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mats[j]) continue;
            var m=mats[j]=new Material(shader);
            m.color=colors[j];
            m.SetFloat("_Smoothness",j==1?.92f:.38f);
            if(j==4){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",colors[j]*4);}
            AssetDatabase.CreateAsset(m,path);
        }
        foreach(string id in AstraDemo.Types){
            var root=new GameObject(id);
            var group=root.AddComponent<LODGroup>();
            var levels=new LOD[3];
            for(int k=0;k<3;k++){
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Models/"+id+k+".obj");
                if(!model) throw new System.Exception("Missing OBJ "+id+k);
                var child=Object.Instantiate(model,root.transform,false);
                child.name="LOD"+k;
                var renderers=child.GetComponentsInChildren<Renderer>();
                foreach(var r in renderers){
                    var a=r.sharedMaterials;
                    for(int i=0;i<a.Length;i++){
                        int slot=a[i]?System.Array.FindIndex(labels,s=>a[i].name.Contains(s)):-1;
                        a[i]=mats[slot<0?Mathf.Min(i,4):slot];
                    }
                    r.sharedMaterials=a;
                }
                levels[k]=new LOD(new[]{.085f,.025f,.0001f}[k],renderers);
            }
            group.SetLODs(levels); group.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(root,Out+id+".prefab");
            Object.DestroyImmediate(root);
        }
        string pathV=Out+"Grade.asset";
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(pathV);
        if(!profile){
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile,pathV);
            var b=profile.Add<Bloom>(); b.intensity.Override(.32f); b.threshold.Override(.95f);
            profile.Add<Vignette>().intensity.Override(.17f);
            var grade=profile.Add<ColorAdjustments>(); grade.contrast.Override(12); grade.saturation.Override(-6);
            foreach(var c in profile.components){c.name=c.GetType().Name;AssetDatabase.AddObjectToAsset(c,profile);}
            EditorUtility.SetDirty(profile);
        }
        var go=new GameObject("Astra Visual Demo");
        go.AddComponent<AstraDemo>();
        var vol=go.AddComponent<Volume>();vol.isGlobal=true;vol.sharedProfile=profile;
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene,AssetDatabase.GenerateUniqueAssetPath(Root+"AstraDemo.unity"));
    }
}
}
