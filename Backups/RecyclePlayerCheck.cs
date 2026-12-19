#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections;
using System.Linq;
public class RecyclePlayerCheck:MonoBehaviour {
 const string report="Backups/RecyclePlayerCheck.txt";
 static void Log(string msg)=>File.AppendAllText(report,msg+"\n");
 [MenuItem("TRASHFORM/Add recycling player and test")]
 static void Build(){
  var scene=SceneManager.GetActiveScene();
  File.WriteAllText(report,"Scene "+scene.name+"\n");
  if(scene.name!="Level2_Recycle"||scene.isDirty||EditorApplication.isPlayingOrWillChangePlaymode||GameObject.Find("Player")){Log("Skipped: check active scene, pending edits or existing player");return;}
  var camera=GameObject.Find("Main Camera").transform;
  var marker=GameObject.Find("PlayerSpawnPoint").transform;
  var pad=GameObject.Find("MixedWasteArea").GetComponent<Collider>().bounds;
  Vector3 pos=new Vector3(pad.center.x,3,pad.min.z-2.25f);
  Physics.SyncTransforms();
  if(!Physics.Raycast(pos,Vector3.down,out var hit,5,~0,QueryTriggerInteraction.Ignore)){Log("No floor");return;}
  Log("Floor "+hit.collider.name+" at "+hit.point);
  pos=hit.point+Vector3.up*.005f;
  var source=EditorSceneManager.OpenScene("Assets/Scenes/Level1_PollutedCity1/Level1_PollutedCity.unity",OpenSceneMode.Additive);
  try{
   var old=source.GetRootGameObjects().Single(g=>g.name=="Player");
   var oldAnim=old.GetComponent<PlayerAnimationController>();
   var prefab=PrefabUtility.GetCorrespondingObjectFromSource(oldAnim.playerAnimator.gameObject);
   var root=new GameObject("Player");
   SceneManager.MoveGameObjectToScene(root,scene);
   root.transform.position=marker.position=pos;
   EditorUtility.CopySerialized(old.GetComponent<CharacterController>(),root.AddComponent<CharacterController>());
   EditorUtility.CopySerialized(old.GetComponent<PlayerMovement>(),root.AddComponent<PlayerMovement>());
   var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform);
   model.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
   var anim=model.GetComponent<Animator>();
   anim.runtimeAnimatorController=oldAnim.playerAnimator.runtimeAnimatorController;
   PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
   var ac=root.AddComponent<PlayerAnimationController>();
   ac.rotationSpeed=oldAnim.rotationSpeed;ac.movementThreshold=oldAnim.movementThreshold;ac.playerAnimator=anim;
   var follow=camera.gameObject.AddComponent<CameraFollow>();
   follow.target=root.transform;follow.offset=new Vector3(0,5.2f,-5.8f);
   camera.position=pos+follow.offset;camera.LookAt(pos+Vector3.up*1.5f);
   Log("Model "+model.name+" animator "+anim.runtimeAnimatorController+" at "+pos);
  }catch(System.Exception e){Log(e.ToString());return;}
  finally{EditorSceneManager.CloseScene(source,true);}
  EditorSceneManager.MarkSceneDirty(scene);
  if(!EditorSceneManager.SaveScene(scene))return;
  Log("Saved");
  SessionState.SetBool("RecycleCheck",true);EditorApplication.isPlaying=true;
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
 static void Check(){
  if(!SessionState.GetBool("RecycleCheck",false))return;
  SessionState.SetBool("RecycleCheck",false);
  var go=new GameObject("Temporary Play Mode test");DontDestroyOnLoad(go);
  var inv=go.AddComponent<WasteInventoryManager>();
  int[] counts={18,16,19,16,6};
  for(int i=0;i<5;i++)for(int j=0;j<counts[i];j++)inv.AddWaste((WasteItemType)i);
  go.AddComponent<RecyclePlayerCheck>();
 }
 IEnumerator Start(){
  yield return new WaitForSeconds(5);
  var p=GameObject.Find("Player");var cc=p.GetComponent<CharacterController>();
  var a=p.GetComponent<PlayerAnimationController>().playerAnimator;var cam=Camera.main;
  var start=p.transform.position;
  Log("Grounded "+cc.isGrounded+" pos "+start+" idle "+!a.GetBool("IsWalking")+" animator "+a.runtimeAnimatorController+" follow "+(cam.GetComponent<CameraFollow>().target==p.transform)+" waste "+FindObjectsByType<WasteItem>(FindObjectsSortMode.None).Length);
  for(int i=0;i<20;i++){cc.Move(Vector3.right*.04f);yield return null;}
  Log("Moved "+(p.transform.position-start)+" walking "+a.GetBool("IsWalking")+" viewport "+cam.WorldToViewportPoint(p.transform.position+Vector3.up));
  for(int i=0;i<20;i++){cc.Move(Vector3.left*.04f);yield return null;}
  yield return new WaitForSeconds(1);
  Log("Stopped "+!a.GetBool("IsWalking")+" grounded "+cc.isGrounded+" camera "+cam.transform.position);
 }
}
#endif
