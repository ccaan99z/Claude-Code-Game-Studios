using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

[InitializeOnLoad]
public static class Airbase04Check
{
    const string Path04 = "Assets/AirWarfareDemo/Map01_v03/Airbase_v04.unity";
    const string Key = "Airbase04.Test";
    static Airbase04Check()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key,false)) return;
            SessionState.SetBool(Key,false);
            EditorApplication.delayCall += Run;
        };
    }

    public static void Prepare()
    {
        if (EditorSceneManager.GetActiveScene().isDirty) return;
        if (!File.Exists(Path04))
        {
            if (!AssetDatabase.CopyAsset(Path04.Replace("v04.", "v03."), Path04)) return;
            var scene = EditorSceneManager.OpenScene(Path04);
            var controller = Camera.main.gameObject.AddComponent<AirbaseCamera04>();
            controller.valley = Terrain.activeTerrain;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) return;
        }
        EditorSceneManager.OpenScene(Path04);
        SessionState.SetBool(Key,true);
        EditorApplication.EnterPlaymode();
    }

    static void Run()
    {
        try
        {
            Camera.main.GetComponent<AirbaseCamera04>().CheckPlay();
            Debug.Log("Airbase04 PLAY PASS");
        }
        catch (System.Exception e) { Debug.LogException(e); }
        finally { EditorApplication.ExitPlaymode(); }
    }
}
