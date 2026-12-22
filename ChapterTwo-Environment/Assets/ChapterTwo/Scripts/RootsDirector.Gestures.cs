using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        Transform heldSpoon;
        bool showingLead,sawTree,sawJewel,reviewAim,stirring;
        bool receivingIncense,prayingAtShrine;
        float aim,gestureClock,incenseReceiveT,prayElapsed;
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
            V treeMid=worldTree.position+V.up*97.12f;
            V d=treeMid-eye;
            float dist=d.magnitude;
            if(dist>340f || dist<112f || V.Dot(view.transform.forward,d/dist)<.35f)return;
            studied.Add(Focus.Necklace);
            StartCoroutine(Study(treeMid,55f));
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
            bool holding=typing&&TypeHeld;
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
                    0.890f-0.009f*keyStrike-dropOffset,
                    0.322f+0.022f*rowShift-dropOffset*0.55f);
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


        bool picking,necklaceHeld;
        float liftChain,torchRaise,ward,struggle,clutch;
        V clasp;
        static readonly V PinchOffset=new V(-.091f,.033f,.009f);

        void FollowClasp()
        {
            if(!rHand)return;
            V pinch=rHand.TransformPoint(PinchOffset);
            float swing=.045f*Mathf.Sin(Time.time*6)+struggle*.31f;
            var hang=Quaternion.LookRotation(-forward,V.up+V.Cross(V.up,forward)*swing);
            var q=Quaternion.Slerp(chainRest,hang,liftChain);
            DrapeChain(liftChain);
            chain.SetPositionAndRotation(pinch-q*V.up*(.105f+.019f*liftChain),q);
        }

        void NecklaceHands()
        {
            if(!picking)return;
            var eye=view.transform;
            V right=V.Cross(V.up,forward);
            if(torchRaise>0||ward>0)
            {
                // The torch goes below frame before the empty hand comes back to shield his face.
                leftArmActive=true;
                V hip=eye.TransformPoint(-.25f,-.49f,.14f);
                V lamp=eye.TransformPoint(-.188f,-.135f,.305f);
                V guard=eye.TransformPoint(-.155f+.05f*struggle,-.102f+.043f*struggle,.33f-.12f*clutch);
                leftHandTargetW=V.Lerp(V.Lerp(hip,lamp,torchRaise),guard,ward);
                leftElbowHintW=eye.TransformPoint(-.39f,-.39f,.055f);
                V ray=V.Lerp(clasp,eye.position+eye.forward*3,liftChain);
                var beam=Quaternion.LookRotation(ray-leftHandTargetW,eye.up);
                leftHandRotW=ward>0?BipHandRotation(eye.up+eye.right*.22f,-eye.forward+eye.right*.32f)
                    :Quaternion.Slerp(eye.rotation,beam,reachAmount)*TorchWrist(true);
                leftFingerPose=ward>0?FingerPose.OpenPalm:FingerPose.TorchFist;
            }
            if(reachAmount<=0)return;
            V display=eye.TransformPoint(.058f,.074f,.39f);
            V trapped=eye.TransformPoint(.133f+.04f*struggle,-.07f+.055f*struggle,.353f-.075f*clutch);
            V home=V.Lerp(display,trapped,catchWrist);
            var down=BipHandRotation(forward*.76f-right*.32f-V.up*.44f,V.up+right*.33f);
            var closed=BipHandRotation(-right+V.up*(.28f+.21f*struggle)+forward*.36f,-forward-V.up*.25f);
            rightArmActive=true;
            rightHandRotW=Quaternion.Slerp(down,closed,liftChain);
            V contact=V.Lerp(clasp,home,liftChain)+V.up*(.085f*Mathf.Sin(liftChain*Mathf.PI));
            V wrist=contact-rightHandRotW*PinchOffset*1.04f;
            rightElbowHintW=eye.position+right*.38f-V.up*.4f;
            rightShoulderCam=eye.InverseTransformPoint(eye.position+right*.18f-V.up*.17f+forward*.055f);
            V extension=eye.InverseTransformPoint(wrist)-rightShoulderCam;
            rightShoulderCam+=extension.normalized*Mathf.Clamp(extension.magnitude-.45f,0,.19f);
            rightHandTargetW=V.Lerp(eye.TransformPoint(.26f,-.45f,.16f),wrist,reachAmount)
                +(V.up*.063f+right*.035f)*Mathf.Sin(reachAmount*Mathf.PI);
            rightFingerPose=reachAmount<.45f?FingerPose.Relaxed:reachAmount<.94f?FingerPose.OpenPalm:FingerPose.Pinch;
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
                // The torso remains square to the counter even when the head turns.
                rightShoulderCam=view.transform.InverseTransformPoint(CupSpot+new V(.19f,1.33f,.06f));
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

        V incenseCarryPosition;
        Quaternion incenseCarryRotation;
        static readonly Quaternion AuntPacketGrip=BipHandRotation(V.back+V.right*.62f,V.left-V.forward*.62f);
        static readonly V AuntPalm=new V(-.084f,.034f,0);
        const float AuntGripHeight=.042f;

        static V IncenseOfferPoint(Transform aunt,float t)
        {
            float lift=Ramp(t,.02f,.205f);
            float extend=Ramp(t,.145f,.33f);
            return aunt.position+aunt.right*Mathf.Lerp(.21f,.055f,lift)
                +V.up*(.925f+.307f*lift+.036f*Mathf.Sin(extend*Mathf.PI))
                +aunt.forward*(.16f+.104f*lift+.19f*extend);
        }

        // The director runs after the character animator. Solve both wrists against
        // separate grip points on the same sleeve, with a brief two-person hold.
        void IncenseReceiveHands()
        {
            float t=incenseReceiveT;
            var aunt=cast.AuntMother;
            if(t<0)
            {
                // She already has the packet at her side on the walk from the porch.
                Transform wrist=aunt.RightHandBone;
                Quaternion rotation=wrist.rotation*Quaternion.Inverse(AuntPacketGrip);
                incensePackModel.SetPositionAndRotation(wrist.TransformPoint(AuntPalm)-rotation*V.up*AuntGripHeight,rotation);
                if(!incensePackModel.gameObject.activeSelf)Show(incensePackModel,true);
                aunt.PosePacketGrip(rotation,0,0);
                return;
            }
            var eye=view.transform;
            V right=-aunt.transform.right,forward=-aunt.transform.forward;
            float take=Ramp(t,.235f,.412f);
            float release=Ramp(t,.444f,.52f);
            float pull=Ramp(t,.49f,.665f);
            float pocket=Ramp(t,.754f,.917f);
            float lift=Ramp(t,0,.155f);
            V offer=V.Lerp(incenseCarryPosition,IncenseOfferPoint(aunt.transform,t),lift);
            V inspect=eye.position+forward*.397f+right*.046f-V.up*.268f;
            V hip=eye.position+right*.268f+forward*.125f-V.up*.68f;
            V pack=V.Lerp(V.Lerp(offer,inspect,pull)+V.up*(.036f*Mathf.Sin(pull*Mathf.PI)),hip,pocket);
            Quaternion facing=Quaternion.LookRotation(forward);
            Quaternion present=Quaternion.Slerp(incenseCarryRotation,facing*Quaternion.Euler(-8,6,7),lift);
            Quaternion orientation=Quaternion.Slerp(present,facing*Quaternion.Euler(-9,-18,12),pull)
                *Quaternion.Euler(24*pocket,0,-16*pocket);
            if(incensePackModel.gameObject.activeSelf!=(t<.918f))Show(incensePackModel,t<.918f);
            incensePackModel.SetPositionAndRotation(pack,orientation);

            if(t<.68f)
            {
                var hand=aunt.RightHandBone;
                var fore=hand.parent;
                var upper=fore.parent;
                float back=Ramp(t,.483f,.677f);
                Quaternion offerGrip=present*AuntPacketGrip;
                Quaternion relaxed=BipHandRotation(V.down-forward*.35f,-right);
                V wrist=offer+present*V.up*AuntGripHeight-offerGrip*V.Scale(AuntPalm,hand.lossyScale);
                wrist+=release*(-right*.071f+forward*.043f);
                V rest=aunt.transform.position-right*.21f+V.up*.945f-forward*.105f;
                V elbow=upper.position-right*.215f-V.up*.34f;
                SolveRealArmIK(upper,fore,hand,upper.position,V.Lerp(wrist,rest,back),
                    Quaternion.Slerp(offerGrip,relaxed,back),elbow);
                aunt.PosePacketGrip(present,release,back);
            }

            if(take<=0||pocket>=1)return;
            Quaternion hold=orientation*BipHandRotation(V.forward-V.right*.62f,V.right+V.forward*.62f);
            Quaternion restPose=BipHandRotation(forward-V.up*.53f,right);
            V baseGrip=pack-orientation*V.up*.048f;
            V grasp=baseGrip-hold*new V(-.075f,.039f,0)*1.04f;
            rightArmActive=true;
            rightHandRotW=Quaternion.Slerp(restPose,hold,take);
            rightHandTargetW=V.Lerp(hip,grasp,take)+right*(.085f*Mathf.Sin(take*Mathf.PI));
            rightShoulderCam=new V(.19f,-.2f,.035f);
            V reach=eye.InverseTransformPoint(rightHandTargetW)-rightShoulderCam;
            rightShoulderCam+=reach.normalized*Mathf.Clamp(reach.magnitude-.448f,0,.19f);
            rightElbowHintW=eye.TransformPoint(.33f,-.37f,.05f);
            rightFingerPose=t<.385f?FingerPose.OpenPalm:FingerPose.IncenseGrip;

            // Opharn supports the red bamboo ends with an open palm as he checks the packet.
            float support=Ramp(t,.496f,.638f)*(1-Ramp(t,.735f,.832f));
            if(support<=0)return;
            leftArmActive=true;
            Quaternion cradle=BipHandRotation(forward*.55f+right,-V.up);
            V below=pack-orientation*V.up*.118f-cradle*new V(-.09f,.018f,0);
            leftHandTargetW=V.Lerp(eye.TransformPoint(-.27f,-.46f,.125f),below,support);
            leftHandRotW=Quaternion.Slerp(BipHandRotation(forward,-right),cradle,support);
            leftShoulderCam=new V(-.19f,-.22f,.025f);
            leftElbowHintW=eye.TransformPoint(-.32f,-.39f,.06f);
            leftFingerPose=FingerPose.Relaxed;
        }

        const float PlantTime=4.18f;
        static readonly V AshDepth=V.down*.015f;

        // The bundle stays intact from the first grip to the final placement and on reload.
        void SetShrineOffering(bool offered)
        {
            shrineOffered=offered;
            threeIncenseModel.SetParent(offered?shrinePlantedIncenseRoot:transform,false);
            threeIncenseModel.SetLocalPositionAndRotation(AshDepth,Quaternion.identity);
            Show(threeIncenseModel,offered);
        }

        IEnumerator PrayAtSpiritHouse()
        {
            prayingAtShrine=true;
            prayElapsed=0;
            player.LockAction(true);
            var eye=view.transform;
            V bowl=shrinePlantedIncenseRoot.position;
            try
            {
                // Walk to the road-facing side of the bowl while keeping it in view.
                V stance=bowl-shrinePlantedIncenseRoot.forward*.55f;
                for(float elapsed=0;elapsed<3.8f;elapsed+=Time.deltaTime)
                {
                    bool arrived=player.StepTowardPoint(stance,.045f,Time.deltaTime,bowl+V.up*.11f);
                    if(arrived&&elapsed>.4f&&switchT>=1)break;
                    yield return null;
                }

                V upright=eye.position;
                Quaternion start=eye.rotation;
                Quaternion facing=Quaternion.LookRotation(bowl+V.up*.112f-upright);
                V forward=V.ProjectOnPlane(bowl-upright,V.up).normalized;
                Show(threeIncenseModel,true);
                Fx("BedsheetRustle",.14f);
                while(prayElapsed<5.35f)
                {
                    prayElapsed+=Time.deltaTime;
                    float t=prayElapsed;
                    float bow=PrayerBow(t);
                    float lean=Ramp(t,2.85f,3.9f)*(1-Ramp(t,4.36f,5.28f));
                    V dip=forward*(.044f*bow+.06f*lean)-V.up*(.058f*bow+.025f*lean);
                    eye.SetPositionAndRotation(upright+dip,Quaternion.Slerp(start,facing,Ramp(t,0,.58f))
                        *Quaternion.Euler(10*bow+2*lean,0,0));
                    if(!shrineOffered&&t>=PlantTime)
                    {
                        SetShrineOffering(true);
                        Fx("BedsheetRustle",.12f);
                    }
                    yield return null;
                }
            }
            finally
            {
                prayingAtShrine=false;
                if(player)
                {
                    player.SyncView();
                    player.LockAction(false);
                }
            }
        }

        static float PrayerBow(float t)=>Ramp(t,1.22f,1.84f)*(1-Ramp(t,2.08f,2.78f));

        void ShrinePrayerHands()
        {
            float t=prayElapsed;
            if(t<=0)return;
            var eye=view.transform;
            V right=eye.right,forward=V.Cross(right,V.up);
            float rise=Ramp(t,0,.96f);
            float join=Ramp(t,.12f,1.03f);
            float bow=PrayerBow(t);
            float part=Ramp(t,2.76f,3.38f);
            float carry=Ramp(t,2.95f,3.82f);
            float press=Ramp(t,3.82f,PlantTime);
            float release=Ramp(t,PlantTime,4.43f);
            float lower=Ramp(t,4.3f,5.26f);

            // Meet palm to palm with the stems between them. Both wrists follow one grip.
            V prayer=eye.TransformPoint(0,-.127f-.012f*bow,.35f);
            V axis=(V.up+forward*(.22f+.18f*bow)).normalized;
            Quaternion hold=Quaternion.LookRotation(V.Cross(right,axis),axis)*Quaternion.Euler(0,58,0);
            Quaternion leftPose=BipHandRotation(axis+right*.021f,-right);
            Quaternion rightPose=BipHandRotation(axis-right*.021f,right);
            V leftRest=eye.TransformPoint(-.25f,-.48f,.13f);
            V rightRest=eye.TransformPoint(.25f,-.48f,.13f);
            float leftWeight=join*(1-part);
            if(leftWeight>.001f)
            {
                leftArmActive=true;
                leftShoulderCam=new V(-.19f,-.21f,.02f);
                leftElbowHintW=eye.TransformPoint(-.33f,-.38f,.09f);
                leftHandTargetW=V.Lerp(leftRest,prayer-right*.0225f-axis*.028f,leftWeight);
                leftHandRotW=Quaternion.Slerp(BipHandRotation(forward,-right),leftPose,leftWeight);
                leftFingerPose=leftWeight>.3f?FingerPose.Sampeah:FingerPose.Relaxed;
            }

            // Roll into a pinch, lift clear of the rim, then press straight down into the ash.
            Quaternion bundle=Quaternion.Slerp(hold,shrinePlantedIncenseRoot.rotation,carry);
            V ash=shrinePlantedIncenseRoot.TransformPoint(AshDepth);
            V stem=V.Lerp(rightRest,prayer-axis*.028f,rise);
            stem=V.Lerp(stem,ash+V.up*(.113f*(1-press)),carry)
                +(right*.06f+V.up*.052f)*Mathf.Sin(Mathf.PI*carry);
            if(!shrineOffered)threeIncenseModel.SetPositionAndRotation(stem,bundle);

            if(lower>=1)return;
            Quaternion pinch=BipHandRotation(forward-right*.33f-V.up*.18f,right+V.up*.48f);
            Quaternion rest=BipHandRotation(forward-V.up*.52f,right);
            float grip=Mathf.Max(1-rise,part);
            rightArmActive=true;
            rightHandRotW=Quaternion.Slerp(Quaternion.Slerp(rightPose,pinch,grip),rest,lower);
            V wrist=V.Lerp(stem+right*.0225f,stem+bundle*V.up*.066f-pinch*PinchOffset*1.04f,grip);
            wrist+=release*(right*.055f-forward*.025f);
            rightHandTargetW=V.Lerp(wrist,rightRest,lower);
            rightShoulderCam=new V(.19f,-.21f,.025f);
            V stretch=eye.InverseTransformPoint(rightHandTargetW)-rightShoulderCam;
            rightShoulderCam+=stretch.normalized*Mathf.Clamp(stretch.magnitude-.45f,0,.19f);
            rightElbowHintW=eye.TransformPoint(.34f,-.38f,.09f);
            rightFingerPose=release>.05f?FingerPose.Relaxed:grip>.42f?FingerPose.CoffeePinch:FingerPose.Sampeah;
        }

        void TickIncenseSmoke()
        {
            for(int p=0;p<incenseSmokePuffs.Length;p++)
            {
                var puff=incenseSmokePuffs[p];
                float cycle=Mathf.Repeat(Time.time*.8f+p/(float)incenseSmokePuffs.Length,1);
                float sway=Mathf.Sin(Time.time*2.6f-cycle*5)*.015f*cycle;
                puff.localPosition=new V((p%3-1)*.019f+sway,.24f+cycle*.16f,0);
                float width=Mathf.Lerp(.002f,.009f,cycle)*Mathf.Sin(cycle*Mathf.PI);
                puff.localScale=new V(width,width*5.2f,width);
            }
        }
    }
}
