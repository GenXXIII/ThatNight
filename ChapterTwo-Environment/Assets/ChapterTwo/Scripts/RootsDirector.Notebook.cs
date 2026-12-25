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
            SetMapPauseState(false);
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
            ResetMapReveal();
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
        bool mapTimePaused;
        void SetMapPauseState(bool paused)
        {
            if(mapTimePaused==paused)
            {
                if(paused)
                {
                    if(Time.timeScale!=0f) Time.timeScale=0f;
                    if(!AudioListener.pause) AudioListener.pause=true;
                    if(player&&!player.MapPaused) player.SetMapPaused(true);
                }
                return;
            }
            mapTimePaused=paused;
            Time.timeScale=paused?0f:1f;
            AudioListener.pause=paused;
            if(player) player.SetMapPaused(paused);
        }

        void OpenPanel(Panel next)
        {
            if(next==Panel.Save&&(shrineOffered||prayingAtShrine))return;
            panel=next;confirm=-1;notice=null;
            panelOpenedFrame=Time.frameCount;
            bool isMap=next==Panel.Map;
            if(isMap) SnapshotMapOnOpen();
            // Save/Load panels unlock the cursor for slot clicks; Hold-M Map pauses the game while keeping
            // the OS cursor locked so the virtual map cursor stays strictly confined inside the map.
            player.SetReading(next==Panel.Save||next==Panel.Load);
            SetMapPauseState(isMap);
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
            if(grade)
            {
                float targetBlur=(playing && panel==Panel.Map)?1f:0f;
                grade.uiBlurStrength=Mathf.MoveTowards(grade.uiBlurStrength,targetBlur,Time.unscaledDeltaTime*14f);
            }
            if(!playing||showingLead||prayingAtShrine||visiting&&panel==Panel.None||review||diaryUI.IsOpen||player.Busy||interviewing||(story.IsPlaying&&panel==Panel.None))
            {
                if(panel==Panel.Map&&!Input.GetKey(KeyCode.M)) OpenPanel(Panel.None);
                return;
            }
            if(panel==Panel.None)
            {
                if(Input.GetKey(KeyCode.M))OpenPanel(Panel.Map);
                else if(Input.GetKeyDown(KeyCode.F9))OpenPanel(Panel.Load);
                return;
            }
            if(panel==Panel.Map)
            {
                // Hold M to keep the map open & paused; releasing M immediately closes it and resumes gameplay
                if(!Input.GetKey(KeyCode.M)||Input.GetKeyDown(KeyCode.Escape))
                {
                    OpenPanel(Panel.None);
                    return;
                }
                TickMapNavigation();
                return;
            }
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetMouseButtonDown(1)||
                panel==Panel.Load&&Input.GetKeyDown(KeyCode.F9))
            {OpenPanel(Panel.None);return;}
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
        GUIStyle fieldText,mapSub,mapLeadStyle,mapBtnStyle;
        Texture2D mapGlowTex,mapDotTex,mapCursorTex,mapDossierTex;

        // Widescreen Map Overlay size & 40m-Square Fog-of-War bounds (shared 1:1 with ChapterTwoSceneSync.BakeTopDownMaps)
        const float MapUIWidth=1060f;
        const float MapUIHeight=540f;
        const float MapTopTextH=64f;
        const float MapViewportH=MapUIHeight-MapTopTextH;
        const float MapViewportAspect=MapUIWidth/MapViewportH;
        const float MapRevealHalfMeters=40.0f;
        const float MapRevealInnerMeters=30.0f;
        const float VillageMapCenterX=8f,VillageMapCenterZ=-56f,VillageMapHalfW=80f,VillageMapHalfH=112f;
        const float ForestMapCenterX=-480f,ForestMapCenterZ=565f,ForestMapHalfW=530f,ForestMapHalfH=585f;

        sealed class RevealMapLayer
        {
            public readonly float centerX,centerZ,halfW,halfH;
            public readonly string resourcePath;
            public int width,height;
            public Color32[] basePixels;
            public byte[] revealMask;
            public Color32[] livePixels;
            public Texture2D liveTex;
            public bool dirty;

            public RevealMapLayer(string resPath,float cx,float cz,float hw,float hh)
            {
                resourcePath=resPath;centerX=cx;centerZ=cz;halfW=hw;halfH=hh;
            }

            public bool EnsureLoaded()
            {
                if(liveTex)return true;
                var src=Resources.Load<Texture2D>(resourcePath);
                if(!src || !src.isReadable)return false;
                width=src.width;
                height=src.height;
                basePixels=src.GetPixels32();
                int count=basePixels.Length;
                revealMask=new byte[count];
                livePixels=new Color32[count];
                var hidden=new Color32(0,0,0,128); // 100% black (50% translucent over gameplay) unrevealed full-map fog
                for(int i=0;i<count;i++) livePixels[i]=hidden;
                liveTex=new Texture2D(width,height,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                liveTex.SetPixels32(livePixels);
                liveTex.Apply(false,false);
                dirty=false;
                return true;
            }

            public void Clear()
            {
                if(revealMask==null)return;
                System.Array.Clear(revealMask,0,revealMask.Length);
                var hidden=new Color32(0,0,0,128);
                for(int i=0;i<livePixels.Length;i++) livePixels[i]=hidden;
                dirty=true;
            }

            // Permanently reveals a softly rounded 10m square around the player's world position
            public void StampWorldSquare(float wx,float wz,float halfMeters,float innerMeters)
            {
                if(!EnsureLoaded())return;
                float u=(wx-(centerX-halfW))/(halfW*2f);
                float v=(wz-(centerZ-halfH))/(halfH*2f);
                float padU=halfMeters/(halfW*2f);
                float padV=halfMeters/(halfH*2f);
                if(u<-padU || u>1f+padU || v<-padV || v>1f+padV)return;

                float pxPerMeterX=width/(halfW*2f);
                float pxPerMeterY=height/(halfH*2f);
                float cx=u*(width-1);
                float cy=v*(height-1);
                float rOutX=halfMeters*pxPerMeterX;
                float rOutY=halfMeters*pxPerMeterY;
                int x0=Mathf.Max(0,Mathf.FloorToInt(cx-rOutX));
                int x1=Mathf.Min(width-1,Mathf.CeilToInt(cx+rOutX));
                int y0=Mathf.Max(0,Mathf.FloorToInt(cy-rOutY));
                int y1=Mathf.Min(height-1,Mathf.CeilToInt(cy+rOutY));
                float featherSpan=Mathf.Max(0.25f,halfMeters-innerMeters);
                const float cornerR=9.0f; // Subtle soft corner on the 40m square so diagonal walking looks smooth
                float boxCore=Mathf.Max(0.5f,halfMeters-cornerR);

                bool changed=false;
                for(int y=y0;y<=y1;y++)
                {
                    float dmz=Mathf.Abs(y-cy)/pxPerMeterY;
                    float qz=Mathf.Max(0f,dmz-boxCore);
                    int row=y*width;
                    for(int x=x0;x<=x1;x++)
                    {
                        float dmx=Mathf.Abs(x-cx)/pxPerMeterX;
                        float qx=Mathf.Max(0f,dmx-boxCore);
                        float d=Mathf.Max(Mathf.Min(Mathf.Max(dmx,dmz),boxCore),0f)+(qx>0f||qz>0f?Mathf.Sqrt(qx*qx+qz*qz):0f);
                        if(d>halfMeters)continue;
                        float t=d<=innerMeters?1f:Mathf.Clamp01(1f-(d-innerMeters)/featherSpan);
                        t=t*t*(3f-2f*t);
                        byte val=(byte)Mathf.RoundToInt(t*255f);
                        int idx=row+x;
                        if(val>revealMask[idx])
                        {
                            revealMask[idx]=val;
                            float a=val/255f;
                            var bp=basePixels[idx];
                            // Keep uniform 50% frosted-glass translucency (alpha 128) across both unrevealed and revealed areas
                            // so blurred live gameplay shines cleanly through the entire map with strictly ordered tones:
                            // unrevealed 100% black < open space 95% < forest 90% < houses & Big Tree 85% < road 80%.
                            livePixels[idx]=new Color32(
                                (byte)Mathf.RoundToInt(bp.r*a),
                                (byte)Mathf.RoundToInt(bp.g*a),
                                (byte)Mathf.RoundToInt(bp.b*a),
                                128);
                            changed=true;
                        }
                    }
                }
                if(changed)dirty=true;
            }

            public Texture2D GetLiveTexture(bool flushDirty=true)
            {
                if(!EnsureLoaded())return null;
                if(flushDirty && dirty)
                {
                    liveTex.SetPixels32(livePixels);
                    liveTex.Apply(false,false);
                    dirty=false;
                }
                return liveTex;
            }

            public void Dispose()
            {
                if(liveTex)Destroy(liveTex);
                liveTex=null;basePixels=null;revealMask=null;livePixels=null;
            }
        }

        RevealMapLayer villageMapLayer,forestMapLayer;
        V lastMapRevealPos,mapSnapshotPos;
        bool hasMapRevealPos,hasWalkedOnMap,hasMapSnapshot;
        Vector2 mapCursorNorm=new Vector2(0.5f,0.5f);
        Vector2 mapViewCenterUV=new Vector2(0.5f,0.5f);

        void GetMapVisibleSpan(RevealMapLayer layer,out float visU,out float visV)
        {
            float fullW=layer.halfW*2f;
            float fullH=layer.halfH*2f;
            float visWorldW=inForest?540f:112f;
            float visWorldH=visWorldW/MapViewportAspect;
            visU=Mathf.Clamp(visWorldW/fullW,0.08f,1f);
            visV=Mathf.Clamp(visWorldH/fullH,0.08f,1f);
        }

        void SnapshotMapOnOpen()
        {
            EnsureMapLayers();
            mapSnapshotPos=view?view.transform.position:Trailhead;
            hasMapSnapshot=true;
            // Flush any newly explored 40m-square areas ONLY when opening the map (frozen while M stays held!)
            villageMapLayer.GetLiveTexture(flushDirty:true);
            forestMapLayer.GetLiveTexture(flushDirty:true);

            // Reset confined map cursor to center and reset viewport back onto the player's latest location
            mapCursorNorm=new Vector2(0.5f,0.5f);
            var active=inForest?forestMapLayer:villageMapLayer;
            GetMapVisibleSpan(active,out float visU,out float visV);
            float pU=Mathf.Clamp01((mapSnapshotPos.x-(active.centerX-active.halfW))/(active.halfW*2f));
            float pV=Mathf.Clamp01((mapSnapshotPos.z-(active.centerZ-active.halfH))/(active.halfH*2f));
            mapViewCenterUV=new Vector2(
                Mathf.Clamp(pU,visU*0.5f,1f-visU*0.5f),
                Mathf.Clamp(pV,visV*0.5f,1f-visV*0.5f));
        }

        void TickMapNavigation()
        {
            EnsureMapLayers();
            var active=inForest?forestMapLayer:villageMapLayer;
            GetMapVisibleSpan(active,out float visU,out float visV);

            // Confine virtual mouse cursor strictly inside the map [0..1] x [0..1]
            float mx=Input.GetAxisRaw("Mouse X");
            float my=Input.GetAxisRaw("Mouse Y");
            const float sensX=0.024f;
            float sensY=sensX*MapViewportAspect;
            mapCursorNorm.x=Mathf.Clamp01(mapCursorNorm.x+mx*sensX);
            mapCursorNorm.y=Mathf.Clamp01(mapCursorNorm.y-my*sensY);

            // Smooth edge-panning when cursor approaches any of the 4 edges until reaching the exact map end
            const float edgeZone=0.18f;
            float panX=0f,panY=0f;
            if(mapCursorNorm.x<edgeZone)
                panX=-Mathf.SmoothStep(0f,1f,(edgeZone-mapCursorNorm.x)/edgeZone);
            else if(mapCursorNorm.x>1f-edgeZone)
                panX=Mathf.SmoothStep(0f,1f,(mapCursorNorm.x-(1f-edgeZone))/edgeZone);

            if(mapCursorNorm.y<edgeZone)
                panY=Mathf.SmoothStep(0f,1f,(edgeZone-mapCursorNorm.y)/edgeZone);
            else if(mapCursorNorm.y>1f-edgeZone)
                panY=-Mathf.SmoothStep(0f,1f,(mapCursorNorm.y-(1f-edgeZone))/edgeZone);

            float dt=Mathf.Min(Time.unscaledDeltaTime,0.05f);
            float speedU=visU*0.62f;
            float speedV=visV*1.15f;
            mapViewCenterUV.x=Mathf.Clamp(mapViewCenterUV.x+panX*speedU*dt,visU*0.5f,1f-visU*0.5f);
            mapViewCenterUV.y=Mathf.Clamp(mapViewCenterUV.y+panY*speedV*dt,visV*0.5f,1f-visV*0.5f);
        }

        void EnsureMapLayers()
        {
            villageMapLayer??=new RevealMapLayer("ChapterTwo/Textures/Map_Village_TopDown",VillageMapCenterX,VillageMapCenterZ,VillageMapHalfW,VillageMapHalfH);
            forestMapLayer??=new RevealMapLayer("ChapterTwo/Textures/Map_Forest_TopDown",ForestMapCenterX,ForestMapCenterZ,ForestMapHalfW,ForestMapHalfH);
        }

        void ResetMapReveal()
        {
            EnsureMapLayers();
            villageMapLayer.Clear();
            forestMapLayer.Clear();
            hasWalkedOnMap=false;
            if(view)
            {
                lastMapRevealPos=view.transform.position;
                hasMapRevealPos=true;
            }
            else hasMapRevealPos=false;
        }

        void StampMapReveal(V worldPos)
        {
            EnsureMapLayers();
            villageMapLayer.StampWorldSquare(worldPos.x,worldPos.z,MapRevealHalfMeters,MapRevealInnerMeters);
            forestMapLayer.StampWorldSquare(worldPos.x,worldPos.z,MapRevealHalfMeters,MapRevealInnerMeters);
            lastMapRevealPos=worldPos;
            hasMapRevealPos=true;
            hasWalkedOnMap=true;
        }

        void TickMapReveal()
        {
            if(!playing || visiting || !view)return;
            V p=view.transform.position;
            if(!hasMapRevealPos)
            {
                lastMapRevealPos=p;
                hasMapRevealPos=true;
                return;
            }
            float dx=p.x-lastMapRevealPos.x;
            float dz=p.z-lastMapRevealPos.z;
            if(dx*dx+dz*dz>=4.0f) // Full map stays unrevealed on first play until the player walks, then reveals 40m continuously
            {
                if(!hasWalkedOnMap) StampMapReveal(lastMapRevealPos);
                StampMapReveal(p);
            }
        }

        void ReleaseMapTextures()
        {
            SetMapPauseState(false);
            villageMapLayer?.Dispose();
            forestMapLayer?.Dispose();
            if(mapGlowTex)Destroy(mapGlowTex);
            if(mapDotTex)Destroy(mapDotTex);
            if(mapCursorTex)Destroy(mapCursorTex);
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

        Texture2D EnsureMapPlayerDot()
        {
            if(mapDotTex)return mapDotTex;
            const int S=32;
            mapDotTex=new Texture2D(S,S,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[S*S];
            float c=(S-1)*0.5f;
            for(int y=0;y<S;y++)
            for(int x=0;x<S;x++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(c,c));
                if(d<=8.5f)
                {
                    float a=Mathf.Clamp01((8.5f-d)*1.2f);
                    px[y*S+x]=new Color(1f,1f,1f,a);
                }
                else if(d<=12.5f)
                {
                    float a=Mathf.Clamp01((12.5f-d)*0.8f);
                    px[y*S+x]=new Color(0f,0f,0f,a*0.92f);
                }
                else px[y*S+x]=new Color(0f,0f,0f,0f);
            }
            mapDotTex.SetPixels32(px);
            mapDotTex.Apply();
            return mapDotTex;
        }

        Texture2D EnsureMapCursorTex()
        {
            if(mapCursorTex)return mapCursorTex;
            const int S=32;
            mapCursorTex=new Texture2D(S,S,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[S*S];
            float c=(S-1)*0.5f;
            for(int y=0;y<S;y++)
            for(int x=0;x<S;x++)
            {
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(c,c));
                // Clean minimalist frosted navigation reticle: crisp outer ring + tiny center dot + soft dark shadow
                float centerDot=Mathf.Clamp01(2.2f-d);
                float ring=Mathf.Clamp01(1.35f-Mathf.Abs(d-9.2f));
                float white=Mathf.Max(centerDot,ring*0.92f);
                float halo=Mathf.Clamp01(2.6f-Mathf.Abs(d-9.2f))*0.62f;
                float a=Mathf.Clamp01(Mathf.Max(white,halo));
                float lum=a>0.001f?Mathf.Clamp01(white/a):0f;
                px[y*S+x]=new Color(lum,lum,lum,a);
            }
            mapCursorTex.SetPixels32(px);
            mapCursorTex.Apply();
            return mapCursorTex;
        }

        static void OutlineBox(Rect r,float t,Color c)
        {
            Fill(new Rect(r.x,r.y,r.width,t),c);
            Fill(new Rect(r.x,r.yMax-t,r.width,t),c);
            Fill(new Rect(r.x,r.y,t,r.height),c);
            Fill(new Rect(r.xMax-t,r.y,t,r.height),c);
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
            if(panel==Panel.Map)
            {
                DrawMapOverlay();
                return;
            }
            DrawSaveLoadPanel();
        }

        void DrawSaveLoadPanel()
        {
            var old=GUI.matrix;
            const float PW=940f,PH=610f;
            float scale=Mathf.Min(Screen.width/(PW+56f),Screen.height/(PH+54f));
            Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.01f,.014f,.018f,.74f));
            GUI.matrix=Matrix4x4.TRS(new V(Screen.width/2f-PW*0.5f*scale,Screen.height/2f-PH*0.5f*scale,0),Quaternion.identity,V.one*scale);

            Rect frame=new Rect(0,0,PW,PH);
            GUI.DrawTexture(frame,EnsureMapDossierBg(),ScaleMode.StretchToFill,true);
            OutlineBox(frame,1.5f,new Color(.82f,.66f,.36f,.55f));
            OutlineBox(new Rect(7,7,PW-14,PH-14),1f,new Color(.82f,.66f,.36f,.16f));
            DrawCornerBrackets(frame,18f,2.5f,amber);

            Fill(new Rect(28,16,4,46),amber);
            Fill(new Rect(28,74,PW-56,1.5f),new Color(.88f,.70f,.38f,.48f));
            Fill(new Rect(28,74,170,1.5f),amber);

            string title=panel==Panel.Save?"SPIRIT HOUSE   •   SAVE JOURNAL":"LOAD FIELD RECORD";
            const string sub="PROVINCIAL INVESTIGATION DOSSIER   •   KAMPONG SPEU";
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
            GUI.Label(closeBtn,"CLOSE   [ESC]",mapBtnStyle);
            if(GUI.Button(closeBtn,GUIContent.none,GUIStyle.none))OpenPanel(Panel.None);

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
            GUI.matrix=old;
        }

        // Minimalist borderless widescreen map overlay floating directly over paused frosted-blur gameplay (Hold M):
        // - Top: ONLY clean Mission text (no banner, no border, no button)
        // - Body: Large widescreen 50%-black frosted-glass viewport at 1:1 world aspect ratio;
        //   mouse stays strictly inside the map and moving to any edge pans smoothly until the end of the playable map;
        //   releasing and holding M again resets cursor & view back to the player's latest location in a loop.
        void DrawMapOverlay()
        {
            EnsureMapLayers();

            var activeLayer=inForest?forestMapLayer:villageMapLayer;
            // Read the frozen texture snapshot taken when M was pressed
            var mapTex=activeLayer.GetLiveTexture(flushDirty:false);
            GetMapVisibleSpan(activeLayer,out float visU,out float visV);

            var old=GUI.matrix;
            float scale=Mathf.Min((Screen.width*0.86f)/MapUIWidth,(Screen.height*0.82f)/MapUIHeight);
            float ox=(Screen.width-MapUIWidth*scale)*0.5f;
            float oy=(Screen.height-MapUIHeight*scale)*0.5f;

            // Integer-pixel snap so the 4 outer veil strips and the 50%-black frosted-glass map rect meet
            // edge-to-edge with zero 1px overlap seam and zero double-darkening inside the map.
            int mapL=Mathf.Clamp(Mathf.RoundToInt(ox),0,Screen.width);
            int mapT=Mathf.Clamp(Mathf.RoundToInt(oy+MapTopTextH*scale),0,Screen.height);
            int mapR=Mathf.Clamp(Mathf.RoundToInt(ox+MapUIWidth*scale),mapL,Screen.width);
            int mapB=Mathf.Clamp(Mathf.RoundToInt(oy+MapUIHeight*scale),mapT,Screen.height);
            Color outerVeil=new Color(0f,0f,0f,0.24f);
            if(mapT>0) Fill(new Rect(0f,0f,Screen.width,mapT),outerVeil);
            if(mapB<Screen.height) Fill(new Rect(0f,mapB,Screen.width,Screen.height-mapB),outerVeil);
            if(mapL>0) Fill(new Rect(0f,mapT,mapL,mapB-mapT),outerVeil);
            if(mapR<Screen.width) Fill(new Rect(mapR,mapT,Screen.width-mapR,mapB-mapT),outerVeil);

            var prevC=GUI.color;
            var (_,khLead,enLead)=Objective();

            // ==================== 1. WIDESCREEN PLAYABLE MAP VIEWPORT (EDGE-PANNED, ZERO OUT-OF-MAP VOID) ====================
            Rect screenVp=new Rect(mapL,mapT,mapR-mapL,mapB-mapT);
            float uvX=Mathf.Clamp(mapViewCenterUV.x-visU*0.5f,0f,1f-visU);
            float uvY=Mathf.Clamp(mapViewCenterUV.y-visV*0.5f,0f,1f-visV);
            Rect uvRect=new Rect(uvX,uvY,visU,visV);
            if(mapTex) GUI.DrawTextureWithTexCoords(screenVp,mapTex,uvRect,true);
            else Fill(screenVp,new Color(0f,0f,0f,0.50f));

            // ==================== 2. NON-DIRECTIONAL PLAYER MARKER (CLIPPED STRICTLY INSIDE MAP) ====================
            V pPos=hasMapSnapshot?mapSnapshotPos:(view?view.transform.position:Trailhead);
            float spanW=activeLayer.halfW*2f;
            float spanH=activeLayer.halfH*2f;
            float playerU=Mathf.Clamp01((pPos.x-(activeLayer.centerX-activeLayer.halfW))/spanW);
            float playerV=Mathf.Clamp01((pPos.z-(activeLayer.centerZ-activeLayer.halfH))/spanH);
            float relX=(playerU-uvX)/visU;
            float relY=1f-(playerV-uvY)/visV;
            if(relX>=0f && relX<=1f && relY>=0f && relY<=1f)
            {
                float px=screenVp.x+relX*screenVp.width;
                float py=screenVp.y+relY*screenVp.height;
                float pulse=0.32f+0.16f*Mathf.Sin(Time.unscaledTime*3.8f);
                float glowSz=28f*scale;
                float dotSz=15f*scale;
                GUI.color=new Color(1f,1f,1f,pulse);
                GUI.DrawTexture(new Rect(px-glowSz*0.5f,py-glowSz*0.5f,glowSz,glowSz),EnsureMapGlow());
                GUI.color=prevC;
                GUI.DrawTexture(new Rect(px-dotSz*0.5f,py-dotSz*0.5f,dotSz,dotSz),EnsureMapPlayerDot());
            }

            // ==================== 3. CONFINED VIRTUAL MOUSE CURSOR INSIDE MAP ====================
            bool atEdge=mapCursorNorm.x<0.18f||mapCursorNorm.x>0.82f||mapCursorNorm.y<0.18f||mapCursorNorm.y>0.82f;
            float curSz=(atEdge?24f:20f)*scale;
            float halfCur=curSz*0.5f;
            float curX=Mathf.Lerp(screenVp.x+halfCur,screenVp.xMax-halfCur,Mathf.Clamp01(mapCursorNorm.x));
            float curY=Mathf.Lerp(screenVp.y+halfCur,screenVp.yMax-halfCur,Mathf.Clamp01(mapCursorNorm.y));
            GUI.color=atEdge?new Color(1f,1f,1f,0.96f):new Color(0.95f,0.95f,0.95f,0.78f);
            GUI.DrawTexture(new Rect(curX-halfCur,curY-halfCur,curSz,curSz),EnsureMapCursorTex());
            GUI.color=prevC;

            // ==================== 4. CLEAN MISSION TEXT ON TOP (NO BANNER, NO BORDER, NO BUTTON) ====================
            GUI.matrix=Matrix4x4.TRS(new V(ox,oy,0f),Quaternion.identity,V.one*scale);
            mapLeadStyle??=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=false};
            Rect enRect=new Rect(0f,0f,MapUIWidth,29f);
            mapLeadStyle.normal.textColor=new Color(0f,0f,0f,0.85f);
            GUI.Label(new Rect(enRect.x+1.5f,enRect.y+1.5f,enRect.width,enRect.height),enLead,mapLeadStyle);
            mapLeadStyle.normal.textColor=new Color(.98f,.97f,.95f,.98f);
            GUI.Label(enRect,enLead,mapLeadStyle);

            KhmerShapedTextRenderer.DrawPlate(
                new Vector2(MapUIWidth*0.5f,27f),khLead,KhmerFontRole.BodyAndSubtitle,15,(int)(MapUIWidth-24f),
                new Color(.96f,.92f,.82f,.95f),new Color(.88f,.84f,.74f,.92f),1f,true);

            GUI.matrix=old;
        }
    }
}
