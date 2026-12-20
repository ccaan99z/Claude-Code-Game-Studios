using System.Collections;
using UnityEngine;

namespace Astra {

/// <summary>The six preview effects of the Astra visual package.</summary>
public enum AstraEffect { Missile, Explosion, Flares, ECM, CrashSmoke, Tracer }

public sealed partial class AstraDemo {
    AstraEffectPlayer fx;

    /// <summary>Plays a preview effect at a plane (API kept as KURULUM.md describes it).</summary>
    public void Preview(AstraEffect kind,Transform plane){
        if(!fx)fx=Node("Effects").AddComponent<AstraEffectPlayer>();
        fx.Preview(kind,plane);
    }
}
}
