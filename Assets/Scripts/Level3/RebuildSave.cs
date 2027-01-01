using UnityEngine;
using System.Linq;
using UnityEngine.Rendering;

[System.Serializable]
public class RebuildData
{
    public bool[] loaded, delivered;
    public int carrying, activeSite, boxes, stage, folds, phase, lights, windows;
    public bool brick,metal,glass,can;
    public int[] park,benches,cabinets;
    public int glazing;
    public Vector3[] remaining;
    public float[] water;
}

public sealed partial class CargoMission
{
    internal bool Capture(Snapshot snapshot){
        if(!garden || garden.Complete)return false;
        snapshot.player=new SavedPose(truck.driver.transform);
        snapshot.vehicle=new SavedPose(transform);
        snapshot.driving=truck.Driving;
        var data=snapshot.rebuild=new RebuildData{
            loaded=(bool[])onboard.Clone(),delivered=(bool[])delivered.Clone(),carrying=carrying
        };
        if(Delivered){
            park.Save(data);boxes.Save(data);station.Save(data);windows.Save(data);garden.Save(data);
        }
        return true;
    }

    System.Collections.IEnumerator ResumeAfterStart(Snapshot snapshot){
        // The truck reparents the FBX and installs its audio in Start.
        yield return null;
        snapshot.vehicle.Apply(transform);
        snapshot.player.Apply(truck.driver.transform);
        var data=snapshot.rebuild;
        carrying=data.carrying;
        for(int i=0;i<4;i++){
            if(!data.loaded[i])continue;
            onboard[i]=true;Loaded++;units+=amounts[i];
            var pack=packs[i];
            if(data.delivered[i]){
                delivered[i]=true;Deliveries++;received+=amounts[i];
                zones[i].SetActive(false);
                pack.SetParent(sites[i],false);
                pack.localPosition=sites[i].InverseTransformPoint(Site(i)+Vector3.up*.18f);
            }else{
                pack.SetParent(transform,false);
                pack.localPosition=new Vector3(i%2==0?-.53f:.53f,-.385f,-.25f-(i/2)*1.72f);
            }
            pack.localRotation=Quaternion.identity;pack.localScale=Vector3.one;
        }
        if(carrying>=0)lift.Pick(packs[carrying]);
        if(Delivered){
            park.Begin(packs[(int)WasteType.Plastic]);
            park.Restore(data);boxes.Restore(data);station.Restore(data);windows.Restore(data);garden.Restore(data);
        }
        if(snapshot.driving)truck.Mount();
        Physics.SyncTransforms();
    }
}

public sealed partial class ParkRestoration
{
    internal void Save(RebuildData data){
        data.park=sites.Select(s=>s.done?4:s.phase).ToArray();
        data.benches=sites.Select(s=>s.bench?s.repair.SaveSteps():0).ToArray();
        data.activeSite=sites.IndexOf(active);data.brick=carrying;
    }
    internal void Restore(RebuildData data){
        for(int i=0;i<sites.Count;i++){
            var site=sites[i];int progress=data.park[i];
            site.done=progress==4;
            if(site.bench){
                if(site.done){site.repair.RestoreComplete();benches++;}
                else site.repair.RestoreSteps(data.benches[i]);
                continue;
            }
            site.phase=Mathf.Min(progress,3);
            for(int j=0;j<site.phase;j++)foreach(var part in site.groups[j]){
                part.sharedMaterial=originals[part];part.shadowCastingMode=ShadowCastingMode.On;
            }
            if(site.done){site.box.enabled=true;bins++;}
        }
        carrying=data.brick;
        active=data.activeSite<0?null:sites[data.activeSite];
        liftTime=1;block.gameObject.SetActive(carrying);
        var bricks=stock.GetComponentsInChildren<Renderer>();
        int remaining=5-Completed-(carrying?1:0);
        for(int i=0;i<bricks.Length;i++)bricks[i].enabled=i<Mathf.CeilToInt(bricks.Length*remaining/5f);
        if(Completed==5)finishedAt=Time.time-5;
    }
}

public sealed partial class BenchRepair
{
    internal int SaveSteps(){
        int bits=(int)phase;
        for(int i=0;i<2;i++){
            if(broken[i]&&!broken[i].enabled)bits|=4<<i;
            if(phase==Phase.Bolts&&!bolts[i])bits|=16<<i;
        }
        return bits;
    }
    internal void RestoreSteps(int bits){
        phase=(Phase)(bits&3);
        for(int i=0;i<2;i++)if((bits&(4<<i))!=0){broken[i].enabled=false;removed++;}
        if(phase==Phase.Remove)return;
        part.enabled=true;
        if(phase==Phase.Fit){part.transform.SetPositionAndRotation(rest,restRotation);return;}
        part.transform.SetPositionAndRotation(anchor,original);
        if(phase!=Phase.Bolts)return;
        FitBolts();
        for(int i=0;i<2;i++)if((bits&(16<<i))!=0){
            Tint(bolts[i],new Color(.18f,.24f,.26f));bolts[i]=null;tight++;
        }
    }
    internal void RestoreComplete(){
        done=true;
        foreach(var fragment in broken)if(fragment)fragment.enabled=false;
        part.transform.SetPositionAndRotation(anchor,original);
        part.enabled=true;
    }
}

