using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using V = UnityEngine.Vector3;

internal static class PollutedCityDecor
{
    const string Target = "Assets/Scenes/Level1_PollutedCity1/Level1_PollutedCity.unity";
    const string Root = "Level1_PollutionDecor";
    const string Menu = "TRASHFORM/Polluted City/";
    const string Label = "Edit Level 1 pollution";

    [MenuItem(Menu + "Generate or Refresh")]
    static void Generate() => Edit(true);

    [MenuItem(Menu + "Remove Generated Decor")]
    static void Remove() => Edit(false);

    static void Edit(bool generate)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            scene.path != Target || SceneManager.sceneCount != 1 ||
            PrefabStageUtility.GetCurrentPrefabStage() != null)
        {
            Debug.LogWarning("In Edit Mode, open only " + Target + " outside Prefab Mode.");
            return;
        }

        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var roots = all.Where(t => t.name == Root).ToArray();
        var markers = all.Select(t => t.GetComponent<PollutionDecorState>()).Where(m => m).ToArray();
        var root = roots.FirstOrDefault();
        var old = markers.FirstOrDefault();
        bool orphaned = root && root.Cast<Transform>().Any(t =>
            (t.name == "Atmosphere backup" && (!old || t != old.transform)) ||
            (t.name.StartsWith("Generated ") && (!old || old.parts == null || !old.parts.Contains(t.gameObject))));
        if (roots.Length > 1 || markers.Length > 1 ||
            orphaned ||
            (root && (root.parent || !root.gameObject.activeSelf || root.position != V.zero ||
                root.rotation != Quaternion.identity || root.localScale != V.one || PrefabUtility.IsPartOfPrefabInstance(root))) ||
            (old && (!root || old.transform.parent != root || old.transform.childCount != 0 ||
                old.GetComponents<Component>().Length != 2 || old.parts == null ||
                old.parts.Any(p => !p || !p.name.StartsWith("Generated ") ||
                    p.transform.parent != root || p.transform.childCount != 0 ||
                    p.GetComponents<Component>().Length != 3 || !p.GetComponent<MeshRenderer>() ||
                    !p.GetComponent<MeshFilter>()))))
        {
            Debug.LogError("Unexpected decor hierarchy. Check the root transform and generated parts before editing.");
            return;
        }
        if (!generate && !old) { Debug.Log("No generated pollution found."); return; }

        // Resolve the active scene's settings object so global fog participates in Undo.
        var settings = typeof(RenderSettings).GetMethod("GetRenderSettings",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, null) as Object;
        if (!settings) { Debug.LogError("Cannot record fog for Undo. Scene unchanged."); return; }

        var live = all.Where(t => t.gameObject.activeInHierarchy && (!root || !t.IsChildOf(root))).ToArray();
        var sun = live.Select(t => t.GetComponent<Light>()).FirstOrDefault(l => l && l.type == LightType.Directional);
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        try
        {
            Undo.RegisterCompleteObjectUndo(settings, Label);
            bool ownsRoot = !root || (old && old.ownsRoot);
            if (old)
            {
                RenderSettings.fog = old.fog;
                RenderSettings.fogMode = old.mode;
                RenderSettings.fogDensity = old.density;
                RenderSettings.fogColor = old.tint;
                if (old.sun && old.sun.gameObject.scene == scene)
                {
                    Undo.RegisterCompleteObjectUndo(old.sun, Label);
                    old.sun.intensity = old.intensity;
                }
                foreach (var part in old.parts) Undo.DestroyObjectImmediate(part);
                Undo.DestroyObjectImmediate(old.gameObject);
                if (!generate && ownsRoot && root.childCount == 0 && root.GetComponents<Component>().Length == 1)
                    Undo.DestroyObjectImmediate(root.gameObject);
            }

            if (generate)
            {
                if (!root) root = Create(Root, null).transform;
                var backup = Create("Atmosphere backup", root);
                backup.tag = "EditorOnly";
                var state = Undo.AddComponent<PollutionDecorState>(backup);
                Undo.RegisterCompleteObjectUndo(state, Label);
                state.ownsRoot = ownsRoot;
                state.fog = RenderSettings.fog;
                state.mode = RenderSettings.fogMode;
                state.density = RenderSettings.fogDensity;
                state.tint = RenderSettings.fogColor;
                state.sun = sun;
                if (sun)
                {
                    state.intensity = sun.intensity;
                    Undo.RegisterCompleteObjectUndo(sun, Label);
                    sun.intensity *= .88f;
                }
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(.64f, .63f, .55f);
                RenderSettings.fogDensity = .012f;
                state.parts = new Layout(live).Build(root);
                EditorUtility.SetDirty(state);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Debug.Log(generate ? "Pollution generated. Inspect before saving." : "Generated pollution removed.");
        }
        catch (Exception e)
        {
            Undo.RevertAllDownToGroup(group);
            Debug.LogException(e);
        }
    }

    static GameObject Create(string name, Transform parent)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, Label);
        if (parent) Undo.SetTransformParent(go.transform, parent, Label);
        return go;
    }

    // Flat-shaded triangles batched by finish. No prefabs, colliders or runtime behaviours.
    sealed class Layout
    {
        const string Dirt = "RoadDirt_Mat", Crack = "RoadCrack_Mat", Asphalt = "PollutedRoad_Mat";
        const string Oil = "242B31", Bag = "303638", Paper = "CDC4A6", Plastic = "638F91",
            Rust = "916344", Straw = "B49A58", Olive = "77713D", Bin = "3C6261", Paint = "A49C79";
        readonly Dictionary<string,List<V>> batches = new Dictionary<string,List<V>>();
        readonly System.Random rng = new System.Random(1705);
        readonly MeshRenderer[] surfaces;
        readonly V[] avoid;
        readonly List<Bounds> walls = new List<Bounds>();
        Bounds[] roads;
        Bounds park;
        float R(float a, float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
        V Offset(float range) => new V(R(-range,range),0,R(-range,range));
        static readonly V U = V.up, X = V.right, Z = V.forward;

        public Layout(Transform[] live)
        {
            surfaces = live.Select(t => t.GetComponent<MeshRenderer>()).Where(r => r && r.enabled).ToArray();
            avoid = live.Where(t => t.GetComponent<WasteCollector>() || t.GetComponent<CharacterController>() ||
                (t.parent && t.parent.name == "WasteObjects")).Select(t => t.position).ToArray();
            roads = surfaces.Where(r => r.name == "MainRoad" || r.name.StartsWith("HorizontalRoad_") ||
                r.name.StartsWith("VerticalRoad_")).Select(r => r.bounds).ToArray();
            park = surfaces.First(r => r.name == "ParkArea").bounds;
            walls.AddRange(surfaces.Where(r => r.name.StartsWith("Building_MainBody")).Select(r => r.bounds));
            if (roads.Length == 0 || walls.Count == 0 || avoid.Length == 0)
                throw new InvalidOperationException("Expected roads, building walls or gameplay objects missing.");
        }

        bool Clear(V p, float margin) => avoid.All(v => (new Vector2(p.x-v.x,p.z-v.z)).sqrMagnitude > margin*margin);
        static bool Inside(Bounds b,V p) => Mathf.Abs(p.x-b.center.x) <= b.extents.x && Mathf.Abs(p.z-b.center.z) <= b.extents.z;
        V Floor(V p)
        {
            p.y = Inside(park,p) ? park.max.y : 0;
            foreach (var road in roads) if (Inside(road,p)) p.y = Mathf.Max(p.y,road.max.y);
            return p + U*.009f;
        }

        void Tri(string finish,V a,V b,V c)
        {
            if (!batches.TryGetValue(finish,out var list)) batches[finish] = list = new List<V>();
            list.Add(a); list.Add(b); list.Add(c);
        }
        void Quad(string f,V a,V b,V c,V d)
        {
            Tri(f,a,b,c); Tri(f,a,c,d);
        }
        // Half-axes are right, up and forward in a right-handed basis.
        void Box(string f,V p,V x,V y,V z)
        {
            for(int i=0;i<3;i++)
            {
                Quad(f,p+z-x-y,p+z+x-y,p+z+x+y,p+z-x+y);
                Quad(f,p-z-x-y,p-z-x+y,p-z+x+y,p-z+x-y);
                (x,y,z) = (y,z,x);
            }
        }
        void Strip(string f,V a,V b,V normal,float width)
        {
            V side = V.Cross(normal,b-a).normalized * width*.5f;
            Quad(f,a-side,b-side,b+side,a+side);
        }
        // A rough ring forms either a flat stain or a faceted mound with a narrow neck.
        void Lump(string f,V p,float x,float z,float height = 0)
        {
            V Ring(int i) {
                float a = i*Mathf.PI/4;
                return (X*(x*Mathf.Cos(a))+Z*(z*Mathf.Sin(a))) * R(.76f,1.16f);
            }
            V first = Ring(0), a = first;
            for(int i=1;i<=8;i++)
            {
                V b = i==8 ? first : Ring(i);
                if (height == 0) Tri(f,p,p+b,p+a);
                else
                {
                    V mid = p+U*height*.40f, top = p+U*height;
                    Quad(f,p+a*.72f,mid+a,mid+b,p+b*.72f);
                    Tri(f,mid+a,top,mid+b);
                }
                a = b;
            }
        }

        void Fracture(V p,V along,V side,V normal,float scale)
        {
            for(int i=0;i<6;i++)
            {
                V next = p + (along*R(.15f,.4f)+side*R(-.21f,.21f))*scale;
                Strip(Crack,p,next,normal,(.055f-.006f*i)*scale);
                if(i==2 || i==4) Strip(Crack,p,p+(along*.2f+side*R(.22f,.43f))*scale,normal,.021f*scale);
                p = next;
            }
        }

        void Litter(V p)
        {
            float a = R(0,6.28f);
            V axis = X*Mathf.Cos(a)+Z*Mathf.Sin(a), side = V.Cross(axis,U);
            if(R(0,1)<.55f)
            {
                V d = axis*R(.07f,.14f), w = side*.067f;
                Quad(Paper,p-w,p+w,p+d+w,p+d-w);
                Quad(Paper,p-d-w+U*.035f,p-d+w+U*.035f,p+w,p-w);
                Strip(Paint,p+d*.65f-w*.7f+U*.002f,p+d*.65f+w*.7f+U*.002f,U,.014f);
            }
            else
            {
                Box(Plastic,p+U*.036f,axis*.084f,U*.035f,side*.042f);
                Box(Rust,p+axis*.101f+U*.036f,axis*.017f,U*.019f,side*.019f);
            }
        }
        void Sack(V p,float h)
        {
            Lump(Bag,p,h*.48f,h*.44f,h);
            Lump(Crack,p+U*h*.85f,h*.15f,h*.15f,h*.23f);
        }
        void Heap(V p,bool bin)
        {
            p = Floor(p);
            if(!Clear(p,2f) || walls.Any(w => Inside(w,p))) return;
            if(bin)
            {
                Box(Bin,p+U*.43f,X*.34f,U*.43f,Z*.31f);
                Box(Crack,p+U*.87f,X*.38f,U*.055f,Z*.35f);
                Box(Paint,p+U*.64f,X*.345f,U*.048f,Z*.316f);
                Sack(p+U*.91f-X*.12f,.43f);
                Sack(p+U*.91f+X*.17f,.33f);
                Box(Paper,p+U*.96f+Z*.31f,X*.09f,U*.01f,(Z-U*.62f)*.19f);
            }
            for(int i=0;i<5;i++)
            {
                V q = Floor(p+Offset(.7f));
                if(bin && Inside(new Bounds(p,V.one*1.05f),q)) q = Floor(q+X*.65f);
                if(i<3) Sack(q,R(.37f,.74f));
                else Box(Rust,q+U*.14f,X*.21f,U*.14f,Z*.17f);
            }
            for(int i=0;i<10;i++) Litter(Floor(p+Offset(1.05f))+U*i*.001f);
        }

        void Road(Bounds road)
        {
            bool horizontal = road.size.x > road.size.z;
            V along = horizontal ? X : Z, across = horizontal ? Z : X;
            float length = V.Dot(road.extents,along), width = V.Dot(road.extents,across);
            for(float t=-length+2;t<length-2;t+=3.9f)
            {
                V center = road.center+along*t;
                if(roads.Count(r => Inside(r,center))>1) continue;
                V start = Floor(center);
                Strip(Paint,start,start+along*.76f,U,.095f);
                Strip(Paint,start+along*.84f,start+along*R(1.1f,1.7f),U,.07f);
                V edge = center+across*(R(0,1)<.5f ? -1 : 1)*(width-.4f);
                V p = Floor(center+across*R(-1.95f,1.95f));
                switch(rng.Next(4))
                {
                    case 0:
                        Lump(Dirt,p,.76f,.54f);
                        Lump(Asphalt,p+U*.003f,.65f,.45f);
                        Lump(Crack,p+U*.006f,.48f,.34f);
                        Fracture(p+U*.008f,along,across,U,.82f);
                        break;
                    case 1:
                        Lump(Oil,p,.57f,.38f);
                        for(int j=0;j<4;j++) Lump(Oil,p+Offset(.62f)+U*(j+1)*.001f,.13f,.09f);
                        break;
                    case 2: Fracture(p+U*.004f,along,across,U,1.2f); break;
                    default: Lump(Dirt,p,.53f,.31f); break;
                }
                if(Clear(edge,1.25f))
                    for(int j=0;j<3;j++) Litter(Floor(edge+along*R(-.7f,.7f)+across*R(-.24f,.24f)));
            }
            foreach(int sign in new[]{-1,1})
                for(int j=0;j<3;j++)
                {
                    V p = road.center+along*((j-1)*29+R(-6,6))+across*sign*(width+.85f);
                    if(!roads.Any(r => Inside(r,p))) Heap(p,j==1);
                }
        }

        void Facade(Bounds wall)
        {
            foreach(V normal in new[]{X,-X,Z,-Z})
            {
                V side = V.Cross(U,normal);
                float half = Mathf.Abs(V.Dot(wall.extents,side));
                if(half<.75f) continue;
                V face = wall.center+normal*(Mathf.Abs(V.Dot(wall.extents,normal))+.012f);
                face.y = Mathf.Max(.12f,wall.min.y+.04f);
                float height = wall.max.y-face.y;
                if(height<2) continue;
                // Broken, sun-bleached paint along the base, behind the grime.
                V baseLine = face-normal*.006f;
                for(int j=0;j<6;j++)
                {
                    V left = baseLine+side*(half*(j/3f-1));
                    V right = left+side*(half/3f);
                    Quad(Paint,left,right,right+U*R(.3f,.58f),left+U*R(.28f,.53f));
                }
                for(int i=0;i<9;i++)
                {
                    V foot = face+side*R(-half+.26f,half-.26f)+normal*(i*.002f);
                    V w = side*R(.05f,.23f);
                    V top = foot+U*R(.25f,1.17f);
                    Quad(i%3==0 ? Asphalt : Dirt,foot-w,foot+w,top+w*.58f,top-w*.25f);
                }
                V corner = face+side*(half-.48f)+U*(height-.15f);
                for(int i=0;i<4;i++)
                {
                    V a = corner-side*i*.11f;
                    Strip(i==0 ? Dirt : Paint,a,a-U*R(.35f,height*.45f),normal,.095f);
                }
                Fracture(face+normal*.04f+U*(height*.82f),-U,side,normal,Mathf.Min(1,height*.29f));
            }
            V toward = wall.center.x>0 ? -X : X;
            Heap(wall.center+toward*(wall.extents.x+1.1f)+Z*wall.extents.z*.72f,false);
        }

        void DryPatch(V p)
        {
            if(!Clear(p,1.4f) || walls.Any(w => Inside(w,p))) return;
            p = Floor(p);
            Lump(Olive,p,.95f,.59f);
            Lump(Dirt,p+U*.003f,.62f,.47f);
            for(int i=0;i<12;i++)
            {
                V basePoint = p+Offset(.52f);
                V tip = basePoint+U*R(.12f,.42f)+Offset(.15f);
                for(int j=0;j<3;j++)
                {
                    V w = Offset(.055f);
                    Tri(Straw,basePoint-w,basePoint+w,tip);
                    Tri(Straw,basePoint+w,basePoint-w,tip);
                }
            }
            Box(Rust,p+U*.24f,X*.035f,U*.24f,Z*.035f);
            Box(Rust,p+U*.42f+X*.12f,X*.024f,(X+U)*.13f,Z*.024f);
            Lump(Olive,p+U*.47f+X*.21f,.19f,.13f,.15f);
        }

        public GameObject[] Build(Transform root)
        {
            foreach(var road in roads) Road(road);
            foreach(var wall in walls) Facade(wall);
            foreach(var r in surfaces.Where(s => s.name.StartsWith("Dustbin_Lid")))
            {
                V p = r.bounds.center;
                p.y = r.bounds.max.y;
                if(!Clear(p,1.3f)) continue;
                Sack(p,.38f);
                Litter(p+X*.15f);
                Heap(p+Z*1.1f,false);
            }
            for(int i=0;i<14;i++) DryPatch(park.center+Offset(4.8f));
            foreach(var r in surfaces.Where(s => s.name == "Trunk"))
                DryPatch(r.bounds.center+X*.62f);

            var parts = new List<GameObject>();
            foreach(var pair in batches)
            {
                string key = pair.Key;
                var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/"+key+".mat");
                if(!material)
                {
                    var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/RoadDirt_Mat.mat");
                    if(!source || !ColorUtility.TryParseHtmlString("#"+key,out Color color))
                        throw new InvalidOperationException("Missing pollution material: "+key);
                    material = new Material(source) { name = "Pollution "+key, color = color };
                    material.SetColor("_BaseColor",color);
                    material.SetFloat("_Smoothness",key==Oil ? .83f : .12f);
                    Undo.RegisterCreatedObjectUndo(material,Label);
                }
                var mesh = new Mesh { name = "Pollution "+key };
                mesh.SetVertices(pair.Value);
                mesh.SetTriangles(Enumerable.Range(0,pair.Value.Count).ToArray(),0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Undo.RegisterCreatedObjectUndo(mesh,Label);
                var go = Create("Generated "+key,root);
                var filter = Undo.AddComponent<MeshFilter>(go);
                var renderer = Undo.AddComponent<MeshRenderer>(go);
                Undo.RecordObjects(new Object[]{filter,renderer},Label);
                filter.sharedMesh = mesh;
                renderer.sharedMaterial = material;
                parts.Add(go);
            }
            return parts.ToArray();
        }
    }
}
