using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Only the demo camera needs long shadows. Never save changes to renderer assets.
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class AirbaseShadowRange : MonoBehaviour
{
    UniversalRenderPipelineAsset active;
    float previous;
    Camera target;
    void OnEnable(){
        target=GetComponent<Camera>();
        RenderPipelineManager.beginCameraRendering+=Before;
        RenderPipelineManager.endCameraRendering+=After;
    }
    void OnDisable(){
        RenderPipelineManager.beginCameraRendering-=Before;
        RenderPipelineManager.endCameraRendering-=After;
        Restore();
    }
    void Before(ScriptableRenderContext context,Camera cam){
        if(cam!=target || active!=null || !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset p))return;
        float range=Mathf.Min(720f,Mathf.Max(0,cam.transform.position.y-104f)*1.7f+cam.orthographicSize*.6f);
        if(range<=p.shadowDistance)return;
        previous=p.shadowDistance;
        active=p;
        p.shadowDistance=range;
    }
    void After(ScriptableRenderContext context,Camera cam){if(cam==target)Restore();}
    void Restore(){if(active!=null)active.shadowDistance=previous;active=null;}
}
