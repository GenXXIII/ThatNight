using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        Transform heldSpoon;
        bool finalGrip,showingLead,sawTree,sawJewel,reviewAim,stirring;
        bool receivingIncense,incenseTakenByOpharn,prayingAtShrine,prayPlantedSticks;
        float aim,gestureClock,incenseReceiveT,prayElapsed;
        V incenseHandoffWorld,prayBowlWorld;
        Focus handling;
        AudioSource hingeAudio;
        AudioClip doorStop,doorCreak;
        readonly HashSet<Focus> studied=new();

        IEnumerator Study(V point,float fov)
        {
            showingLead=true;
            player.LockAction(true);
            var start=view.transform.rotation;
            var target=Quaternion.LookRotation(point-view.transform.position);
            float lens=view.fieldOfView;
            bool captured=false;
            for(float time=0;time<1.65f;time+=Time.deltaTime)
            {
                float u=Ease(time/.55f)*(1-Ease((time-1.1f)/.55f));
                view.transform.rotation=Quaternion.Slerp(start,target,u);
                view.fieldOfView=Mathf.Lerp(lens,fov,u);
                if(review&&!captured&&time>.6f)
                {
                    captured=true;
                    yield return new WaitForEndOfFrame();
                    cam.CaptureFrameNow(fov>30?"44_Tree":"44_Jewel",false);
                }
                yield return null;
            }
            view.transform.rotation=start;
            view.fieldOfView=lens;player.SyncView();
            player.LockAction(false);
            showingLead=false;
        }

        // Never zoom in on indoor or close-range tasks (house, letter, doors, box, diary).
        // Only allow a subtle wide atmospheric sight beat when spotting the distant Giant Sacred World Tree in the forest!
        void CheckLead(V eye)
        {
            if(review||player.Aiming||Input.GetMouseButton(0)||Cursor.lockState!=CursorLockMode.Locked)return;
            if(!inForest || !worldTree || studied.Contains(Focus.Necklace))return;
            V treeMid=worldTree.position+V.up*18f;
            V d=treeMid-eye;
            float dist=d.magnitude;
            if(dist>95f || dist<38f || V.Dot(view.transform.forward,d/dist)<.55f)return;
            studied.Add(Focus.Necklace);
            StartCoroutine(Study(treeMid,54f));
        }

        void PrepareDoors()
        {
            openIcon=Resources.Load<Texture2D>("ChapterTwo/Textures/UnityHandOpen");
            grabIcon=Resources.Load<Texture2D>("ChapterTwo/Textures/UnityHandGrab");
            hingeAudio=gameObject.AddComponent<AudioSource>();
            hingeAudio.playOnAwake=false;
            doorCreak=Resources.Load<AudioClip>("ChapterTwo/Audio/Foley/TimberDoor");
            doorStop=Resources.Load<AudioClip>("ChapterTwo/Audio/Foley/Knuckle");
        }

        void StartDoor(HingeOpening op=null)
        {
            float fraction=op!=null?op.fraction:(dragging==Focus.Entrance?entrance:bedroom);
            if(fraction<.02f || fraction>.98f)effects.PlayOneShot(doorStop,.38f);
            hingeAudio.clip=doorCreak;
            hingeAudio.volume=.56f;
            // Heavy, low-pitched timber door / wooden shutter creak
            hingeAudio.pitch=op!=null&&op.isWindow?.78f:(dragging==Focus.Entrance?.58f:.68f);
            hingeAudio.time=.015f+fraction*.30f;
            hingeAudio.Play();
        }

        void ReleaseDoor()
        {
            if(hingeAudio)hingeAudio.Stop();
            if(entrance>=1&&dragging==Focus.Entrance||bedroom>=1&&dragging==Focus.Bedroom)
                effects.PlayOneShot(shoes[1,2],.42f);
            dragging=Focus.None;
        }

        void BeginHandling(Focus item)
        {
            handling=item;
            gestureClock=0;
            player.LockAction(true);
        }

        void TickHandling()
        {
            gestureClock+=Time.deltaTime;
            float u=Mathf.Clamp01(gestureClock/.91f);
            reachAmount=Ramp(gestureClock,.14f,.40f)*(1-Ramp(gestureClock,.55f,.76f));
            if(handling==Focus.Case&&!openedCase)
            {
                lidAngle=Ramp(gestureClock,.43f,.78f);
                lid.localEulerAngles=V.right*(108*Ease(lidAngle));
            }
            if(u<1)return;
            var item=handling;
            handling=Focus.None;
            player.LockAction(false);
            Examine(item);
        }

        void DeskHands()
        {
            // Keep real rigged typing arms completely hidden until the player holds Left Mouse Button to type
            bool holding=typing&&(review||Input.GetMouseButton(0));
            typeRaise=Mathf.MoveTowards(typeRaise,holding?1f:0f,Time.deltaTime*(holding?7.2f:8.0f));
            bool visible=typeRaise>0.01f;
            if(!visible)return;

            float lift=Ease(typeRaise);
            V deskFwd=screen.parent.forward;
            V deskUp=screen.parent.up;
            V deskRight=screen.parent.right;

            for(int i=0;i<2;i++)
            {
                float side=i==0?-1f:1f;
                float phase=(typingBeat+i)*Mathf.PI*.5f;
                float pulse=holding?Mathf.Sin(phase):0;
                float keyStrike=pulse*pulse;
                float rowShift=Mathf.Sin(Time.time*(3.1f+i*0.9f)+i*1.7f);
                float colShift=Mathf.Cos(Time.time*(4.3f-i*0.7f)+i*2.3f);
                float dropOffset=(1f-lift)*0.15f;

                // Wrist position right at the laptop palm-rest so real sculpted fingers land cleanly on the black keys!
                V wristPos=DeskPoint(
                    side*(0.088f+0.018f*colShift),
                    0.907f-0.011f*keyStrike-dropOffset,
                    0.298f+0.016f*rowShift-dropOffset*0.55f);
                V fDir=(deskFwd-deskRight*(side*0.14f)-deskUp*(0.16f+0.08f*keyStrike)).normalized;
                V bDir=(deskUp+deskRight*(side*0.12f)).normalized;
                Quaternion rot=BipHandRotation(fDir,bDir);
                V elbow=DeskPoint(side*0.26f,0.78f,-0.06f);

                if(i==0)
                {
                    leftArmActive=true;
                    leftHandTargetW=wristPos;
                    leftHandRotW=rot;
                    leftElbowHintW=elbow;
                    leftShoulderCam=new V(-.22f,-.24f,-.06f);
                    leftFingerPose=holding?FingerPose.TypingTap:FingerPose.TypingHover;
                    leftTapPulse=pulse;
                }
                else
                {
                    rightArmActive=true;
                    rightHandTargetW=wristPos;
                    rightHandRotW=rot;
                    rightElbowHintW=elbow;
                    rightShoulderCam=new V(.22f,-.24f,-.06f);
                    rightFingerPose=holding?FingerPose.TypingTap:FingerPose.TypingHover;
                    rightTapPulse=pulse;
                }
            }
        }

        bool usingHand,reachLeft;
        float stow,handTravel;
        V contactPoint,contactNormal;
        Transform contactPanel;
        V panelPoint,panelNormal;
        FingerPose contactPose;
        bool carryingDoor,panelReleased;

        // Lock onto one moving leaf. The midpoint of two open doors is empty space.
        void BindPanel(HingeOpening op)
        {
            panelReleased=false;
            var eye=view.transform;
            var a=op.panelA;
            var b=op.panelB;
            V offset=op.anchorLocalOffset;
            V other=new V(-offset.x,offset.y,offset.z);
            bool useB=b&&(!a||(b.TransformPoint(other)-eye.position).sqrMagnitude<
                            (a.TransformPoint(offset)-eye.position).sqrMagnitude);
            contactPanel=useB?b:a;
            if(!contactPanel)return;
            panelPoint=useB?other:offset;
            panelPoint.y+=Mathf.Clamp(contactPanel.InverseTransformPoint(eye.position).y-panelPoint.y-.24f,-.27f,.30f);
            panelNormal=V.forward*Mathf.Sign(contactPanel.InverseTransformPoint(eye.position).z);
            panelPoint+=panelNormal*.047f;
            if(Physics.Raycast(eye.position,eye.forward,out var hit,1.15f,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)&&op.OwnsTransform(hit.transform))
            {
                contactPanel=b&&(hit.transform==b||hit.transform.IsChildOf(b))?b:a;
                panelPoint=contactPanel.InverseTransformPoint(hit.point);
                panelNormal=contactPanel.InverseTransformDirection(hit.normal);
            }
            // Put the palm at chest height even when the cursor is on the bottom rail.
            float chest=contactPanel.InverseTransformPoint(eye.position).y-.25f;
            panelPoint.y=Mathf.Clamp(chest,offset.y-.32f,offset.y+.32f);
        }

        void UpdateReach(float dt,bool available)
        {
            if(!available)
            {
                usingHand=carryingDoor=false;
                stow=handTravel=0;
                contactPanel=null;
                return;
            }
            bool door=activeOpening!=null;
            bool working=door||handling!=Focus.None;
            if(working&&!usingHand)
            {
                // Preserve the light in its current hand throughout the interaction.
                reachLeft=!player.Sidearm||!player.FlashlightOn;
                usingHand=true;
            }
            if(!usingHand)return;
            if(door&&!carryingDoor)BindPanel(activeOpening);
            carryingDoor=door;
            if(door&&contactPanel)
            {
                contactPoint=contactPanel.TransformPoint(panelPoint);
                contactNormal=contactPanel.TransformDirection(panelNormal);
                contactPose=activeOpening.dragOpening?FingerPose.OpenPalm:FingerPose.Hook;
            }
            else if(handling!=Focus.None)
            {
                contactPoint=Aim(handling);
                contactNormal=-view.transform.forward;
                contactPose=FingerPose.Pinch;
                if(handling==Focus.Case&&lid)
                {
                    contactPoint=lid.TransformPoint(0,.012f,-.248f);
                    contactPose=FingerPose.Hook;
                }
                if(handling==Focus.Journal&&diary)
                    contactPoint+=V.ProjectOnPlane(view.transform.position-contactPoint,V.up).normalized*.064f;
                if(handling==Focus.Mirror)
                {
                    contactPose=FingerPose.OpenPalm;
                    contactPoint+=view.transform.right*(.065f*Mathf.Sin(gestureClock*8));
                }
                if(handling==Focus.Save)contactPose=FingerPose.Hook;
            }

            bool extend=door&&!panelReleased||(handling!=Focus.None&&gestureClock<.55f);
            stow=Mathf.MoveTowards(stow,extend||handTravel>0?1:0,dt*7.2f);
            if(!extend||stow>=1)
                handTravel=Mathf.MoveTowards(handTravel,extend?1:0,dt*(extend?3.8f:4.8f));
            if(working)
            {
                float bend=door?Ease(handTravel):Ramp(gestureClock,.025f,.355f)*(1-Ramp(gestureClock,.55f,.83f));
                player.LeanTo(contactPoint,bend,door,dt);
            }
            if(stow<=0&&!working)usingHand=false;
        }

        void ReachForContact()
        {
            var eye=view.transform;
            float side=reachLeft?-1:1;
            float u=Ease(handTravel);
            V normal=eye.InverseTransformDirection(contactNormal);
            V point=eye.InverseTransformPoint(contactPoint);
            bool press=contactPose==FingerPose.OpenPalm;
            V tangent=V.ProjectOnPlane(V.up-V.right*(side*.18f),normal);
            V direction=press&&tangent.sqrMagnitude>.01f?tangent.normalized:new V(-side*.20f,.08f,1);
            V back=press?normal:new V(side*.5f,.84f,-.1f);
            // Roll the wrist towards the surface before the fingertips arrive.
            Quaternion palm=BipHandRotation(direction,back);
            V contact=point+normal*(press?.014f:.010f)-palm*new V(press?-.094f:-.135f,.012f,0)*1.04f;
            V shoulder=new V(side*.18f,-.20f,.035f);
            // Protract the shoulder before straightening the elbow. Keep bone lengths fixed.
            V extension=contact-shoulder;
            // Once the leaf swings beyond reach, let it coast instead of stretching the arm.
            if(carryingDoor&&handTravel>=.99f&&extension.magnitude>.715f)panelReleased=true;
            shoulder+=extension.normalized*(u*Mathf.Clamp(extension.magnitude-.51f,0,.125f));
            V end=shoulder+V.ClampMagnitude(contact-shoulder,.545f);
            V start=new V(side*.26f,-.48f,.13f);
            V arc=new V(side*.045f,.060f,-.038f)*Mathf.Sin(u*Mathf.PI);
            V wrist=V.Lerp(start,end,u)+arc;
            Quaternion rest=BipHandRotation(new V(-side*.3f,-.48f,.83f),new V(side,.6f,0));
            Quaternion rotation=eye.rotation*Quaternion.Slerp(rest,palm,Ramp(handTravel,0,.88f));
            FingerPose fingers=handTravel>.78f?contactPose:handTravel>.34f?FingerPose.OpenPalm:FingerPose.Relaxed;
            V elbow=eye.TransformPoint(side*.32f,-.44f,.08f);
            if(reachLeft)
            {
                leftArmActive=true;
                leftShoulderCam=shoulder;
                leftElbowHintW=elbow;
                leftHandTargetW=eye.TransformPoint(wrist);
                leftHandRotW=rotation;
                leftFingerPose=fingers;
            }
            else
            {
                rightArmActive=true;
                rightShoulderCam=shoulder;
                rightElbowHintW=elbow;
                rightHandTargetW=eye.TransformPoint(wrist);
                rightHandRotW=rotation;
                rightFingerPose=fingers;
            }
        }


        bool brushing,necklaceHeld;
        float liftChain,guard;
        V clasp;
        Quaternion chainRest;

        void FollowClasp()
        {
            if(!reach||!jewel)return;
            // Match the clasp to the solved fingers, even if the elbow hit its reach limit.
            V pinch=reach.TransformPoint(new V(-.091f,.033f,.009f));
            var eye=view.transform;
            V up=V.Slerp(V.up,eye.up,finalGrip?.84f:.32f);
            up+=eye.right*(Mathf.Sin(Time.time*6.8f)*.055f);
            var hang=Quaternion.LookRotation(up,-eye.forward);
            var q=Quaternion.Slerp(chainRest,hang,liftChain);
            jewel.SetPositionAndRotation(pinch-q*new V(0,.008f,.105f),q);
        }

        void NecklaceHands()
        {
            var eye=view.transform;
            if(guard>.001f)
            {
                leftArmActive=true;
                leftShoulderCam=new V(-.18f,-.19f,.03f);
                leftElbowHintW=eye.TransformPoint(-.38f,-.32f,.09f);
                leftHandTargetW=eye.TransformPoint(V.Lerp(new V(-.27f,-.5f,.14f),
                    new V(-.169f,-.042f,.364f),guard));
                leftHandRotW=BipHandRotation(eye.up+eye.right*.24f+eye.forward*.31f,-eye.forward-eye.right*.37f);
                leftFingerPose=FingerPose.OpenPalm;
            }
            if(!necklaceHeld&&reachAmount<=.001f)return;
            rightArmActive=true;
            rightElbowHintW=eye.TransformPoint(.33f,-.38f,.10f);
            V rest=eye.TransformPoint(.27f,-.48f,.16f);
            V point=brushing?cover.position+V.up*.028f:clasp;
            Quaternion down=BipHandRotation(forward*.76f-eye.right*.32f-V.up*.44f,V.up+eye.right*.33f);
            V offset=brushing?new V(-.132f,.014f,0):new V(-.091f,.033f,.009f);
            V contact=point-down*offset*1.04f;
            V local=eye.InverseTransformPoint(contact);
            V shoulder=new V(.175f,-.16f,.042f);
            V extension=local-shoulder;
            shoulder+=extension.normalized*Mathf.Clamp(extension.magnitude-.525f,0,.165f);
            float u=Ease(reachAmount);
            rightShoulderCam=V.Lerp(rightShoulderCam,shoulder,u*(1-liftChain));
            V wrist=V.Lerp(rest,contact,u)+V.up*(.05f*Mathf.Sin(u*Mathf.PI));
            var closed=BipHandRotation(-eye.right+eye.up*.27f+eye.forward*.36f,-eye.forward-eye.up*.25f);
            V held=eye.TransformPoint(.132f,-.037f,.388f);
            if(finalGrip)
            {
                held=eye.TransformPoint(.10f,.054f+.003f*Mathf.Sin(Time.time*17),.39f);
                rightShoulderCam=new V(.18f,-.16f,.015f);
            }
            else if(necklaceHeld)held=V.Lerp(rest,held,u);
            rightHandTargetW=V.Lerp(wrist,held,liftChain);
            rightHandRotW=Quaternion.Slerp(down,closed,liftChain);
            rightFingerPose=necklaceHeld?FingerPose.TorchFist:brushing||u<.75f?FingerPose.OpenPalm:FingerPose.Pinch;
        }

        void Gesture()
        {
            if(receivingIncense)
            {
                IncenseReceiveHands();
                return;
            }
            if(prayingAtShrine)
            {
                ShrinePrayerHands();
                return;
            }
            if(stirring)
            {
                if(!heldSpoon)heldSpoon=coffeeMug.Find("Spoon");
                var spoon=heldSpoon;
                if(!spoon)return;
                rightArmActive=true;
                // Position real wrist just behind/right of the spoon so real sculpted fingers pinch the spoon handle cleanly!
                V toCup=(coffeeMug.position-view.transform.position); toCup.y=0f;
                V fwd=toCup.sqrMagnitude>.01f?toCup.normalized:view.transform.forward;
                V rt=V.Cross(V.up,fwd).normalized;
                rightHandRotW=BipHandRotation(fwd-V.up*.28f-rt*.12f,rt*.70f+V.up*.72f);
                V pinch=spoon.position+spoon.up*.066f-rightHandRotW*new V(-.118f,.031f,.025f);
                rightHandTargetW=V.Lerp(view.transform.TransformPoint(.25f,-.45f,.15f),pinch,spoonWeight);
                rightElbowHintW=view.transform.TransformPoint(new V(.28f,-.36f,.06f));
                rightShoulderCam=new V(.19f,-.20f,.048f);
                rightFingerPose=spoonWeight>.65f?FingerPose.CoffeePinch:FingerPose.Relaxed;
                return;
            }
            if(playing)
            {
                if(usingHand&&handTravel>0)ReachForContact();
                return;
            }
            if(!diaryUI.IsOpen&&panel==Panel.None)NecklaceHands();
        }

        // First-person hand animation: Opharn reaches out to accept the Khmer incense pack (ធូប ១ ដុំ) from Aunt
        void IncenseReceiveHands()
        {
            var eye=view.transform;
            float t=Mathf.Clamp01(incenseReceiveT);
            float reachIn=Ramp(t,.18f,.48f);
            float pullBack=Ramp(t,.52f,.78f);
            float stowDown=Ramp(t,.82f,.99f);
            if(reachIn<=.001f || stowDown>=.999f) return;

            V hipStart=eye.TransformPoint(.25f,-.46f,.14f);
            V viewHold=eye.TransformPoint(.09f,-.11f,.34f);
            V target=incenseHandoffWorld;
            // Smoothly reach from hip -> Aunt's outstretched hand -> inspect pack in view -> lower into pocket
            V handW=t<.50f
                ? V.Lerp(hipStart,target,reachIn)
                : V.Lerp(V.Lerp(target,viewHold,pullBack),hipStart,stowDown);

            Quaternion reachRot=BipHandRotation(
                (target-eye.position).normalized-eye.right*.12f,
                eye.right*.72f+eye.up*.68f);
            Quaternion holdRot=BipHandRotation(
                eye.forward*.72f-eye.right*.45f+eye.up*.24f,
                eye.right*.65f+eye.up*.55f-eye.forward*.30f);

            rightArmActive=true;
            rightShoulderCam=new V(.19f,-.21f,.02f);
            rightElbowHintW=eye.TransformPoint(.33f,-.39f,.08f);
            rightHandTargetW=handW-reachRot*new V(-.085f,.022f,.01f);
            rightHandRotW=Quaternion.Slerp(reachRot,holdRot,pullBack);
            rightFingerPose=t>=.45f?FingerPose.CoffeePinch:FingerPose.OpenPalm;

            if(incensePackModel && incenseTakenByOpharn)
            {
                V packPos=handW+rightHandRotW*new V(-.010f,.008f,.006f);
                Quaternion packRot=Quaternion.LookRotation(
                    V.ProjectOnPlane(eye.forward,V.up).sqrMagnitude>.01f?V.ProjectOnPlane(eye.forward,V.up).normalized:eye.forward,
                    (V.up-eye.right*.14f).normalized);
                incensePackModel.SetPositionAndRotation(packPos,packRot);
            }
        }

        // First-person animation after saving & exiting Save UI:
        // 1) Raise 3 lit Khmer incense sticks (ធូប ៣ សរសៃ) in traditional Sampeah prayer hold & bow respectfully
        // 2) Extend right hand forward and press the 3 lit sticks cleanly into the Spirit House bronze incense bowl
        // 3) Withdraw respectfully while the 3 lit sticks remain glowing in the shrine!
        IEnumerator PrayAtSpiritHouse()
        {
            if(review || prayingAtShrine || !shrineIncenseBowl) yield break;
            prayingAtShrine=true;
            prayElapsed=0f;
            prayPlantedSticks=false;
            prayBowlWorld=shrineIncenseBowl.position;
            player.LockAction(true);
            usingHand=false;
            handTravel=stow=0f;

            // Step smoothly within natural arm reach (~0.78m) of the bronze incense bowl if standing slightly back
            float approachTimer=0f;
            while(approachTimer<.75f)
            {
                V flat=prayBowlWorld-view.transform.position;flat.y=0f;
                if(flat.magnitude<=.82f)break;
                approachTimer+=Time.deltaTime;
                if(player.StepTowardPoint(prayBowlWorld,.76f,Time.deltaTime))break;
                yield return null;
            }

            Quaternion startRot=view.transform.rotation;
            V lookTarget=prayBowlWorld+V.up*.11f;
            V toAltar=lookTarget-view.transform.position;
            Quaternion altarRot=toAltar.sqrMagnitude>.01f?Quaternion.LookRotation(toAltar.normalized,V.up):startRot;

            if(threeIncenseModel) Show(threeIncenseModel,true);
            Fx("BedsheetRustle",.14f);

            const float totalDuration=3.45f;
            while(prayElapsed<totalDuration)
            {
                prayElapsed+=Time.deltaTime;
                float t=prayElapsed;

                // Gentle respectful head bow during Sampeah prayer (0.65s..1.45s), then steady gaze on the incense bowl
                float align=Ramp(t,0f,.42f);
                float bowWave=Ramp(t,.58f,.98f)*(1f-Ramp(t,1.15f,1.58f));
                Quaternion baseRot=Quaternion.Slerp(startRot,altarRot,align);
                view.transform.rotation=baseRot*Quaternion.Euler(bowWave*6.5f,0f,0f);

                // Plant the 3 persistent glowing incense sticks in the Spirit House bowl at the exact insertion beat!
                if(!prayPlantedSticks && t>=2.36f)
                {
                    prayPlantedSticks=true;
                    if(threeIncenseModel) Show(threeIncenseModel,false);
                    PlantThreeIncenseSticksInBowl();
                    Fx("BedsheetRustle",.18f);
                    if(effects && doorStop)
                    {
                        effects.pitch=1.32f;
                        effects.PlayOneShot(doorStop,.18f);
                        effects.pitch=1f;
                    }
                }
                yield return null;
            }

            if(!prayPlantedSticks)
            {
                prayPlantedSticks=true;
                PlantThreeIncenseSticksInBowl();
            }
            if(threeIncenseModel) Show(threeIncenseModel,false);
            player.SyncView();
            prayingAtShrine=false;
            player.LockAction(false);
        }

        void ShrinePrayerHands()
        {
            var eye=view.transform;
            float t=prayElapsed;

            // Phase timelines (in seconds):
            // 0.00..0.55: Raise both hands to Sampeah prayer hold in front of chest/eyes
            // 0.55..1.45: Bow hands gently together in prayer with 3 lit sticks held upright
            // 1.45..2.36: Left hand lowers; right hand carries 3 sticks over the bronze incense bowl & presses them into ash
            // 2.36..3.45: Right hand releases & withdraws cleanly down
            float raise=Ramp(t,0f,.55f);
            float bow=Ramp(t,.58f,.98f)*(1f-Ramp(t,1.15f,1.55f));
            float leftDrop=Ramp(t,1.38f,1.90f);
            float moveOverBowl=Ramp(t,1.45f,2.05f);
            float pressIntoAsh=Ramp(t,2.02f,2.36f);
            float withdraw=Ramp(t,2.48f,3.35f);

            V leftRest=eye.TransformPoint(-.24f,-.48f,.14f);
            V rightRest=eye.TransformPoint(.24f,-.48f,.14f);

            // Sampeah prayer center point in front of Opharn's chest/face (slightly bowed during prayer beat)
            V prayCenter=eye.TransformPoint(0f,-.115f-.024f*bow,.345f+.018f*bow);
            V leftPray=prayCenter-eye.right*.028f;
            V rightPray=prayCenter+eye.right*.028f;

            // Left hand active during raise + prayer, lowers cleanly as right hand plants the 3 sticks
            float leftWeight=raise*(1f-leftDrop);
            if(leftWeight>.005f)
            {
                leftArmActive=true;
                leftShoulderCam=new V(-.19f,-.21f,.02f);
                leftElbowHintW=eye.TransformPoint(-.32f,-.38f,.10f);
                leftHandTargetW=V.Lerp(leftRest,leftPray,leftWeight);
                Quaternion lRestRot=BipHandRotation(eye.forward-eye.up*.5f,eye.right);
                Quaternion lPrayRot=BipHandRotation(
                    (eye.up*.74f+eye.forward*.60f+eye.right*.18f).normalized,
                    (-eye.right*.90f-eye.forward*.28f+eye.up*.12f).normalized);
                leftHandRotW=Quaternion.Slerp(lRestRot,lPrayRot,leftWeight);
                leftFingerPose=leftWeight>.45f?FingerPose.OpenPalm:FingerPose.Relaxed;
            }

            // Right hand: hip -> Sampeah prayer -> hover above incense bowl -> press sticks into ash -> withdraw
            V stickBaseTarget=prayBowlWorld+V.up*Mathf.Lerp(.115f,.005f,pressIntoAsh);
            V rightPlantPos=stickBaseTarget+V.up*.060f+eye.right*.030f-eye.forward*.025f;
            V rightPos=t<1.45f
                ? V.Lerp(rightRest,rightPray,raise)
                : (t<2.48f
                    ? V.Lerp(rightPray,rightPlantPos,moveOverBowl)
                    : V.Lerp(rightPlantPos,rightRest,withdraw));

            Quaternion rRestRot=BipHandRotation(eye.forward-eye.up*.5f,-eye.right);
            Quaternion rPrayRot=BipHandRotation(
                (eye.up*.74f+eye.forward*.60f-eye.right*.18f).normalized,
                (eye.right*.90f-eye.forward*.28f+eye.up*.12f).normalized);
            Quaternion rPlantRot=BipHandRotation(
                (eye.forward*.84f-eye.up*.32f-eye.right*.16f).normalized,
                (eye.right*.72f+eye.up*.64f).normalized);

            rightArmActive=raise>.005f && withdraw<.995f;
            if(rightArmActive)
            {
                rightShoulderCam=new V(.19f,-.21f,.025f);
                rightElbowHintW=eye.TransformPoint(.33f,-.37f,.10f);
                rightHandTargetW=rightPos;
                Quaternion rRot=t<1.45f
                    ? Quaternion.Slerp(rRestRot,rPrayRot,raise)
                    : (t<2.48f
                        ? Quaternion.Slerp(rPrayRot,rPlantRot,moveOverBowl)
                        : Quaternion.Slerp(rPlantRot,rRestRot,withdraw));
                rightHandRotW=rRot;
                rightFingerPose=t>2.45f?FingerPose.OpenPalm:(t>.35f?FingerPose.Pinch:FingerPose.Relaxed);
            }

            // Drive the 3 lit incense sticks & gently drifting smoke wisps while held before planting!
            if(threeIncenseModel && threeIncenseModel.gameObject.activeSelf && !prayPlantedSticks)
            {
                V sticksBase;
                Quaternion sticksRot;
                if(t<1.45f)
                {
                    sticksBase=V.Lerp(rightRest,prayCenter-V.up*.045f,raise);
                    V tiltUp=(V.up*.88f+eye.forward*(.22f+.14f*bow)).normalized;
                    sticksRot=Quaternion.LookRotation(V.ProjectOnPlane(eye.forward,tiltUp).normalized,tiltUp);
                }
                else
                {
                    V fromBase=prayCenter-V.up*.045f;
                    sticksBase=V.Lerp(fromBase,stickBaseTarget,moveOverBowl);
                    V upDir=V.Slerp((V.up*.88f+eye.forward*.22f).normalized,V.up,moveOverBowl);
                    sticksRot=Quaternion.LookRotation(V.ProjectOnPlane(eye.forward,upDir).normalized,upDir);
                }
                threeIncenseModel.SetPositionAndRotation(sticksBase,sticksRot);

                if(incenseSmokePuffs!=null)
                {
                    for(int p=0;p<incenseSmokePuffs.Length;p++)
                    {
                        var puff=incenseSmokePuffs[p];
                        if(!puff)continue;
                        float cycle=Mathf.Repeat(Time.time*.85f+p/(float)incenseSmokePuffs.Length,1f);
                        float swayX=Mathf.Sin(Time.time*2.6f+p*1.7f)*.016f*cycle;
                        float swayZ=Mathf.Cos(Time.time*2.1f+p*2.3f)*.012f*cycle;
                        puff.localPosition=new V(swayX,.245f+cycle*.18f,swayZ);
                        float sc=Mathf.Lerp(.009f,.028f,cycle)*Mathf.Sin(cycle*Mathf.PI);
                        puff.localScale=V.one*Mathf.Max(.002f,sc);
                    }
                }
            }
        }
    }
}
