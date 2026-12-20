using System.Collections;
using UnityEngine;

namespace Astra {

/// <summary>The six preview effects of the Astra visual package.</summary>
public enum AstraEffect { Missile, Explosion, Flares, ECM, CrashSmoke, Tracer }

/// <summary>
/// Plays Astra's particle previews (missile trail, explosion, flares, ECM rings,
/// crash smoke, AA tracer) at a target. Visual only: no damage or hit logic.
/// Moved out of AstraDemo so the sandbox can use the same effects.
/// </summary>
public sealed class AstraEffectPlayer : MonoBehaviour {
    Material puff;

    /// <summary>Plays <paramref name="kind"/> at <paramref name="target"/>. Cleans itself up after a few seconds.</summary>
    public void Preview(AstraEffect kind,Transform target){
        if(!target)return;
        if(!puff){
            var shader=Resources.Load<Shader>("Astra/Puff");
            if(!shader){Debug.LogError("[Astra] Resources/Astra/Puff shader missing.");return;}
            puff=new Material(shader){name="Astra Puff (runtime)"};
        }
        StartCoroutine(Emit(kind,target));
    }

    void OnDestroy(){if(puff)Destroy(puff);}

    IEnumerator Emit(AstraEffect kind,Transform plane){
        var go=new GameObject(kind.ToString());
        go.transform.SetParent(transform,false);
        go.transform.position=plane.position;
        var ps=go.AddComponent<ParticleSystem>();
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.loop=false;main.duration=4;main.maxParticles=2500;
        var emission=ps.emission;emission.enabled=false;
        var shape=ps.shape;shape.enabled=false;
        var fade=ps.colorOverLifetime;fade.enabled=true;
        var ramp=new Gradient();
        ramp.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.78f,.4f),new GradientAlphaKey(0,1)});
        fade.color=ramp;
        var size=ps.sizeOverLifetime;size.enabled=true;
        size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.55f,1,1.65f));
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=puff;
        ps.Play();
        void Dot(Vector3 p,Vector3 velocity,float radius,float life,Color color){
            ps.Emit(new ParticleSystem.EmitParams{position=p,velocity=velocity,startSize=radius,startLifetime=life,startColor=color},1);
        }
        Color fire=new Color(1,.48f,.07f),smoke=new Color(.19f,.21f,.24f,.65f);
        var origin=plane.position;
        var up=Vector3.up;var dir=plane.forward;var side=plane.right;
        if(kind==AstraEffect.Explosion){
            for(int i=0;i<115;i++){
                var r=Random.insideUnitSphere;
                Dot(origin,r*36,13,.28f+Random.value*.45f,i%3==0?Color.white:fire);
                Dot(origin+r*3,r*12+up*9,16,1.9f,smoke);
            }
        }else if(kind==AstraEffect.Flares){
            for(int i=-1;i<=1;i+=2)for(int j=0;j<9;j++){
                var v=side*i*(16+j*2)-dir*(12+j)+Random.insideUnitSphere*6;
                Dot(origin,v,6,1.7f,fire);Dot(origin,v,3,1.4f,Color.white);
            }
        }else if(kind==AstraEffect.ECM){
            for(int k=0;k<3;k++){
                for(int i=0;i<144;i++){
                    float a=i*Mathf.PI/72;
                    Dot(origin,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*46,4,1.1f,Color.cyan);
                }
                yield return new WaitForSeconds(.29f);
            }
        }else{
            for(int i=0;i<65;i++){
                if(!plane)break; // target destroyed mid-effect
                float u=i/64f;
                if(kind==AstraEffect.Missile){
                    var p=origin+dir*(9+u*145);
                    Dot(p,up*2,5,1.35f,new Color(.89f,.9f,.91f,.55f));
                    Dot(p,dir*5,4,.09f,fire);Dot(p,dir*7,2,.07f,Color.white);
                }else if(kind==AstraEffect.Tracer){
                    if(i%13<7)Dot(Vector3.Lerp(origin-side*55-up*65,origin+side*17+up*19,u),up*4,2.6f,.075f,fire);
                }else{
                    var p=plane.position-dir*(7+u*70)+up*(24-24*u*u);
                    Dot(p,up*5+Random.insideUnitSphere*3,12,2.35f,smoke);
                    Dot(p,up,6,.32f,fire);
                }
                yield return new WaitForSeconds(.016f);
            }
        }
        Destroy(go,3);
    }
}

public sealed partial class AstraDemo {
    AstraEffectPlayer fx;

    /// <summary>Plays a preview effect at a plane (API kept as KURULUM.md describes it).</summary>
    public void Preview(AstraEffect kind,Transform plane){
        if(!fx)fx=Node("Effects").AddComponent<AstraEffectPlayer>();
        fx.Preview(kind,plane);
    }
}
}
