using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Video;
using System.IO;

[InitializeOnLoad]
static class OpeningCheck
{
    const string Flag="Trashform.IntroTest";
    const string FileName="Backups/IntroCheck.txt";
    [MenuItem("TRASHFORM/Test opening")]
    static void Run(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var old=EditorSceneManager.playModeStartScene;
        SessionState.SetString(Flag+"Old",old?AssetDatabase.GetAssetPath(old):"");
        SessionState.SetBool(Flag,true);
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Level1_PollutedCity1/Level1_PollutedCity.unity");
        File.WriteAllText(FileName,"Test started\n");
        EditorApplication.isPlaying=true;
    }
    static OpeningCheck(){
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(Flag,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode){next=0;EditorApplication.update+=Check;}
            if(s==PlayModeStateChange.EnteredEditMode){
                EditorApplication.update-=Check;
                var path=SessionState.GetString(Flag+"Old","");
                EditorSceneManager.playModeStartScene=path==""?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                SessionState.SetBool(Flag,false);
            }
        };
    }
    static double next;
    static void Check(){
        if(!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<next)return;
        next=EditorApplication.timeSinceStartup+2;
        var v=Object.FindFirstObjectByType<VideoPlayer>();
        File.AppendAllText(FileName, (v?"Frame "+v.frame+" audio tracks "+v.audioTrackCount:"No video")+" scale "+Time.timeScale+" level "+UnityEngine.SceneManagement.SceneManager.GetActiveScene().name+"\n");
    }
}
