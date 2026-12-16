using UnityEditor;
using UnityEngine;
using V = UnityEngine.Vector3;

internal static partial class CityRedesign
{
    sealed partial class Painter
    {
        static readonly int[] Signs={-1,1};
        static readonly V[] Compass={X,-X,Z,-Z};

        public void Streetscape()
        {
            Block(Road,At(0,0)-U*.4f,96,.4f,96);
            Solid("Continuous road bed",At(0,0)-U*.4f,96,.4f,96);
            foreach(V axis in new[]{X,Z})
            {
                V side=V.Cross(U,axis);
                foreach(int road in Streets)
                {
                    V origin=At(0,0)+side*road+U*.007f;
                    for(int i=-46;i<=46;i+=4)
                    {
                        if(Mathf.Abs(i-Mathf.Round(i/32f)*32)<6) continue;
                        V p=origin+axis*i;
                        Strip(Paint,p-axis*.94f,p+axis*R(.34f,.85f),.115f,U);
                        foreach(int sign in Signs)
                        {
                            V q=p+side*(3.56f*sign);
                            Strip(Ochre,q-axis*1.96f,q+axis*1.98f,.082f,U);
                        }
                    }
                    foreach(int cross in Streets)
                    foreach(int sign in Signs)
                    {
                        V p=origin+axis*(cross+sign*4.84f);
                        for(int j=-4;j<=4;j++)
                        {
                            V q=p+side*j*.79f;
                            Strip(Paint,q-axis*.65f,q+axis*R(.36f,.7f),.37f,U);
                        }
                        Strip(Curb,p+axis*sign*1.04f,p+axis*sign*1.04f+side*sign*3.44f,.16f,U);
                    }
                }
            }
            foreach(int i in new[]{-42,-16,16,42})
            foreach(int j in new[]{-42,-16,16,42})
            {
                int w=Mathf.Abs(i)==42?12:24, d=Mathf.Abs(j)==42?12:24;
                V p=At(i,j);
                Block(Concrete,p,w,.09f,d);
                Solid("Walkable paving",p,w,.09f,d);
                p+=U*.094f;
                for(int k=2;k<w;k+=2)
                {
                    V q=p+X*(k-w*.5f);
                    Strip(Joint,q-Z*d*.5f,q+Z*d*.5f,.021f,U);
                }
                for(int k=2;k<d;k+=2)
                {
                    V q=p+Z*(k-d*.5f)+U*.001f;
                    Strip(Joint,q-X*w*.5f,q+X*w*.5f,.023f,U);
                }
                foreach(V normal in Compass)
                {
                    V side=V.Cross(U,normal);
                    int span=normal.x==0?w:d;
                    V edge=p+normal*((normal.x==0?d:w)*.5f-.12f);
                    for(int k=0;k<span;k++)
                    {
                        V q=edge+side*(k+.5f-span*.5f);
                        Box(k%9==3?Joint:Curb,q,side*.485f,U*.012f,normal*.12f);
                    }
                }
            }
            foreach(V normal in Compass)
            {
                V side=V.Cross(U,normal);
                V p=At(0,0)+normal*47.46f;
                Solid("District boundary",p,normal.x==0?96:1,2,normal.x==0?1:96);
                for(int j=-47;j<=47;j+=2)
                {
                    V q=p+side*j;
                    Box(Concrete,q+U*.44f,side*.984f,U*.44f,normal*.33f);
                    Box(j%4==1?Ochre:Rust,q+U*.65f-normal*.338f,side*.85f,U*.07f,normal*.014f);
                }
            }
        }

