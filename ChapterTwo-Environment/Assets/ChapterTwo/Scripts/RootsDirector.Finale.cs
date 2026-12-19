using System.Collections;
using System.Collections.Generic;
using ThatNight.ChapterOne;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        Transform Target(string name,V pos)
        {
            var t=new GameObject(name).transform;
            t.SetParent(transform);t.position=pos;return t;
        }

        V standingEye,forward;
        float cinematicBeam=1;

        static float LightDip(float time,float start,float width)
        {
            float t=(time-start)/width;
            return Ramp(t,0,.32f)*(1-Ramp(t,.55f,1));
        }

        // Upgrade VeiledWoman materials so she looks like a genuinely terrifying, realistic pale human figure
        // with wet jet-black tangled hair concealing her face and dark antique Longvek funeral silk.
        static List<Material> StyleTerrifyingGhost(GameObject woman)
        {
            var created=new List<Material>();
            foreach(var r in woman.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                var orig=r.sharedMaterials;
                var next=new Material[orig.Length];
                for(int i=0;i<orig.Length;i++)
                {
                    if(!orig[i])continue;
                    var m=new Material(orig[i]);
                    string mn=orig[i].name.ToLowerInvariant();
                    if(mn.Contains("hair"))
                    {
                        // Thick wet jet-black tangled Cambodian hair concealing face (higher alpha cutoff removes stray card streaks)
                        m.color=new Color(.018f,.020f,.026f,1f);
                        if(m.HasProperty("_Cutoff"))m.SetFloat("_Cutoff",.58f);
                        m.SetFloat("_Glossiness",.24f);
                        m.SetFloat("_Metallic",.02f);
                    }
                    else if(mn.Contains("body")||mn.Contains("head")||mn.Contains("skin"))
                    {
                        // Counter-tint warm skin texture into authentic desaturated bloodless corpse-pale human skin
                        m.color=new Color(.46f,.68f,.84f,1f);
                        m.SetFloat("_Glossiness",.14f);
                        m.SetFloat("_Metallic",0f);
                    }
                    else if(mn.Contains("chest")||mn.Contains("sbai"))
                    {
                        // Aged decayed dark crimson-charcoal Longvek ceremonial chest wrap
                        m.color=new Color(.18f,.065f,.075f,1f);
                        m.SetFloat("_Glossiness",.10f);
                    }
                    else
                    {
                        // Dark damp weathered antique funeral Sampot skirt
                        m.color=new Color(.085f,.082f,.095f,1f);
                        m.SetFloat("_Glossiness",.09f);
                    }
                    m.DisableKeyword("_EMISSION");
                    created.Add(m);
                    next[i]=m;
                }
                r.sharedMaterials=next;
            }
            return created;
        }

        // Part 1: Realistic human discovery of Bopha's necklace + sharp instinctive recoil & defensive flashlight scan
        IEnumerator Discovery()
        {
            allowGlance=false;
            playing=false;
            bool hadLight=player.FlashlightOn;
            player.DisableControl();

            fade=0;
            V mark=jewel.position;
            clasp=jewel.TransformPoint(0,.008f,.105f);
            chainRest=jewel.rotation;
            V start=view.transform.position;
            V facing=view.transform.forward;
            forward=V.ProjectOnPlane(mark-start,V.up).normalized;
            if(forward.sqrMagnitude<.1f)forward=V.forward;
            V right=V.Cross(V.up,forward).normalized;

            standingEye=mark-forward*1.12f+V.up*1.58f;
            V crouchEye=mark-forward*.40f+V.up*.525f;
            V recoilEye=standingEye-forward*1.25f+right*.22f; // Realistic 1.25m backward defensive step!

            player.SetFlashlight(true);

            // 1. Crouch down carefully, aiming flashlight at the glint in the roots
            yield return Shot("45_NecklaceGlint",2.2f,t=>{
                float u=Ease(t);
                V eye=V.Lerp(start,crouchEye,u)+new V(0f,-Mathf.Sin(u*Mathf.PI)*.04f,0f);
                Look(eye,eye+V.Slerp(facing,(mark-eye).normalized,Ease(t*1.8f)),23);
            },"CH2_New_08");

            // 2. Brush leaves and damp earth off Bopha's gold lotus necklace
            Fx("BedsheetRustle",.42f);
            var earth=cover.position;
            brushing=true;
            yield return Shot("46_BrushLeaves",2.1f,t=>{
                reachAmount=Ramp(t,0,.32f)*(1-Ramp(t,.67f,1));
                cover.position=earth+new V(.27f,-.052f,-.05f)*Ramp(t,.31f,.71f);
                V eye=crouchEye+new V(0f,Mathf.Sin(t*4f)*.008f,0f);
                Look(eye,mark,24);
            });
            brushing=false;
            yield return Shot("47_NecklaceCloseup",1.15f,t=>Look(crouchEye,mark,24+5*Ease(t)));

            // 3. Fingers reach toward necklace -> sudden dead silence, wind gust & ghost whisper right behind his neck!
            yield return Shot("48_FirstReach",1.0f,t=>{reachAmount=.96f*Ease(t);Look(crouchEye,mark,29);},null,.84f);
            sound.SilenceAll();effects.Stop();
            var rest=new V[leaves.Length];
            var leafRot=new Quaternion[leaves.Length];
            for(int i=0;i<leaves.Length;i++){rest[i]=leaves[i].position;leafRot[i]=leaves[i].localRotation;}
            cam.TriggerImpulse(.024f,2.5f);

            // REAL HUMAN REACTION: Violent flinch, scramble rapidly to feet stepping BACK 1.25m, whip flashlight around!
            yield return Shot("49_GhostWarning",2.35f,t=>{
                reachAmount=.96f*(1-Ease(t*7));
                for(int i=0;i<leaves.Length;i++)
                {
                    float u=Mathf.Clamp01(t*1.5f-(i%9)*.045f);
                    float k=Mathf.Sin(u*Mathf.PI);
                    leaves[i].position=rest[i]+new V(k*Mathf.Sin(i+u*6),k*(.48f+i%6*.22f),u*.95f);
                    leaves[i].localRotation=leafRot[i]*Quaternion.Euler(k*160*Mathf.Cos(u*7+i),u*360,k*65);
                }
                float scramble=Ease(t*1.75f);
                float jolt=Mathf.Sin(t*22f)*0.015f*(1f-t);
                V eye=V.Lerp(crouchEye,recoilEye,scramble)+new V(jolt,Mathf.Sin(scramble*Mathf.PI)*.09f,0f);
                // Raise the gaze out of the crouch before turning to follow the sound.
                float lift=Ramp(t,0,.23f);
                V gaze=V.Slerp((mark-crouchEye).normalized,forward,lift);
                V scanDir=Quaternion.AngleAxis(-118f*Ramp(t,.045f,.67f),V.up)*gaze;
                Look(eye,eye+scanDir*Mathf.Lerp(.66f,4,lift),Mathf.Lerp(29,21,lift),-3.5f*Mathf.Sin(t*Mathf.PI));
            },"CH2_New_09A");

            // 4. Panicked realistic flashlight sweep scanning dark trunks behind -> right -> left
            sound.PlayWeddingEerieWind(.26f);
            yield return Shot("50_TurnLookBack",1.35f,t=>{
                float u=Ease(t);
                float sweepAngle=Mathf.Lerp(-118f,-215f,u);
                V breath=new V(0f,Mathf.Sin(t*10f)*.009f,0f);
                Look(recoilEye+breath,recoilEye+Quaternion.AngleAxis(sweepAngle,V.up)*forward*5f,21,Mathf.Sin(t*6f)*1.4f);
            });
            yield return Shot("51_EmptyForest",2.65f,t=>{
                float u=Ease(t);
                float sweepAngle=Mathf.Lerp(-215f,-155f,u);
                V breath=new V(0f,Mathf.Sin(t*9f)*.007f,0f);
                Look(recoilEye+breath,recoilEye+Quaternion.Euler(0f,sweepAngle,0f)*forward*5f,21);
            },"CH2_New_09B");

            sound.SetDreadDrone(.28f);
            skip=false;fade=0f;
            warned=true;inspecting=false;playing=true;
            cam.Restore();cam.SetGrade(.32f,-.14f,.94f);
            view.nearClipPlane=.035f;view.fieldOfView=63;
            // Place player at the exact spot he backed up to so spatial continuity feels 100% real!
            player.EnableAt(recoilEye-V.up*ChapterTwoFirstPersonController.EyeHeight,view.transform.rotation,hadLight);
        }

        // Part 2: Cautious human retrieval — glances nervously over shoulder before quickly snatching Bopha's necklace
        IEnumerator TakeNecklace()
        {
            allowGlance=false;
            V start=view.transform.position;
            fade=0;
            V mark=jewel.position;
            clasp=jewel.TransformPoint(0,.008f,.105f);
            chainRest=jewel.rotation;
            V facing=view.transform.forward;
            forward=V.ProjectOnPlane(mark-start,V.up).normalized;
            if(forward.sqrMagnitude<.1f)forward=V.forward;

            standingEye=mark-forward*1.12f+V.up*1.58f;
            V low=mark-forward*.39f+V.up*.51f;
            player.SetFlashlight(true);

            // Nervous glance left/behind before crouching down to grab the evidence quickly
            yield return Shot("52_SecondGrab",3.0f,t=>{
                if(t<0.24f)
                {
                    float g=Ease(t/0.24f);
                    V lookCheck=V.Slerp(facing,Quaternion.Euler(0,-65f,0)*forward,Mathf.Sin(g*Mathf.PI));
                    Look(start,start+lookCheck*4f,22);
                }
                else
                {
                    float k=(t-0.24f)/0.76f;
                    float down=Ease(k*2.3f);
                    float rise=Ease((k-.62f)/.38f);
                    V eye=V.Lerp(V.Lerp(start,low,down),standingEye,rise);
                    reachAmount=Ramp(k,.17f,.445f)*(1-Ramp(k,.84f,1));
                    if(k>=.46f)necklaceHeld=true;
                    liftChain=Ramp(k,.46f,.66f);
                    V dir=V.Slerp(facing,(mark-eye).normalized,Ease(k*3f));
                    Look(eye,eye+V.Slerp(dir,forward,rise),22);
                }
            },null,.72f);
            story.ClearCinematicSubtitle();
            skip=false;
        }

        AudioClip FadingBreath()
        {
            const int hz=22050;
            var clip=AudioClip.Create("Panicked breath",hz*6,1,hz,false);
            var samples=new float[clip.samples];
            var random=new System.Random(711);
            float low=0,high=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)hz;
                float noise=(float)random.NextDouble()*2-1;
                low+=.052f*(noise-low);high+=.285f*(noise-high);
                float pulse=Mathf.Pow(Mathf.Abs(Mathf.Sin(5.2f*t-.28f*t*t)),2);
                samples[i]=(.69f*(high-low)*pulse+.25f*Mathf.Sin(t*343)*Mathf.Exp(-t*5))*(1-t/6);
            }
            clip.SetData(samples,0);return clip;
        }

        // Part 3: Realistic human panic, flickering flashlight, real terrifying VeiledWoman ghost stalking,
        // stumbling backward over a gnarled root onto the forest floor, towering loom & visceral lunge!
        IEnumerator Attack()
        {
            allowGlance=false;
            reachAmount=0;
            V right=V.Cross(V.up,forward).normalized;
            V feet=standingEye-V.up*1.58f;

            // Spawn the hi-poly 81-bone VeiledWoman driven by Chapter 1's real horror ShadowGhostWoman animator!
            var woman=Instantiate(Resources.Load<GameObject>("ChapterTwo/Prefabs/VeiledWoman"));
            woman.transform.localScale=V.one*1.04f;
            var ghostMats=StyleTerrifyingGhost(woman);

            var shadowGhost=woman.AddComponent<ShadowGhostWoman>();
            shadowGhost.modelRoot=woman.transform;
            shadowGhost.concealFaceInChapterOne=true;
            shadowGhost.useCachedRestArms=true;
            shadowGhost.neckCrackClip=Resources.Load<AudioClip>("ChapterOne/Audio/NeckCrack");
            shadowGhost.screamClip=Resources.Load<AudioClip>("Audio/Cinematic/Scream") ?? Resources.Load<AudioClip>("ChapterOne/Audio/Scream");
            shadowGhost.CacheBones();

            // Place the Veiled Woman 3.8m behind Opharn beneath the towering dark roots
            V ghostStart=feet-forward*3.85f;
            float groundY=SiteLayout.HillHeight(ghostStart.x,ghostStart.z);
            ghostStart.y=Mathf.Min(feet.y,groundY);
            woman.transform.SetPositionAndRotation(ghostStart,Quaternion.LookRotation(forward));

            // Dramatic horror rim silhouette light behind the ghost + low moonlight scatter (zero cartoonish blue glow!)
            var rim=Practical(ghostStart-forward*1.15f+V.up*2.25f+right*.55f,new Color(.52f,.64f,.82f),1.35f,5.2f);
            var keyFlash=Practical(standingEye-forward*.35f,new Color(1f,.94f,.82f),1.6f,9.5f);
            foreach(var lamp in glade.GetComponentsInChildren<Light>())lamp.intensity*=.22f;
            rim.renderMode=LightRenderMode.ForcePixel;
            keyFlash.renderMode=LightRenderMode.ForcePixel;

            var filter=effects.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency=11000;
            var breath=FadingBreath();
            sound.SetDreadDrone(.65f);
            float initialHealth=health;

            // The necklace stays in the fist through the fall.
            necklaceHeld=true;liftChain=1;

            // 1. Sudden rustle behind + flashlight starts flickering wildly -> Opharn whips around defensively!
            player.SetFlashlight(true);
            Fx("BedsheetRustle",.75f);
            shadowGhost.SetState(GhostAnimState.AngryTurnAndNeckCircle,standingEye);

            yield return Shot("53A_WhipAround",1.55f,t=>{
                float u=Ease(t);
                // Short irregular voltage drops keep the silhouette readable.
                cinematicBeam=1-.65f*LightDip(t,.05f,.23f)-.74f*LightDip(t,.52f,.20f);
                keyFlash.intensity=1.45f*cinematicBeam;
                keyFlash.transform.position=standingEye;

                V dir=Quaternion.Euler(0f,-180f*Ease(t*1.25f),0f)*forward;
                V eye=standingEye+new V(Mathf.Sin(t*22f)*.012f,Mathf.Sin(t*14f)*.010f,0f);
                Look(eye,eye+dir*4f-V.up*.12f,20,-3f*Mathf.Sin(u*Mathf.PI));
            },null,.85f);

            // 2. REAL HUMAN REACTION: Opharn sees the Veiled Woman stalking toward him -> stumbles backward in panic!
            V stumbleEnd=standingEye+forward*1.55f-right*.25f;
            shadowGhost.SetState(GhostAnimState.ScaryWalk,stumbleEnd);
            effects.PlayOneShot(breath,.85f);
            cam.TriggerImpulse(.026f,2.5f);

            yield return Shot("53_StumbleBack",2.75f,t=>{
                float u=Ease(t);
                cinematicBeam=1-.59f*LightDip(t,.12f,.17f)-.72f*LightDip(t,.46f,.21f)-.79f*Ramp(t,.76f,1);
                keyFlash.intensity=1.45f*cinematicBeam;

                // Panicked uneven backward steps (real human stumble gait!)
                guard=.70f*Ramp(t,.06f,.24f)*(1-Ramp(t,.68f,.99f));
                float stepBounce=Mathf.Abs(Mathf.Sin(t*Mathf.PI*5f))*.055f;
                float sway=Mathf.Sin(t*Mathf.PI*5f)*.085f;
                V eye=V.Lerp(standingEye,stumbleEnd,u)+right*sway+V.up*(stepBounce-.06f*u);
                keyFlash.transform.position=eye;
                shadowGhost.UpdateStalkTarget(eye,1.45f);

                V ghostHead=shadowGhost.GetHeadWorldPosition();
                rim.transform.position=woman.transform.position-forward*.95f+V.up*2.15f;
                Look(eye,ghostHead-V.up*.16f,19,sway*34f+Mathf.Sin(t*26f)*1.4f);
                health=initialHealth*(1f-.22f*u);
            },"CH2_New_10A",.76f);

            // 3. Heel catches a gnarled tree root -> realistic TRIP & FALL BACKWARD onto the forest floor!
            V groundEye=stumbleEnd+forward*.62f-V.up*1.26f;
            Fx("BedsheetRustle",.92f);
            bool struckGround=false;
            cinematicBeam=1;
            shadowGhost.SetState(GhostAnimState.ThreatenLoom,groundEye);

            yield return Shot("54_TripAndLoom",3.15f,t=>{
                float fall=Ease(Mathf.Clamp01(t/0.34f));
                V eye=V.Lerp(stumbleEnd,groundEye,fall);
                guard=Ramp(t,0,.19f)*(1-Ramp(t,.25f,.49f))+.82f*Ramp(t,.63f,.94f);
                if(!struckGround&&t>=.31f)
                {
                    struckGround=true;
                    cam.TriggerImpulse(.036f,3.1f);
                    if(doorStop)effects.PlayOneShot(doorStop,.78f);
                }
                // Keep ghost stalking tightly right up above his fallen body so she looms terrifyingly overhead!
                V loomPos=V.Lerp(woman.transform.position,groundEye-forward*1.49f,1-Mathf.Exp(-2.1f*Time.deltaTime));
                loomPos.y=feet.y;
                woman.transform.position=loomPos;
                rim.transform.position=loomPos-forward*.85f+V.up*2.1f;
                rim.intensity=2.05f+.18f*Mathf.Sin(t*22f);

                // Dropped flashlight rolls on the dirt casting eerie flickering low upward light on her dark veil & pale hands
                float dyingLight=(1-Ramp(t,.38f,.8f))*(1-.72f*LightDip(t,.19f,.16f));
                player.SetFlashlight(false);
                keyFlash.enabled=true;
                keyFlash.color=Color.Lerp(new Color(1,.94f,.82f),new Color(.66f,.78f,.98f),fall);
                keyFlash.transform.position=groundEye+right*.48f-V.up*.18f;
                keyFlash.intensity=1.15f+.65f*dyingLight;

                V ghostHead=shadowGhost.GetHeadWorldPosition();
                float roll=Mathf.Lerp(0f,-24f,fall)+Mathf.Sin(t*14f)*1.6f;
                Look(eye,ghostHead-V.up*.10f,19,roll);
                health=initialHealth*(.78f-.45f*Ease(t));
            },"CH2_New_10B",.77f);

            // 4. Final terrifying lunge straight down at Opharn on the forest floor!
            sound.StopAmbience();sound.SetDreadDrone(.14f);
            player.SetFlashlight(false);
            keyFlash.intensity=.94f;
            ScarePulse("Scream",.68f,.28f);
            cam.TriggerImpulse(.048f,4.2f);
            shadowGhost.SetState(GhostAnimState.FlyingNeckGrab,groundEye-forward*.94f);
            V lastGaze=view.transform.forward;

            yield return Shot("55_Collapse",2.45f,t=>{
                float u=Ease(t);
                V eye=groundEye+new V(Mathf.Sin(t*32f)*.018f*(1f-u),-.08f*u,0f);
                V ghostHead=shadowGhost.GetHeadWorldPosition();
                guard=.82f*(1-Ramp(t,.11f,.36f));
                V gaze=ghostHead-eye;
                if(gaze.sqrMagnitude>.38f&&V.Dot(gaze,-forward)>.3f)lastGaze=gaze.normalized;
                Look(eye,eye+V.Slerp(lastGaze,V.up,Ramp(t,.22f,.72f)*.74f),18,-24f-29f*u);
                fade=Ramp(t,.18f,.43f);
                grade.bokehStrength=u*.58f;grade.focusDist=.52f;grade.focusRange=.34f;
                filter.cutoffFrequency=Mathf.Lerp(6500,340,u);
                health=initialHealth*.33f*(1f-u);
            },null,.12f);
            woman.SetActive(false);
            keyFlash.enabled=false;rim.enabled=false;

            // 5. Final fading glimpse of Bopha's golden necklace still clutched tightly in Opharn's trembling hand
            finalGrip=true;reachAmount=1;
            var glint=Practical(view.transform.TransformPoint(-.11f,.17f,.21f),new Color(.92f,.82f,.64f),.42f,1.6f);
            glint.renderMode=LightRenderMode.ForcePixel;
            yield return Shot("55B_LastGrip",3.4f,t=>{
                grade.focusDist=.46f;grade.bokehStrength=.35f;
                fade=1-Ramp(t,0,.18f)+Ramp(t,.51f,1);
                glint.intensity=1.32f*(1-fade);
            },null,.34f);

            Show(reach,false);
            Destroy(woman);
            if(rim)Destroy(rim.gameObject);
            if(keyFlash)Destroy(keyFlash.gameObject);
            if(glint)Destroy(glint.gameObject);
            foreach(var m in ghostMats)if(m)Destroy(m);
            finalGrip=necklaceHeld=false;reachAmount=0;
            effects.Stop();Destroy(breath);sound.SilenceAll();fade=1;

            yield return Shot("56_Darkness",3.2f,t=>{
                view.clearFlags=CameraClearFlags.SolidColor;
                view.backgroundColor=Color.black;
                view.cullingMask=0;
            },"CH2_New_11");
            story.ClearCinematicSubtitle();
            skip=false;
            yield return new WaitForSeconds(review?.1f:1.65f);
        }
    }
}
