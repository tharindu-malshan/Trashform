using UnityEngine;
using System.Linq;
using System.Collections.Generic;

[System.Serializable]
public class RecyclingData
{
    public int score,lives,delivered,interlock,fault,repair,cargo=-1;
    public float time,height;
    public bool running,jammed,unlocked,delivery;
    public bool[] bolts,pallets;
    public float[] moving,cycles;
    public WasteState[] items;
    [System.Serializable]
    public class WasteState{
        public bool sorted,wrong,held,waiting;
        public SavedPose pose;
        public Vector3 velocity,spin;
    }
}

public partial class WasteSortingManager
{
    internal WasteItem[] items;
    internal bool Capture(Snapshot snapshot){
        if(gameEnded || items==null || items.Length==0 || !conveyor || !entrance)return false;
        snapshot.player=new SavedPose(entrance.player);
        var pickup=entrance.player.GetComponent<WastePickup>();
        var data=snapshot.yard=new RecyclingData{score=score,lives=currentLives,time=SecondsLeft};
        data.items=items.Select(item=>{
            if(!item && sortedWasteItems<totalWasteItems)return new RecyclingData.WasteState{waiting=true};
            var s=new RecyclingData.WasteState{sorted=!item || item.isSorted};
            if(s.sorted)return s;
            s.pose=new SavedPose(item.transform);
            s.wrong=item.wrongSortCounted;
            s.held=pickup && pickup.IsHolding(item);
            var body=item.GetComponent<Rigidbody>();
            s.velocity=body.linearVelocity;s.spin=body.angularVelocity;
            return s;
        }).ToArray();
        conveyor.Save(data);
        if(entrance.Unlocked)entrance.Save(snapshot);
        return true;
    }

    internal void Restore(Snapshot snapshot){
        snapshot.player.Apply(entrance.player);
        var data=snapshot.yard;
        var bins=FindObjectsByType<RecyclingBin>(FindObjectsSortMode.None);
        for(int i=0;i<items.Length;i++){
            var item=items[i];var s=data.items[i];
            if(s.waiting)continue;
            if(s.sorted){
                item.MarkAsSorted();
                var type=item.wasteType;
                conveyor.Store(item,bins.First(b=>b.acceptedWasteType==type));
                sortedWasteItems++;hud.Record(type);
                if(progress)progress.Record(type);
            }else{
                s.pose.Apply(item.transform);item.wrongSortCounted=s.wrong;
                var body=item.GetComponent<Rigidbody>();
                body.linearVelocity=s.velocity;body.angularVelocity=s.spin;
                if(s.held)entrance.player.GetComponent<WastePickup>().RestoreHeld(item);
            }
        }
        score=data.score;currentLives=data.lives;SecondsLeft=data.time;
        UpdateHUD();ShowTime();
        conveyor.Restore(data);
        if(data.unlocked){
            entrance.Unlock(this);
            entrance.Restore(snapshot);
        }
        Physics.SyncTransforms();
    }
}

public sealed partial class RecyclingConveyor
{
    sealed class Flight { public float distance; }
    readonly List<Flight> moving=new();
    internal void Save(RecyclingData data){
        data.running=running;data.delivered=Delivered;data.interlock=(int)state;
        data.jammed=jamTriggered;data.moving=moving.Select(f=>f.distance).ToArray();
    }
    internal void Restore(RecyclingData data){
        foreach(var type in Order){
            var q=batches[type];
            while(Delivered<data.delivered && q.Count>0){
                Destroy(q.Dequeue().gameObject);Pending--;Delivered++;
            }
        }
        jamTriggered=data.jammed;
        if(!data.running)return;
        running=true;
        StartCoroutine(ProcessBins(data.moving,data.interlock));
    }
}

public partial class FactoryEntrance
{
    internal void Save(Snapshot snapshot){
        var data=snapshot.yard;data.unlocked=true;
        data.cycles=stations.Select(s=>s.Cycle).ToArray();
        repair.Save(data,stations);
        if(Delivery)Delivery.Save(snapshot);
    }
    internal void Restore(Snapshot snapshot){
        var data=snapshot.yard;
        repair.Restore(data,stations);
        for(int i=0;i<4;i++)stations[i].ResumeCycle(data.cycles[i]);
        finished=stations.Count(s=>s.Done);
        leftDoor.position=leftClosed+Vector3.left*1.95f;
        rightDoor.position=rightClosed+Vector3.right*1.95f;
        if(data.delivery){
            StartDelivery();
            leftDoor.position+=Vector3.up*4.6f;
            Delivery.Restore(snapshot);
        }
    }
}

public sealed partial class MachineRepair
{
    internal void Save(RecyclingData data,RecyclingStation[] stations){
        data.fault=System.Array.IndexOf(stations,machine);
        data.repair=(int)step;data.bolts=(bool[])turned.Clone();
    }
    internal void Restore(RecyclingData data,RecyclingStation[] stations){
        machine=stations[data.fault];
        if(data.repair==0)return;
        if(data.repair!=(int)Step.Ready)BreakDown();
        else machine.Repaired();
        step=(Step)data.repair;
        if(step!=Step.Toolbox)toolbox.GetChild(0).gameObject.SetActive(false);
        data.bolts.CopyTo(turned,0);
        count=turned.Count(x=>x);
    }
}

public sealed partial class ForkliftDelivery
{
    internal void Save(Snapshot snapshot){
        var data=snapshot.yard;data.delivery=true;
        snapshot.vehicle=new SavedPose(lift);snapshot.driving=Driving;
        data.cargo=cargo;data.height=height;data.pallets=(bool[])done.Clone();
    }
    internal void Restore(Snapshot snapshot){
        var data=snapshot.yard;
        snapshot.vehicle.Apply(lift);
        height=data.height;cargo=data.cargo;
        forks.localPosition=Vector3.up*height;
        for(int i=0;i<4;i++){
            if(!data.pallets[i])continue;
            done[i]=true;Delivered++;
            loads[i].SetPositionAndRotation(bays[i],Quaternion.identity);
            foreach(var mark in marks[i])mark.sharedMaterial=Paint("Delivered");
        }
        if(cargo>=0){
            loads[cargo].GetComponent<BoxCollider>().enabled=false;
            loads[cargo].SetParent(lift,true);
            loads[cargo].localRotation=Quaternion.identity;
            loads[cargo].localPosition=new Vector3(0,height,Reach);
        }
        if(snapshot.driving)Use();
    }
}