        public void Neighbourhood(Transform cam,Transform player)
        {
            // Perimeter silhouettes beyond the barriers frame the playable grid.
            foreach(V n in Compass)
            for(int i=-5;i<=5;i++)
            {
                V p=At(0,0)+n*R(56,62)+V.Cross(U,n)*i*10;
                float h=R(8,25);
                Block(i%2==0?Iron:Joint,p,9,h,9);
                Block(Joint,p+U*h,5,1.4f,4);
                for(float y=2;y<h-1;y+=3)
                    Box(Glass,p+U*y-n*4.52f,V.Cross(U,n)*3.8f,U*.48f,n*.04f);
            }
            Flush("Distant tenements");

            foreach(int sx in Signs)
            foreach(int sz in Signs)
            {
                V center=At(sx*16,sz*16)+U*.09f;
                if(sx==-1 && sz==1) { Park(center); Flush("Derelict square"); continue; }
                foreach(int dx in Signs)
                foreach(int dz in Signs)
                {
                    V p=center+X*dx*4.85f+Z*dz*4.85f;
                    bool shop=dz==-sz && dx==-sx;
                    Tower(p,shop?2:rand.Next(2,5),shop,sz*dx>0?Clay:dx>0?Lime:Sage);
                    var go=Flush(shop?"Shuttered shops":"Walk-up apartments");
                    var sight=Add<CitySightline>(go);
                    sight.viewer=cam; sight.player=player;
                }
            }
            foreach(V n in Compass)
            for(int i=-2;i<=2;i++)
            {
                V p=At(0,0)+n*42+V.Cross(U,n)*i*15+U*.09f;
                Tower(p,rand.Next(1,4),i%2==0,i%2==0?Sage:Clay);
                var sight=Add<CitySightline>(Flush("Perimeter shops and flats"));
                sight.viewer=cam; sight.player=player;
            }
        }

        void Tower(V p,int floors,bool shop,string finish)
        {
            float h=floors*3.03f+.25f;
            Block(finish,p,8,h,8);
            Solid("Building footprint",p,8.28f,h,8.28f);
            Block(Joint,p+U*h,8.35f,.18f,8.35f);
            Block(Iron,p+U*(h+.18f),2.8f,1.08f,2.65f);
            V tank=p+U*(h+.18f)+X*2.4f-Z*2.3f;
            Block(Rust,tank,1.35f,1.58f,1.35f);
            Block(Joint,tank+U*1.58f,1.46f,.11f,1.46f);
            Beam(Iron,tank,tank+U*3,.035f);
            Beam(Iron,tank+U*2.82f-X*.65f,tank+U*2.82f+X*.65f,.028f);
            foreach(V n in Compass)
            {
                V s=V.Cross(U,n), face=p+n*4;
                void Panel(string id,V q,float w,float height,float depth)=>
                    Box(id,q+n*depth*.5f,s*w*.5f,U*height*.5f,n*depth*.5f);
                Panel(Joint,face+U*.23f,8,.46f,.045f);
                Panel(Iron,face+s*3.7f+U*h*.5f,.12f,h,.15f);
                for(int f=0;f<floors;f++)
                {
                    V row=face+U*(f*3.03f);
                    Panel(Concrete,row+U*2.96f,8.06f,.13f,.16f);
                    if(shop && f==0)
                    {
                        Panel(Iron,row+U*1.17f,6.8f,2.32f,.09f);
                        for(int k=1;k<13;k++)
                            Panel(Joint,row+U*k*.17f,6.8f,.037f,.115f);
                        Panel(Rust,row+U*1.1f,.14f,2.2f,.135f);
                        Panel(Teal,row+U*2.61f,7,.54f,.16f);
                        for(int k=0;k<13;k++)
                        {
                            V q=row+U*2.31f+s*(k-6)*.52f;
                            Box(k%2==0?Rust:Chalk,q+n*.46f,s*.26f,U*.045f,n*.46f-U*.13f);
                        }
                        Panel(Chalk,row+U*2.61f+n*.16f,.34f,.10f,.03f);
                        Panel(Chalk,row+U*2.61f+n*.19f,.10f,.34f,.02f);
                        continue;
                    }
                    for(int j=-1;j<=1;j++)
                    {
                        V win=row+s*j*2.38f+U*1.57f;
                        if(j==0 && f==0)
                        {
                            Panel(Timber,row+U*1.18f,1.32f,2.36f,.12f);
                            Panel(Glass,row+U*1.69f,1.04f,.86f,.135f);
                            continue;
                        }
                        Panel(Joint,win,1.62f,1.72f,.055f);
                        Panel(rand.Next(18)==0?Glow:Glass,win,1.43f,1.51f,.07f);
                        Panel(Iron,win,.065f,1.55f,.09f);
                        Panel(Curb,win-U*.86f,1.82f,.12f,.245f);
                        if(rand.Next(4)==0)
                        {
                            Beam(Timber,win-s*.82f-U*.4f+n*.15f,win+s*.83f+U*.61f+n*.15f,.082f);
                            Beam(Timber,win-s*.82f+U*.29f+n*.16f,win+s*.83f+U*.04f+n*.16f,.062f);
                        }
                        if(j==0 && f>0)
                        {
                            Panel(Concrete,win-U*.99f,2.2f,.15f,.74f);
                            Panel(Iron,win+n*.68f,2.2f,.07f,.065f);
                            for(int k=-4;k<=4;k++) Panel(Iron,win+n*.68f+s*k*.26f-U*.48f,.04f,.96f,.055f);
                        }
                    }
                }
                for(int j=0;j<7;j++)
                {
                    V a=face+n*.014f+s*R(-3.65f,3.65f)+U*(h-.17f);
                    Strip(j%2==0?Earth:Joint,a,a-U*R(.49f,2.9f),R(.04f,.22f),n);
                }
                Fracture(face+n*.028f-s*1.27f+U*2.84f,-U,s,n);
            }
        }

