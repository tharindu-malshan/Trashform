#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
public class BatchCheck : MonoBehaviour {
 const string report="Backups/BatchResults.txt";
 [MenuItem("TRASHFORM/Test Batch Drop")]
 static void Begin(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().name!="Level1_PollutedCity")return;
  SessionState.SetBool("Trashform.BatchCheck",true);
  File.WriteAllText(report,"Started\n");EditorApplication.isPlaying=true;
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){
  if(!SessionState.GetBool("Trashform.BatchCheck",false))return;
  SessionState.SetBool("Trashform.BatchCheck",false);
  var o=new GameObject("Temporary drop check");DontDestroyOnLoad(o);o.AddComponent<BatchCheck>();
 }
 void Log(string s)=>File.AppendAllText(report,s+"\n");
 bool ready;
 int previous, escaped, maxBatch;
 float peak, start;
 bool Inside(Bounds pad,Bounds b) => b.min.x>=pad.min.x && b.max.x<=pad.max.x && b.min.z>=pad.min.z && b.max.z<=pad.max.z;
 void LateUpdate(){
  if(!ready)return;
  var a=FindObjectsByType<WasteItem>(FindObjectsSortMode.None);
  if(a.Length==0)return;
  if(previous!=a.Length){
   if(previous==0)start=Time.time;
   maxBatch=Mathf.Max(maxBatch,a.Length-previous);
   previous=a.Length;Log("t="+(Time.time-start).ToString("F2")+" count "+previous);
  }
  var pad=GameObject.Find("MixedWasteArea").GetComponent<Collider>().bounds;
  foreach(var w in a){
   var b=w.GetComponent<BoxCollider>().bounds;
   if(!Inside(pad,b)||w.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled&&!Inside(pad,r.bounds))){
    if(escaped<2)Log("Outside "+w.name+" "+b+" "+w.transform.position);
    escaped++;
   }
   peak=Mathf.Max(peak,b.center.y);
  }
 }
 void OnLoaded(Scene s,LoadSceneMode mode){ready=true;}
 IEnumerator Start(){
  yield return null;
  var inv=WasteInventoryManager.Instance;
  var items=FindFirstObjectByType<WasteScoreManager>().wasteParent.GetComponentsInChildren<WasteCollector>();
  foreach(var item in items)inv.AddWaste(item.wasteItemType);
  foreach(var g in items.GroupBy(t=>t.wasteItemType))Log(g.Key+" "+g.Count());
  for(int n=1;n<=3;n++){
   Log("Trial "+n);
   previous=escaped=maxBatch=0;peak=0;
   ready=false; SceneManager.sceneLoaded+=OnLoaded;yield return SceneManager.LoadSceneAsync("Level2_Recycle");SceneManager.sceneLoaded-=OnLoaded;
   yield return new WaitForSeconds(8);
   var box=GameObject.Find("MixedWasteArea").GetComponent<Collider>().bounds;
   var mgr=FindFirstObjectByType<WasteSortingManager>();
   ready=false;
   var items2=FindObjectsByType<WasteItem>(FindObjectsSortMode.None);
   var bodies=items2.Select(w=>w.GetComponent<Rigidbody>()).ToArray();
   Log("Total "+mgr.totalWasteItems+" max batch "+maxBatch+" peak "+peak+" outside samples "+escaped+" on platform "+items2.Count(w=>Inside(box,w.GetComponent<BoxCollider>().bounds)&&Mathf.Abs(w.GetComponent<BoxCollider>().bounds.min.y-box.max.y)<.035f)+" moving "+bodies.Count(t=>t.linearVelocity.magnitude>.1f)+" lives "+mgr.currentLives+" sorted "+mgr.sortedWasteItems);
   Log("Visible models inside "+items2.Count(w=>w.GetComponentsInChildren<MeshRenderer>().Where(r=>r.enabled).All(r=>Inside(box,r.bounds))));
   if(n==3){
    var bin=FindObjectsByType<RecyclingBin>(FindObjectsSortMode.None).Single(b=>b.acceptedWasteType==WasteType.Glass).GetComponent<Collider>();
    foreach(var w in items2.Where(w=>w.wasteType==WasteType.Glass)){
     var rb=w.GetComponent<Rigidbody>();
     rb.position+=bin.bounds.center+Vector3.up*(bin.bounds.extents.y+.75f)-w.GetComponent<Collider>().bounds.center;rb.WakeUp();
     for(int i=0;i<100&&!w.isSorted;i++)yield return new WaitForFixedUpdate();
    }
    Log("Glass sorted "+mgr.sortedWasteItems+" score "+mgr.score+" lives "+mgr.currentLives);
   }
   if(n<3)yield return null;
  }
  Log("Finished");
 }
}
#endif
