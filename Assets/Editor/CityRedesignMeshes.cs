using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

internal static partial class CityRedesign
{
    sealed partial class Painter
    {
        const string Road="424447", Concrete="988F7F", Curb="B6AEA0", Joint="4D4A42",
            Ash="282927", Tar="191E22", Paint="C5B986", Ochre="C2933D", Rust="90482C",
            Iron="46504F", Glass="304446", Timber="7F6144", Teal="326362",
            Clay="9D6550", Lime="B59D7A", Sage="828574", Moss="636036", Straw="A99052",
            Sack="252E2E", Chalk="D3CAB0", Earth="64513D", Water="38484A", Glow="EFAB59";
        readonly System.Random rand;
        readonly Transform parent;
        readonly Dictionary<string,Material> palette = new Dictionary<string,Material>();
        readonly List<V> vertices = new List<V>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly Dictionary<string,List<int>> faces = new Dictionary<string,List<int>>();
        Texture2D grain, brick;
        readonly Material baseMat;
        public Painter(Transform parent,int seed)
        {
            this.parent=parent;
            rand=new System.Random(5237+seed);
            baseMat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Road_Mat.mat");
            Need(baseMat,"Missing original URP road material.");
        }
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)rand.NextDouble());
        V Scatter(float d)=>X*R(-d,d)+Z*R(-d,d);
        static V At(float x,float z)=>new V(x,Grade,z);

        // Seamless aggregate or running-bond masonry. Scene-local textures, no asset writes.
        Texture2D Surface(bool masonry)
        {
            const int n=256;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true) {
                name=masonry?"Weathered running bond":"Pitted aggregate", wrapMode=TextureWrapMode.Repeat,
                filterMode=FilterMode.Trilinear,anisoLevel=4 };
            var pixels=new Color32[n*n];
            var noise=new System.Random(185);
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=x/(float)n,v=y/(float)n;
                float Layer(float f)=>Mathf.PerlinNoise(u*f,v*f)*(1-u)*(1-v)+
                    Mathf.PerlinNoise((u-1)*f,v*f)*u*(1-v)+Mathf.PerlinNoise(u*f,(v-1)*f)*(1-u)*v+
                    Mathf.PerlinNoise((u-1)*f,(v-1)*f)*u*v;
                float tone=.64f+.19f*Layer(6)+.13f*Layer(23)+.14f*(float)noise.NextDouble();
                if(masonry)
                {
                    int row=y/16, bx=(x+row%2*16)%256;
                    tone*= y%16==0 || bx%32==0 ? .61f : .87f+.13f*Mathf.Sin(row*74+bx/32*21);
                }
                else if(noise.NextDouble()<.021) tone*=.46f;
                pixels[y*n+x]=new Color(tone,tone,tone,1);
            }
            tex.SetPixels32(pixels); tex.Apply(true,false);
            Undo.RegisterCreatedObjectUndo(tex,Label);
            return tex;
        }
        Material FinishFor(string id)
        {
            if(palette.TryGetValue(id,out var existing)) return existing;
            ColorUtility.TryParseHtmlString("#"+id,out var color);
            var mat=new Material(baseMat){name="District "+id};
            mat.SetColor("_BaseColor",color);
            bool smooth=id==Water || id==Glass || id==Tar;
            mat.SetFloat("_Smoothness",smooth?.78f:.14f);
            mat.SetFloat("_Metallic",id==Iron || id==Glass?.32f:0);
            if(id==Clay) mat.SetTexture("_BaseMap",brick ? brick : (brick=Surface(true)));
            else if(!smooth) mat.SetTexture("_BaseMap",grain ? grain : (grain=Surface(false)));
            if(id==Glow)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",color*.55f);
            }
            Undo.RegisterCreatedObjectUndo(mat,Label);
            return palette[id]=mat;
        }
        void Tri(string id,V a,V b,V c)
        {
            if(!faces.TryGetValue(id,out var indices)) faces[id]=indices=new List<int>();
            V n=V.Cross(b-a,c-a);
            bool floor=Mathf.Abs(n.y)>Mathf.Max(Mathf.Abs(n.x),Mathf.Abs(n.z));
            bool side=Mathf.Abs(n.x)>Mathf.Abs(n.z);
            void Put(V p)
            {
                indices.Add(vertices.Count); vertices.Add(p);
                uv.Add(new Vector2(!floor && side?p.z:p.x,floor?p.z:p.y)*.33f);
            }
            Put(a); Put(b); Put(c);
        }
        void Quad(string id,V a,V b,V c,V d)
        {
            Tri(id,a,b,c); Tri(id,a,c,d);
        }
        void Box(string id,V p,V x,V y,V z)
        {
            if(V.Dot(V.Cross(x,y),z)<0) z=-z;
            for(int i=0;i<3;i++)
            {
                Quad(id,p+z-x-y,p+z+x-y,p+z+x+y,p+z-x+y);
                Quad(id,p-z-x-y,p-z-x+y,p-z+x+y,p-z+x-y);
                (x,y,z)=(y,z,x);
            }
        }
        void Block(string id,V p,float width,float height,float depth) =>
            Box(id,p+U*height*.5f,X*width*.5f,U*height*.5f,Z*depth*.5f);
        void Strip(string id,V a,V b,float width,V normal)
        {
            V s=V.Cross(normal,b-a).normalized*width*.5f;
            Quad(id,a-s,b-s,b+s,a+s);
        }
        void Beam(string id,V a,V b,float r)
        {
            V axis=(b-a).normalized;
            V side=V.Cross(axis,Mathf.Abs(axis.y)>.9f?X:U).normalized;
            Box(id,(a+b)/2,side*r,(b-a)/2,V.Cross(side,axis)*r);
        }
        void Patch(string id,V p,float x,float z,float h=0)
        {
            V Ring(int i)
            {
                float a=i*Mathf.PI/5;
                return (X*x*Mathf.Cos(a)+Z*z*Mathf.Sin(a))*R(.75f,1.16f);
            }
            V first=Ring(0),a=first;
            for(int i=1;i<=10;i++)
            {
                V b=i==10?first:Ring(i);
                if(h==0) Tri(id,p,p+b,p+a);
                else
                {
                    V mid=p+U*h*.42f;
                    Quad(id,p+a*.71f,mid+a,mid+b,p+b*.71f);
                    Tri(id,mid+a,p+U*h,mid+b);
                }
                a=b;
            }
        }
        public GameObject Flush(string label="District surfaces")
        {
            if(vertices.Count==0) return null;
            var go=Child(label,parent);
            var mesh=new Mesh { name=label, indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16 };
            mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.subMeshCount=faces.Count;
            int slot=0;
            foreach(var indices in faces.Values) mesh.SetTriangles(indices,slot++,false);
            mesh.RecalculateBounds(); mesh.RecalculateNormals();
            Undo.RegisterCreatedObjectUndo(mesh,Label);
            Add<MeshFilter>(go).sharedMesh=mesh;
            Add<MeshRenderer>(go).sharedMaterials=faces.Keys.Select(FinishFor).ToArray();
            vertices.Clear(); uv.Clear(); faces.Clear();
            return go;
        }
        void Solid(string name,V bottom,float w,float h,float d)
        {
            var col=Add<BoxCollider>(Child(name,parent));
            col.center=bottom+U*h*.5f;
            col.size=new V(w,h,d);
        }
    }
}