        void Park(V center)
        {
            V p=center+U*.014f;
            Block(Moss,p,19,.012f,19);
            foreach(V d in new[]{X,Z})
                Box(Earth,p+U*(d==X?.024f:.029f),d*9.52f,U*.005f,V.Cross(U,d)*1.17f);
            foreach(int a in Signs)
            foreach(int b in Signs)
            {
                V q=p+X*a*5+Z*b*5;
                Patch(Earth,q+U*.019f,3.8f,3.45f);
                for(int k=0;k<4;k++)
                {
                    V tree=q+Scatter(2.6f);
                    V top=tree+U*R(2.4f,4.7f)+Scatter(.6f);
                    Beam(Timber,tree,top,.135f);
                    for(int j=0;j<6;j++)
                    {
                        V fork=V.Lerp(tree,top,R(.42f,.92f));
                        V end=fork+Scatter(1.56f)+U*R(.5f,1.8f);
                        Beam(Timber,fork,end,.054f);
                        Beam(Timber,end,end+U*.62f+Scatter(.42f),.022f);
                        if(j%3==0) Patch(j==0?Moss:Straw,end-U*.24f,.82f,.72f,.82f);
                    }
                }
                for(int k=0;k<22;k++) Weeds(q+Scatter(3.2f)+U*.024f);
            }
            foreach(int sign in Signs)
            {
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Waste/Park_bench.fbx");
                if(!asset) continue;
                var bench=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent.gameObject.scene);
                Undo.RegisterCreatedObjectUndo(bench,Label);
                Undo.SetTransformParent(bench.transform,parent,Label);
                Undo.RegisterCompleteObjectUndo(bench.transform,Label);
                bench.transform.rotation=Quaternion.Euler(0,sign*90,0);
                Bounds bounds=default;
                bool first=true;
                foreach(var filter in bench.GetComponentsInChildren<MeshFilter>(true))
                {
                    Bounds b=filter.sharedMesh.bounds;
                    foreach(int x in Signs) foreach(int y in Signs) foreach(int z in Signs)
                    {
                        V v=filter.transform.TransformPoint(b.center+V.Scale(b.extents,new V(x,y,z)));
                        if(first) bounds=new Bounds(v,V.zero); else bounds.Encapsulate(v);
                        first=false;
                    }
                }
                Need(!first && bounds.size.magnitude>.001f,"Park bench mesh missing.");
                float scale=2.2f/Mathf.Max(bounds.size.x,bounds.size.z);
                V pivot=new V(bounds.center.x,bounds.min.y,bounds.center.z)-bench.transform.position;
                bench.transform.localScale*=scale;
                bench.transform.position=p+X*sign*1.96f+Z*sign*3-pivot*scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(bench.transform);
            }
            foreach(V n in Compass)
            for(int i=-9;i<=9;i++)
            {
                if(Mathf.Abs(i)<2 || i==6) continue;
                V s=V.Cross(U,n), q=p+n*9.5f+s*i;
                Beam(Rust,q,q+U*R(.88f,1.28f)+s*R(-.2f,.2f),.041f);
                Beam(Iron,q+U*.82f-s*.5f,q+U*.82f+s*.5f,.033f);
            }
        }
    }
}
