using UnityEngine;
using UnityEditor;
using System.Linq;
using System.IO;
[InitializeOnLoad]
static class ViewProbe {
 static ViewProbe(){EditorApplication.delayCall+=Report;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=Report;};}
 static void Report(){
 var c=Camera.main; if(!c)return;
 var log="Camera "+c.transform.position+" "+c.transform.forward+"\n";
 var ray=c.ViewportPointToRay(new Vector3(.5f,.5f,0));
 foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
 bool skin=r is SkinnedMeshRenderer;
 if(!skin&&(!r.bounds.IntersectRay(ray,out var d)||d>16))continue;
 log+=r.name+" "+r.bounds+" scale "+r.transform.lossyScale+" "+r.sharedMaterial+"\n";
 if(r is SkinnedMeshRenderer sk){
 var m=new Mesh(); sk.BakeMesh(m);m.RecalculateBounds();log+="Baked "+m.bounds+" world "+sk.transform.TransformPoint(m.bounds.center)+" world size "+Vector3.Scale(m.bounds.size,sk.transform.lossyScale)+" root "+sk.rootBone+"\n";Object.DestroyImmediate(m);}
 }
 foreach(var g in Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsSortMode.None))log+=g.name+" "+g.color+" "+g.rectTransform.rect+"\n";
 File.WriteAllText("Backups/ViewProbe"+Application.isPlaying+".txt",log);
 }
}
