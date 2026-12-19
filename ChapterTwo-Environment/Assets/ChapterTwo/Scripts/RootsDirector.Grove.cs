using System.Collections.Generic;
using ThatNight.ChapterOne;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        // Leave the walking line, alternate approach and the full fall clear.
        static float TrailGap(V p,V a,V b)
        {
            V segment=b-a;
            float u=Mathf.Clamp01(V.Dot(p-a,segment)/segment.sqrMagnitude);
            return (p-(a+segment*u)).sqrMagnitude;
        }

        void DressGrove()
        {
            var sources=yard.GetComponentsInChildren<ForestFoliageCell>(true);
            var random=new System.Random(706);
            float Between(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            V start=ForestStart,bank=Bank,mark=jewel.position,alternate=RoadPoint(-928,954);
            var centers=new[]{V.Lerp(start,bank,.29f),bank,mark};
            void Scatter(string meshName,int count,float min,float max,float margin)
            {
                var src=System.Array.Find(sources,s=>s.mesh&&s.mesh.name==meshName&&s.material);
                if(!src)return;
                foreach(V center in centers)
                {
                    var points=new List<V>(count);
                    var scales=new List<Vector2>(count);
                    for(int i=0;i<count;i++)
                    {
                        float angle=Between(0,Mathf.PI*2);
                        float r=Between(margin,center==mark?24:32);
                        V p=center+new V(Mathf.Cos(angle)*r,0,Mathf.Sin(angle)*r);
                        if((p-mark).sqrMagnitude<39 || TrailGap(p,start,bank)<margin*margin
                           || TrailGap(p,bank,mark)<margin*margin || TrailGap(p,alternate,mark)<margin*margin)continue;
                        // Avoid planting on the moonlit pool.
                        if(p.x>-934 && p.z<955)continue;
                        p.y=SiteLayout.HillHeight(p.x,p.z)-.04f;
                        points.Add(p);
                        scales.Add(new Vector2(Between(0,360),Between(min,max)));
                    }
                    var root=Target("Riverbank - "+meshName,center);
                    root.SetParent(yard,true);
                    var cell=root.gameObject.AddComponent<ForestFoliageCell>();
                    cell.mesh=src.mesh;cell.material=src.material;
                    cell.positions=points.ToArray();cell.rotationScale=scales.ToArray();
                    cell.distance=src.distance;
                }
            }
            Scatter("Lush fern and forest grass",185,.37f,1.04f,1.6f);
            Scatter("Tropical understory shrub",79,.49f,1.22f,2.7f);
            Scatter("Jungle understory sapling",57,.74f,1.65f,4.2f);

            // Shared creased blades retain the individual transforms used by the gust.
            var blade=new Mesh{name="Fallen leaf"};
            blade.vertices=new[]{new V(0,0,-.5f),new V(-.46f,0,-.19f),new V(-.41f,.14f,.19f),
                new V(.05f,.32f,.5f),new V(.44f,.07f,.17f),new V(.5f,0,-.19f),
                new V(.01f,.69f,-.19f),new V(0,.72f,.19f)};
            blade.triangles=new[]{0,1,6, 6,1,2, 6,2,7, 7,2,3, 0,6,5, 5,6,7, 5,7,4, 4,7,3};
            blade.RecalculateNormals();blade.RecalculateBounds();
            gearMeshes.Add(blade);
            var colors=new[]{new Color(.29f,.17f,.065f),new Color(.17f,.19f,.063f),new Color(.37f,.27f,.12f)};
            var mats=new Material[colors.Length];
            for(int i=0;i<mats.Length;i++)
            {
                var mat=new Material(Shader.Find("Standard")){color=colors[i],enableInstancing=true};
                mat.SetFloat("_Glossiness",.14f);
                mats[i]=mat;villageMats.Add(mat);
            }
            for(int i=0;i<leaves.Length;i++)
            {
                var leaf=leaves[i];
                if(!leaf||!leaf.TryGetComponent<MeshFilter>(out var mf)||!leaf.TryGetComponent<Renderer>(out var mr))continue;
                mf.sharedMesh=blade;mr.sharedMaterial=mats[i%mats.Length];
                leaf.localScale*=Between(.54f,1.12f);
                leaf.rotation=Quaternion.Euler(Between(-5,5),Between(0,360),Between(-9,9));
                mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
    }
}
