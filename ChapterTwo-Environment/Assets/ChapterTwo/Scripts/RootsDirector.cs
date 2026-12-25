using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ThatNight.ChapterOne;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;
using Actor=ThatNight.ChapterTwo.ChapterTwoHumanAnimator;
using Mode=ThatNight.ChapterTwo.Ch2AnimMode;
using Mood=ThatNight.ChapterTwo.Ch2Emotion;

namespace ThatNight.ChapterTwo
{
    [DefaultExecutionOrder(80)]
    public sealed partial class RootsDirector : MonoBehaviour
    {
        public ChapterTwoNarrative story;
        public Camera view;
        public ChapterTwoCameraGrade grade;
        public ChapterTwoFirstPersonController player;
        public Light sun;
        public Transform office,road,yard,screen,files,frame,bag,coffeeMug;
        public TextMesh report;
        public Transform festoons,fan,sedan;
        public Material paper,velvet;
        public static V CanalPoint(float z)=>new V(4.4f*Mathf.Sin(z*.043f)+1.67f*Mathf.Sin(z*.079f),0,z);
        public Transform diary,jewel,cover,glade,worldTree;
        public Transform[] leaves;
        public Material hairMaterial;

#if UNITY_EDITOR
        // Single-source-of-truth scene sync: materializes every runtime structure directly into UnderTheRoots.unity
        // so the Unity Editor Scene View matches the actual playable game 1:1 with zero Play Mode duplicates.
        public void SyncSceneStructuresForEditor()
        {
            if (office && screen) FitHeadquarters();
            if (report)
            {
                report.characterSize = .00275f;
                report.text = "PHNOM PENH, 2014\n____________________________\n\n";
            }
            if (sedan)
            {
                FinishSedan();
                sedan.gameObject.SetActive(true);
                sedan.SetPositionAndRotation(RoadPoint(49.5f, -148f), Quaternion.identity);
            }
            if (office && road) PrepareNeighbour();
            if (yard)
            {
                Blackout(yard);
                DressHillRoad();
                SetupTrail();
                SetEvidence();
            }
            UpgradeAllRealisticPBR();
        }
#endif

        [Serializable] class Bundle { public Line[] lines; }
        [Serializable] class Line { public string speaker,id,english; }
        readonly Dictionary<string,Line> lines=new();
        readonly ChapterTwoDiaryUI diaryUI=new();
        ChapterTwoCastManager cast;
        ChapterTwoCameraRig cam;
        ChapterTwoAudioRig sound;
        Actor man;
        AudioSource effects,steps,scareSrc;
        Material sky;
        bool review,skip,playing,ending,waitSpaceRelease;
        float fade=1,elapsed,scareFlash,spaceHold,forestSkipHold;
        const float HoldSkipSeconds=1.15f;
        bool CanHoldSkip=>!openingFilm&&!playing&&!typing&&!inCar&&!ending&&!review&&!prayingAtShrine&&panel==Panel.None&&!diaryUI.IsOpen;
        static bool treeRequested,launchChecked;
        float treeHold;
        bool CanJumpToTree=>!openingFilm&&!review&&!ending&&!discovered&&!showingLead&&!prayingAtShrine
            &&panel==Panel.None&&!diaryUI.IsOpen&&!treeRequested
            &&(!inForest||(!player.Busy&&!sawJewel&&V.Distance(view.transform.position,jewel.position)>10));
        bool CanSkipForest=>playing&&inForest&&CanJumpToTree;

