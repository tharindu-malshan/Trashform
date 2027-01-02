using UnityEngine;
using System.Collections.Generic;

public sealed class RestoredStreet : MonoBehaviour
{
    readonly List<Material> paints=new();
    readonly List<Mesh> meshes=new();
    readonly Dictionary<string,Material> palette=new();
    readonly List<Transform> cars=new(), people=new();
    readonly List<(Transform joint,float sign,bool wheel)> joints=new();
    static readonly string[] colors={"00A698","E88632","4386B9","E25745","F4D994","6961AC"};
    Material Paint(string hex){
        if(palette.TryGetValue(hex,out var value))return value;
        ColorUtility.TryParseHtmlString("#"+hex,out var tint);
        var mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=tint};
        mat.SetFloat("_Smoothness",.34f);
        paints.Add(mat);palette[hex]=mat;
        return mat;
    }

    public void Reveal(){
        foreach(var sight in FindObjectsByType<CitySightline>(FindObjectsSortMode.None))sight.enabled=false;
        foreach(var t in FindObjectsByType<Transform>(FindObjectsSortMode.None)){
            switch(t.name){
                case "Scaffolding":case "Scaffolding footprint":case "ConstructionBarrier":
                case "ConstructionBarrier footprint":case "Toolbox":case "Toolbox footprint":
                case "Pollution":case "Safety marks":case "RecyclingTruck":case "Dispatch pallets":
                    t.gameObject.SetActive(false);break;
                case "Walk-up apartments":case "Shuttered shops":case "Perimeter shops and flats":
                case "Distant tenements":Refinish(t);break;
            }
        }
        var vehicle=Resources.Load<GameObject>("CityHatch");
        var resident=Resources.Load<GameObject>("Resident");
        for(int i=0;i<6;i++)cars.Add(Actor(vehicle,i,true));
        for(int i=0;i<10;i++)people.Add(Actor(resident,i,false));
        Animate(0);
    }

    void Refinish(Transform building){
        var filter=building.GetComponent<MeshFilter>();
        if(!filter || !filter.sharedMesh.isReadable)return;
        var renderer=building.GetComponent<MeshRenderer>();
        var materials=renderer.sharedMaterials;
        var mesh=filter.mesh;
        meshes.Add(mesh);
        var vertices=mesh.vertices;
        for(int i=0;i<materials.Length;i++){
            var id=materials[i].name.Replace("District ","");
            if(id=="282927" || id=="64513D"){
                mesh.SetTriangles(System.Array.Empty<int>(),i,false);
                continue;
            }
            // CityRedesign emits timber boxes (36 indices) and flat weather streaks (6).
            // Preserve full-height doors, window surrounds and roof slabs.
            if(id=="7F6144" || id=="4D4A42"){
                int count=id=="7F6144"?36:6;
                var indices=mesh.GetTriangles(i);
                var clean=new List<int>();
                for(int j=0;j<indices.Length;j+=count){
                    var bounds=new Bounds(vertices[indices[j]],Vector3.zero);
                    int end=Mathf.Min(j+count,indices.Length);
                    for(int k=j;k<end;k++)bounds.Encapsulate(vertices[indices[k]]);
                    var size=bounds.size;
                    if(id=="7F6144"?size.y<2:Mathf.Max(size.x,size.z)<.23f && size.y>.45f)continue;
                    for(int k=j;k<end;k++)clean.Add(indices[k]);
                }
                mesh.SetTriangles(clean,i,false);
            }
            var color=id switch {
                "304446"=>"5FACC4","9D6550"=>"EA9B72","828574"=>"91C9BB","B59D7A"=>"FFDA91",
                "90482C"=>"E96247","988F7F"=>"E6DACA","B6AEA0"=>"FFF0CD","326362"=>"15898B",
                "46504F"=>"445F73","4D4A42"=>"4B5962","D3CAB0"=>"FFF2DB",_=>null
            };
            if(color!=null)materials[i]=Paint(color);
        }
        renderer.sharedMaterials=materials;
    }

    Transform Actor(GameObject prefab,int i,bool vehicle){
        var root=Instantiate(prefab,transform).transform;
        root.localPosition=Vector3.zero;
        root.rotation=Quaternion.identity;
        var parts=root.GetComponentsInChildren<Renderer>();
        Vector3 forward=Vector3.zero;
        foreach(var part in parts){
            string id=part.name.Split('.')[0];
            string c=id switch {
                "Paint" or "Sleeve"=>colors[i%colors.Length],"Glass"=>"26455C","Rim"=>"C9DAE1",
                "Skin"=>i%3==0?"995B41":i%3==1?"DEA276":"C27E59","Hair"=>i%2==0?"432D2B":"241A20",
                "Leg"=>"28455B","Lamp"=>"FFF3BC","Red"=>"E03927",_=>"182332"
            };
            part.sharedMaterial=Paint(c);
            var p=root.InverseTransformPoint(part.bounds.center);
            if(id=="Lamp"||id=="Eye")forward=Vector3.forward*Mathf.Sign(p.z);
            bool wheel=id=="Wheel";
            bool arm=id=="Sleeve"||id=="Arm";
            if(!arm && !wheel && id!="Leg" && id!="Shoe")continue;
            var joint=new GameObject(id+" pivot").transform;
            joint.SetParent(root,false);
            joint.localPosition=wheel?p:new Vector3(p.x,arm?1.36f:.9f,0);
            part.transform.SetParent(joint,true);
            joints.Add((joint,(arm?-1:1)*Mathf.Sign(p.x),wheel));
        }
        int sign=i%2==0?1:-1;
        root.rotation=Quaternion.FromToRotation(forward,Vector3.right*sign);
        if(!vehicle)root.localScale*=.91f+.045f*(i%4);
        return root;
    }
    public void Animate(float t){
        for(int i=0;i<cars.Count;i++){
            int sign=i%2==0?1:-1;
            cars[i].position=new Vector3(sign*(Mathf.Repeat(t*6.5f+i*16+9,96)-48),.11f,sign*1.76f);
        }
        for(int i=0;i<people.Count;i++){
            int sign=i%2==0?1:-1;
            people[i].position=new Vector3(sign*(Mathf.Repeat(t*1.24f+i*9.6f+19,96)-48),.19f+.025f*Mathf.Abs(Mathf.Sin(t*5)),sign*4.47f);
        }
        foreach(var j in joints)j.joint.localRotation=Quaternion.Euler(j.wheel?t*1146f:Mathf.Sin(t*5)*25*j.sign,0,0);
    }
    void OnDestroy(){
        foreach(var mat in paints)Destroy(mat);
        foreach(var mesh in meshes)Destroy(mesh);
    }
}
