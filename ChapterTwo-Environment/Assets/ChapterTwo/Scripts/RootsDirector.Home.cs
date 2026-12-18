using System.Collections;
using static ThatNight.ChapterTwo.VillageMotorbike;
using UnityEngine;
using V=UnityEngine.Vector3;
using Mode=ThatNight.ChapterTwo.Ch2AnimMode;
using Mood=ThatNight.ChapterTwo.Ch2Emotion;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        Light Practical(V position,Color color,float intensity,float radius)
        {
            var light=Target("Practical",position).gameObject.AddComponent<Light>();
            light.range=radius;light.color=color;light.intensity=intensity;
            return light;
        }

        static readonly V VillageCentre=new(2100,0,0);
        static V AuntSpot=>VillageCentre+new V(0.2f,.015f,5.6f);
        Transform village;
        bool metAunt,visiting;

        /// <summary>
        /// Builds Aunt's isolated Cambodian wooden stilt house standing alone in a dark forest clearing,
        /// surrounded on all sides by dense jungle trees, tropical undergrowth, and a narrow dirt forest path.
        /// </summary>
        void PrepareNeighbour()
        {
            village=Target("Svay Chrum / Aunt's isolated forest house",VillageCentre);
            Transform Solid(string name,V centre,V size,Material mat)
            {
                var t=Node(village,name,centre);
                Box(t,V.zero,size,mat);
                t.gameObject.AddComponent<BoxCollider>().size=size;
                return t;
            }
            var soilMat=road.Find("Lawn").GetComponent<Renderer>().sharedMaterial;
            var house=road.Find("Family house");
            var wood=screen.parent.Find("Writing surface").GetComponent<Renderer>().sharedMaterial;
            var forestMat=new Material(soilMat){color=new Color(0.18f,0.24f,0.16f)};

            // Broad forest floor clearing + subtle worn dirt footpath from car to Aunt's lone porch
            Solid("Forest clearing ground",new V(0,-.105f,4f),new V(150,.2f,150),forestMat);
            for(int i=0;i<10;i++)
            {
                float pz=-11f+i*2.1f;
                float px=Mathf.Sin(i*0.55f)*0.55f;
                Box(village,new V(px,.008f,pz),new V(2.4f+0.25f*Mathf.Sin(i),.016f,2.35f),soilMat);
            }

            // ONE isolated Cambodian stilt house standing completely alone in the forest clearing
            var home=Instantiate(house,village);
            home.name="Auntie's lone forest house";
            home.localPosition=new V(0.8f,0f,14.8f);
            home.localRotation=Quaternion.Euler(0f,-4f,0f);
            home.localScale=V.one*0.80f;
            var wall=home.gameObject.AddComponent<BoxCollider>();
            wall.size=new V(14f,6f,11.5f);wall.center=V.up*3f;

            // Warm interior lamp glow spilling softly through Aunt's wooden shutters
            var houseGlow=Practical(home.position+new V(0.4f,3.1f,-3.6f),new Color(1f,.62f,.28f),1.7f,9.5f);
            houseGlow.transform.SetParent(village,true);

            // Rustic wooden lantern post beside the dirt path entrance to her lone porch
            Box(village,new V(-2.3f,1.25f,4.4f),new V(.11f,2.5f,.11f),wood);
            Box(village,new V(-1.95f,2.38f,4.4f),new V(.72f,.08f,.08f),wood);

            // Dense 360-degree Cambodian jungle forest enclosing the isolated house clearing
            var treeTpl=road.Find("Orchard");
            var shrubTpl=road.Find("Hibiscus");
            var rng=new System.Random(20069);
            float NextR(float lo,float hi)=>lo+(hi-lo)*(float)rng.NextDouble();

            if(treeTpl)
            {
                // Inner clearing perimeter ring + deeper dense jungle canopy rings
                for(int ring=0;ring<3;ring++)
                {
                    int count=ring==0?24:ring==1?28:30;
                    float minRad=ring==0?13.5f:ring==1?23f:35f;
                    float maxRad=ring==0?19.5f:ring==1?32f:52f;
                    for(int i=0;i<count;i++)
                    {
                        float ang=(i/(float)count)*Mathf.PI*2f+NextR(-0.14f,0.14f);
                        float rad=NextR(minRad,maxRad);
                        float tx=Mathf.Cos(ang)*rad;
                        float tz=6f+Mathf.Sin(ang)*rad;

                        // Keep the lone house footprint and the narrow south forest car track clear
                        if(Mathf.Abs(tx-0.8f)<9.5f && tz>6.5f && tz<23.5f)continue;
                        if(Mathf.Abs(tx)<5.2f && tz>-19f && tz<9f)continue;

                        var t=Instantiate(treeTpl,village);
                        t.name="Forest jungle tree";
                        t.localPosition=new V(tx,0f,tz);
                        t.localRotation=Quaternion.Euler(0f,NextR(0f,360f),0f);
                        float sc=NextR(0.85f,1.55f)*(ring==2?1.2f:1.0f);
                        t.localScale=treeTpl.localScale*sc;
                    }
                }
                // Flanking jungle trees framing the narrow dirt approach road behind the sedan
                for(int i=0;i<10;i++)
                {
                    int s=i%2==0?-1:1;
                    float tx=s*NextR(5.8f,10.5f);
                    float tz=-15f+(i/2)*4.6f+NextR(-1.2f,1.2f);
                    var t=Instantiate(treeTpl,village);
                    t.name="Trail canopy tree";
                    t.localPosition=new V(tx,0f,tz);
                    t.localRotation=Quaternion.Euler(0f,NextR(0f,360f),0f);
                    t.localScale=treeTpl.localScale*NextR(0.9f,1.35f);
                }
            }

            if(shrubTpl)
            {
                for(int i=0;i<44;i++)
                {
                    float ang=NextR(0f,Mathf.PI*2f);
                    float rad=NextR(9.5f,26f);
                    float sx=Mathf.Cos(ang)*rad;
                    float sz=5f+Mathf.Sin(ang)*rad;
                    if(Mathf.Abs(sx)<3.4f && sz>-14f && sz<8f)continue;
                    if(Mathf.Abs(sx-0.8f)<7.5f && sz>9f && sz<21f)continue;
                    var bush=Instantiate(shrubTpl,village);
                    bush.name="Forest undergrowth";
                    bush.localPosition=new V(sx,0f,sz);
                    bush.localRotation=Quaternion.Euler(0f,NextR(0f,360f),0f);
                    bush.localScale=shrubTpl.localScale*NextR(0.85f,1.65f);
                }
            }

            // Warm porch lantern lighting contrasting with cool blue forest moonlight
            var postLamp=Practical(VillageCentre+new V(-1.62f,2.28f,4.4f),new Color(1f,.66f,.30f),2.1f,10f);
            postLamp.transform.SetParent(village,true);
            var porchLantern=Practical(AuntSpot+new V(1.1f,2.35f,2.4f),new Color(1f,.58f,.25f),2.7f,11f);
            porchLantern.transform.SetParent(village,true);
            var forestMoon=Practical(VillageCentre+new V(-8f,12f,-4f),new Color(.42f,.58f,.92f),1.15f,36f);
            forestMoon.transform.SetParent(village,true);
            Show(village,false);
        }

        /// <summary>
        /// Non-playable opening cutscene: Opharn arrives at Aunt's isolated forest house,
        /// walks in first-person POV along the forest path to meet Aunt (wearing her traditional Sampot),
        /// and walks slowly beside her while they talk before heading to Bopha's wedding hill.
        /// Every dialogue line can be skipped with Space.
        /// </summary>
        IEnumerator VillageVisit()
        {
            bool skipped=skip;
            skip=false;atVillage=true;visiting=true;playing=false;fade=1;
            story.ClearCinematicSubtitle();sound.SilenceAll();
            player.DisableControl();
            cast.HideAllOfficeCast();Show(man.transform,false);
            Show(office,false);Show(road,false);Show(yard,false);
            Show(village,true);Show(sedan,true);
            SetDay(.055f);RenderSettings.fogDensity=.026f;
            cam.Restore();cam.SetGrade(.14f,-.09f,1.26f);view.nearClipPlane=.035f;
            sedan.SetPositionAndRotation(VillageCentre+new V(1.55f,.01f,-10.2f),Quaternion.Euler(0f,-6f,0f));
            foreach(var light in sedan.GetComponentsInChildren<Light>(true))light.enabled=true;

            var aunt=cast.AuntMother;
            Show(aunt.transform,true);
            V auntStart=AuntSpot+new V(0.6f,0f,0.6f);
            V auntWalkEnd=AuntSpot+new V(-1.9f,0f,2.4f);
            Place(aunt,auntStart,186f,Mode.StandingConverse,Mood.Worried);
            aunt.lookWorldPos=VillageCentre+new V(-0.5f,1.5f,-6f);

            sound.PlayWeddingEerieWind(.22f);
            sound.PlayMysteryScore(.11f);
            surface=Surface.Dirt;
            elapsed=0;

            float stepClock=0f;
            void StepAudio(float pace)
            {
                stepClock+=Time.deltaTime*pace;
                if(stepClock>=1f)
                {
                    stepClock-=1f;
                    shoeIndex=(shoeIndex+1)%4;
                    var clip=shoes[(int)Surface.Dirt,shoeIndex];
                    if(clip && steps)
                    {
                        steps.pitch=0.96f+0.07f*Mathf.Sin(Time.time*13f);
                        steps.panStereo=shoeIndex%2==0?-.08f:.08f;
                        steps.PlayOneShot(clip,story.IsVoiceAudioPlaying?0.36f:0.58f);
                    }
                }
            }

            V walkFrom=VillageCentre+new V(-0.75f,1.62f,-7.6f);
            V walkMeet=auntStart+new V(-0.35f,1.62f,-2.35f);
            V walkTogetherEnd=auntWalkEnd+new V(-0.15f,1.62f,-2.05f);

            // 1. Opening non-playable POV walk through the forest clearing up to Aunt's lone house
            if(!skipped)
            {
                yield return Shot("26I_ForestApproach",4.4f,t=>{
                    float u=Ease(t);
                    fade=1f-Ease(t*3.2f);
                    float bobY=Mathf.Sin(t*Mathf.PI*12f)*0.022f*(1f-Ease((t-0.84f)/0.16f));
                    float swayX=Mathf.Cos(t*Mathf.PI*6f)*0.014f*(1f-Ease((t-0.84f)/0.16f));
                    V eye=V.Lerp(walkFrom,walkMeet,u)+new V(swayX,bobY,0f);
                    V look=V.Lerp(VillageCentre+new V(0.5f,2.3f,12f),Head(aunt)-V.up*.10f,Ease((t-0.25f)/0.75f));
                    aunt.lookWorldPos=eye;
                    Look(eye,look,24f,swayX*-18f);
                    if(t<0.90f)StepAudio(2.05f);
                },null,0.55f);

                // 2. Aunt greets Opharn (MC_Porch1) as she steps slightly forward toward him
                aunt.emotion=Mood.Worried;
                yield return Shot("MC_Porch1",3.6f,t=>{
                    V eye=walkMeet+new V(0f,Mathf.Sin(t*2.4f)*0.005f,0f);
                    aunt.lookWorldPos=eye;
                    aunt.transform.rotation=Quaternion.LookRotation(V.ProjectOnPlane(eye-aunt.transform.position,V.up));
                    Look(eye,Head(aunt)-V.up*.10f,28f);
                },"MC_Porch1");

                // 3. Walk slowly alongside Aunt across her lone forest yard as they talk (MC_Porch2 & MC_Porch3)
                aunt.mode=Mode.WalkNatural;
                aunt.PrimeWalk(0.75f);
                V midAunt=V.Lerp(auntStart,auntWalkEnd,0.52f);
                V midEye=V.Lerp(walkMeet,walkTogetherEnd,0.52f);
                yield return Shot("MC_Porch2",3.6f,t=>{
                    float u=Ease(t);
                    V aPos=V.Lerp(auntStart,midAunt,u);
                    aunt.transform.position=aPos;
                    V dir=V.ProjectOnPlane(auntWalkEnd-auntStart,V.up);
                    if(dir.sqrMagnitude>.001f)aunt.transform.rotation=Quaternion.Slerp(aunt.transform.rotation,Quaternion.LookRotation(dir),Time.deltaTime*4f);
                    float bobY=Mathf.Sin(t*Mathf.PI*8f)*0.018f;
                    V eye=V.Lerp(walkMeet,midEye,u)+new V(0f,bobY,0f);
                    aunt.lookWorldPos=eye;
                    Look(eye,Head(aunt)-V.up*.09f,26f);
                    StepAudio(1.45f);
                },"MC_Porch2");

                aunt.emotion=Mood.Shocked;
                yield return Shot("MC_Porch3",4.8f,t=>{
                    float u=Ease(t);
                    V aPos=V.Lerp(midAunt,auntWalkEnd,u);
                    aunt.transform.position=aPos;
                    bool stopped=t>0.72f;
                    if(stopped && aunt.mode!=Mode.StandingConverse)aunt.mode=Mode.StandingConverse;
                    V faceDir=V.ProjectOnPlane((stopped?walkTogetherEnd:auntWalkEnd)-aPos,V.up);
                    if(faceDir.sqrMagnitude>.001f)aunt.transform.rotation=Quaternion.Slerp(aunt.transform.rotation,Quaternion.LookRotation(faceDir),Time.deltaTime*4f);
                    float bobY=stopped?Mathf.Sin(t*2.4f)*0.004f:Mathf.Sin(t*Mathf.PI*7f)*0.016f;
                    V eye=V.Lerp(midEye,walkTogetherEnd,u)+new V(0f,bobY,0f);
                    aunt.lookWorldPos=eye;
                    Look(eye,Head(aunt)-V.up*.10f,27f);
                    if(!stopped)StepAudio(1.35f);
                },"MC_Porch3",0.78f);

                // 4. Aunt tells Opharn about Bopha's letter tied to the wedding tent post (MC_Porch4 & MC_Porch5)
                aunt.mode=Mode.StandingConverse;
                aunt.emotion=Mood.Uneasy;
                yield return Shot("MC_Porch4",3.8f,t=>{
                    V eye=walkTogetherEnd+new V(0f,Mathf.Sin(t*2.2f)*0.004f,0f);
                    V faceDir=V.ProjectOnPlane(eye-auntWalkEnd,V.up);
                    if(faceDir.sqrMagnitude>.001f)aunt.transform.rotation=Quaternion.Slerp(aunt.transform.rotation,Quaternion.LookRotation(faceDir),Time.deltaTime*5f);
                    aunt.lookWorldPos=t>0.4f?sedan.position:eye;
                    Look(eye,Head(aunt)-V.up*.11f,29f);
                },"MC_Porch4");

                aunt.emotion=Mood.Worried;
                yield return Shot("MC_Porch5",3.6f,t=>{
                    V eye=walkTogetherEnd+new V(0f,Mathf.Sin(t*2.2f)*0.004f,0f);
                    aunt.lookWorldPos=eye;
                    Look(eye,Head(aunt)-V.up*.10f,28f);
                },"MC_Porch5");

                yield return Shot("26J_Depart",1.35f,t=>{
                    fade=Ease(t);
                    Look(walkTogetherEnd,Head(aunt)-V.up*.10f,28f);
                });
            }

            metAunt=true;
            Show(village,false);Show(aunt.transform,false);
            visiting=false;skip=skipped||pendingLoad!=null;
        }

        IEnumerator CallHome()
        {
            Show(office,false);
            cast.HideAllOfficeCast();
            Show(village,true);
            var aunt=cast.AuntMother;
            Show(aunt.transform,true);
            Place(aunt,AuntSpot,178,Mode.HoldPhoneCall,Mood.Worried);
            aunt.phoneRaise=0;
            aunt.phoneDialing=false;
            var receiver=Instantiate(cast.HeldPhone,aunt.RightHandBone,false);
            receiver.transform.localScale=V.one*1.1f;
            receiver.SetActive(true);
            aunt.handset=receiver.transform;
            aunt.SnapPoseImmediate();
            sound.PlayPhoneDial(.36f);
            V eye=AuntSpot+new V(-.74f,1.59f,-.96f);
            V centre=Head(aunt)-V.up*.155f;
            void Phone(float t)=>Look(eye,centre,41);
            yield return Shot("15_Ring",2.35f,t=>{
                aunt.phoneRaise=Ease((t-.21f)*1.75f);Phone(t);
            });
            foreach(string id in new[]{"MC_CallAnswer","MC_CallHome","MC_CallRice","MC_CallCold",
                "MC_CallAlone","MC_CallKnock","MC_CallTwice","MC_CallThree","MC_CallStay"})
            {
                bool flinch=id=="MC_CallKnock"||id=="MC_CallCold";
                aunt.emotion=flinch?Mood.Shocked:id=="MC_CallStay"?Mood.Uneasy:Mood.Worried;
                aunt.lookWorldPos=AuntSpot+new V(flinch?.65f:-.42f,flinch?1.5f:1.22f,-2.4f);
                yield return Shot(id,2.9f,Phone,id);
            }
            if(!skip)sound.PlayPhoneHangup(.34f);
            yield return Shot("26_HangUp",1.6f,t=>{
                aunt.phoneRaise=1-Ease(t*1.4f);Phone(t);fade=Ease((t-.45f)*2);
            });
            aunt.handset=null;Destroy(receiver);
            Show(aunt.transform,false);Show(village,false);
        }
    }
}
