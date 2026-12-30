using System.Collections.Generic;
using UnityEngine;

public sealed partial class BoxDelivery
{
    readonly Dictionary<string,Material> palette=new();
    Material Paint(string id){
        if(palette.TryGetValue(id,out var m))return m;
        if(!ColorUtility.TryParseHtmlString("#"+id,out var c))
            throw new System.FormatException("Mission 2 material: "+id);
        m=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=c};
        m.SetFloat("_Smoothness",.18f);
        return palette[id]=m;
    }
    static Transform Group(Transform parent,string name,Vector3 pos){
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.localPosition=pos;
        return t;
    }
    // FBX faces +Z. Keep the gameplay pivots independent of the import orientation.
    Transform Model(Transform parent,string id,Vector3 point,float heightOffset=0){
        var asset=Resources.Load<GameObject>("Mission2/"+id);
        var pivot=Group(parent,id,point);
        var model=Instantiate(asset,pivot,false).transform;
        model.localPosition=Vector3.up*heightOffset;
        model.localRotation=Quaternion.Euler(0,180,0);
        foreach(var r in model.GetComponentsInChildren<MeshRenderer>()){
            string key=r.sharedMaterial.name.Replace("Kraft_","");
            r.sharedMaterial=Paint(key);
        }
        return pivot;
    }
    static readonly string[,] Stock={
        {"RedApple","Orange","GreenApple"},
        {"RedBook","BlueBook","GreenBook"},
        {"MintShirt","CoralShirt","BlueShirt"}
    };

    void BuildWorld(Transform centre){
        bench=Model(centre,"PackingWorkbench",new Vector3(3.65f,0,1));
        var collider=bench.gameObject.AddComponent<BoxCollider>();
        collider.center=Vector3.up*.49f;collider.size=new Vector3(2.4f,.98f,1.2f);
        // Face the south road from the outer wall, clear of the second row of buildings.
        var locations=new[]{
            new Vector3(-11.15f,.2f,-24.85f),
            new Vector3(11.15f,.2f,-26.25f), // The depot wall extends farther toward the street.
            new Vector3(20.85f,.2f,7.15f)
        };
        var illuminated=new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=Mint};
        palette.Add("Sign lettering",illuminated);
        for(int i=0;i<shops.Length;i++){
            var root=fronts[i]=Model(null,shops[i],locations[i]);
            var shop=displays[i]=Group(root,"Display",Vector3.zero);
            shutters[i]=Model(root,"RollerShutter",new Vector3(0,0,-1.22f));
            var wall=root.gameObject.AddComponent<BoxCollider>();
            wall.size=new Vector3(6.6f,2.3f,1.2f);wall.center=new Vector3(0,1.15f,-.6f);
            // Keep the lettering and the shopkeeper visible from the elevated camera.
            foreach(Transform part in root.GetChild(0))
                if(part.name.StartsWith("Awning"))part.position+=Vector3.forward*.37f;
            var fascia=Model(root,shops[i]+"Sign",new Vector3(0,2.21f,-.88f));
            var lettering=fascia.GetChild(0).Find("OpenText");
            lettering.SetParent(shop,true);
            lettering.localPosition+=new Vector3(0,-.025f,-.02f);
            lettering.GetComponent<MeshRenderer>().sharedMaterial=illuminated;
            var label=signs[i]=Group(root,"Closed",new Vector3(0,2.51f,-1.39f)).gameObject.AddComponent<TextMesh>();
            label.anchor=TextAnchor.MiddleCenter;label.fontSize=72;label.characterSize=.056f;label.fontStyle=FontStyle.Bold;
            label.text=shops[i].ToUpperInvariant()+"    /    CLOSED";
            var light=Group(shop,"Warm light",new Vector3(0,1.88f,-1.42f)).gameObject.AddComponent<Light>();
            light.color=new Color(1,.81f,.54f);light.range=4;light.intensity=1.8f;
            Model(shop,"Shopkeeper",new Vector3(0,0,-.55f));
            var sight=root.gameObject.AddComponent<CitySightline>();
            sight.viewer=truck.follow.transform;sight.player=truck.driver.transform;
            shop.gameObject.SetActive(false);
        }
    }
}
