using UnityEngine;
namespace Astra {
public sealed partial class AstraDemo {
    static readonly Color Ink=new Color(.025f,.068f,.105f,.94f),Blue=new Color(.19f,.89f,.94f),Red=new Color(1,.37f,.28f),Gold=new Color(1,.74f,.29f);
    static readonly string[] Effects={"Füze","Patlama","Flare","ECM","Düşüş izi","Uçaksavar"};
    GUIStyle font;
    void Box(Rect r,Color c){
        GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
    }
    void Label(Rect r,string s,Color c,int px=14){
        font.fontSize=px;font.normal.textColor=c;GUI.Label(r,s,font);
    }
    bool Btn(Rect r,string s,bool selected=false){
        bool hover=r.Contains(Event.current.mousePosition);
        Box(r,selected?Blue:Ink);
        Box(new Rect(r.x,r.y,r.width,2),hover?Gold:Blue);
        Label(r,s,selected?Ink:Color.white);
        return GUI.Button(r,GUIContent.none,GUIStyle.none);
    }
    void Line(Vector2 a,Vector2 b,Color c,float w=2){
        var m=GUI.matrix;var d=b-a;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
        Box(new Rect(a.x,a.y,d.magnitude,w),c);GUI.matrix=m;
    }
    void Ring(Vector2 p,float r,Color c){
        Vector2 a=p+Vector2.right*r;
        for(int i=1;i<=80;i++){
            float t=i*Mathf.PI/40;
            var b=p+r*new Vector2(Mathf.Cos(t),Mathf.Sin(t));
            Line(a,b,c,1.5f);a=b;
        }
    }
    void Bar(float y,string title,float value,Color c){
        Label(new Rect(238,y,218,20),title,Color.white);
        Box(new Rect(244,y+23,206,6),Color.gray);
        Box(new Rect(244,y+23,206*Mathf.Clamp01(value),6),c);
    }
    Vector2 ScreenPoint(Vector3 pos){
        var v=cam.WorldToScreenPoint(pos);
        return new Vector2(v.x,Screen.height-v.y);
    }
    void OnGUI(){
        if(!cam||active==null)return;
        if(font==null)font=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
        float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float w=Screen.width/scale,h=Screen.height/scale;
        var mini=new Rect(20,h-210,190,190);
        if(strategic){
            Box(new Rect(0,0,w,h),new Color(.01f,.045f,.09f,.4f));
            for(int k=-2000;k<=2000;k+=2000){
                Vector2 P(float x,float z)=>ScreenPoint(new Vector3(x,0,z))/scale;
                var border=new Color(.76f,.88f,1,.52f);
                Line(P(k,-4000),P(k,4000),border,1);
                Line(P(-4000,k),P(4000,k),border,1);
            }
            var center=ScreenPoint(active.model.position)/scale;
            float ratio=h/(cam.orthographicSize*2);
            Ring(center,ratio*1500,Blue);Ring(center,ratio*800,Gold);
            Label(new Rect(w-285,75,265,24),"RADAR   1.5 km",Blue);
            Label(new Rect(w-285,99,265,24),"MENZİL   800 m",Gold);
        }
        Box(new Rect(14,h-216,202,202),Ink);GUI.DrawTexture(mini,map);
        var occupied=new System.Collections.Generic.List<Vector2>();
        foreach(var f in fleet){
            var pos=f.model.position;var c=f.hostile?Red:Blue;
            Vector2 pt=mini.center+new Vector2(pos.x,-pos.z)*(mini.width/8000);
            Box(new Rect(pt.x-3,pt.y-3,6,6),f==active?Gold:c);
            if(cam.WorldToScreenPoint(pos).z<0)continue;
            var p=ScreenPoint(pos)/scale;
            if(strategic){
                var anchor=p;
                while(occupied.Exists(other=>(other-p).sqrMagnitude<34*34))p.x+=36;
                occupied.Add(p);
                if(p!=anchor)Line(anchor,p,c,1);
                Box(new Rect(p.x-13,p.y-11,26,22),Ink);
                for(int s=-1;s<=1;s+=2){
                    var q=p+new Vector2(s*13,0);
                    Line(p+Vector2.down*13,q,c);
                    Line(q,f.hostile?p+Vector2.up*13:q+Vector2.up*10,c);
                }
                Label(new Rect(p.x-10,p.y-9,20,19),Roles[f.type].Substring(0,1),c,12);
            }
            if(f==active){
                float r=strategic?18:Mathf.Clamp(15*h/distance,20,155);
                for(int a=-1;a<=1;a+=2)for(int b=-1;b<=1;b+=2){
                    var q=p+new Vector2(a,b)*r;
                    Line(q,q-Vector2.right*a*10,Gold);Line(q,q-Vector2.up*b*10,Gold);
                }
            }
            if(!f.hostile&&GUI.Button(new Rect(p.x-16,p.y-16,32,32),GUIContent.none,GUIStyle.none))active=f;
        }
        if(GUI.Button(mini,GUIContent.none,GUIStyle.none))strategic=!strategic;
        Box(new Rect(14,14,256,44),Ink);Label(new Rect(14,14,256,44),"AIR WARFARE    /    RTS",Blue,19);
        if(Btn(new Rect(280,14,155,44),strategic?"RTS KAMERA":"STRATEJİK HARİTA",strategic))strategic=!strategic;
        if(Btn(new Rect(442,14,112,44),evening?"GÜNDÜZ":"AKŞAM"))Lighting(!evening);
        if(Btn(new Rect(562,14,50,44),"−"))distance=Mathf.Min(1600,distance*1.5f);
        if(Btn(new Rect(618,14,50,44),"+"))distance=Mathf.Max(45,distance/1.5f);
        if(Btn(new Rect(675,14,140,44),"SONRAKİ UÇAK")){
            do{active=fleet[(fleet.IndexOf(active)+1)%fleet.Count];}while(active.hostile);
        }
        Box(new Rect(226,h-157,242,143),Ink);
        Label(new Rect(228,h-147,238,30),Types[active.type].ToUpperInvariant()+"   /   "+Roles[active.type],Blue,16);
        Bar(h-108,"YAKIT    "+Mathf.RoundToInt(active.fuel*100)+"%",active.fuel,Blue);
        Bar(h-65,"MÜHİMMAT    "+active.ammo,active.ammo/(8f-active.type),Gold);
        LabelPanel(w-552,h-113,"DESTE    /    BİRİM ÇAĞIR",538);
        for(int i=0;i<4;i++)if(Btn(new Rect(w-552+135*i,h-75,130,61),Roles[i])){
            if(next<24){
                active=Spawn(i,new Vector3(-1600+next%6*110,490,-900+next/6*110),false);next++;
            }
        }
        if(next>=24)LabelPanel(w-552,h-113,"DESTE TÜKENDİ",538);
        for(int i=0;i<6;i++)if(Btn(new Rect(w-130,155+i*41,116,36),Effects[i])){
            strategic=false;distance=220;Preview((AstraEffect)i,active.model);
            if(i==0&&active.ammo>0)active.ammo--;
        }
        GUI.matrix=old;
    }
    void LabelPanel(float x,float y,string s,float width){
        var r=new Rect(x,y,width,34);Box(r,Ink);Label(r,s,Blue);
    }
}
}
