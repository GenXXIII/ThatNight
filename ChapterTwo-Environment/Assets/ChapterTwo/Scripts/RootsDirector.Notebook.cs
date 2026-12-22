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
            public bool aunt,incensePack,letter,box,diary,torch,gun,gateVisited,shrineOffered;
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
            torch=player.FlashlightOn,gun=player.Sidearm,energy=player.Stamina,life=health,gateVisited=visitedGate,shrineOffered=this.shrineOffered
        };

        void RestoreRecord(Record r)
        {
            metAunt=true;hasIncensePack=true;studied.Clear();foundLetter=r.letter;openedCase=r.box;readDiary=r.diary;visitedGate=r.gateVisited;
            SetShrineOffering(r.shrineOffered);
            entrance=bedroom=0;
            Push(Focus.Entrance,.63f*r.front);Push(Focus.Bedroom,.58f*r.room);
            lidAngle=r.box?1:0;lid.localEulerAngles=V.right*(108*lidAngle);
            player.Sidearm=r.gun;player.RestoreEnergy(r.energy);health=r.life;
            // All saves resume at the roadside shelter, including after the clearing.
            cam.Restore();cam.SetGrade(.21f,-.12f,1.33f);
            view.nearClipPlane=.035f;view.fieldOfView=63;
            player.EnableAt(RoadPoint(53.9f,-92),Quaternion.Euler(5,-7,0),r.torch);
            UpdateForest(view.transform.position);
            focus=dragging=Focus.None;
            sawTree=sawJewel=calledOut=false;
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
        static readonly Color amber=new(.95f,.78f,.44f),ink=new(.045f,.052f,.055f,.97f);
        static readonly Color mapParchment=new(.105f,.115f,.102f,1f),mapGoldDim=new(.62f,.50f,.28f,.65f);
        GUIStyle fieldText,mapSmall,mapSub,mapLeadStyle,mapBtnStyle;
        Texture2D mapPaperTex,mapConeTex,mapGlowTex;

        Texture2D EnsureMapPaper()
        {
            if(mapPaperTex)return mapPaperTex;
            const int W=460,H=448;
            mapPaperTex=new Texture2D(W,H,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[W*H];
            for(int y=0;y<H;y++)
            {
                float ny=y/(float)H;
                for(int x=0;x<W;x++)
                {
                    float nx=x/(float)W;
                    // Subtle aged field-dossier nocturnal olive-parchment grain
                    float n1=Mathf.PerlinNoise(nx*5.5f+2.3f,ny*5.5f+1.7f);
                    float n2=Mathf.PerlinNoise(nx*14f+7.1f,ny*14f+4.4f);
                    float grain=(Mathf.PerlinNoise(nx*72f,ny*72f)-0.5f)*0.032f;

                    // Topographic elevation field (higher hills on east/west flanks, gentle valley road center)
                    float elev=n1*0.65f+n2*0.35f+Mathf.Abs(nx-0.46f)*0.42f+ny*0.24f;
                    // Crisp subtle topographic contour rings
                    float contourFrac=Mathf.Abs((elev*13f)%1f-0.5f);
                    float contour=contourFrac<0.028f?1f:0f;

                    // Dense tropical forest canopy blobs on east/west ridges & northern highlands
                    float forestMask=Mathf.Clamp01((Mathf.Abs(nx-0.44f)-0.13f)*4.2f+ny*0.45f+(n1-0.48f)*1.4f);
                    float canopy=Mathf.PerlinNoise(nx*24f+3.2f,ny*24f+8.9f)>0.54f?forestMask:0f;

                    // Soft dark vignette near viewport edges
                    float vx=(nx-0.5f)*2f,vy=(ny-0.5f)*2f;
                    float vig=Mathf.Clamp01(1f-(vx*vx+vy*vy)*0.36f);

                    float r=0.105f+n1*0.032f+grain-canopy*0.030f+contour*0.048f;
                    float g=0.118f+n1*0.034f+grain+canopy*0.012f+contour*0.042f;
                    float b=0.098f+n1*0.022f+grain-canopy*0.018f+contour*0.022f;
                    r*=Mathf.Lerp(0.62f,1.06f,vig);
                    g*=Mathf.Lerp(0.62f,1.06f,vig);
                    b*=Mathf.Lerp(0.64f,1.04f,vig);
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
            // Minimalist text-free Health Bar only: hidden when full, appears when hurt, disappears 3s after healing to full!
            if(healthBarAlpha > 0.01f)
            {
                float barW=168f*scale,barH=7f*scale;
                float bx=26f*scale,by=Screen.height-42f*scale;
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
            float scale=Mathf.Min(Screen.width/940f,Screen.height/640f);
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,.68f));
            GUI.matrix=Matrix4x4.TRS(new V(Screen.width/2f-440*scale,Screen.height/2f-290*scale,0),Quaternion.identity,V.one*scale);

            // Outer atmospheric dossier panel with subtle brass/gold double frame
            Fill(new Rect(0,0,880,580),ink);
            OutlineBox(new Rect(0,0,880,580),1.5f,new Color(.76f,.61f,.34f,.55f));
            OutlineBox(new Rect(6,6,868,568),1f,new Color(.76f,.61f,.34f,.18f));
            Fill(new Rect(28,74,824,1.5f),new Color(.88f,.70f,.38f,.65f));

            string title=panel==Panel.Map?(inForest?"SACRED TREE FOREST":"SVAY CHRUM DISTRICT")
                :panel==Panel.Save?"SPIRIT HOUSE   •   SAVE JOURNAL":"LOAD FIELD RECORD";
            string sub=panel==Panel.Map?(inForest?"DEEP WOODS SURVEY   •   CASE 06-118":"FIELD INVESTIGATION MAP   •   CASE 06-118")
                :"PROVINCIAL INVESTIGATION DOSSIER   •   KAMPONG SPEU";
            Note(title,30,14,23,amber,580);
            mapSub??=new GUIStyle(GUI.skin.label){fontSize=11,fontStyle=FontStyle.Normal,alignment=TextAnchor.MiddleLeft};
            mapSub.normal.textColor=new Color(.74f,.71f,.62f,.80f);
            GUI.Label(new Rect(31,45,560,20),sub,mapSub);

            mapBtnStyle??=new GUIStyle(GUI.skin.button){fontSize=13,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            mapBtnStyle.normal.textColor=new Color(.94f,.88f,.76f);
            if(GUI.Button(new Rect(742,22,108,32),"Close   Esc",mapBtnStyle))OpenPanel(Panel.None);

            if(panel==Panel.Map)DrawMap();
            else if(panel!=Panel.None)
            {
                for(int i=0;i<5;i++)
                {
                    int y=98+i*82;
                    var row=new Rect(30,y,820,70);
                    bool active=row.Contains(Event.current.mousePosition)||i==selected;
                    Fill(row,active?new Color(.16f,.20f,.18f,.95f):new Color(.08f,.095f,.10f,.92f));
                    Fill(new Rect(30,y,4,70),active?amber:new Color(.42f,.36f,.24f,.55f));
                    OutlineBox(row,1f,active?new Color(.95f,.78f,.44f,.65f):new Color(1,1,1,.08f));
                    Note("0"+(i+1),50,y+16,22,amber,60);
                    var slot=slots[i];
                    Note(slot?.task??"Empty Field Slot",112,y+7,16,slot!=null?new Color(.95f,.94f,.90f):new Color(.52f,.54f,.52f),680);
                    Note(slot?.date??"—   No record saved",112,y+34,12,new Color(.68f,.66f,.58f),500);
                    if(GUI.Button(row,GUIContent.none,GUIStyle.none))UseSlot(i);
                }
                Note(notice??(panel==Panel.Save?"Click a slot or press 1-5 to save. This shrine can be used once.":"Click a slot or press 1 – 5 to confirm"),32,520,15,amber,680);
            }
            GUI.matrix=old;
        }

        void DrawMap()
        {
            // Left tactical/parchment map viewport (460 x 448)
            var vp=new Rect(28,94,460,448);
            GUI.DrawTexture(vp,EnsureMapPaper());

            // Subtle survey coordinate grid over the parchment terrain
            for(int i=1;i<8;i++)
            {
                Fill(new Rect(vp.x+i*(vp.width/8f),vp.y,1,vp.height),new Color(.88f,.80f,.60f,.06f));
                Fill(new Rect(vp.x,vp.y+i*(vp.height/8f),vp.width,1),new Color(.88f,.80f,.60f,.06f));
            }
            OutlineBox(vp,1.5f,new Color(.80f,.66f,.38f,.55f));

            // Coordinate mapper cleanly framed inside vp (28..488, 94..542)
            Vector2 Map(V pos)=>inForest
                ? new Vector2(vp.x+395f+(pos.x*0.36f),vp.y+415f-(pos.z*0.37f))
                : new Vector2(vp.x+148f+pos.x*2.45f,vp.y+122f-pos.z*2.18f);

            // Road ribbon & dashed trail helpers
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
                for(int k=0;k<pts.Length-1;k++) DrawSegment(pts[k],pts[k+1],width+4f,casing);
                for(int k=0;k<pts.Length-1;k++) DrawSegment(pts[k],pts[k+1],width,fill);
                for(int k=0;k<pts.Length-1;k++) DrawSegment(pts[k],pts[k+1],1.2f,new Color(.96f,.84f,.62f,.35f));
            }

            void DrawLandmark(V pos,string label,Color accent,int iconKind,float labelDx=14f,float labelDy=-11f)
            {
                Vector2 p=Map(pos);
                p.x=Mathf.Clamp(p.x,vp.x+16,vp.xMax-16);
                p.y=Mathf.Clamp(p.y,vp.y+16,vp.yMax-16);

                // Subtle warm glow halo for major shrines/targets
                if(iconKind==1 || iconKind==4)
                {
                    var oldC=GUI.color;
                    GUI.color=new Color(accent.r,accent.g,accent.b,.42f);
                    GUI.DrawTexture(new Rect(p.x-18,p.y-18,36,36),EnsureMapGlow());
                    GUI.color=oldC;
                }

                // Distinctive top-down icon per landmark type
                if(iconKind==1) // Save Sala (rotated golden diamond sanctuary emblem)
                {
                    var oldM=GUI.matrix;
                    GUI.matrix=LocalRotate(oldM,45f,p);
                    Fill(new Rect(p.x-7,p.y-7,14,14),new Color(.08f,.06f,.04f,.95f));
                    Fill(new Rect(p.x-5.5f,p.y-5.5f,11,11),accent);
                    Fill(new Rect(p.x-2.2f,p.y-2.2f,4.4f,4.4f),new Color(1f,.96f,.82f));
                    GUI.matrix=oldM;
                }
                else if(iconKind==2) // Wedding House / Tent (architectural roofed rectangle)
                {
                    Fill(new Rect(p.x-7,p.y-6,14,12),new Color(.06f,.06f,.07f,.95f));
                    Fill(new Rect(p.x-5.5f,p.y-4.5f,11,9),accent);
                    Fill(new Rect(p.x-5.5f,p.y-0.5f,11,1.2f),new Color(.15f,.12f,.09f,.8f));
                }
                else if(iconKind==3) // Parked Car (compact sedan silhouette)
                {
                    Fill(new Rect(p.x-5,p.y-7,10,14),new Color(.06f,.07f,.08f,.95f));
                    Fill(new Rect(p.x-3.5f,p.y-5.5f,7,11),accent);
                    Fill(new Rect(p.x-2.5f,p.y-2f,5,4),new Color(.22f,.30f,.34f));
                }
                else if(iconKind==4) // Giant Sacred Tree (ancient concentric tree rings)
                {
                    Fill(new Rect(p.x-8,p.y-8,16,16),new Color(.08f,.06f,.04f,.95f));
                    Fill(new Rect(p.x-6.5f,p.y-6.5f,13,13),accent);
                    Fill(new Rect(p.x-3.5f,p.y-3.5f,7,7),new Color(.14f,.10f,.06f));
                    Fill(new Rect(p.x-1.5f,p.y-1.5f,3,3),new Color(1f,.94f,.72f));
                }
                else // Trail marker
                {
                    Fill(new Rect(p.x-5.5f,p.y-5.5f,11,11),new Color(.05f,.06f,.06f,.95f));
                    Fill(new Rect(p.x-4,p.y-4,8,8),accent);
                }

                // Clean semi-transparent dark pill behind label so text is razor-sharp over terrain
                mapSmall??=new GUIStyle(GUI.skin.label){fontSize=12,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleLeft};
                float lw=Mathf.Max(64f,label.Length*7.2f+14f);
                float lx=p.x+labelDx,ly=p.y+labelDy;
                if(lx+lw>vp.xMax-8) lx=p.x-lw-12f;
                Fill(new Rect(lx-4,ly,lw,20),new Color(.04f,.05f,.055f,.78f));
                Fill(new Rect(lx-4,ly,2,20),accent);
                mapSmall.normal.textColor=accent;
                GUI.Label(new Rect(lx+2,ly-1,lw,22),label,mapSmall);
            }

            // Draw road network & landmarks
            var roadCasing=new Color(.12f,.08f,.05f,.85f);
            var redDirtRoad=new Color(.68f,.44f,.27f,.92f);
            var forestTrail=new Color(.76f,.64f,.42f,.72f);

            if(inForest)
            {
                Vector2 pHouse=Map(SiteLayout.HousePosition);
                V treePos=jewel?jewel.position:new V(-899f,21f,966f);
                Vector2 pTree=Map(treePos);
                Vector2 pMid=Vector2.Lerp(pHouse,pTree,0.5f)+new Vector2(-28f,16f);
                DrawRoadRibbon(new[]{pHouse,pMid,pTree},3.2f,roadCasing,forestTrail,true);
                DrawLandmark(SiteLayout.HousePosition,"Wedding House",new Color(.90f,.90f,.86f),2);
                DrawLandmark(treePos,"Sacred World Tree",amber,4);
            }
            else
            {
                var roadPts=new System.Collections.Generic.List<Vector2>{Map(Trailhead)};
                foreach(var p in SiteLayout.HillRoad) roadPts.Add(Map(new V(p.x,0,p.y)));
                roadPts.Add(Map(SiteLayout.HousePosition));
                DrawRoadRibbon(roadPts.ToArray(),6.0f,roadCasing,redDirtRoad,false);
                DrawRoadRibbon(new[]{Map(SiteLayout.HousePosition),Map(WoodLine)},3.2f,roadCasing,forestTrail,true);

                DrawLandmark(Trailhead,"Parked Car",new Color(.88f,.90f,.92f),3,14f,-8f);
                if(ledger) DrawLandmark(ledger.position,shrineOffered?"Spirit House":"Spirit House (Save)",amber,1,14f,-10f);
                V tentPos=envelope?envelope.position:SiteLayout.HousePosition+new V(2f,0f,-22f);
                DrawLandmark(tentPos,"Wedding Tent",new Color(.92f,.86f,.74f),2,14f,-8f);
                DrawLandmark(SiteLayout.HousePosition,"Wedding House",new Color(.94f,.94f,.90f),2,14f,-14f);
                DrawLandmark(WoodLine,"Forest Trailhead",new Color(.68f,.84f,.72f),0,14f,-10f);
            }

            // Player position + rotating translucent vision cone + crisp mint directional arrow
            var here=Map(view.transform.position);
            here.x=Mathf.Clamp(here.x,vp.x+14,vp.xMax-14);
            here.y=Mathf.Clamp(here.y,vp.y+14,vp.yMax-14);
            var mint=new Color(.42f,.96f,.82f);
            var facing=view.transform.forward;
            float yawDeg=Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg;

            var prevM=GUI.matrix;
            var prevC=GUI.color;
            GUI.matrix=LocalRotate(prevM,yawDeg,here);
            GUI.color=new Color(mint.r,mint.g,mint.b,0.52f);
            GUI.DrawTexture(new Rect(here.x-28,here.y-52,56,52),EnsureMapCone());
            GUI.color=prevC;
            // Crisp player arrow tip
            Fill(new Rect(here.x-3,here.y-15,6,9),mint);
            GUI.matrix=prevM;

            // Player glowing core badge
            GUI.color=new Color(mint.r,mint.g,mint.b,0.35f+0.15f*Mathf.Sin(Time.unscaledTime*4f));
            GUI.DrawTexture(new Rect(here.x-16,here.y-16,32,32),EnsureMapGlow());
            GUI.color=prevC;
            Fill(new Rect(here.x-6.5f,here.y-6.5f,13,13),new Color(.04f,.07f,.07f,.96f));
            Fill(new Rect(here.x-4.5f,here.y-4.5f,9,9),mint);

            // Ornate Compass Rose (top-right inside map viewport)
            Vector2 cmp=new Vector2(vp.xMax-42,vp.y+42);
            Fill(new Rect(cmp.x-26,cmp.y-26,52,52),new Color(.04f,.05f,.055f,.72f));
            OutlineBox(new Rect(cmp.x-26,cmp.y-26,52,52),1f,mapGoldDim);
            Fill(new Rect(cmp.x-1,cmp.y-18,2,36),amber);
            Fill(new Rect(cmp.x-18,cmp.y-1,36,2),mapGoldDim);
            Fill(new Rect(cmp.x-3,cmp.y-16,6,8),amber);
            Note("N",cmp.x-5,cmp.y-35,12,amber,20);
            Note("S",cmp.x-4,cmp.y+12,10,new Color(.7f,.66f,.56f),20);
            Note("W",cmp.x-33,cmp.y-11,10,new Color(.7f,.66f,.56f),20);
            Note("E",cmp.x+21,cmp.y-11,10,new Color(.7f,.66f,.56f),20);

            // Scale Bar (bottom-left inside map viewport)
            Fill(new Rect(vp.x+14,vp.yMax-26,74,18),new Color(.04f,.05f,.055f,.72f));
            Fill(new Rect(vp.x+20,vp.yMax-13,52,2),amber);
            Fill(new Rect(vp.x+20,vp.yMax-17,2,6),amber);
            Fill(new Rect(vp.x+70,vp.yMax-17,2,6),amber);
            Note(inForest?"200 m":"50 m",vp.x+32,vp.yMax-32,10,new Color(.88f,.82f,.68f),50);

            // ==================== RIGHT-HAND INVESTIGATION BRIEFING SIDEBAR ====================
            float sx=512f,sw=340f;

            // 1. Current Lead Card
            Fill(new Rect(sx,94,sw,142),new Color(.08f,.09f,.095f,.94f));
            Fill(new Rect(sx,94,4,142),amber);
            OutlineBox(new Rect(sx,94,sw,142),1f,new Color(.88f,.70f,.38f,.30f));
            Note("CURRENT LEAD",sx+16,102,12,amber,260);
            Fill(new Rect(sx+16,126,sw-32,1),new Color(.88f,.70f,.38f,.25f));
            var (_,khLead,enLead)=Objective();
            mapLeadStyle??=new GUIStyle(fieldText){fontSize=17,wordWrap=true,alignment=TextAnchor.UpperLeft,fontStyle=FontStyle.Bold};
            mapLeadStyle.normal.textColor=new Color(.96f,.93f,.86f);
            GUI.Label(new Rect(sx+16,136,sw-28,92),enLead,mapLeadStyle);

            // 2. Live Case Progress Checklist (Renewed 5-stage Chapter 2 wedding-to-tree progression)
            Fill(new Rect(sx,248,sw,162),new Color(.075f,.085f,.09f,.90f));
            OutlineBox(new Rect(sx,248,sw,162),1f,new Color(1,1,1,.10f));
            Note("INVESTIGATION LOG",sx+16,254,12,amber,260);
            Fill(new Rect(sx+16,277,sw-32,1),new Color(1,1,1,.10f));
            (bool done,string label)[] clues={
                (visitedGate || foundLetter,"1. Go up the road to the wedding place"),
                (readDiary,"2. Investigate the wedding place"),
                (sawTree,"3. Find the giant tree in the forest"),
                (sawJewel,"4. Investigate around the giant tree"),
                (discovered,"5. Pick up Bopha's necklace")
            };
            for(int i=0;i<clues.Length;i++)
            {
                float cy=286+i*24;
                Fill(new Rect(sx+18,cy+3,12,12),clues[i].done?amber:new Color(.18f,.20f,.20f));
                OutlineBox(new Rect(sx+18,cy+3,12,12),1f,clues[i].done?amber:new Color(.45f,.45f,.42f));
                Note(clues[i].label,sx+38,cy-3,12,clues[i].done?new Color(.95f,.92f,.82f):new Color(.56f,.58f,.56f),285);
            }

            // 3. Map Legend Box
            Fill(new Rect(sx,422,sw,84),new Color(.075f,.085f,.09f,.88f));
            OutlineBox(new Rect(sx,422,sw,84),1f,new Color(1,1,1,.08f));
            Note("LEGEND",sx+16,428,11,amber,120);
            Fill(new Rect(sx+18,456,10,10),mint); Note("Your Position",sx+35,449,12,mint,135);
            Fill(new Rect(sx+178,456,10,10),amber); Note("Spirit House",sx+195,449,12,amber,135);
            Fill(new Rect(sx+18,480,10,10),new Color(.92f,.92f,.88f)); Note("Key Landmarks",sx+35,473,12,new Color(.88f,.88f,.84f),135);
            Fill(new Rect(sx+178,483,14,4),redDirtRoad); Note("Red Dirt Road",sx+198,473,12,new Color(.86f,.72f,.58f),135);

            // 4. Footer shortcut bar
            Note("M  Close    •    ESC  Resume    •    F9  Load",sx+6,518,12,new Color(.78f,.76f,.70f),340);
        }
    }
}
