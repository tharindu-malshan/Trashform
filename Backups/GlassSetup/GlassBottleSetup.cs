using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using V=UnityEngine.Vector3;
using O=UnityEngine.Object;

static class GlassBottleSetup
{
 const string folder="Assets/Prefabs/Waste/";
 const string dest=folder+"GlassBottle_Collectible.prefab";
 const string log="Backups/GlassSetup/report.txt";
 static void Note(string s)=>File.AppendAllText(log,s+"\n");
 static Bounds Visible(GameObject go){
  var renderers=go.GetComponentsInChildren<MeshRenderer>().Where(m=>m.enabled).ToArray();
  var b=renderers.First().bounds;
  foreach(var m in renderers)b.Encapsulate(m.bounds);
  return b;
 }
 static GameObject Make(){
  if(File.Exists(dest))return AssetDatabase.LoadAssetAtPath<GameObject>(dest);
  var root=new GameObject("GlassBottle_Collectible");
  try{
   var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Waste/trashform_glass_bottle.fbx");
   var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);
   var size=Visible(model).size;
   Note("Model "+size);
   if(size.y>=size.x && size.y>=size.z)model.transform.Rotate(V.right,90,Space.World);
   else if(size.x>size.z)model.transform.Rotate(V.up,90,Space.World);
   model.transform.localScale*=.95f/Visible(model).size.z;
   model.transform.position-=Visible(model).center;
   Note("Final "+Visible(model));
   var col=root.AddComponent<BoxCollider>();
   col.size=Visible(model).size+new V(.1f,.09f,.04f);col.isTrigger=true;
   var rb=root.AddComponent<Rigidbody>();rb.useGravity=false;rb.isKinematic=true;
   var wc=root.AddComponent<WasteCollector>();
   EditorUtility.CopySerialized(AssetDatabase.LoadAssetAtPath<GameObject>(folder+"PlasticBottle_Collectible.prefab").GetComponent<WasteCollector>(),wc);
   wc.wasteType=WasteType.Glass;wc.wasteItemType=WasteItemType.GlassBottle;
   root.AddComponent<WasteItem>().wasteType=WasteType.Glass;
   return PrefabUtility.SaveAsPrefabAsset(root,dest);
  }finally{O.DestroyImmediate(root);}
 }
 static T Find<T>(Scene s) where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).Single();
 static void Fill(Scene s,GameObject prefab){
  var parent=Find<WasteScoreManager>(s).wasteParent;
  var list=parent.Cast<Transform>().ToList();
  int count=list.Count(t=>t.GetComponent<WasteCollector>().wasteItemType==WasteItemType.GlassBottle);
  if(count==6)return;
  if(count!=0)throw new Exception("Unexpected existing glass pickups");
  bool polluted=s.name.Contains("Polluted");
  var goals=new[]{new V(2,0,9),new V(-2,0,-21),new V(22,0,2),new V(-21,0,-2),new V(-28,0,24),new V(26,0,-22)};
  Physics.SyncTransforms();
  int index=0;
  foreach(var goal in goals){
   var options=from t in list.Take(parent.childCount-index)
     from i in Enumerable.Range(0,16)
     let angle=i*22.5f
     let p=V.Scale(t.position,new V(1,0,1))+Quaternion.Euler(0,angle,0)*V.forward*3f
     where p.magnitude>4 && Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.z))<33.8f
     where !polluted || new[]{-32,0,32}.Any(r=>Mathf.Min(Mathf.Abs(p.x-r),Mathf.Abs(p.z-r))<2.45f)
     where list.All(q=>V.Scale(q.position-p,new V(1,0,1)).magnitude>2.45f)
     orderby (p-goal).sqrMagnitude
     select p;
   bool placed=false;
   foreach(var spot in options){
    V p=spot;
    var hits=Physics.RaycastAll(p+V.up*3,V.down,4,~0,QueryTriggerInteraction.Ignore).Where(h=>h.collider.gameObject.scene==s).OrderByDescending(h=>h.point.y).ToArray();
    if(hits.Length==0 || hits[0].point.y>.35f || hits[0].normal.y<.95f)continue;
    p.y=polluted?.1f:hits[0].point.y;
    if(Physics.OverlapBox(p+V.up*.95f,new V(.65f,.8f,.65f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore).Any(c=>c.gameObject.scene==s))continue;
    var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
    obj.name="GlassBottle_"+(++index).ToString("00");
    obj.transform.rotation=Quaternion.Euler(0,17+index*53,0);
    obj.transform.position=p+V.up*(Visible(obj).extents.y+.035f);
    list.Add(obj.transform);placed=true;Note(obj.name+" "+obj.transform.position+" "+hits[0].collider.name);break;
   }
   if(!placed)throw new Exception("No free spot");
  }
  Note(s.name+" total "+parent.childCount);
 }
 [MenuItem("TRASHFORM/Add Glass Bottles")]
 static void Run(){
  File.WriteAllText(log,"Starting\n");
  try{
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Play mode");
   var prefab=Make();
   if(!prefab.GetComponent<WasteCollector>().collectSound || prefab.GetComponent<WasteItem>().wasteType!=WasteType.Glass)throw new Exception("Prefab check");
   foreach(string file in new[]{"Level2_Recycle/Level2_Recycle","Level1_CleanCity/Level1_CleanCity","Level1_PollutedCity1/Level1_PollutedCity"}){
    string path="Assets/Scenes/"+file+".unity";
    var s=SceneManager.GetSceneByPath(path);
    bool opened=!s.isLoaded;
    if(opened)s=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
    try{
     if(s.isDirty)throw new Exception("Unsaved scene "+path);
     if(file.StartsWith("Level2")){
      var sp=Find<Level2WasteSpawner>(s);sp.glassBottlePrefab=prefab;EditorUtility.SetDirty(sp);
      Note("Level 2 linked "+sp.glassBottlePrefab.name);
     }else Fill(s,prefab);
     EditorSceneManager.MarkSceneDirty(s);
     if(!EditorSceneManager.SaveScene(s))throw new Exception("Save failed");
    }finally{if(opened)EditorSceneManager.CloseScene(s,true);}
   }
   Note("Complete");
  }catch(Exception e){Note(e.ToString());Debug.LogException(e);}
 }
}
