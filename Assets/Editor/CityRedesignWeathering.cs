using UnityEngine;
using V = UnityEngine.Vector3;

internal static partial class CityRedesign
{
    sealed partial class Painter
    {
        void Fracture(V p,V dir,V side,V normal)
        {
            for(int j=0;j<7;j++)
            {
                V next=p+dir*R(.13f,.34f)+side*R(-.21f,.21f);
                Strip(Ash,p,next,.056f-j*.006f,normal);
                if(j==2 || j==4)
                    Strip(Ash,p,p+dir*.23f+side*(j==2?.35f:-.42f),.023f,normal);
                p=next;
            }
        }

        void Weeds(V p)
        {
            for(int i=0;i<11;i++)
            {
                V a=p+Scatter(.16f), w=Scatter(.045f), tip=a+U*R(.12f,.52f)+Scatter(.17f);
                string id=i%3==0?Straw:Moss;
                Tri(id,a-w,a+w,tip); Tri(id,a+w,a-w,tip);
            }
        }

        void Bag(V p,float size)
        {
            Patch(rand.Next(3)==0?Iron:Sack,p,size*.48f,size*.49f,size);
            Patch(Ash,p+U*size*.83f,size*.145f,size*.14f,size*.25f);
        }

        void Trash(V p)
        {
            float a=R(0,6.28f);
            V d=X*Mathf.Cos(a)+Z*Mathf.Sin(a), s=V.Cross(d,U);
            if(rand.Next(3)==0)
            {
                Box(Teal,p+U*.034f,d*.098f,U*.033f,s*.042f);
                Box(Rust,p+d*.113f+U*.034f,d*.018f,U*.019f,s*.018f);
            }
            else
            {
                V w=s*.086f;
                Quad(Chalk,p-w,p+w,p+w+d*.15f,p-w+d*.15f);
                Quad(Chalk,p-w-d*.124f+U*.058f,p+w-d*.124f+U*.058f,p+w,p-w);
                Strip(Joint,p-w*.8f+d*.1f+U*.002f,p+w*.8f+d*.1f+U*.002f,.021f,U);
            }
        }

        void Dump(V p,V side,V n)
        {
            Box(Teal,p+U*.55f,side*.8f,U*.55f,n*.49f);
            Box(Ash,p+U*1.12f,side*.86f,U*.05f,n*.52f);
            Box(Rust,p+U*1.37f+n*.65f,side*.84f,U*.042f,n*.29f+U*.33f);
            for(int i=-2;i<=2;i++)
            {
                Box(Iron,p+side*i*.3f+U*.5f,side*.04f,U*.49f,n*.505f);
                Bag(p+U*1.14f+side*i*.29f,R(.41f,.72f));
            }
            V pile=p+side*1.68f;
            Patch(Earth,pile,1,.84f,.43f);
            for(int i=0;i<8;i++)
            {
                V q=pile+Scatter(.66f);
                if(i%3==0) Block(Timber,q,.54f,.41f,.35f);
                else Bag(q,R(.52f,.98f));
            }
            Bag(pile+U*.42f,.86f);
            for(int i=0;i<12;i++) Trash(pile+side*R(-1.4f,1.6f)+n*R(-1,1)+U*.008f);
        }

        public void Weathering()
        {
            foreach(V axis in new[]{X,Z})
            foreach(int road in Streets)
            {
                V side=V.Cross(U,axis);
                V origin=At(0,0)+side*road;
                for(int i=-33;i<=33;i+=3)
                {
                    V p=origin+axis*i+side*R(-2.78f,2.78f)+U*(axis==X?.012f:.019f);
                    if(p.sqrMagnitude<6) continue;
                    Fracture(p,axis,side,U);
                    if(i%2==0)
                    {
                        Patch(Joint,p,.97f,.64f);
                        Patch(Tar,p+U*.002f,.76f,.45f);
                        Patch(Water,p+U*.004f,.49f,.29f);
                    }
                    else
                    {
                        Patch(Tar,p,.34f,.46f);
                        for(int j=0;j<5;j++) Patch(Tar,p+Scatter(.68f)+U*(j+1)*.001f,.083f,.054f);
                    }
                }
                foreach(int s in Signs)
                foreach(int t in Signs)
                {
                    V edge=origin+axis*t*16+side*s*4;
                    V n=side*s;
                    for(int j=-11;j<=11;j++)
                    {
                        V p=edge+axis*j;
                        Trash(p-n*R(.1f,.7f)+U*.024f);
                        if(j%4==0) Weeds(p+n*.28f+U*.11f);
                        if(j%6==0)
                        {
                            V drain=p-n*.32f+U*.021f;
                            Box(Ash,drain,axis*.43f,U*.006f,n*.23f);
                            for(int k=-3;k<=3;k++)
                                Box(Iron,drain+axis*k*.11f+U*.008f,axis*.021f,U*.006f,n*.23f);
                        }
                    }
                    // Keep the main walking strip free between heaps and kerbs.
                    Dump(edge-axis*6+n*2.14f+U*.105f,axis,n);
                    V pole=edge+axis*8+n*.53f+U*.09f;
                    V top=pole+U*4.88f+axis*R(-.52f,.52f);
                    Beam(Iron,pole,top,.063f);
                    Beam(Rust,pole,pole+U*.66f,.123f);
                    Beam(Iron,top,top-n*1.35f+U*.25f,.046f);
                    Box(Iron,top-n*1.34f+U*.25f,axis*.16f,U*.09f,n*.4f);
                    Box(rand.Next(3)==0?Glow:Chalk,top-n*1.34f+U*.15f,axis*.125f,U*.025f,n*.34f);
                }
                Flush("Storm drains, refuse and road wear "+axis+" "+road);
            }
        }
    }
}
