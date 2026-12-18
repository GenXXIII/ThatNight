using ThatNight.ChapterOne;
using UnityEngine;
using V=UnityEngine.Vector3;
using static ThatNight.ChapterTwo.VillageMotorbike;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        bool inForest,interviewing,discovered,calledOut,inspecting,warned;
        V earthStart;
        Transform ledger;
        V WoodLine=>RoadPoint(-14,35);
        ForestDetailCell[] cells;
        V lastCellEye;
        V ForestStart=>RoadPoint(-973,909);
        V Bank=>RoadPoint(-944,960);
        Texture2D openIcon,grabIcon;

        Transform Memorial(V desk)
        {
            var stand=Node(yard,"Roadside memorial",desk);
            stand.rotation=Quaternion.Euler(0,102,0);
            var timber=screen.parent.Find("Writing surface").GetComponent<Renderer>().sharedMaterial;
            var brass=diary.Find("Gold spine").GetComponent<Renderer>().sharedMaterial;
            Box(stand,new V(0,1.015f,0),new V(1.61f,.086f,.63f),timber);
            Box(stand,new V(0,.92f,0),new V(1.54f,.12f,.52f),velvet);
            Box(stand,new V(0,.87f,0),new V(1.56f,.016f,.53f),brass);
            foreach(int sign in new[]{-1,1})
            {
                Box(stand,new V(.63f*sign,.46f,0),new V(.1f,.92f,.4f),timber);
                var lamp=Node(stand,"Lantern",new V(.58f*sign,1.09f,0));
                Box(lamp,V.zero,new V(.21f,.052f,.21f),brass);
                Box(lamp,V.up*.15f,new V(.135f,.26f,.135f),paper);
                Box(lamp,V.up*.31f,new V(.23f,.06f,.23f),velvet);
                Box(lamp,V.up*.357f,new V(.088f,.045f,.088f),brass);
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
                    Box(lamp,new V(x*.077f,.15f,z*.077f),new V(.014f,.28f,.014f),brass);
                var glow=Practical(lamp.position+lamp.up*.18f-lamp.forward*.14f,new Color(1,.5f,.16f),1.5f,2.3f);
                glow.transform.SetParent(lamp,true);
            }
            var book=Node(stand,"Ledger",V.up*1.09f);
            Box(book,V.zero,new V(.54f,.034f,.36f),velvet);
            foreach(int side in new[]{-1,1})
            {
                var page=Node(book,"Paper",new V(.124f*side,.036f,0));
                page.localEulerAngles=V.forward*side*5;
                Box(page,V.zero,new V(.246f,.025f,.334f),paper);
                for(int i=0;i<10;i++)Box(page,new V(0,.013f,.13f-i*.028f),new V(.18f,.002f,.003f),velvet);
            }
            Box(book,new V(.026f,.06f,-.068f),new V(.012f,.002f,.27f),velvet);
            return book;
        }

        void SetupTrail()
        {
            earthStart=cover.position;
            var sala=System.Array.Find(yard.GetComponentsInChildren<Transform>(true),t=>t.name=="Wayside sala");
            V desk=sala?sala.TransformPoint(-1.55f,.1f,0):RoadPoint(55.9f,-92);
            ledger=Memorial(desk);
            Practical(desk+V.up*2.4f,new Color(1,.57f,.23f),1.35f,8);
            cells=yard.GetComponentsInChildren<ForestDetailCell>(true);
            lastCellEye=Trailhead;
            inForest=false;
        }

        void UpdateForest(V p)
        {
            bool nowInForest=p.z>45f || p.x<-26f;
            if(nowInForest!=inForest)
            {
                inForest=nowInForest;
                RenderSettings.fogDensity=inForest?.011f:.009f;
                sound.SetDreadDrone(inForest?.19f:.13f);
            }
            if(cells!=null && (lastCellEye-p).sqrMagnitude>64f)
            {
                foreach(var cell in cells)cell.SetVisible(p);
                lastCellEye=p;
            }
            float range=V.Distance(p,jewel.position);
            if(!sawTree && range<55f) sawTree=true;
            if(!sawJewel && range<10f) sawJewel=true;
            if(!calledOut && range<16f)
            {
                calledOut=true;
                Say("Clue_Wait");
            }
        }
    }
}