        void JumpToTree()
        {
            if(playing&&inForest)
            {
                SkipToGiantTree();
                return;
            }
            // Reload once so an office, driving or dialogue coroutine cannot resume over the grove.
            treeRequested=true;
            SceneManager.LoadScene(gameObject.scene.name);
        }
        V Y(float x,float y,float z)=>glade.position+new V(x,y,z);
        static float Ease(float t)=>Mathf.SmoothStep(0,1,t);
        static void Show(Transform t,bool active){ if(t) t.gameObject.SetActive(active); }
        static void SafeDestroy(UnityEngine.Object obj){ if(!obj)return; if(Application.isPlaying)Destroy(obj); else DestroyImmediate(obj); }
        static V Head(Actor a)=>a.HeadBone.position+V.up*.065f;
        static void Place(Actor a,V p,float yaw,Mode mode,Mood mood=Mood.Neutral)
        {
            a.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));
            a.mode=mode;a.emotion=mood;a.lookTarget=null;a.lookWorldPos=null;
            a.SnapPoseImmediate();
        }
        bool allowGlance;
        void Look(V from,V at,float mm=32,float tilt=0,float vibration=0)
        {
            if(allowGlance && !playing && !inCar && !review && !openingFilm && Cursor.lockState==CursorLockMode.Locked)
            {
                var dir=at-from;
                if(dir.sqrMagnitude>.001f)
                    at=from+Quaternion.LookRotation(dir)*Quaternion.Euler(glance.y,glance.x,0)*V.forward*dir.magnitude;
            }
            cam.SetLensTrack(mm,from,at,mm>45?.68f:3,.23f);
            cam.SetPose(from,at,Time.time,.003f,.09f,tilt,vibration);
        }
        void SetDay(float day)
        {
            sky.SetFloat("_Day",day);
            sun.intensity=Mathf.Lerp(.22f,1.03f,day);
            sun.color=Color.Lerp(new Color(.36f,.52f,.72f),new Color(1,.84f,.68f),day);
            RenderSettings.ambientSkyColor=Color.Lerp(new Color(.05f,.075f,.115f),new Color(.66f,.73f,.84f),day);
            RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.03f,.045f,.068f),new Color(.52f,.47f,.42f),day);
            RenderSettings.ambientGroundColor=Color.Lerp(new Color(.016f,.02f,.028f),new Color(.34f,.29f,.25f),day);
            RenderSettings.fogColor=Color.Lerp(new Color(.028f,.046f,.074f),new Color(.8f,.73f,.61f),day);
        }
        IEnumerator Start()
        {
            review=Array.IndexOf(Environment.GetCommandLineArgs(),"-chapter2Review")>=0;
            openingFilm=!review&&Array.IndexOf(Environment.GetCommandLineArgs(),"-openingFilm")>=0;
            recordInserts=review&&Array.IndexOf(Environment.GetCommandLineArgs(),"-reviewInserts")>=0;
            if(openingFilm) StartCoroutine(RecordOpening());
            Cursor.visible=false;
            RenderSettings.skybox=sky=new Material(RenderSettings.skybox);
            grade.gradeMaterial=new Material(grade.gradeMaterial);
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared;
            RenderSettings.fogDensity=.006f;
            var data=Resources.Load<TextAsset>("ChapterTwo/Audio/Voices/khmer_dialogue_ch2");
            foreach(var line in JsonUtility.FromJson<Bundle>("{\"lines\":"+data.text.Trim()+"}").lines)
                lines[line.id]=line;
            sound=new ChapterTwoAudioRig(transform);
            effects=gameObject.AddComponent<AudioSource>();
            steps=gameObject.AddComponent<AudioSource>();
            steps.playOnAwake=false;steps.volume=.54f;
            scareSrc=gameObject.AddComponent<AudioSource>();
            scareSrc.spatialBlend=0f;
            cam=new ChapterTwoCameraRig(view,grade);
            if(review)
            {
                cam.CaptureOutputDir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","Captures","MissingCousin"));
                foreach(string id in lines.Keys)
                    if(string.IsNullOrWhiteSpace(story.GetKhmerText(id))||string.IsNullOrWhiteSpace(lines[id].english)) Debug.LogError("Missing dialogue "+id);
                Debug.Log("ROOTS dialogue checked "+lines.Count);
            }
            cast=new ChapterTwoCastManager(null,null);
            man=cast.Protagonist;
            PrepareFootfalls();PrepareDoors();
            PrepareNeighbour();BuildHands();FinishSedan();
            UpgradeAllRealisticPBR();
            InitPerformance();
            bool direct=!review&&(treeRequested||(!launchChecked&&Array.IndexOf(Environment.GetCommandLineArgs(),"-bigTree")>=0));
            launchChecked=true;
            treeRequested=false;
            if(direct)
            {
                skip=true;
                yield return HillRoad();
            }
            else yield return MissingCousin();
            if(filmFrame>0)yield break;
            yield return Explore(direct);
            yield return TakeNecklace();
            yield return Attack();
            ending=true;elapsed=0;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            if(review)
            {
                Debug.Log("ROOTS finished • Longvek");
                yield return new WaitForSeconds(.5f);
                Application.Quit();
            }
        }
        Vector2 glance;
        void Update()
        {
            elapsed+=Time.deltaTime;
            if(allowGlance && !playing && !inCar && !review && !openingFilm && !ending && Cursor.lockState==CursorLockMode.Locked)
            {
                glance.x=Mathf.Clamp(glance.x+Input.GetAxisRaw("Mouse X")*1.1f,-8,8);
                glance.y=Mathf.Clamp(glance.y-Input.GetAxisRaw("Mouse Y")*1.1f,-5,5);
            }
            else glance=Vector2.zero;
            TickMenu();
            TickMapReveal();
            TickPerformance();
            if(!atVillage && fan)fan.Rotate(V.up,116*Time.deltaTime);
            if(scareFlash>0f)scareFlash=Mathf.MoveTowards(scareFlash,0f,Time.deltaTime*2.8f);
            sound?.Tick(Time.deltaTime);
            TickFootfalls();
            // Hold Space to skip only the current cutscene scene to the next scene (must release Space between skips)
            if(!Input.GetKey(KeyCode.Space)) waitSpaceRelease=false;
            if(CanHoldSkip && !waitSpaceRelease)
            {
                if(Input.GetKey(KeyCode.Space))
                {
                    spaceHold+=Time.deltaTime;
                    if(spaceHold>=HoldSkipSeconds){skip=true;spaceHold=0f;waitSpaceRelease=true;}
                }
                else
                {
                    spaceHold=Mathf.MoveTowards(spaceHold,0f,Time.deltaTime*2.6f);
                }
            }
            else spaceHold=0f;

            treeHold=CanJumpToTree&&Input.GetKey(KeyCode.B)?treeHold+Time.deltaTime:0;
            forestSkipHold=CanSkipForest&&!waitSpaceRelease&&Input.GetKey(KeyCode.Space)?forestSkipHold+Time.deltaTime:0;
            if(Mathf.Max(treeHold,forestSkipHold)>=HoldSkipSeconds)
            {
                waitSpaceRelease=Input.GetKey(KeyCode.Space);
                treeHold=forestSkipHold=0;
                JumpToTree();
                return;
            }

            TickVitals(Time.deltaTime);
            if(ending&&Input.GetKeyDown(KeyCode.Return))
                SceneManager.LoadScene(gameObject.scene.name);
            if(ending&&Input.GetKeyDown(KeyCode.Escape))Application.Quit();
        }
        void OnDestroy()
        {
            SetMapPauseState(false);
            ReleaseHands();ReleaseMapTextures();diaryUI.Dispose();
            if(dotCursor)Destroy(dotCursor);
            foreach(var m in villageMats)if(m)Destroy(m);
            villageMats.Clear();
            if(printTexture)Destroy(printTexture);
            if(printPaper)Destroy(printPaper);
            DisposeSound();
            sound?.Dispose();cast?.Dispose();
            if(grade&&grade.gradeMaterial&&sky)Destroy(grade.gradeMaterial);
            if(sky)Destroy(sky);
        }
        bool atVillage;
        IEnumerator Shot(string name,float seconds,Action<float> move,string voice=null,float still=.5f,bool continuous=false,float postBreath=.38f)
        {
            if(skip)yield break;
            if(openingFilm)Debug.Log($"OPENING_SHOT {filmFrame} {name}");
            if(!continuous)cam.ForceSnapNextFrame();
            Line pendingLine=null;
            ChapterTwoSpeaker pendingRole=default;
            string pendingWho=null;
            float voiceLead=0f;
            if(voice!=null&&lines.TryGetValue(voice,out var l))
            {
                pendingLine=l;
                pendingRole=(ChapterTwoSpeaker)Enum.Parse(typeof(ChapterTwoSpeaker),l.speaker);
                pendingWho=pendingRole switch{
                    ChapterTwoSpeaker.Coworker1=>"Dara", ChapterTwoSpeaker.Coworker2=>"Srey Mom",
                    ChapterTwoSpeaker.TeamLeader=>"Team leader", ChapterTwoSpeaker.Protagonist=>"Opharn",
                    ChapterTwoSpeaker.Ghost=>"Whisper", ChapterTwoSpeaker.Vendor=>"Fruit seller", ChapterTwoSpeaker.Neighbour=>"Neighbour", _=>"Aunt"};
                voiceLead=review ? 0f : 0.18f;
                float voiceSpan=Mathf.Max(story.GetVoiceDuration(l.id)+postBreath,story.GetReadableDuration(l.english,l.id)+(postBreath-.20f));
                seconds=Mathf.Max(seconds,voiceLead+voiceSpan);
            }
            if(review&&!insertActive)seconds=Mathf.Max(.56f,seconds*.23f);
            bool taken=false,spoke=false;
            for(float t=0;t<1;t+=(insertActive?1f/24:Time.deltaTime)/seconds)
            {
                if(skip)break;
                if(pendingLine!=null&&!spoke&&t*seconds>=voiceLead)
                {
                    spoke=true;
                    if(openingFilm)Debug.Log($"OPENING_VOICE {filmFrame} {voice}");
                    story.SetCinematicSubtitle(pendingRole,pendingWho,pendingLine.english,pendingLine.id);
                }
                move(t);
                if(review&&!taken&&t>=still&&!insertActive)
                {
                    taken=true;yield return new WaitForEndOfFrame();
                    cam.CaptureFrameNow(name,true);
                }
                yield return null;
            }
            move(1);
            if(voice!=null)story.ClearCinematicSubtitle();
        }
        void Fx(string clip,float vol=.44f)
        {
            var c=Resources.Load<AudioClip>("Audio/Cinematic/"+clip);
            if(!c) c=Resources.Load<AudioClip>("ChapterOne/Audio/"+clip);
            if(c)effects.PlayOneShot(c,vol);
        }
        void ScarePulse(string clipName,float vol=.62f,float flash=.22f)
        {
            var c=Resources.Load<AudioClip>("Audio/Cinematic/"+clipName);
            if(!c) c=Resources.Load<AudioClip>("ChapterOne/Audio/"+clipName);
            if(c&&scareSrc)scareSrc.PlayOneShot(c,vol);
            scareFlash=Mathf.Max(scareFlash,flash);
        }
        GUIStyle label;
        void Text(string value,float y,int size,Color color)
        {
            label??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            label.fontSize=Mathf.RoundToInt(size*Mathf.Clamp(Screen.height/850f,.76f,2));
            var r=new Rect(0,Screen.height*y,Screen.width,label.fontSize*1.64f);
            label.normal.textColor=Color.black;GUI.Label(r,value,label);
            r.y-=1;label.normal.textColor=color;GUI.Label(r,value,label);
        }
        void OnGUI()
        {
            GUI.depth=50;
            float w=Screen.width,h=Screen.height;
            if(!playing)
            {
                GUI.DrawTexture(new Rect(0,0,w,h*.071f),Texture2D.blackTexture);
                GUI.DrawTexture(new Rect(0,h*.929f,w,h*.071f),Texture2D.blackTexture);
            }
            if(scareFlash>0.01f)
            {
                GUI.color=new Color(.18f,.02f,.02f,scareFlash);
                GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            if(fade>0)
            {
                GUI.color=new Color(0,0,0,fade);GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.blackTexture);GUI.color=Color.white;
            }
            Color gold=new Color(1,.85f,.56f);
            if(!playing&&atVillage&&health<1&&!ending&&fade<.9f)DrawVitals();
            if(ending)
            {
                GUI.color=new Color(1,1,1,Ease(elapsed/2));
                Text("T H A T    N I G H T",.29f,44,new Color(.81f,.19f,.14f));
                Text("C H A P T E R    3",.45f,19,gold);
                Text("LONGVEK  –  THE PAST",.516f,34,Color.white);
                if(elapsed>3)Text("ENTER   Replay chapter       /       ESC   Quit",.85f,15,Color.gray);
                GUI.color=Color.white;
            }
            else if(panel!=Panel.None)DrawPanel();
            else if(diaryUI.IsOpen)
            {
                diaryUI.DrawGUI();
            }
            else if(playing)
            {
                DrawInvestigation(gold);
            }
            else if(!atVillage || inCar)
            {
                if(typing && !TypeHeld)
                {
                    var icon=openIcon;
                    if(icon)
                    {
                        float size=Mathf.Clamp(h*.026f,18f,26f);
                        GUI.DrawTexture(new Rect((w-size)/2,(h-size)/2,size,size),icon);
                    }
                }
                if(!string.IsNullOrEmpty(taskHint)) Text(taskHint,.937f,17,gold);
            }
            if(CanJumpToTree&&fade<.92f&&(playing&&!inForest||treeHold>0))
            {
                var hint=new Rect(18,h-104,164,24);
                Fill(hint,new Color(.02f,.025f,.03f,.72f));
                GUI.Label(hint,"    Hold B   /   Big Tree");
                Fill(new Rect(hint.x,hint.yMax-2,hint.width*treeHold/HoldSkipSeconds,2),gold);
            }
            if(CanHoldSkip && fade<.92f && (atVillage || spaceHold>0))
            {
                CircleSkipUI.Draw(w-224f,h-56f,Mathf.Clamp01(spaceHold/HoldSkipSeconds),"Hold Space: Skip Scene");
            }
            else if(CanSkipForest && fade<.92f)
            {
                CircleSkipUI.Draw(w-232f,h-56f,Mathf.Clamp01(forestSkipHold/HoldSkipSeconds),"Hold Space: Big Tree");
            }
        }
    }
}