public sealed partial class BoxDelivery
{
    internal void Save(RebuildData data){
        data.boxes=Finished;data.stage=(int)state;data.folds=stage?step:0;
    }
    internal void Restore(RebuildData data){
        if(park.Completed!=5)return;
        unlock=0;won=Time.time-3;
        for(int i=0;i<data.boxes;i++){
            paper-=Cost;
            var box=Model(null,"DeliveryBox",Vector3.zero,-.225f);
            box.SetParent(fronts[i],false);
            box.localPosition=new Vector3(-1.1f,.24f,-1.48f);box.localRotation=Quaternion.identity;
            displays[i].gameObject.SetActive(true);signs[i].gameObject.SetActive(false);
            shutters[i].gameObject.SetActive(false);
            Finished++;
        }
        state=(State)data.stage;
        if(state!=State.Collect){
            paper-=Cost;
            parcel=state==State.Fold?Model(null,"FlatPack",Vector3.zero,-.034f):Model(null,"DeliveryBox",Vector3.zero,-.225f);
            if(state==State.Fold && data.folds>0){
                EnterBench();
                while(step<data.folds){Apply(1);AdvanceFold();}
                LeaveBench();
            }
        }
        var sheets=stack.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.Contains("_Sheet")).OrderBy(r=>r.bounds.center.y).ToArray();
        for(int i=0;i<sheets.Length;i++)sheets[i].enabled=i*total<paper*sheets.Length;
        if(paper==0)stack.gameObject.SetActive(false);
    }
}

public sealed partial class StationRepair
{
    internal void Save(RebuildData data){data.metal=collected;data.phase=phase;data.lights=Lights;data.cabinets=panels.Select(p=>p.CompletedSteps).ToArray();}
    internal void Restore(RebuildData data){
        if(!data.metal)return;
        collected=true;stock.gameObject.SetActive(false);
        phase=data.phase;Metal-=phase;
        foreach(var r in fixtures[0].GetComponentsInChildren<Renderer>())
            if(phase==2 || phase==1 && (r.name.Contains("_Post") || r.name.Contains("_Back") || r.name.Contains("_Leg")))r.enabled=true;
        for(int i=0;i<panels.Length;i++)panels[i].RestoreSteps(data.cabinets[i]);
        for(int i=0;i<data.lights;i++)EndRepair(true);
        if(Complete)finishedAt=Time.time-6;
    }
}

public sealed partial class WindowRepair
{
    internal void Save(RebuildData data){data.glass=collected;data.windows=Installed;
        if(prepared){
            data.glazing=(int)task+1;
            data.remaining=targets.Select(t=>t.position).ToArray();
        }}
    internal void Restore(RebuildData data){
        if(!data.glass)return;
        collected=true;kit.gameObject.SetActive(false);
        for(;Installed<data.windows;Installed++){
            foreach(var r in windows[Installed].GetComponentsInChildren<Renderer>())
                if(r.name.Contains("_Shard")||r.name.Contains("_Pane"))r.enabled=false;
            Part("Interior",Vector3.forward*.055f,new Vector3(1.61f,1.41f,.02f),Ink);
            pane=Part("Recycled glazing",Vector3.back*.019f,new Vector3(1.59f,1.39f,.025f),Color.white);
            var surface=pane.GetComponent<Renderer>();surface.SetPropertyBlock(null);surface.sharedMaterial=glass;
            Remaining--;
        }
        if(Complete){finished=Time.time-6;return;}
        if(data.glazing==0)return;
        cam=truck.follow.GetComponent<Camera>();
        Prepare();
        var saved=(Task)(data.glazing-1);
        void ClearTargets(){
            foreach(var t in targets)t.gameObject.SetActive(false);
            targets.Clear();
        }
        if(task==Task.Remove && saved!=task){ClearTargets();BeginCleaning();}
        if(task==Task.Clean && saved!=task){ClearTargets();BeginFit();}
        if(task==Task.Fit && saved==Task.Secure)Fit();
        foreach(var t in targets.ToArray()){
            if(data.remaining.Any(pos=>(pos-t.position).sqrMagnitude<.00001f))continue;
            if(task==Task.Secure)Paint(t.GetComponent<Renderer>(),new Color(.06f,.62f,.43f));
            else t.gameObject.SetActive(false);
            targets.Remove(t);
        }
    }
}

public sealed partial class ParkGarden
{
    internal void Save(RebuildData data){
        data.can=equipped;
        data.water=plots.Select(p=>p.Planted?p.water:-1f).ToArray();
    }
    internal void Restore(RebuildData data){
        equipped=data.can;pickup=equipped?1:0;
        for(int i=0;i<plots.Length;i++){
            if(data.water[i]<0)continue;
            var p=plots[i];p.water=data.water[i];
            p.seed.gameObject.SetActive(!p.Grown);
            if(p.Grown){p.tree.gameObject.SetActive(true);p.tree.localScale=p.size;p.age=1;}
        }
    }
}
