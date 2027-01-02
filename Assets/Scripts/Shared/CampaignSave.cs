using UnityEngine;
using UnityEngine.SceneManagement;

// One local campaign slot. Only a run started or resumed from the menu owns it.
public static partial class CampaignSave
{
    static string key = "TF.Campaign.v1";
    [System.Serializable]
    class Checkpoint
    {
        public Summary results;
        public int level;
        public int[] counts;
        public bool completed;
        public bool hasState;
        public Snapshot state;
    }

    [System.Serializable]
    public sealed class Summary
    {
        public bool timed,city,factory;
        public float seconds;
        public int collected,drains,dogs,streets,recycled,machines,pallets,mistakes;
        public int FactoryStars => factory ? SortingStars(mistakes) : 0;
    }
    public static int SortingStars(int mistakes) => mistakes==0 ? 3 : mistakes<=2 ? 2 : 1;
    public static Summary Results => run?.results ?? (IsReplay ? Read()?.results : null) ?? new Summary();
    public static void Tick(float seconds){
        if(run?.results!=null && !run.completed && run.level==SceneLevel && pending==null)
            run.results.seconds+=seconds;
    }

    static Checkpoint run;
    public static bool IsReplay { get; private set; }
    public static void EnterMenu() => ResetSession();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() {
#if UNITY_EDITOR
        PreviewingEnding=false;
#endif
        IsReplay=false; run=null; pending=null; dirty=false; toast=0; }

    static Checkpoint Read()
    {
        if (!PlayerPrefs.HasKey(key)) return null;
        try
        {
            var data = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(key));
            if (data == null || data.level < 1 || data.level > 3 || (data.completed && data.level != 3)) return null;
            // JsonUtility may construct empty inline objects for null fields.
            // Legacy saves and incomplete snapshots retain their level checkpoint.
            if (data.hasState && (data.state == null || !data.state.Matches(data.level)))
                data.hasState = false;
            if (data.level == 1) return data;
            if (data.counts == null || data.counts.Length != (data.level == 2 ? 5 : 4)) return null;
            int total = 0;
            foreach (int amount in data.counts)
            {
                if (amount < 0 || amount > 25) return null;
                total += amount;
            }
            return total == 25 ? data : null;
        }
        catch (System.ArgumentException) { return null; }
    }

    public static int SavedLevel => Read()?.level ?? 0;
    public static bool Completed => Read()?.completed ?? false;

    static void Write(Checkpoint data)
    {
#if UNITY_EDITOR
        if(PreviewingEnding)return;
#endif
        dirty=false;
        run = data;
        PlayerPrefs.SetString(key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static void NewGame()
    {
        ResetSession();
        if (WasteInventoryManager.Instance) WasteInventoryManager.Instance.ClearInventory();
        CargoMission.ResetProgress();
        Write(new Checkpoint { level = 1, results = new Summary{timed=true} });
    }

    public static void CityCleaned(int collected,int drains,int dogs,int streets)
    {
        var inventory = WasteInventoryManager.Instance;
        if (run == null || run.level != 1 || !inventory) return;
        var counts = new int[5];
        for (int i = 0; i < counts.Length; i++) counts[i] = inventory.GetWasteCount((WasteItemType)i);
        var r=run.results ?? new Summary();
        r.city=true;r.collected=collected;r.drains=drains;r.dogs=dogs;r.streets=streets;
        Write(new Checkpoint { level = 2, counts = counts, results=r });
    }

    public static void Recycled(int[] sorted,int mistakes,int machines,int pallets)
    {
        if (run == null || run.level != 2) return;
        var r=run.results ?? new Summary();
        r.factory=true;r.mistakes=mistakes;r.machines=machines;r.pallets=pallets;
        r.recycled=0;
        foreach(int count in sorted)r.recycled+=count;
        Write(new Checkpoint { level = 3, counts = (int[])sorted.Clone(), results=r });
    }

    public static void Restored()
    {
        if (run == null || run.level != 3) return;
        run.hasState=false;run.state = null;
        run.completed = true;
        Write(run);
    }

    public static bool Resume(int replayLevel = 0)
    {
#if UNITY_EDITOR
        if(PreviewingEnding && replayLevel==3){
            BeginEndingPreview();
            LevelLoading.Load("Level3_Rebuild");
            return true;
        }
#endif
        var data = Read();
        if (data == null) return false;
        if (replayLevel != 0)
        {
            int lastFinished = data.completed ? 3 : data.level - 1;
            if (replayLevel < 1 || replayLevel > lastFinished) return false;
            // Level 3 stores a four-material manifest, so rebuild the original five waste groups.
            if (replayLevel == 2) data.counts = new[] { 5, 5, 5, 5, 5 };
            data.level = replayLevel;
        }
        IsReplay = replayLevel != 0 || data.completed;
        run = IsReplay ? null : data;
        pending = !IsReplay && data.hasState ? data.state : null;
        dirty=false;
        var inventory = WasteInventoryManager.Instance;
        if (inventory) inventory.ClearInventory();
        CargoMission.ResetProgress();
        if (data.level == 2)
        {
            if (!inventory) inventory = new GameObject("Waste inventory").AddComponent<WasteInventoryManager>();
            for (int i = 0; i < data.counts.Length; i++)
                for (int j = 0; j < data.counts[i]; j++) inventory.AddWaste((WasteItemType)i);
            LevelLoading.Load("Level2_Recycle");
        }
        else if (data.level == 3)
        {
            CargoMission.Dispatch(data.counts);
            LevelLoading.Load("Level3_Rebuild");
        }
        else
        {
            if(pending!=null) Object.FindAnyObjectByType<WasteScoreManager>().Restore(Take(1));
            LevelLoading.RevealCity();
        }
        return true;
    }
}
