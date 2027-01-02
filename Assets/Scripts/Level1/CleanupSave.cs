using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[System.Serializable]
public class CleanupData
{
    public bool[] collected;
    public int[] litter,loops;
    public bool washer;
    public string[] masks;
}

public partial class WasteScoreManager
{
    internal bool Capture(Snapshot data){
        if(completed)return false;
        data.player=new SavedPose(FindAnyObjectByType<CharacterController>().transform);
        var city=data.city=new CleanupData();
        city.collected=wasteParent.Cast<Transform>().Select(t=>t.GetComponent<WasteCollector>().Collected || !t.gameObject.activeSelf).ToArray();
        drains.Save(city);rescue.Save(city);washing.Save(city);
        return true;
    }
    internal void Restore(Snapshot data){
        var city=data.city;
        data.player.Apply(FindAnyObjectByType<CharacterController>().transform);
        for(int i=0;i<totalWaste;i++){
            if(!city.collected[i])continue;
            var item=wasteParent.GetChild(i);
            WasteInventoryManager.Instance.AddWaste(item.GetComponent<WasteCollector>().wasteItemType);
            item.gameObject.SetActive(false);
            collectedWaste++;
        }
        drains.Restore(city);rescue.Restore(city);washing.Restore(city);
        UpdateScoreUI();
        CityAudio.Live.RestoreProgress(Fraction);
        CheckCompletion();
    }
}
public sealed partial class DrainCleaning
{
    readonly List<Transform[]> original=new();
    internal void Save(CleanupData data){
        data.litter=new int[sites.Length];
        for(int i=0;i<sites.Length;i++)
            for(int j=0;j<original[i].Length;j++)
                if(sites[i].litter.Contains(original[i][j]))data.litter[i]|=1<<j;
    }
    internal void Restore(CleanupData data){
        for(int i=0;i<sites.Length;i++){
            var site=sites[i];
            for(int j=0;j<original[i].Length;j++){
                if((data.litter[i]&(1<<j))!=0)continue;
                var part=original[i][j];part.gameObject.SetActive(false);site.litter.Remove(part);
            }
            if(site.litter.Count!=0)continue;
            site.cleared=true;Cleared++;site.water.gameObject.SetActive(false);
        }
        hud.DrainStatus(Cleared,Cleared==Count?"All drains flowing":"",false);
    }
}

public sealed partial class AnimalRescue
{
    internal void Save(CleanupData data){
        data.loops=new int[pets.Length];
        for(int i=0;i<pets.Length;i++)
            for(int j=0;j<pets[i].loops.Length;j++)
                if(!pets[i].loops[j].gameObject.activeSelf)data.loops[i]|=1<<j;
    }
    internal void Restore(CleanupData data){
        for(int i=0;i<pets.Length;i++){
            var pet=pets[i];
            for(int j=0;j<pet.loops.Length;j++){
                if((data.loops[i]&(1<<j))==0)continue;
                pet.loops[j].gameObject.SetActive(false);pet.cut++;
            }
            if(pet.cut==pet.loops.Length){Saved++;pet.dog.gameObject.SetActive(false);}
        }
        hud.PetStatus(Saved,Complete?"Both dogs are safe":"",false);
    }
}

public sealed partial class StreetCleaning
{
    internal void Save(CleanupData data){
        data.washer=equipped;
        data.masks=new string[surfaces.Length];
        for(int i=0;i<surfaces.Length;i++){
            var s=surfaces[i];
            if(s.left==0){data.masks[i]="done";continue;}
            if(s.left==s.total)continue;
            var bits=new byte[W*H/8];
            new System.Collections.BitArray(s.washed).CopyTo(bits,0);
            data.masks[i]=System.Convert.ToBase64String(bits);
        }
    }
    internal void Restore(CleanupData data){
        equipped=data.washer;
        for(int i=0;i<surfaces.Length;i++){
            var s=surfaces[i];
            var mask=data.masks[i];
            if(string.IsNullOrEmpty(mask))continue;
            if(mask=="done"){s.left=0;Washed++;areas[i].enabled=false;continue;}
            new System.Collections.BitArray(System.Convert.FromBase64String(mask)).CopyTo(s.washed,0);
            for(int n=0;n<s.washed.Length;n++)if(s.washed[n]){s.pixels[n]=Wet(n);s.left--;}
            s.map.SetPixels32(s.pixels);s.map.Apply(false);
        }
        hud.WashStatus(Washed,Complete?"Streets clean":"",false);
    }
}
