#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using V=UnityEngine.Vector3;
public class InstallYard:MonoBehaviour {
 const string log="Backups/YardTest.txt", dir="Assets/Models/Level2/RecyclingYard/", md="Assets/Materials/Level2/RecyclingYard/";
 static void L(string s)=>File.AppendAllText(log,s+"\n");
 static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var col);return col;}
 static Dictionary<string,string> colors=new Dictionary<string,string>{
 {"Yard_Ink","192d37"},
 {"Yard_Steel","516771"},
 {"Yard_Zinc","a0b1b1"},
 {"Yard_Ivory","f6f2db"},
 {"Yard_Amber","ffae23"},
 {"Yard_Clay","ce562d"},
 {"Yard_Teal","14746e"},
 {"Yard_Mint","58cbad"},
 {"Yard_Blue","2364ce"},
 {"Yard_Gold","ecc029"},
 {"Yard_Red","cf4144"},
 {"Yard_Green","229464"},
 {"Yard_Wood","b6895a"},
 {"Yard_Kraft","c29d70"},
 {"Yard_Dark","324651"},
 {"Yard_Glass","5694a4"},
 {"Yard_Pine","29655b"},
 {"Yard_Leaf","51835f"},
 {"Yard_Sage","80a56f"},
 {"Yard_Hill","719497"},
 {"Yard_Slate","455a67"}
 };
 static Material Mat(string name,string hex,V? size=null){
  string path=md+name+".mat";
  var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
  mat.SetColor("_BaseColor",C(hex));mat.SetFloat("_Smoothness",name=="Yard_Glass"?.61f:size.HasValue?.12f:.28f);
  if(size.HasValue){
   var tile=new Vector2(size.Value.x/3,size.Value.z/3);
   mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"Concrete.png"));
   mat.SetTextureScale("_BaseMap",tile);
  }
  EditorUtility.SetDirty(mat);return mat;
 }
 static void Ground(string obj,string color){
  var g=GameObject.Find(obj);var r=g.GetComponent<MeshRenderer>();r.sharedMaterial=Mat("Yard_"+obj,color,r.bounds.size);
 }
 static void Block(Transform parent,float x,float z,float w,float d,float h){
  var c=parent.gameObject.AddComponent<BoxCollider>();c.center=new V(x,h/2,z);c.size=new V(w,h,d);
 }
 [MenuItem("TRASHFORM/Install yard and preview")]
 static void Build(){
  File.WriteAllText(log,"Start\n");
  try{
   var scene=SceneManager.GetActiveScene();
   if(scene.name!="Level2_Recycle"||(scene.isDirty&&!GameObject.Find("Recycling Yard | Blender"))||EditorApplication.isPlayingOrWillChangePlaymode)throw new System.Exception("Check scene or unsaved edits: "+scene.name+" "+scene.isDirty);
   if(!AssetDatabase.IsValidFolder(md.TrimEnd('/')))AssetDatabase.CreateFolder("Assets/Materials/Level2","RecyclingYard");
   var prior=GameObject.Find("Recycling Yard | Blender");
   if(prior)Undo.DestroyObjectImmediate(prior);
   var yard=new GameObject("Recycling Yard | Blender").transform;
   foreach(string path in Directory.GetFiles(dir,"*.fbx")){
    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/'));
    var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,yard);
    var r=go.GetComponentInChildren<MeshRenderer>();
    L(go.name+" "+r.bounds);
    if(go.name=="Sorting_Station"&&r.bounds.center.x>0)throw new System.Exception("Axis mismatch");
    r.sharedMaterials=r.sharedMaterials.Select(m=>Mat(m.name,colors[m.name])).ToArray();
    if(go.name=="Floor_Graphics")r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    PrefabUtility.RecordPrefabInstancePropertyModifications(r);
   }
   var blocks=new GameObject("Solid areas").transform;blocks.SetParent(yard);
   foreach(int s in new[]{-1,1}){
    Block(blocks,s*39,0,.34f,78,3);Block(blocks,0,s*39,78,.34f,3);
    Block(blocks,s*26,22,17.5f,17.6f,8);
   }
   foreach(float x in new[]{-29.8f,-18.1f})Block(blocks,x,-3.6f,.24f,10.6f,1.32f);
   foreach(float x in new[]{-30.45f,-17.65f})Block(blocks,x,5.6f,.4f,.5f,4.9f);
   foreach(float z in new[]{-5f,.5f,5.7f})Block(blocks,-33,z,2.45f,4.9f,4.8f);
   foreach(float z in new[]{-7f,0,7})Block(blocks,33,z,2.45f,4.9f,4.8f);
   foreach(float z in new[]{-4f,3})Block(blocks,-7,z,2.45f,4.9f,4.8f);
   foreach(float x in new[]{10f,19,26})Block(blocks,x,-3,4.7f,6.3f,3.3f);
   foreach(float x in new[]{10f,15,20,25})Block(blocks,x,6,3.15f,3.3f,7.4f);
   foreach(float x in new[]{-33f,-28.8f})Block(blocks,x,10.5f,3.15f,3.3f,7.4f);
   for(int i=-30;i<=30;i+=10)Block(blocks,i,-30,8,3.2f,2.7f);
   for(int i=-26;i<=22;i+=12)foreach(int z in new[]{-22,-25})Block(blocks,i+2.21f,z,6.42f,1.6f,1.36f);
   Block(blocks,-9,7.7f,2,4.2f,3);Block(blocks,2,-23.6f,2,4.2f,3);
   Ground("RecyclingCenter_Ground","707d82");Ground("SortingArea_Marker","98a7a5");
   Ground("StorageArea_Marker","83918e");Ground("ProcessingArea_Marker","859796");Ground("MixedWasteArea","48606b");
   Ground("FactoryEntrance_Marker","d9a641");
   var sun=GameObject.Find("Directional Light").GetComponent<Light>();
   sun.transform.rotation=Quaternion.Euler(48,-32,0);sun.color=C("fff1dc");sun.intensity=1.55f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.7f;
   RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
   RenderSettings.ambientSkyColor=C("c4dcf1");RenderSettings.ambientEquatorColor=C("b8cbd2");RenderSettings.ambientGroundColor=C("93948c");
   RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=24;RenderSettings.fogEndDistance=102;RenderSettings.fogColor=C("bbd5dc");
   foreach(var bin in Object.FindObjectsByType<RecyclingBin>(FindObjectsSortMode.None))L(bin.name+" "+bin.acceptedWasteType+" "+bin.GetComponent<Collider>().bounds);
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
   if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
   L("Saved");SessionState.SetBool("YardPreview",true);EditorApplication.isPlaying=true;
  }catch(System.Exception e){L(e.ToString());Debug.LogException(e);}
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
 static void Boot(){
  if(!SessionState.GetBool("YardPreview",false))return;
  SessionState.SetBool("YardPreview",false);
  var go=new GameObject("Yard preview inventory");DontDestroyOnLoad(go);
  var inv=go.AddComponent<WasteInventoryManager>();int[] counts={18,16,19,16,6};
  for(int i=0;i<5;i++)for(int j=0;j<counts[i];j++)inv.AddWaste((WasteItemType)i);
  go.AddComponent<InstallYard>();
 }
 IEnumerator Start(){
  yield return new WaitForSeconds(6);
  var a=FindObjectsByType<WasteItem>(FindObjectsSortMode.None);
  var p=GameObject.Find("MixedWasteArea").GetComponent<Collider>().bounds;
  L("Items "+a.Length+" on pad "+a.Count(w=>{var q=w.GetComponent<Collider>().bounds;return q.min.x>p.min.x&&q.max.x<p.max.x&&q.min.z>p.min.z&&q.max.z<p.max.z&&Mathf.Abs(q.min.y-p.max.y)<.05f;})+" grounded "+GameObject.Find("Player").GetComponent<CharacterController>().isGrounded);
 }
}
#endif
