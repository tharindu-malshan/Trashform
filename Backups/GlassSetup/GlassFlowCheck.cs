#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor;
public class GlassFlowCheck : MonoBehaviour {
 const string report="Backups/GlassSetup/PlayTest.txt";
 [MenuItem("TRASHFORM/Test Glass Flow")]
 static void Begin(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().name!="Level1_PollutedCity")return;
  SessionState.SetBool("Trashform.GlassCheck",true);
  File.WriteAllText(report,"Started\n");EditorApplication.isPlaying=true;
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){
  if(!SessionState.GetBool("Trashform.GlassCheck",false))return;
  SessionState.SetBool("Trashform.GlassCheck",false);
  var o=new GameObject("Temporary glass check");DontDestroyOnLoad(o);o.AddComponent<GlassFlowCheck>();
 }
 void Log(string s)=>File.AppendAllText(report,s+"\n");
 IEnumerator Start(){
  yield return null;
  var score=FindFirstObjectByType<WasteScoreManager>();
  var player=FindFirstObjectByType<PlayerMovement>();
  var items=score.wasteParent.GetComponentsInChildren<WasteCollector>().OrderByDescending(c=>c.wasteItemType==WasteItemType.GlassBottle).ToArray();
  var inv=WasteInventoryManager.Instance;
  Log("Items "+items.Length+" start "+score.wasteScoreText.text);
  foreach(var item in items){
   if(!item.gameObject.activeSelf)continue;
   var col=item.GetComponent<BoxCollider>();
   if(item.name=="SodaCan_10 (1)" && col){
    var visual=item.GetComponentsInChildren<MeshRenderer>().First(m=>m.enabled);
    Log("Temporary Play Mode adjustment "+item.name+" collider "+col.bounds+" mesh "+visual.bounds);
    col.center=item.transform.InverseTransformPoint(visual.bounds.center);
    Physics.SyncTransforms();
   }
   var pos=item.GetComponent<Collider>().bounds.center;
   player.transform.position=new Vector3(pos.x,.11f,pos.z);
   Physics.SyncTransforms();
   for(int i=0;i<6 && item.GetComponent<Collider>().enabled;i++)yield return new WaitForFixedUpdate();
   if(item.wasteItemType==WasteItemType.GlassBottle||item.GetComponent<Collider>().enabled)Log(item.name+" "+score.wasteScoreText.text+" glass "+inv.GetWasteCount(WasteItemType.GlassBottle));
  }
  yield return new WaitForSeconds(.45f);
  Log(score.wasteScoreText.text+" complete panel "+score.levelCompletePanel.activeInHierarchy+" inventory "+inv.GetTotalWasteCount());
  var button=score.levelCompletePanel.GetComponentsInChildren<Button>().Single(t=>t.name=="ContinueButton");
  if(!button.gameObject.activeInHierarchy || !button.IsInteractable())yield break;
  button.onClick.Invoke();
  yield return null;
  yield return null;
  yield return new WaitForSeconds(.45f);
  var mgr=FindFirstObjectByType<WasteSortingManager>();
  var all=FindObjectsByType<WasteItem>(FindObjectsSortMode.None);
  var glass=all.Where(w=>w.wasteType==WasteType.Glass).ToArray();
  var bin=FindObjectsByType<RecyclingBin>(FindObjectsSortMode.None).Single(b=>b.acceptedWasteType==WasteType.Glass).GetComponent<Collider>();
  Log(SceneManager.GetActiveScene().name+" same inventory "+(WasteInventoryManager.Instance==inv)+" spawned "+all.Length+" total "+mgr.totalWasteItems+" glass "+glass.Length+" bin "+bin.bounds+" score "+mgr.score+" lives "+mgr.currentLives);
  foreach(var item in glass){
   var rb=item.GetComponent<Rigidbody>();
   Log(item.name+" start "+rb.position+" sorted "+item.isSorted);
   rb.position=bin.bounds.center+Vector3.up*(bin.bounds.extents.y+.75f);
   rb.rotation=Quaternion.identity;rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.WakeUp();
   for(int j=0;j<110&&!item.isSorted;j++)yield return new WaitForFixedUpdate();
   Log("Glass sorted "+item.isSorted+" at "+rb.position+" score "+mgr.score+" sorted count "+mgr.sortedWasteItems+" lives "+mgr.currentLives);
  }
  yield return new WaitForSeconds(.6f);
  Log("Final "+mgr.scoreText.text+" "+mgr.livesText.text+" glass sorted "+glass.Count(w=>w.isSorted)+" wrong "+glass.Count(w=>w.wrongSortCounted));
  Log("Finished");
 }
}
#endif
