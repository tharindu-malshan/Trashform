#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
public class DropCheck : MonoBehaviour {
 const string report="Backups/DropResults.txt";
 [MenuItem("TRASHFORM/Test Waste Drop")]
 static void Begin(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().name!="Level1_PollutedCity")return;
  SessionState.SetBool("Trashform.DropCheck",true);
  File.WriteAllText(report,"Started\n");EditorApplication.isPlaying=true;
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){
  if(!SessionState.GetBool("Trashform.DropCheck",false))return;
  SessionState.SetBool("Trashform.DropCheck",false);
  var o=new GameObject("Temporary drop check");DontDestroyOnLoad(o);o.AddComponent<DropCheck>();
 }
 void Log(string s)=>File.AppendAllText(report,s+"\n");
 Rigidbody[] bodies;
 float peak; bool ready;
 void FixedUpdate(){
  if(ready&&bodies==null && SceneManager.GetActiveScene().name=="Level2_Recycle"){
   var a=FindObjectsByType<WasteItem>(FindObjectsSortMode.None);
   if(a.Length==0)return;
   bodies=a.Select(w=>w.GetComponent<Rigidbody>()).ToArray();
   Log("Spawn "+a.Length+" min "+bodies.Min(t=>t.position.y)+" max "+bodies.Max(t=>t.position.y));
  }
  if(bodies!=null&&bodies.Length>0&&bodies[0])peak=Mathf.Max(peak,bodies.Max(t=>t.position.y));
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
   peak=0;
   ready=false; SceneManager.sceneLoaded+=OnLoaded;yield return SceneManager.LoadSceneAsync("Level2_Recycle");SceneManager.sceneLoaded-=OnLoaded;
   yield return new WaitForSeconds(6);
   var box=GameObject.Find("MixedWasteArea").GetComponent<Collider>().bounds;
   var mgr=FindFirstObjectByType<WasteSortingManager>();
   Log("Pad "+box+" peak "+peak+" on pad "+bodies.Count(t=>box.Contains(new Vector3(t.position.x,box.center.y,t.position.z))&&t.position.y>=box.max.y)+" below ground "+bodies.Count(t=>t.position.y<0)+" moving "+bodies.Count(t=>t.linearVelocity.magnitude>.1f)+" max horizontal distance "+bodies.Max(t=>Vector3.Scale(t.position-box.center,new Vector3(1,0,1)).magnitude)+" lives "+mgr.currentLives+" sorted "+mgr.sortedWasteItems);
   ready=false;bodies=null;
   if(n<3)yield return null;
  }
  Log("Finished");
 }
}
#endif
