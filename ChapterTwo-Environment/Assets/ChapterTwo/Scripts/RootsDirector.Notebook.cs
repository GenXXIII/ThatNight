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
            public bool aunt,incensePack,letter,box,diary,torch,gun,gateVisited,shrineOffered,hasAmmo;
            public int mag,reserve,lootMask;
            public float front,room,energy,life;
        }
        Record pendingLoad;
        readonly Record[] slots=new Record[5];
        int selected,confirm=-1,panelOpenedFrame;
        string notice;
        float health=1,prevHealth=1,healthHurtCooldown,healthFullHold,healthBarAlpha;
        bool visitedGate,hasIncensePack,shrineOffered;

        void TickVitals(float dt)
        {
            // Detect damage -> immediately reveal health bar & reset heal delay
            if(health < prevHealth - 0.001f)
            {
                healthHurtCooldown=4.0f;
                healthFullHold=3.0f;
            }
            prevHealth=health;

            // Gentle passive recovery during normal exploration so health heals back to full and then hides after 3s
            if(playing && health<1f && !ending)
            {
                if(healthHurtCooldown>0f) healthHurtCooldown-=dt;
                else health=Mathf.MoveTowards(health,1f,dt*0.14f);
            }

            bool showBar;
            if(health < 0.999f)
            {
                healthFullHold=3.0f;
                showBar=true;
            }
            else if(healthFullHold > 0f)
            {
                healthFullHold-=dt;
                showBar=true;
            }
            else
            {
                showBar=false;
            }
            healthBarAlpha=Mathf.MoveTowards(healthBarAlpha,showBar?1f:0f,dt*(showBar?6.5f:2.4f));
        }
        static string SlotPath(int i)=>Path.Combine(Application.persistentDataPath,"Chapter2-"+(i+1)+".json");

        Record Snapshot()=>new Record {
            version=1,date=DateTime.Now.ToString("dd MMM yyyy   HH:mm"),task=Objective().task,
            aunt=metAunt,incensePack=hasIncensePack,letter=foundLetter,box=openedCase,diary=readDiary,front=entrance,room=bedroom,
            torch=player.FlashlightOn,gun=player.Sidearm,energy=player.Stamina,life=health,gateVisited=visitedGate,shrineOffered=this.shrineOffered,
            hasAmmo=true,mag=ammoMag,reserve=ammoReserve,lootMask=GetLootMask()
        };

        void RestoreRecord(Record r)
        {
            metAunt=true;hasIncensePack=true;studied.Clear();foundLetter=r.letter;openedCase=r.box;readDiary=r.diary;visitedGate=r.gateVisited;
            SetShrineOffering(r.shrineOffered);
            entrance=bedroom=0;
            Push(Focus.Entrance,.63f*r.front);Push(Focus.Bedroom,.58f*r.room);
            if(caseChest!=null)
            {
                caseChest.isOpen=r.box;caseChest.fraction=r.box?1f:0f;caseChest.gliding=false;caseChest.openTimer=0f;caseChest.Apply();
            }
            SyncBoxFloats();
            player.Sidearm=r.gun;player.Scoped=false;player.RestoreEnergy(r.energy);health=r.life;
            ammoMag=r.hasAmmo?Mathf.Clamp(r.mag,0,MagCapacity):MagCapacity;
            ammoReserve=r.hasAmmo?Mathf.Max(0,r.reserve):StartReserveAmmo;
            ApplyLootMask(r.lootMask);
            reloadingGun=false;reloadTimer=0f;
            // All saves resume cleanly on the open road beside the Spirit House, including after the clearing.
            cam.Restore();cam.SetGrade(.19f,-.10f,1.36f);
            view.nearClipPlane=.035f;view.fieldOfView=63;
            player.EnableAt(RoadPoint(52.2f,-92.3f),Quaternion.Euler(5,-9,0),r.torch);
            UpdateForest(view.transform.position);
            focus=dragging=Focus.None;
            sawTree=sawJewel=calledOut=false;
            elapsed=0;
            checkpoint=RoadPoint(52.2f,-92.3f);yaw=-9;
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
            if(next==Panel.Save&&(shrineOffered||prayingAtShrine))return;
            panel=next;confirm=-1;notice=null;
            panelOpenedFrame=Time.frameCount;
            player.SetReading(next!=Panel.None);
            if(review||next!=Panel.Save&&next!=Panel.Load)return;
            for(int i=0;i<slots.Length;i++)
            {
                try{slots[i]=ReadSlot(SlotPath(i));}
                catch(Exception){slots[i]=null;notice="Could not read slot "+(i+1);}
            }
        }
        void UseSlot(int i)
        {
            if(panel!=Panel.Save&&panel!=Panel.Load)return;
            selected=i;
            if(panel==Panel.Load)
            {
                if(slots[i]==null){notice="This slot has no readable save.";return;}
                OpenPanel(Panel.None);
                if(visiting){pendingLoad=slots[i];metAunt=true;}
                else RestoreRecord(slots[i]);
                return;
            }
            SaveAtShrine(i,SlotPath(i));
        }
        void SaveAtShrine(int i,string path)
        {
            if(panel!=Panel.Save||prayingAtShrine||shrineOffered)return;
            if(File.Exists(path)&&confirm!=i)
            {
                confirm=i;notice="Select slot "+(i+1)+" again to replace it.";return;
            }
            var data=Snapshot();
            // Loading this slot resumes after the offering, even if the player quit mid-bow.
            data.shrineOffered=true;
            try{WriteSlot(path,data);}
            catch(Exception){notice="Could not write this save. Check available disk space.";return;}
            slots[i]=data;
            focus=Focus.None;
            OpenPanel(Panel.None);
            StartCoroutine(PrayAtSpiritHouse());
        }
        void TickMenu()
        {
            if(!playing||showingLead||prayingAtShrine||visiting&&panel==Panel.None||review||diaryUI.IsOpen||player.Busy||interviewing||story.IsPlaying)return;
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
            if(Input.GetKeyDown(KeyCode.Return)){UseSlot(selected);return;}
            for(int i=0;i<5;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))){UseSlot(i);return;}
        }

        static void Fill(Rect rect,Color c)
        {
            var old=GUI.color;GUI.color=c;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        }
        static readonly Color amber=new(.95f,.78f,.44f),ink=new(.042f,.048f,.052f,.97f);
        static readonly Color mapGoldDim=new(.66f,.53f,.30f,.65f);
        GUIStyle fieldText,mapSmall,mapSub,mapLeadStyle,mapBtnStyle,mapGridStyle,mapStatLabel,mapStatVal;
        Texture2D mapPaperTex,mapConeTex,mapGlowTex,mapRingTex,mapDossierTex;

        void ReleaseMapTextures()
        {
            if(mapPaperTex)Destroy(mapPaperTex);
            if(mapConeTex)Destroy(mapConeTex);
            if(mapGlowTex)Destroy(mapGlowTex);
            if(mapRingTex)Destroy(mapRingTex);
            if(mapDossierTex)Destroy(mapDossierTex);
        }

        Texture2D EnsureMapDossierBg()
        {
            if(mapDossierTex)return mapDossierTex;
            const int W=128,H=96;
            mapDossierTex=new Texture2D(W,H,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[W*H];
            for(int y=0;y<H;y++)
            {
                float ny=y/(float)(H-1);
                for(int x=0;x<W;x++)
                {
                    float nx=x/(float)(W-1);
                    float dx=(nx-0.5f)*2f,dy=(ny-0.5f)*2f;
                    float vig=Mathf.Clamp01(1f-(dx*dx+dy*dy)*0.24f);
                    float topWarm=Mathf.Pow(ny,2.5f)*0.028f;
                    float r=(0.048f+topWarm*1.15f)*vig;
                    float g=(0.054f+topWarm*0.95f)*vig;
                    float b=(0.056f+topWarm*0.70f)*vig;
                    px[y*W+x]=new Color(r,g,b,0.975f);
                }
            }
            mapDossierTex.SetPixels32(px);
            mapDossierTex.Apply();
            return mapDossierTex;
        }

        Texture2D EnsureMapRing()
        {
            if(mapRingTex)return mapRingTex;
            const int S=96;
            mapRingTex=new Texture2D(S,S,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[S*S];
            float half=(S-1)*0.5f;
            float ringR=half-3.5f;
            for(int y=0;y<S;y++)
            for(int x=0;x<S;x++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(half,half));
                float a=Mathf.Clamp01(1f-Mathf.Abs(d-ringR)/1.8f);
                px[y*S+x]=new Color(1f,1f,1f,a);
            }
            mapRingTex.SetPixels32(px);
            mapRingTex.Apply();
            return mapRingTex;
        }

        Texture2D EnsureMapPaper()
        {
            if(mapPaperTex)return mapPaperTex;
            const int W=540,H=500;
            mapPaperTex=new Texture2D(W,H,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[W*H];
            for(int y=0;y<H;y++)
            {
                float ny=y/(float)H;
                for(int x=0;x<W;x++)
                {
                    float nx=x/(float)W;
                    // Rich aged nocturnal Cambodian cartographic parchment with subtle warm paper fiber
                    float n1=Mathf.PerlinNoise(nx*4.8f+2.3f,ny*4.8f+1.7f);
                    float n2=Mathf.PerlinNoise(nx*13f+7.1f,ny*13f+4.4f);
                    float grain=(Mathf.PerlinNoise(nx*86f,ny*86f)-0.5f)*0.036f;

                    // Topographic elevation field (higher wooded hills on flanks, elevated wedding terrace near top-left)
                    float elev=n1*0.60f+n2*0.40f+Mathf.Abs(nx-0.46f)*0.40f+ny*0.26f;
                    float cMinor=Mathf.Abs((elev*16f)%1f-0.5f)<0.024f?1f:0f;
                    float cMajor=Mathf.Abs((elev*4f)%1f-0.5f)<0.016f?1f:0f;

                    // Shaded tropical woodland canopies on eastern/western slopes & northern highland
                    float forestMask=Mathf.Clamp01((Mathf.Abs(nx-0.44f)-0.13f)*4.0f+ny*0.42f+(n1-0.46f)*1.3f);
                    float canopy=Mathf.PerlinNoise(nx*26f+3.2f,ny*26f+8.9f)>0.53f?forestMask:0f;

                    // Soft warm aged-map vignette toward the edges
                    float vx=(nx-0.5f)*2f,vy=(ny-0.5f)*2f;
                    float vig=Mathf.Clamp01(1f-(vx*vx+vy*vy)*0.34f);

                    float r=0.128f+n1*0.038f+grain-canopy*0.032f+cMinor*0.042f+cMajor*0.055f;
                    float g=0.134f+n1*0.035f+grain+canopy*0.014f+cMinor*0.038f+cMajor*0.048f;
                    float b=0.106f+n1*0.022f+grain-canopy*0.016f+cMinor*0.020f+cMajor*0.026f;
                    r*=Mathf.Lerp(0.58f,1.08f,vig);
                    g*=Mathf.Lerp(0.58f,1.08f,vig);
                    b*=Mathf.Lerp(0.60f,1.04f,vig);
                    px[y*W+x]=new Color(Mathf.Clamp01(r),Mathf.Clamp01(g),Mathf.Clamp01(b),1f);
                }
            }
            mapPaperTex.SetPixels32(px);
            mapPaperTex.Apply();
            return mapPaperTex;
        }

        Texture2D EnsureMapGlow()
        {
            if(mapGlowTex)return mapGlowTex;
            const int S=64;
            mapGlowTex=new Texture2D(S,S,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[S*S];
            float half=(S-1)*0.5f;
            for(int y=0;y<S;y++)
            for(int x=0;x<S;x++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(half,half))/half;
                float a=Mathf.Pow(Mathf.Clamp01(1f-d),2.2f);
                px[y*S+x]=new Color(1f,1f,1f,a);
            }
            mapGlowTex.SetPixels32(px);
            mapGlowTex.Apply();
            return mapGlowTex;
        }

        Texture2D EnsureMapCone()
        {
            if(mapConeTex)return mapConeTex;
            const int S=64;
            mapConeTex=new Texture2D(S,S,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var px=new Color32[S*S];
            // Upward-pointing 58-degree player vision cone originating at bottom center (S/2, 0)
            for(int y=0;y<S;y++)
            for(int x=0;x<S;x++)
            {
                float dx=(x-S*0.5f)/(S*0.5f);
                float dy=y/(float)S; // Unity Texture2D y=0 is bottom, y=S-1 is top (pointing UP!)
                float dist=Mathf.Sqrt(dx*dx+dy*dy);
                float ang=Mathf.Abs(Mathf.Atan2(dx,Mathf.Max(0.001f,dy)))*Mathf.Rad2Deg;
                float radial=Mathf.Clamp01(1f-dist);
                float angular=Mathf.Clamp01(1f-(ang-18f)/14f);
                float a=radial*radial*angular*0.58f;
                px[y*S+x]=new Color(1f,1f,1f,a);
            }
            mapConeTex.SetPixels32(px);
            mapConeTex.Apply();
            return mapConeTex;
        }

        static void OutlineBox(Rect r,float t,Color c)
        {
            Fill(new Rect(r.x,r.y,r.width,t),c);
            Fill(new Rect(r.x,r.yMax-t,r.width,t),c);
            Fill(new Rect(r.x,r.y,t,r.height),c);
            Fill(new Rect(r.xMax-t,r.y,t,r.height),c);
        }

        static Matrix4x4 LocalRotate(Matrix4x4 baseMatrix,float deg,Vector2 pivot)
        {
            return baseMatrix
                * Matrix4x4.TRS(new V(pivot.x,pivot.y,0f),Quaternion.identity,V.one)
                * Matrix4x4.TRS(V.zero,Quaternion.Euler(0f,0f,deg),V.one)
                * Matrix4x4.TRS(new V(-pivot.x,-pivot.y,0f),Quaternion.identity,V.one);
        }

        static void DrawSegment(Vector2 a,Vector2 b,float thickness,Color c)
        {
            Vector2 d=b-a;
            float len=d.magnitude;
            if(len<0.2f)return;
            // Pure local-space rasterized ribbon (100% immune to GUI.matrix scale/offset quirks!)
            float step=Mathf.Max(1.2f,thickness*0.32f);
            int count=Mathf.Max(2,Mathf.CeilToInt(len/step));
            float half=thickness*0.5f;
            for(int i=0;i<=count;i++)
            {
                Vector2 p=Vector2.Lerp(a,b,i/(float)count);
                Fill(new Rect(p.x-half,p.y-half,thickness,thickness),c);
            }
        }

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
            // Minimalist text-free Health Bar only: sits cleanly right above the bottom-left Gun HUD when hurt!
            if(healthBarAlpha > 0.01f)
            {
                float barW=164f*scale,barH=6f*scale;
                float bx=18f*scale,by=Screen.height-78f*scale;
                Fill(new Rect(bx-2f,by-2f,barW+4f,barH+4f),new Color(.02f,.025f,.03f,.78f*healthBarAlpha));
                Fill(new Rect(bx,by,barW,barH),new Color(.20f,.21f,.22f,.85f*healthBarAlpha));
                Color barCol=health<.35f?new Color(.94f,.20f,.18f,healthBarAlpha):new Color(.86f,.30f,.25f,healthBarAlpha);
                Fill(new Rect(bx,by,barW*Mathf.Clamp01(health),barH),barCol);
            }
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
            // Do not route the click that opened the journal to a slot under the cursor.
            if(Time.frameCount==panelOpenedFrame&&Event.current.isMouse)return;
            var old=GUI.matrix;
            const float PW=940f,PH=610f;
            float scale=Mathf.Min(Screen.width/(PW+56f),Screen.height/(PH+54f));
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.01f,.014f,.018f,.74f));
            GUI.matrix=Matrix4x4.TRS(new V(Screen.width/2f-PW*0.5f*scale,Screen.height/2f-PH*0.5f*scale,0),Quaternion.identity,V.one*scale);

            // Outer atmospheric dossier shell with rich vignette gradient, antique gold double frame & corner brackets
            Rect frame=new Rect(0,0,PW,PH);
            GUI.DrawTexture(frame,EnsureMapDossierBg(),ScaleMode.StretchToFill,true);
            OutlineBox(frame,1.5f,new Color(.82f,.66f,.36f,.55f));
            OutlineBox(new Rect(7,7,PW-14,PH-14),1f,new Color(.82f,.66f,.36f,.16f));
            DrawCornerBrackets(frame,18f,2.5f,amber);

            // Refined header bar
            Fill(new Rect(28,16,4,46),amber);
            Fill(new Rect(28,74,PW-56,1.5f),new Color(.88f,.70f,.38f,.48f));
            Fill(new Rect(28,74,170,1.5f),amber);

            string title=panel==Panel.Map?(inForest?"SACRED TREE FOREST":"SVAY CHRUM VILLAGE")
                :panel==Panel.Save?"SPIRIT HOUSE   •   SAVE JOURNAL":"LOAD FIELD RECORD";
            string sub=panel==Panel.Map?(inForest?"DEEP WOODS SURVEY   •   PHNOM PENH CASE 06-118":"FIELD INVESTIGATION MAP   •   PHNOM PENH CASE 06-118")
                :"PROVINCIAL INVESTIGATION DOSSIER   •   KAMPONG SPEU";
            Note(title,42,13,23,new Color(.98f,.93f,.82f),600);
            mapSub??=new GUIStyle(GUI.skin.label){fontSize=11,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
            mapSub.normal.textColor=new Color(.82f,.72f,.52f,.82f);
            GUI.Label(new Rect(43,44,580,20),sub,mapSub);

            Rect closeBtn=new Rect(PW-158,22,130,34);
            bool closeHover=closeBtn.Contains(Event.current.mousePosition);
            Fill(closeBtn,closeHover?new Color(.88f,.70f,.38f,.24f):new Color(.08f,.095f,.105f,.90f));
            OutlineBox(closeBtn,1f,closeHover?amber:new Color(.82f,.66f,.36f,.45f));
            mapBtnStyle??=new GUIStyle(GUI.skin.label){fontSize=12,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            mapBtnStyle.normal.textColor=closeHover?Color.white:new Color(.95f,.89f,.76f);
            GUI.Label(closeBtn,panel==Panel.Map?"CLOSE   [M / ESC]":"CLOSE   [ESC]",mapBtnStyle);
            if(GUI.Button(closeBtn,GUIContent.none,GUIStyle.none))OpenPanel(Panel.None);

            if(panel==Panel.Map)DrawMap();
            else if(panel!=Panel.None)
            {
                for(int i=0;i<5;i++)
                {
                    int y=98+i*86;
                    var row=new Rect(30,y,PW-60,74);
                    bool active=row.Contains(Event.current.mousePosition)||i==selected;
                    Fill(row,active?new Color(.15f,.19f,.17f,.95f):new Color(.075f,.09f,.095f,.92f));
                    Fill(new Rect(30,y,4,74),active?amber:new Color(.42f,.36f,.24f,.55f));
                    OutlineBox(row,1f,active?new Color(.95f,.78f,.44f,.65f):new Color(1,1,1,.08f));
                    Note("0"+(i+1),52,y+18,22,amber,60);
                    var slot=slots[i];
                    Note(slot?.task??"Empty Field Slot",116,y+9,16,slot!=null?new Color(.96f,.94f,.90f):new Color(.52f,.54f,.52f),720);
                    Note(slot?.date??"—   No record saved",116,y+38,12,new Color(.68f,.66f,.58f),520);
                    if(GUI.Button(row,GUIContent.none,GUIStyle.none))UseSlot(i);
                }
                Note(notice??(panel==Panel.Save?"Click a slot or press 1–5 to save. This shrine can be used once.":"Click a slot or press 1–5 to confirm"),32,542,14,amber,740);
            }
            GUI.matrix=old;
        }

        void DrawMap()
        {
            // Left high-detail topographic survey map viewport (516 x 486)
            var vp=new Rect(28,94,516,486);
            GUI.DrawTexture(vp,EnsureMapPaper(),ScaleMode.StretchToFill,true);

            // Subtle survey coordinate grid with A-F / 1-6 edge indices
            mapGridStyle??=new GUIStyle(GUI.skin.label){fontSize=9,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            mapGridStyle.normal.textColor=new Color(.88f,.78f,.56f,.36f);
            for(int i=1;i<6;i++)
            {
                float gx=vp.x+i*(vp.width/6f);
                float gy=vp.y+i*(vp.height/6f);
                Fill(new Rect(gx,vp.y,1,vp.height),new Color(.90f,.80f,.58f,.075f));
                Fill(new Rect(vp.x,gy,vp.width,1),new Color(.90f,.80f,.58f,.075f));
            }
            for(int i=0;i<6;i++)
            {
                GUI.Label(new Rect(vp.x+i*(vp.width/6f),vp.y+2,vp.width/6f,14),((char)('A'+i)).ToString(),mapGridStyle);
                GUI.Label(new Rect(vp.x+2,vp.y+i*(vp.height/6f),14,vp.height/6f),(i+1).ToString(),mapGridStyle);
            }
            OutlineBox(vp,1.5f,new Color(.82f,.68f,.38f,.58f));
            OutlineBox(new Rect(vp.x+4,vp.y+4,vp.width-8,vp.height-8),1f,new Color(.82f,.68f,.38f,.14f));

            // Coordinate mapper cleanly framed inside vp
            Vector2 Map(V pos)=>inForest
                ? new Vector2(vp.x+442f+(pos.x*0.39f),vp.y+448f-(pos.z*0.40f))
                : new Vector2(vp.x+170f+pos.x*2.72f,vp.y+148f-pos.z*2.12f);

            void DrawRoadRibbon(Vector2[] pts,float width,Color casing,Color fill,bool dashed=false)
            {
                if(dashed)
                {
                    for(int k=0;k<pts.Length-1;k++)
                    {
                        float dist=Vector2.Distance(pts[k],pts[k+1]);
                        int steps=Mathf.Max(2,Mathf.CeilToInt(dist/12f));
                        for(int s=0;s<steps;s+=2)
                        {
                            Vector2 p0=Vector2.Lerp(pts[k],pts[k+1],s/(float)steps);
                            Vector2 p1=Vector2.Lerp(pts[k],pts[k+1],Mathf.Min(1f,(s+1)/(float)steps));
                            DrawSegment(p0,p1,width,fill);
                        }
                    }
                    return;
                }
                for(int k=0;k<pts.Length-1;k++) DrawSegment(pts[k],pts[k+1],width+4.5f,casing);
                for(int k=0;k<pts.Length-1;k++) DrawSegment(pts[k],pts[k+1],width,fill);
                for(int k=0;k<pts.Length-1;k++) DrawSegment(pts[k],pts[k+1],1.2f,new Color(.96f,.86f,.66f,.36f));
            }

            void DrawLandmark(V pos,string label,Color accent,int iconKind,float labelDx=15f,float labelDy=-11f)
            {
                Vector2 p=Map(pos);
                p.x=Mathf.Clamp(p.x,vp.x+20,vp.xMax-20);
                p.y=Mathf.Clamp(p.y,vp.y+22,vp.yMax-22);

                if(iconKind==1 || iconKind==4)
                {
                    var oldC=GUI.color;
                    GUI.color=new Color(accent.r,accent.g,accent.b,.44f);
                    GUI.DrawTexture(new Rect(p.x-20,p.y-20,40,40),EnsureMapGlow());
                    GUI.color=oldC;
                }

                if(iconKind==1) // Spirit House Sanctuary (rotated golden diamond)
                {
                    var oldM=GUI.matrix;
                    GUI.matrix=LocalRotate(oldM,45f,p);
                    Fill(new Rect(p.x-7.5f,p.y-7.5f,15,15),new Color(.06f,.05f,.04f,.96f));
                    Fill(new Rect(p.x-5.5f,p.y-5.5f,11,11),accent);
                    Fill(new Rect(p.x-2.2f,p.y-2.2f,4.4f,4.4f),new Color(1f,.97f,.84f));
                    GUI.matrix=oldM;
                }
                else if(iconKind==2) // Wedding House (stylized architectural roof footprint)
                {
                    Fill(new Rect(p.x-11,p.y-8,22,16),new Color(.06f,.06f,.07f,.94f));
                    Fill(new Rect(p.x-9.5f,p.y-6.5f,19,13),accent);
                    Fill(new Rect(p.x-9.5f,p.y-0.8f,19,1.6f),new Color(.24f,.18f,.12f,.85f));
                    Fill(new Rect(p.x-3,p.y+6.5f,6,3.5f),new Color(.74f,.64f,.48f,.92f)); // Front stairs stub
                }
                else if(iconKind==5) // Wedding Marquee Tent (crimson & ivory pavilion footprint)
                {
                    Fill(new Rect(p.x-11,p.y-7,22,14),new Color(.08f,.05f,.05f,.92f));
                    Fill(new Rect(p.x-9.5f,p.y-5.5f,19,11),new Color(.68f,.24f,.24f,.88f));
                    Fill(new Rect(p.x-5f,p.y-5.5f,10,11),new Color(.94f,.89f,.78f,.90f));
                }
                else if(iconKind==3) // Parked Sedan
                {
                    Fill(new Rect(p.x-5.5f,p.y-8,11,16),new Color(.05f,.06f,.07f,.95f));
                    Fill(new Rect(p.x-4,p.y-6.5f,8,13),accent);
                    Fill(new Rect(p.x-2.8f,p.y-2.5f,5.6f,4.5f),new Color(.20f,.28f,.34f));
                }
                else if(iconKind==4) // Giant Sacred Tree (concentric ancient golden rings)
                {
                    var oldC=GUI.color;
                    GUI.color=accent;
                    GUI.DrawTexture(new Rect(p.x-11,p.y-11,22,22),EnsureMapRing());
                    GUI.color=oldC;
                    Fill(new Rect(p.x-5.5f,p.y-5.5f,11,11),new Color(.12f,.08f,.04f,.95f));
                    Fill(new Rect(p.x-3.5f,p.y-3.5f,7,7),new Color(1f,.92f,.62f));
                }
                else // Trailhead marker
                {
                    Fill(new Rect(p.x-5.5f,p.y-5.5f,11,11),new Color(.05f,.06f,.06f,.95f));
                    Fill(new Rect(p.x-3.8f,p.y-3.8f,7.6f,7.6f),accent);
                }

                // Crisp semi-transparent dark pill behind label
                mapSmall??=new GUIStyle(GUI.skin.label){fontSize=11,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
                float lw=Mathf.Max(66f,label.Length*6.9f+16f);
                float lx=p.x+labelDx,ly=p.y+labelDy;
                if(lx+lw>vp.xMax-10) lx=p.x-lw-14f;
                lx=Mathf.Clamp(lx,vp.x+16,vp.xMax-lw-8);
                ly=Mathf.Clamp(ly,vp.y+18,vp.yMax-26);
                Fill(new Rect(lx-4,ly,lw,20),new Color(.035f,.042f,.048f,.84f));
                Fill(new Rect(lx-4,ly,2.5f,20),accent);
                OutlineBox(new Rect(lx-4,ly,lw,20),1f,new Color(accent.r,accent.g,accent.b,.24f));
                mapSmall.normal.textColor=accent;
                GUI.Label(new Rect(lx+3,ly-1,lw,22),label,mapSmall);
            }

            // Draw road network, wedding compound pad & landmarks
            var roadCasing=new Color(.10f,.07f,.04f,.88f);
            var redDirtRoad=new Color(.72f,.46f,.27f,.94f);
            var forestTrail=new Color(.82f,.68f,.44f,.76f);

            var (goalPos,khLead,enLead)=Objective();

            if(inForest)
            {
                Vector2 pHouse=Map(SiteLayout.HousePosition);
                V treePos=jewel?jewel.position:new V(-899f,21f,966f);
                Vector2 pTree=Map(treePos);
                Vector2 pMid=Vector2.Lerp(pHouse,pTree,0.5f)+new Vector2(-32f,18f);
                DrawRoadRibbon(new[]{pHouse,pMid,pTree},3.6f,roadCasing,forestTrail,true);
                DrawLandmark(SiteLayout.HousePosition,"Wedding House",new Color(.92f,.91f,.86f),2);
                DrawLandmark(treePos,"Sacred World Tree",amber,4);
            }
            else
            {
                // Soft compound clearing tint around the wedding house & marquee
                Vector2 pad=Map(SiteLayout.HousePosition+new V(0f,0f,-6f));
                Fill(new Rect(pad.x-42,pad.y-36,84,80),new Color(.78f,.68f,.48f,.09f));
                OutlineBox(new Rect(pad.x-42,pad.y-36,84,80),1f,new Color(.84f,.72f,.48f,.18f));

                var roadPts=new System.Collections.Generic.List<Vector2>{Map(Trailhead)};
                foreach(var p in SiteLayout.HillRoad) roadPts.Add(Map(new V(p.x,0,p.y)));
                roadPts.Add(Map(SiteLayout.HousePosition));
                DrawRoadRibbon(roadPts.ToArray(),6.4f,roadCasing,redDirtRoad,false);
                DrawRoadRibbon(new[]{Map(SiteLayout.HousePosition),Map(WoodLine)},3.4f,roadCasing,forestTrail,true);

                DrawLandmark(Trailhead,"Parked Car",new Color(.88f,.91f,.94f),3,15f,-9f);
                if(ledger) DrawLandmark(ledger.position,shrineOffered?"Spirit House":"Spirit House (Save)",amber,1,15f,-10f);
                V tentPos=SiteLayout.HousePosition+new V(2f,0f,-20f);
                DrawLandmark(tentPos,"Wedding Marquee",new Color(.94f,.86f,.74f),5,16f,-4f);
                DrawLandmark(SiteLayout.HousePosition,"Wedding House",new Color(.96f,.95f,.90f),2,16f,-16f);
                DrawLandmark(WoodLine,"Forest Trailhead",new Color(.64f,.88f,.74f),0,-124f,-20f);
            }

            // Soft pulsing golden radar beacon on the map marking the Main Task area
            Vector2 goalPt=Map(goalPos);
            goalPt.x=Mathf.Clamp(goalPt.x,vp.x+22,vp.xMax-22);
            goalPt.y=Mathf.Clamp(goalPt.y,vp.y+22,vp.yMax-22);
            float radarT=Mathf.Repeat(Time.unscaledTime*0.65f,1f);
            float radarRad=Mathf.Lerp(10f,29f,radarT);
            var prevC=GUI.color;
            GUI.color=new Color(amber.r,amber.g,amber.b,(1f-radarT)*0.68f);
            GUI.DrawTexture(new Rect(goalPt.x-radarRad,goalPt.y-radarRad,radarRad*2f,radarRad*2f),EnsureMapRing());
            GUI.color=prevC;

            // Player position + smoothly rotating translucent vision cone + crisp directional marker
            var here=Map(view.transform.position);
            here.x=Mathf.Clamp(here.x,vp.x+16,vp.xMax-16);
            here.y=Mathf.Clamp(here.y,vp.y+16,vp.yMax-16);
            var mint=new Color(.42f,.96f,.82f);
            var facing=view.transform.forward;
            float yawDeg=Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg;

            var prevM=GUI.matrix;
            GUI.matrix=LocalRotate(prevM,yawDeg,here);
            GUI.color=new Color(mint.r,mint.g,mint.b,0.56f);
            GUI.DrawTexture(new Rect(here.x-30,here.y-56,60,56),EnsureMapCone());
            GUI.color=prevC;
            // Tapered directional pointer tip
            Fill(new Rect(here.x-3.2f,here.y-14,6.4f,7),mint);
            Fill(new Rect(here.x-1.6f,here.y-17,3.2f,4),Color.white);
            GUI.matrix=prevM;

            GUI.color=new Color(mint.r,mint.g,mint.b,0.34f+0.14f*Mathf.Sin(Time.unscaledTime*4f));
            GUI.DrawTexture(new Rect(here.x-17,here.y-17,34,34),EnsureMapGlow());
            GUI.color=prevC;
            Fill(new Rect(here.x-6.5f,here.y-6.5f,13,13),new Color(.04f,.07f,.07f,.96f));
            Fill(new Rect(here.x-4.5f,here.y-4.5f,9,9),mint);

            // Refined Circular Compass Rose (top-right inside map viewport)
            Vector2 cmp=new Vector2(vp.xMax-44,vp.y+46);
            GUI.color=new Color(.03f,.04f,.045f,.75f);
            GUI.DrawTexture(new Rect(cmp.x-28,cmp.y-28,56,56),EnsureMapGlow());
            GUI.color=new Color(amber.r,amber.g,amber.b,.62f);
            GUI.DrawTexture(new Rect(cmp.x-24,cmp.y-24,48,48),EnsureMapRing());
            GUI.color=prevC;
            Fill(new Rect(cmp.x-1,cmp.y-17,2,34),mapGoldDim);
            Fill(new Rect(cmp.x-17,cmp.y-1,34,2),mapGoldDim);
            Fill(new Rect(cmp.x-2.5f,cmp.y-17,5,15),amber);
            Fill(new Rect(cmp.x-2.5f,cmp.y-2.5f,5,5),new Color(1f,.96f,.84f));
            Note("N",cmp.x-5,cmp.y-39,11,amber,20);
            Note("S",cmp.x-4,cmp.y+15,9,new Color(.72f,.68f,.58f),20);
            Note("W",cmp.x-35,cmp.y-10,9,new Color(.72f,.68f,.58f),20);
            Note("E",cmp.x+24,cmp.y-10,9,new Color(.72f,.68f,.58f),20);

            // Cartographic Scale Bar (bottom-left inside map viewport)
            Fill(new Rect(vp.x+16,vp.yMax-30,86,20),new Color(.035f,.042f,.048f,.80f));
            OutlineBox(new Rect(vp.x+16,vp.yMax-30,86,20),1f,new Color(.82f,.68f,.38f,.35f));
            Fill(new Rect(vp.x+24,vp.yMax-16,58,2),amber);
            Fill(new Rect(vp.x+24,vp.yMax-20,2,6),amber);
            Fill(new Rect(vp.x+52,vp.yMax-19,1.5f,4),mapGoldDim);
            Fill(new Rect(vp.x+80,vp.yMax-20,2,6),amber);
            Note(inForest?"200 m":"50 m",vp.x+38,vp.yMax-35,10,new Color(.92f,.86f,.72f),52);

            // ==================== RIGHT-HAND BRIEFING SIDEBAR (MAIN TASK ONLY) ====================
            float sx=562f,sw=350f;

            // 1. HERO MAIN TASK CARD (Only the single active Main Task — Khmer + English, zero secondary tasks!)
            Rect taskCard=new Rect(sx,94,sw,188);
            Fill(taskCard,new Color(.078f,.088f,.094f,.95f));
            Fill(new Rect(taskCard.x,taskCard.y,4,taskCard.height),amber);
            OutlineBox(taskCard,1.2f,new Color(.90f,.72f,.38f,.44f));
            DrawCornerBrackets(taskCard,10f,1.8f,amber);

            // Small rotating gold diamond badge beside "MAIN TASK"
            Vector2 dBadge=new Vector2(sx+22,114);
            GUI.matrix=LocalRotate(prevM,45f,dBadge);
            Fill(new Rect(dBadge.x-4.5f,dBadge.y-4.5f,9,9),amber);
            GUI.matrix=prevM;
            Note("MAIN TASK",sx+36,102,13,amber,220);
            Fill(new Rect(sx+16,130,sw-32,1),new Color(.90f,.72f,.38f,.30f));

            // Shaped Khmer Main Task + crisp English Main Task right below
            float khHeight=KhmerShapedTextRenderer.DrawPlate(
                new Vector2(sx+18,144),khLead,KhmerFontRole.BodyAndSubtitle,18,(int)(sw-36),
                new Color(1f,.92f,.72f),new Color(.96f,.84f,.58f),1f,false);
            mapLeadStyle??=new GUIStyle(fieldText){fontSize=17,wordWrap=true,alignment=TextAnchor.UpperLeft,fontStyle=FontStyle.Bold};
            mapLeadStyle.normal.textColor=new Color(.97f,.95f,.90f);
            float enY=144f+Mathf.Max(28f,khHeight+10f);
            GUI.Label(new Rect(sx+18,enY,sw-32,taskCard.yMax-enY-10f),enLead,mapLeadStyle);

            // 2. FIELD STATUS CARD (Current Location, Sidearm Ammo, Spirit House Shrine)
            Rect statCard=new Rect(sx,296,sw,128);
            Fill(statCard,new Color(.068f,.078f,.084f,.92f));
            OutlineBox(statCard,1f,new Color(1,1,1,.10f));
            Note("FIELD STATUS",sx+16,303,11,amber,220);
            Fill(new Rect(sx+16,326,sw-32,1),new Color(1,1,1,.09f));

            mapStatLabel??=new GUIStyle(GUI.skin.label){fontSize=11,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
            mapStatLabel.normal.textColor=new Color(.68f,.67f,.60f);
            mapStatVal??=new GUIStyle(GUI.skin.label){fontSize=12,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleRight};

            string zoneName=inForest
                ? (sawTree?"Giant Sacred Tree Clearing":"Deep Forest Trail")
                : (view.transform.position.z<-22f?"Svay Chrum Hill Road":(room?"Wedding House — Upper Floor":"Wedding Compound"));
            void StatRow(float ry,string k,string v,Color vc)
            {
                GUI.Label(new Rect(sx+16,ry,130,22),k,mapStatLabel);
                mapStatVal.normal.textColor=vc;
                GUI.Label(new Rect(sx+130,ry,sw-148,22),v,mapStatVal);
            }
            StatRow(334,"LOCATION",zoneName,new Color(.94f,.92f,.86f));
            Color ammoCol=ammoMag==0?new Color(.95f,.36f,.30f):ammoMag<=2?amber:mint;
            StatRow(362,"SIDEARM  9MM",$"{ammoMag:00}  /  {ammoReserve:00}  ROUNDS",ammoCol);
            StatRow(390,"SPIRIT HOUSE",shrineOffered?"Offering Completed":"Available to Save",shrineOffered?new Color(.64f,.86f,.74f):amber);

            // 3. COMPACT VISUAL LEGEND CARD
            Rect legCard=new Rect(sx,438,sw,104);
            Fill(legCard,new Color(.068f,.078f,.084f,.90f));
            OutlineBox(legCard,1f,new Color(1,1,1,.09f));
            Note("MAP LEGEND",sx+16,444,11,amber,160);
            Fill(new Rect(sx+16,466,sw-32,1),new Color(1,1,1,.08f));

            Fill(new Rect(sx+18,479,10,10),mint); Note("Your Position",sx+35,472,11,mint,135);
            GUI.color=amber; GUI.DrawTexture(new Rect(sx+184,476,16,16),EnsureMapRing()); GUI.color=prevC;
            Note("Main Objective",sx+206,472,11,amber,135);

            Vector2 legDia=new Vector2(sx+23,507);
            GUI.matrix=LocalRotate(prevM,45f,legDia);
            Fill(new Rect(legDia.x-4.5f,legDia.y-4.5f,9,9),amber);
            GUI.matrix=prevM;
            Note("Spirit House",sx+35,495,11,new Color(.95f,.86f,.64f),135);
            Fill(new Rect(sx+186,502,12,8),new Color(.94f,.93f,.88f)); Note("Wedding Site",sx+206,495,11,new Color(.90f,.90f,.86f),135);

            Fill(new Rect(sx+18,524,14,4),redDirtRoad); Note("Hill Road",sx+38,516,11,new Color(.88f,.72f,.56f),135);
            Fill(new Rect(sx+186,524,14,3),forestTrail); Note("Forest Trail",sx+206,516,11,new Color(.84f,.76f,.58f),135);

            // 4. Clean footer shortcut bar
            Note("M  Close Map    •    ESC  Resume    •    F9  Load",sx+12,556,12,new Color(.78f,.75f,.68f),340);
        }
    }
}
