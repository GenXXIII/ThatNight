using System;
using System.IO;
using UnityEngine;
using ThatNight.ChapterOne;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        enum Panel { None,Map,Save,Load }
        Panel panel;
        [Serializable] sealed class Record
        {
            public int version;
            public string date,task;
            public bool aunt,letter,box,diary,torch,gun,gateVisited;
            public float front,room,energy,life;
            public bool warning;
        }
        Record pendingLoad;
        readonly Record[] slots=new Record[5];
        int selected,confirm=-1;
        string notice;
        float health=1;
        bool visitedGate;
        static string SlotPath(int i)=>Path.Combine(Application.persistentDataPath,"Chapter2-"+(i+1)+".json");

        Record Snapshot()=>new Record {
            version=1,warning=warned,date=DateTime.Now.ToString("dd MMM yyyy   HH:mm"),task=Objective().task,
            aunt=metAunt,letter=foundLetter,box=openedCase,diary=readDiary,front=entrance,room=bedroom,
            torch=player.FlashlightOn,gun=player.Sidearm,energy=player.Stamina,life=health,gateVisited=visitedGate
        };

        void RestoreRecord(Record r)
        {
            metAunt=true;studied.Clear();foundLetter=r.letter;openedCase=r.box;readDiary=r.diary;visitedGate=r.gateVisited;
            entrance=bedroom=0;
            Push(Focus.Entrance,.63f*r.front);Push(Focus.Bedroom,.58f*r.room);
            lidAngle=r.box?1:0;lid.localEulerAngles=V.right*(108*lidAngle);
            player.Sidearm=r.gun;player.RestoreEnergy(r.energy);health=r.life;
            inForest=false;
            player.EnableAt(RoadPoint(53.9f,-92),Quaternion.Euler(5,-7,0),r.torch);
            focus=dragging=Focus.None;
            sawTree=sawJewel=warned=calledOut=r.warning;
            cover.position=earthStart+(warned?new V(.27f,-.052f,-.05f):V.zero);
            elapsed=0;
            checkpoint=RoadPoint(53.9f,-92);yaw=-7;
            bend=true;stairs=room=false;
            fade=review?0:1;
            Physics.SyncTransforms();
        }

        static Record ReadSlot(string path)
        {
            if(!File.Exists(path))return null;
            var r=JsonUtility.FromJson<Record>(File.ReadAllText(path));
            if(r==null||r.version!=1||string.IsNullOrEmpty(r.task))throw new InvalidDataException();
            return r;
        }
        static void WriteSlot(string path,Record data)
        {
            var temp=path+".tmp";
            File.WriteAllText(temp,JsonUtility.ToJson(data));
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }
        void OpenPanel(Panel next)
        {
            panel=next;confirm=-1;notice=null;
            player.SetReading(next!=Panel.None);
            if(next!=Panel.Save&&next!=Panel.Load)return;
            for(int i=0;i<slots.Length;i++)
            {
                try{slots[i]=ReadSlot(SlotPath(i));}
                catch(Exception){slots[i]=null;notice="Could not read slot "+(i+1);}
            }
        }
        void UseSlot(int i)
        {
            selected=i;
            if(panel==Panel.Load)
            {
                if(slots[i]==null){notice="This slot has no readable save.";return;}
                OpenPanel(Panel.None);
                if(visiting){pendingLoad=slots[i];metAunt=true;}
                else RestoreRecord(slots[i]);
                return;
            }
            if(File.Exists(SlotPath(i))&&confirm!=i)
            {
                confirm=i;notice="Select slot "+(i+1)+" again to replace it.";return;
            }
            try
            {
                var data=Snapshot();
                WriteSlot(SlotPath(i),data);
                slots[i]=data;notice="Saved in slot "+(i+1);confirm=-1;
            }
            catch(Exception){notice="Could not write this save. Check available disk space.";}
        }
        void TickMenu()
        {
            if(!playing||showingLead||visiting&&panel==Panel.None||review||diaryUI.IsOpen||player.Busy||interviewing||story.IsPlaying)return;
            if(panel==Panel.None)
            {
                if(Input.GetKeyDown(KeyCode.M))OpenPanel(Panel.Map);
                else if(Input.GetKeyDown(KeyCode.F9))OpenPanel(Panel.Load);
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetMouseButtonDown(1)||
                panel==Panel.Map&&Input.GetKeyDown(KeyCode.M)||panel==Panel.Load&&Input.GetKeyDown(KeyCode.F9))
            {OpenPanel(Panel.None);return;}
            if(panel==Panel.Map)return;
            if(Input.GetKeyDown(KeyCode.UpArrow))selected=(selected+4)%5;
            if(Input.GetKeyDown(KeyCode.DownArrow))selected=(selected+1)%5;
            if(Input.GetKeyDown(KeyCode.Return))UseSlot(selected);
            for(int i=0;i<5;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))UseSlot(i);
        }

        static void Fill(Rect rect,Color c)
        {
            var old=GUI.color;GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        }
        static readonly Color amber=new(.96f,.79f,.49f),ink=new(.03f,.045f,.05f,.96f);
        GUIStyle fieldText;
        void Note(string s,float x,float y,int size,Color c,float width=650)
        {
            fieldText??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,fontStyle=FontStyle.Bold};
            fieldText.normal.textColor=c;fieldText.fontSize=size;
            GUI.Label(new Rect(x,y,width,size+13),s,fieldText);
        }
        void DrawVitals()
        {
            var old=GUI.matrix;
            float scale=Mathf.Clamp(Screen.height/780f,.7f,2);
            GUI.matrix=Matrix4x4.TRS(new V(22*scale,Screen.height-111*scale,0),Quaternion.identity,V.one*scale);
            Fill(new Rect(0,0,254,63),new Color(.015f,.023f,.025f,.72f));
            void Bar(string name,int y,float amount,Color color)
            {
                Note(name,12,y-10,11,Color.white,75);
                Fill(new Rect(84,y,144,5),new Color(.24f,.26f,.24f));
                Fill(new Rect(84,y,144*Mathf.Clamp01(amount),5),color);
            }
            Bar("HEALTH",18,health,new Color(.88f,.32f,.26f));

            if(playing)Note("M   Map       F9   Load       G   Sidearm",12,29,12,amber);
            GUI.matrix=old;
            if(playing && player.Stamina<.999f)
            {
                float width=145*scale,x=(Screen.width-width)*.5f,y=Screen.height*.66f;
                Fill(new Rect(x-1,y-1,width+2,5*scale+2),ink);
                Fill(new Rect(x,y,width*player.Stamina,5*scale),player.Stamina<.2f?amber:new Color(.53f,.85f,.75f));
            }
        }

        void DrawPanel()
        {
            var old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/850f,Screen.height/630f);
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,.55f));
            GUI.matrix=Matrix4x4.TRS(new V(Screen.width/2f-380*scale,Screen.height/2f-280*scale,0),Quaternion.identity,V.one*scale);
            Fill(new Rect(0,0,760,560),ink);
            Fill(new Rect(30,76,700,1),amber);
            Note(panel==Panel.Map?(inForest?"THE FOREST":"SVAY CHRUM"):panel==Panel.Save?"SHELTER   /   SAVE GAME":"LOAD GAME",30,23,23,amber);
            if(GUI.Button(new Rect(638,24,90,30),"Close   Esc"))OpenPanel(Panel.None);
            if(panel==Panel.Map)DrawMap();
            else if(panel!=Panel.None)
            {
                for(int i=0;i<5;i++)
                {
                    int y=99+i*76;
                    var row=new Rect(30,y,700,66);
                    bool active=row.Contains(Event.current.mousePosition)||i==selected;
                    Fill(row,active?new Color(.19f,.245f,.24f):new Color(.09f,.116f,.123f));
                    Note("0"+(i+1),48,y+14,22,amber);
                    var slot=slots[i];
                    Note(slot?.task??"Empty",103,y+5,16,Color.white,605);
                    Note(slot?.date??"—",103,y+31,13,Color.gray);
                    if(GUI.Button(row,GUIContent.none,GUIStyle.none))UseSlot(i);
                }
                Note(notice??"Select a slot with the mouse or press 1 – 5",32,492,16,amber);
            }
            GUI.matrix=old;
        }

        void DrawMap()
        {
            Vector2 Map(V pos)=>inForest?
                new Vector2(360+(pos.x*0.32f),470-(pos.z*0.36f)):
                new Vector2(115+pos.x*2.15f,187-pos.z*1.93f);
            void Line(Vector2 a,Vector2 b)
            {
                int count=Mathf.CeilToInt(Vector2.Distance(a,b)/6);
                for(int i=0;i<count;i++)
                {
                    var dot=Vector2.Lerp(a,b,(float)i/count);
                    Fill(new Rect(dot.x-1.6f,dot.y-1.6f,3.2f,3.2f),new Color(.68f,.56f,.39f));
                }
            }
            void Pin(V pos,string text,Color color,int offset=0)
            {
                Vector2 p=Map(pos);
                Fill(new Rect(p.x-5,p.y-5,10,10),color);
                Note(text,p.x+10,p.y-13+offset,14,color,200);
            }
            for(int i=0;i<8;i++)
            {
                Fill(new Rect(38+i*45,92,1,430),new Color(1,1,1,.05f));
                Fill(new Rect(38,96+58*i,354,1),new Color(1,1,1,.05f));
            }
            if(inForest)
            {
                Line(Map(SiteLayout.HousePosition),Map(jewel.position));
                Pin(SiteLayout.HousePosition,"Wedding house",Color.white);
                Pin(jewel.position,"Giant tree",amber);
            }
            else
            {
                Vector2 last=Map(Trailhead);
                foreach(var p in SiteLayout.HillRoad)
                {
                    var next=Map(new V(p.x,0,p.y));Line(last,next);last=next;
                }
                Line(last,Map(SiteLayout.HousePosition));Line(Map(SiteLayout.HousePosition),Map(WoodLine));
                Pin(Trailhead,"Parked car",Color.white);
                Pin(ledger.position,"Save shelter",amber);
                
                Pin(envelope.position,"Tent",Color.white,-11);
                Pin(SiteLayout.HousePosition,"Wedding house",Color.white);
                Pin(WoodLine,"Tree path",Color.white);
            }
            var here=Map(view.transform.position);
            here.x=Mathf.Clamp(here.x,38,392);here.y=Mathf.Clamp(here.y,96,520);
            var mint=new Color(.48f,.94f,.81f);
            Fill(new Rect(here.x-7,here.y-7,14,14),mint);
            var facing=view.transform.forward;
            var direction=new Vector2(facing.x,-facing.z).normalized;
            for(int i=6;i<=19;i+=2)
            {
                var dot=here+direction*i;
                Fill(new Rect(dot.x-2,dot.y-2,4,4),mint);
            }
            Note("N  ^",351,93,16,amber);
            Fill(new Rect(430,119,13,13),mint);Note("YOU",452,113,14,mint);
            Note("CURRENT LEAD",430,177,14,amber);
            GUI.Label(new Rect(430,214,275,114),Objective().task,new GUIStyle(fieldText){fontSize=20,wordWrap=true,alignment=TextAnchor.UpperLeft});
            Note("M   Close map",430,464,14,Color.white);
        }
    }
}
