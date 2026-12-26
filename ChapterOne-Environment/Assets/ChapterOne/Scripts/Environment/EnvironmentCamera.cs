using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    // A scene inspection tool, not a player controller. No tasks, story state or progression.
    public sealed class EnvironmentCamera:MonoBehaviour
    {
        public EnvironmentLighting lighting;public Material grade;
        // Keep the inspection camera above the same hill surface as the road and grass.
        static Vector3 RoadView(float progress)
        {
            var centre = SiteLayout.RoadCenter(progress);
            return new Vector3(centre.x, SiteLayout.HillHeight(centre.x, centre.y) + 1.75f, centre.y);
        }

        public static readonly Vector3[] Positions={
            new Vector3(0,SiteLayout.HillElevation+1.72f,SiteLayout.WeddingFront-4.5f),
            SiteLayout.HousePoint(new Vector3(SiteLayout.HouseWidth/2+4,3.7f,-SiteLayout.HouseDepth/2-9)),
            new Vector3(-11,SiteLayout.HillElevation+1.65f,-9.5f),
            SiteLayout.KitchenPosition+new Vector3(2.2f,1.9f,-6.2f),
            SiteLayout.HousePoint(new Vector3(0,3.95f,-SiteLayout.HouseDepth/2+.7f)),new Vector3(36,38,-40),
            SiteLayout.HousePoint(new Vector3(-SiteLayout.HouseWidth/4+.5f,3.95f,2.4f)),
            SiteLayout.HousePoint(new Vector3(SiteLayout.HouseWidth/4+.5f,3.95f,2.4f)),
            SiteLayout.CattleShelterPosition+new Vector3(-7.5f,2.1f,-8),
            RoadView(.45f),
            new Vector3(18,SiteLayout.HillElevation+1.35f,-23),
            new Vector3(8,SiteLayout.HillElevation+1.85f,-15.5f),
            new Vector3(15,19.1f,-23),
            new Vector3(7,SiteLayout.HillElevation+1.65f,SiteLayout.WeddingFront-4.5f),
            new Vector3(4.5f,SiteLayout.HillElevation+1.65f,-8.5f),
            new Vector3(13,SiteLayout.HillElevation+1.7f,14),
            SiteLayout.HousePoint(new Vector3(-2.0f,1.5f,-6.0f)),
            SiteLayout.HousePoint(new Vector3(6.8f,4.1f,-4.9f)),
            new Vector3(12.5f,SiteLayout.HillElevation+3.7f,-19),
            SiteLayout.HousePoint(new Vector3(-.9f,3.9f,-4.6f))
        };
        public static readonly Vector3[] Targets={
            new Vector3(-2,SiteLayout.HillElevation+3.7f,13),SiteLayout.HousePoint(new Vector3(0,4.2f,0)),
            new Vector3(-11,SiteLayout.HillElevation+1.6f,7),SiteLayout.KitchenPosition+new Vector3(0,1.3f,1.4f),
            SiteLayout.HousePoint(new Vector3(0,3.55f,1.5f)),new Vector3(0,SiteLayout.HillElevation+1,13),
            SiteLayout.HousePoint(new Vector3(-SiteLayout.HouseWidth/4,3.2f,SiteLayout.HouseDepth/2-.8f)),
            SiteLayout.HousePoint(new Vector3(SiteLayout.HouseWidth/4,3.2f,SiteLayout.HouseDepth/2-.8f)),
            SiteLayout.CattleShelterPosition+new Vector3(0,1.5f,0),
            RoadView(.52f),
            new Vector3(0,SiteLayout.HillElevation+1.6f,-15),
            new Vector3(175,SiteLayout.HillElevation+45,-560),
            SiteLayout.HousePoint(new Vector3(0,8,0)),
            new Vector3(7,SiteLayout.HillElevation+1.4f,SiteLayout.EntranceSideFront),
            new Vector3(13,SiteLayout.HillElevation+1.4f,5.5f),
            new Vector3(17,SiteLayout.HillElevation+1.4f,23),
            SiteLayout.HousePoint(new Vector3(-4,.6f,-3.8f)),
            SiteLayout.HousePoint(new Vector3(.5f,2.75f,-2.1f)),
            new Vector3(12.5f,SiteLayout.HillElevation+4.9f,SiteLayout.EntranceSideFront),
            SiteLayout.HousePoint(new Vector3(-3.4f,2.8f,-2.3f))
        };
        public static readonly string[] Names={"Entrance","House","Wedding canopy","Outdoor kitchen","Living room","Site overview","Bedroom 1","Bedroom 2","Cattle shelter","Hidden forest road","Wedding reveal turn","Mountain view from wedding","House landmark on mountain","Entrance photo corner","Dance and ceremony","Cooks banquet kitchen","Under house sitting platform","Wrist tying ceremony","Front fabric covers","Processional fruit trays"};
        bool showHelp=true,review;int view;float yaw,pitch;
        Camera cachedCam;
        ForestExploration cachedExplorer;
        float smoothedFogDensity = 0.0042f;
        float smoothedMistStrength = 0.13f;

        // Cinematic post-processing overrides (driven cleanly by CinematicCameraRig; zero effect when inactive)
        [HideInInspector] public bool cinematicGradeOverride;
        [HideInInspector] public float cinematicHorrorBlend;
        [HideInInspector] public float cinematicFocusDist = 6f;
        [HideInInspector] public float cinematicFocusRange = 4f;
        [HideInInspector] public float cinematicBokehStrength = 0f;
        [HideInInspector] public float cinematicWarmthShift = 0f;
        [HideInInspector] public float cinematicExposure = 1f;
        [HideInInspector] public float cinematicFlashBoost = 0f;

        // Play Mode must never save the last shot's focus and lighting into the authored material.
        Material liveGrade;
        void OnDestroy()
        {
            if (liveGrade) Destroy(liveGrade);
        }

        void Start()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=30;
            cachedCam = GetComponent<Camera>();
            cachedExplorer = GetComponent<ForestExploration>();
            if (cachedCam) cachedCam.depthTextureMode |= DepthTextureMode.Depth;
            if (!GetComponent<ForestMistController>())
            {
                var mist = gameObject.AddComponent<ForestMistController>();
                mist.lighting = lighting;
            }
            EnvironmentPerformance.Apply(cachedCam);
            SyncLook();
            review=Array.Exists(Environment.GetCommandLineArgs(),a=>a=="-environmentReview");
            if(review)StartCoroutine(Review());
            else if(Array.Exists(Environment.GetCommandLineArgs(),a=>a=="-forestPreview"))
            {
                lighting.ApplyStage(AtmosphereStage.NightHorror);
                var explorer=GetComponent<ForestExploration>();
                if(explorer){explorer.Visit(0);explorer.SetWalking(true);if(explorer.flashlight)explorer.flashlight.enabled=false;}
            }
        }
        public void SetView(int index)
        {
            view=index;transform.position=Positions[index];transform.LookAt(Targets[index]);yaw=transform.eulerAngles.y;pitch=transform.eulerAngles.x;
        }
        public void SyncLook() { yaw=transform.eulerAngles.y;pitch=Mathf.DeltaAngle(0,transform.eulerAngles.x); }
        void Update()
        {
            if(review||GameplayReview.IsRunning)return;
            // Never let inspection debug hotkeys or cursor unlocks interfere with active story gameplay
            if(ChapterOneDirector.Instance != null)return;
            if(Input.GetKeyDown(KeyCode.Escape)){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            if(Input.GetKeyDown(KeyCode.H))showHelp=!showHelp;
            if(Input.GetKeyDown(KeyCode.N))lighting.Apply(!lighting.daylight);
            if(Input.GetKeyDown(KeyCode.F12))Capture("manual-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            var explorer=GetComponent<ForestExploration>();
            if(explorer && explorer.Walking)return;
            if(Input.GetKeyDown(KeyCode.R))SetView(10);
            if(Input.GetKeyDown(KeyCode.M))SetView(11);
            if(Input.GetKeyDown(KeyCode.T))SetView(12);
            if(Input.GetKeyDown(KeyCode.P))SetView(13);
            if(Input.GetKeyDown(KeyCode.V))SetView(14);
            if(Input.GetKeyDown(KeyCode.C))SetView(15);
            if(Input.GetKeyDown(KeyCode.B))SetView(16);
            if(Input.GetKeyDown(KeyCode.J))SetView(17);
            if(Input.GetKeyDown(KeyCode.G))SetView(18);
            if(Input.GetKeyDown(KeyCode.F))SetView(19);
            for(int i=0;i<9;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))SetView(i);
            if(Input.GetKeyDown(KeyCode.Alpha0))SetView(9);
            if(Input.GetMouseButton(1))
            {
                Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
                yaw+=Input.GetAxisRaw("Mouse X")*1.6f;pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*1.6f,-85,85);transform.rotation=Quaternion.Euler(pitch,yaw,0);
                Vector3 direction=new Vector3((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
                transform.position+=transform.TransformDirection(direction)*Time.unscaledDeltaTime*(Input.GetKey(KeyCode.LeftShift)?7:1.65f);
            }
            else {Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        }
        void LateUpdate()
        {
            if (!lighting) return;
            if (!cachedExplorer) cachedExplorer = GetComponent<ForestExploration>();

            bool inNightmare = ChapterOneDirector.Instance != null &&
                               ChapterOneDirector.Instance.currentScene == GameScene.Scene00_ForestNightmare;
            float clearBlend = (inNightmare && cachedExplorer != null) ? Mathf.Clamp01(cachedExplorer.ClearingBlend) : 0f;
            bool indoors = !inNightmare && ForestMistController.IsInsideMainHouse(transform.position, margin: 0.25f);

            float targetFog = lighting.BaseStageFogDensity;
            float targetMist = 0f;

            switch (lighting.currentStage)
            {
                case AtmosphereStage.NightHorror:
                    if (inNightmare)
                    {
                        // Subtle moonlit fog inside forest (~70% lower) -> even clearer in the open clear spot!
                        targetFog = Mathf.Lerp(lighting.nightFogDensity, 0.0018f, clearBlend);
                        targetMist = Mathf.Lerp(0.19f, 0.07f, clearBlend);
                    }
                    else
                    {
                        targetFog = indoors ? 0.0016f : 0.0044f;
                        targetMist = indoors ? 0.04f : 0.16f;
                    }
                    break;

                case AtmosphereStage.Dawn4AM:
                    // Light pre-dawn countryside mist across Chapter One outdoors (clean inside house rooms!)
                    targetFog = indoors ? 0.0015f : 0.0040f;
                    targetMist = indoors ? 0.03f : 0.13f;
                    break;

                case AtmosphereStage.EveningWarm:
                    targetFog = indoors ? 0.0015f : 0.0035f;
                    targetMist = indoors ? 0.02f : 0.08f;
                    break;

                case AtmosphereStage.MorningPeaceful:
                    targetFog = indoors ? 0.0010f : 0.0026f;
                    targetMist = indoors ? 0.00f : 0.04f;
                    break;

                case AtmosphereStage.AfternoonCelebration:
                default:
                    targetFog = 0.0018f;
                    targetMist = 0f;
                    break;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float blend = 1f - Mathf.Exp(-2.2f * dt);
            smoothedFogDensity = Mathf.Lerp(smoothedFogDensity, targetFog, blend);
            smoothedMistStrength = Mathf.Lerp(smoothedMistStrength, targetMist, blend);
            RenderSettings.fogDensity = smoothedFogDensity;
        }

        void OnRenderImage(RenderTexture source,RenderTexture target)
        {
            if(grade)
            {
                if (!liveGrade) liveGrade = new Material(grade) { hideFlags = HideFlags.DontSave };
                bool isNight = lighting && lighting.currentStage == AtmosphereStage.NightHorror;
                bool isDawn = lighting && lighting.currentStage == AtmosphereStage.Dawn4AM;
                float horrorVal = cinematicGradeOverride ? cinematicHorrorBlend : (isNight ? 1f : (isDawn ? 0.45f : 0f));
                liveGrade.SetFloat("_Horror", horrorVal);
                liveGrade.SetFloat("_MistStrength", smoothedMistStrength);
                liveGrade.SetFloat("_FocusDist", cinematicGradeOverride ? cinematicFocusDist : 12f);
                liveGrade.SetFloat("_FocusRange", cinematicGradeOverride ? cinematicFocusRange : 8f);
                liveGrade.SetFloat("_BokehStrength", cinematicGradeOverride ? cinematicBokehStrength : 0f);
                liveGrade.SetFloat("_WarmthShift", cinematicGradeOverride ? cinematicWarmthShift : 0f);
                liveGrade.SetFloat("_CinematicExposure", cinematicGradeOverride ? cinematicExposure : 1f);
                liveGrade.SetFloat("_FlashBoost", cinematicGradeOverride ? cinematicFlashBoost : 0f);

                Color mistBase = isNight
                    ? new Color(0.085f, 0.165f, 0.205f, 1f)
                    : (isDawn ? new Color(0.10f, 0.175f, 0.225f, 1f) : RenderSettings.fogColor * 1.15f);
                Color moonGlow = isNight
                    ? new Color(0.36f, 0.64f, 0.74f, 1f)
                    : (isDawn ? new Color(0.34f, 0.56f, 0.68f, 1f) : new Color(0.55f, 0.58f, 0.52f, 1f));
                liveGrade.SetColor("_MistColor", mistBase);
                liveGrade.SetColor("_MoonGlowColor", moonGlow);

                Vector4 moonScreen = new Vector4(0.5f, 0.68f, 0f, 0f);
                if (cachedCam && lighting && lighting.key)
                {
                    Vector3 toMoon = -lighting.key.transform.forward;
                    float align = Mathf.Clamp01(Vector3.Dot(cachedCam.transform.forward, toMoon) * 0.85f + 0.15f);
                    Vector3 vp = cachedCam.WorldToViewportPoint(cachedCam.transform.position + toMoon * 400f);
                    moonScreen = new Vector4(Mathf.Clamp(vp.x, -0.3f, 1.3f), Mathf.Clamp(vp.y, 0.15f, 1.15f), vp.z > 0f ? align : 0f, 0f);
                }
                liveGrade.SetVector("_MoonScreenPos", moonScreen);
                Graphics.Blit(source,target,liveGrade);
            }
            else Graphics.Blit(source,target);
        }
        void OnGUI()
        {
            // Do NOT show debug study HUD during game flow when Director is running
            if (ChapterOneDirector.Instance != null) return;

            var interactions=GetComponent<PlayerInteraction>();
            if(interactions&&interactions.explorer&&interactions.explorer.Walking)return;
            if(review){GUI.Label(new Rect(18,18,650,30),"Automatic environment review — please leave this window open; it closes when finished.");return;}
            if(!showHelp)return;
            GUI.color=new Color(.035f,.04f,.04f,.88f);GUI.DrawTexture(new Rect(18,18,570,112),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(32,27,450,24),"THAT NIGHT  /  CHAPTER ONE  /  ENVIRONMENT STUDY");
            GUI.Label(new Rect(32,51,450,22),"1 Entrance  3 Tables  6 Overview  P Photo  V Dance  C Cooks  N Day");
            var explorer=GetComponent<ForestExploration>();
            GUI.Label(new Rect(32,74,540,22),explorer&&explorer.Walking?"WASD Walk · Shift faster · Right click capture mouse · Esc release":"Hold right mouse + WASD move · Q/E down/up · Shift faster");
            if(explorer)GUI.Label(new Rect(32,97,540,22),(explorer.Walking?"WALK":"FLY")+"  X Walk / Fly   F8 Forest views   K Horror night   H Hide");
        }
        string OutputFolder()
        {string root=Application.isEditor?Path.GetDirectoryName(Application.dataPath):Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));string folder=Path.Combine(root,"Review");Directory.CreateDirectory(folder);return folder;}
        void Capture(string filename)
        {
            var cam=GetComponent<Camera>();var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var old=cam.targetTexture;var active=RenderTexture.active;
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(OutputFolder(),filename+".png"),image.EncodeToPNG());cam.targetTexture=old;RenderTexture.active=active;Destroy(image);rt.Release();Destroy(rt);
        }
        [Serializable] class ReviewResult {public string gpu,resolution,method;public bool visualReviewComplete,timingComplete;public string[] captures;public float averageFps,p95Ms,focusedFraction;public int sceneRenderers;}
        IEnumerator Review()
        {
            showHelp=false;yield return new WaitForSeconds(3);var captures=new List<string>();
            for(int day=0;day<2;day++)
            {
                lighting.Apply(day==1);
                for(int i=0;i<Names.Length;i++){SetView(i);yield return new WaitForSeconds(.7f);string name=(day==0?"night-":"day-")+Names[i].Replace(" ","-");Capture(name);captures.Add(name+".png");}
            }
            var pending=new ReviewResult{gpu=SystemInfo.graphicsDeviceName,resolution=Screen.width+"x"+Screen.height,method=captures.Count+" scene captures completed; "+(Application.isBatchMode?"batch capture only, no interactive frame timing.":"timing not yet completed."),visualReviewComplete=true,captures=captures.ToArray(),sceneRenderers=FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length};
            File.WriteAllText(Path.Combine(OutputFolder(),"result.json"),JsonUtility.ToJson(pending,true));
            if(Application.isBatchMode){Debug.Log("ENVIRONMENT_REVIEW "+JsonUtility.ToJson(pending));Application.Quit();yield break;}
            lighting.Apply(false);SetView(0);yield return new WaitForSeconds(2);
            // Normal rendered frames, with no capture/readback during the timing interval.
            Application.targetFrameRate=60;var frames=new List<float>();int focused=0;float until=Time.realtimeSinceStartup+8;
            while(Time.realtimeSinceStartup<until){yield return null;frames.Add(Time.unscaledDeltaTime*1000);if(Application.isFocused)focused++;}
            frames.Sort();float sum=0;foreach(float ms in frames)sum+=ms;
            var result=new ReviewResult{gpu=SystemInfo.graphicsDeviceName,resolution=Screen.width+"x"+Screen.height,method="Entrance night view; visible normal rendering; 60 FPS cap; no GPU readback during timing. Not an exhaustive benchmark.",visualReviewComplete=true,timingComplete=true,captures=captures.ToArray(),averageFps=frames.Count*1000/sum,p95Ms=frames[(int)(frames.Count*.95f)],focusedFraction=focused/(float)frames.Count,sceneRenderers=FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length};
            File.WriteAllText(Path.Combine(OutputFolder(),"result.json"),JsonUtility.ToJson(result,true));Debug.Log("ENVIRONMENT_REVIEW "+JsonUtility.ToJson(result));Application.Quit();
        }
    }
}
