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

        V leanAnchor;

        float ActiveHoldProgress()
        {
            if(activeOpening!=null)
                return Mathf.Clamp01(Mathf.Abs(activeOpening.fraction-activeOpening.dragStart)/OpeningHoldThreshold);
            if(activeBox!=null)
                return Mathf.Clamp01(Mathf.Abs(activeBox.fraction-activeBox.dragStart)/OpeningHoldThreshold);
            return 0f;
        }

        void BeginHandling(Focus item)
        {
            handling=item;
            leanAnchor=Aim(item);
            gestureClock=0;
            player.LockAction(true);
        }

        void TickHandling()
        {
            float dur=handling==Focus.Save?.18f:.30f;
            gestureClock=Mathf.Min(dur,gestureClock+Time.deltaTime);
            float prog=Mathf.Clamp01(gestureClock/dur);
            reachAmount=Ramp(prog,.04f,.65f);

            if(prog>=1f)
            {
                var item=handling;
                handling=Focus.None;
                reachAmount=0f;
                player.LockAction(false);
                Examine(item);
            }
        }

        // One beat per character, alternating hands. A finger lifts while its neighbour lands.
        static readonly int[] KeyPattern={0,1,2,0,1,3,0,2,3,1,2,0,1,2,0,3};
        Vector4 TypingFingers(int hand)
        {
            Vector4 taps=Vector4.zero;
            int beat=Mathf.FloorToInt(typingBeat);
            for(int i=beat-1;i<=beat+1;i++)
            {
                if(i<0||(i&1)!=hand)continue;
                float distance=Mathf.Abs(typingBeat-i-.66f);
                float press=1-Ramp(distance,0,.74f);
                int finger=KeyPattern[i%KeyPattern.Length];
                taps[finger]+=press;
                taps[(finger+1)%4]-=.19f*press;
            }
            return taps;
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
                Vector4 taps=holding?TypingFingers(i):Vector4.zero;
                float keyStrike=Mathf.Max(Mathf.Max(taps.x,taps.y),Mathf.Max(taps.z,taps.w));
                float rowShift=.62f*Mathf.Sin(typingBeat*.47f+i);
                float colShift=.52f*Mathf.Cos(typingBeat*.37f+i)+.46f*(taps.w-taps.x);
                float dropOffset=(1f-lift)*0.15f;

                // Wrist position right at the laptop palm-rest so real sculpted fingers land cleanly on the black keys!
                V wristPos=DeskPoint(
                    side*(0.088f+0.018f*colShift),
                    0.885f-0.004f*keyStrike-dropOffset,
                    0.322f+0.022f*rowShift-dropOffset*0.55f);
                V fDir=(deskFwd-deskRight*(side*0.14f)-deskUp*(0.134f+0.014f*keyStrike)).normalized;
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
                    leftTaps=taps;
                }
                else
                {
                    rightArmActive=true;
                    rightHandTargetW=wristPos;
                    rightHandRotW=rot;
                    rightElbowHintW=elbow;
                    rightShoulderCam=new V(.22f,-.24f,-.06f);
                    rightFingerPose=holding?FingerPose.TypingTap:FingerPose.TypingHover;
                    rightTaps=taps;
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
            bool boxDrag=activeBox!=null;
            bool working=door||boxDrag||handling!=Focus.None;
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
            else if(boxDrag)
            {
                contactPoint=activeBox.WorldLatch();
                contactNormal=-view.transform.forward;
                contactPose=activeBox.dragOpening?FingerPose.Hook:FingerPose.OpenPalm;
            }
            else if(handling!=Focus.None)
            {
                contactPoint=Aim(handling);
                contactNormal=-view.transform.forward;
                contactPose=FingerPose.Pinch;
                if(handling==Focus.Journal&&diary)
                    contactPoint+=V.ProjectOnPlane(view.transform.position-contactPoint,V.up).normalized*.064f;
            }

            bool extend=door&&!panelReleased||boxDrag||handling!=Focus.None;
            stow=Mathf.MoveTowards(stow,extend||handTravel>0?1:0,dt*7.2f);
            if(!extend||stow>=1)
                handTravel=Mathf.MoveTowards(handTravel,extend?1:0,dt*(extend?2.65f:3.05f));
            if(working)
            {
                float bend=door||boxDrag?Ease(handTravel):Ramp(gestureClock,.025f,.43f);
                V leanPt=door?contactPoint:boxDrag?activeBox.WorldAim():leanAnchor;
                player.LeanTo(leanPt,bend,door,dt);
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
            V pad=press?new V(-.094f,.012f,0):contactPose==FingerPose.Pinch
                ?new V(PinchOffset.x,PinchOffset.y,side*PinchOffset.z):new V(-.105f,.04f,0);
            V contact=point+normal*(press?.014f:.006f)-palm*pad*1.04f;
            V shoulder=new V(side*.18f,-.20f,.035f);
            // Protract the shoulder before straightening the elbow. Keep bone lengths fixed.
            V extension=contact-shoulder;
            // Once the leaf swings beyond reach, let it coast instead of stretching the arm.
            if(carryingDoor&&handTravel>=.99f&&extension.magnitude>.715f)panelReleased=true;
            shoulder+=extension.normalized*(u*Mathf.Clamp(extension.magnitude-.47f,0,.055f));
            V end=shoulder+V.ClampMagnitude(contact-shoulder,.50f);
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
        static readonly V PinchOffset=new V(-.11f,.034f,.024f);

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
            rightShoulderCam+=extension.normalized*Mathf.Clamp(extension.magnitude-.46f,0,.06f);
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
            if(steam!=null&&(brewReach>0||stirring))CoffeeSteam();
            if(brewReach>0){BrewHand();return;}
            if(stirring)
            {
                if(!heldSpoon)heldSpoon=coffeeMug.Find("Spoon");
                var spoon=heldSpoon;
                if(!spoon)return;
                // Maintain the same pinch through pickup, stirring and release.
                brewGrip=spoon.position+spoon.up*.066f;
                brewLeft=false;
                brewPose=FingerPose.CoffeePinch;
                brewReach=spoonWeight;
                if(spoonWeight>0)BrewHand();
                brewReach=0;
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
                // Carry the retrieved packet at her side until she reaches Opharn.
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
            rightShoulderCam+=reach.normalized*Mathf.Clamp(reach.magnitude-.46f,0,.065f);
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

        const float PlantTime=1.82f;
        V prayerChest;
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
                // Walk cleanly to an unobstructed road-facing stance (0.74m clear of the single pillar collider!)
                V shrineFront=V.ProjectOnPlane(-shrinePlantedIncenseRoot.forward,V.up).normalized;
                if(shrineFront.sqrMagnitude<0.01f)shrineFront=V.left;
                V stance=bowl+shrineFront*0.74f;
                V lookTarget=bowl+V.up*.11f;

                // If standing beside or behind the shrine, step cleanly out toward the road first so the pillar never blocks the path
                V toPlayer=V.ProjectOnPlane(eye.position-bowl,V.up);
                bool needClearArc=V.Dot(toPlayer,shrineFront)<0.35f;
                V waypoint=bowl+shrineFront*1.12f;

                float bestDist=float.MaxValue,stuckTime=0f;
                for(float elapsed=0;elapsed<1.65f;elapsed+=Time.deltaTime)
                {
                    V walkGoal=needClearArc?waypoint:stance;
                    float tol=needClearArc?0.22f:0.12f;
                    bool arrived=player.StepTowardPoint(walkGoal,tol,Time.deltaTime,lookTarget);
                    V flatGap=V.ProjectOnPlane(walkGoal-eye.position,V.up);
                    float curDist=flatGap.magnitude;
                    if(needClearArc && (arrived || curDist<0.28f || elapsed>0.55f))
                    {
                        needClearArc=false;
                        bestDist=float.MaxValue;
                        stuckTime=0f;
                        continue;
                    }
                    if(curDist<bestDist-0.012f){bestDist=curDist;stuckTime=0f;}
                    else stuckTime+=Time.deltaTime;
                    if((arrived || stuckTime>0.24f) && elapsed>.22f && switchT>=1)break;
                    yield return null;
                }

                V upright=eye.position;
                Quaternion start=eye.rotation;
                Quaternion facing=Quaternion.LookRotation(bowl+V.up*.112f-upright);
                V forward=V.ProjectOnPlane(bowl-upright,V.up).normalized;
                // Keep joined hands anchored to the chest as the head bows over them.
                prayerChest=upright+facing*new V(0,-.194f,.37f);
                float reach=Mathf.Clamp(V.ProjectOnPlane(bowl-upright,V.up).magnitude-.42f,.09f,.36f);
                if(recordInserts)BeginInsert("Offering");
                Show(threeIncenseModel,true);
                Fx("BedsheetRustle",.14f);
                while(prayElapsed<5.86f)
                {
                    prayElapsed+=Time.deltaTime;
                    float t=prayElapsed;
                    float bow=PrayerBow(t);
                    float lean=Ramp(t,.62f,1.62f)*(1-Ramp(t,2.05f,2.8f));
                    V dip=forward*(.043f*bow+reach*lean)-V.up*(.084f*bow+.071f*lean);
                    eye.SetPositionAndRotation(upright+dip,Quaternion.Slerp(start,facing,Ramp(t,0,.58f))
                        *Quaternion.Euler(13*bow+3*lean,0,0));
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
                insertActive=false;
                prayingAtShrine=false;
                if(player)
                {
                    player.SyncView();
                    player.LockAction(false);
                }
            }
        }

        static float PrayerBow(float t)=>Ramp(t,3.24f,3.84f)*(1-Ramp(t,4.17f,4.89f));

        void ShrinePrayerHands()
        {
            float t=prayElapsed;
            if(t<=0)return;
            var eye=view.transform;
            V right=eye.right,forward=V.Cross(right,V.up);
            float rise=Ramp(t,0,.72f);
            float carry=Ramp(t,.67f,1.47f);
            float press=Ramp(t,1.47f,PlantTime);
            float release=Ramp(t,PlantTime,2.12f);
            float join=Ramp(t,2.04f,2.81f);
            float leftJoin=Ramp(t,1.96f,2.78f);
            float bow=PrayerBow(t);
            float lift=Ramp(t,2.78f,3.42f)*(1-Ramp(t,4.65f,5.31f));
            float lower=Ramp(t,5.28f,5.82f);

            // Gather the empty palms low, raise them as a pair, then incline the head.
            V prayer=prayerChest+V.up*(.081f*lift-.065f*bow)-forward*(.045f*lift-.025f*bow);
            V axis=(V.up+forward*(.36f-.23f*lift+.21f*bow)).normalized;
            Quaternion hold=Quaternion.LookRotation(V.Cross(right,axis),axis)*Quaternion.Euler(0,58,0);
            Quaternion leftPose=BipHandRotation(axis+right*.064f,-right);
            Quaternion rightPose=BipHandRotation(axis-right*.064f,right);
            V leftRest=eye.TransformPoint(-.25f,-.48f,.13f);
            V rightRest=eye.TransformPoint(.25f,-.48f,.13f);
            const float palmOffset=.0205f;
            if(leftJoin>0&&lower<1)
            {
                leftArmActive=true;
                leftShoulderCam=new V(-.19f,-.21f,.02f);
                leftElbowHintW=eye.TransformPoint(-.31f,-.42f,.09f);
                V gather=V.Lerp(leftRest,prayer-right*palmOffset,leftJoin)
                    +(forward*.072f+V.up*.048f)*Mathf.Sin(Mathf.PI*leftJoin);
                leftHandTargetW=V.Lerp(gather,leftRest,lower);
                leftHandRotW=Quaternion.Slerp(BipHandRotation(forward,-right),leftPose,
                    Ramp(t,1.98f,2.65f)*(1-lower));
                leftFingerPose=t>2.14f&&lower<.65f?FingerPose.Sampeah:FingerPose.Relaxed;
            }

            // Roll into a pinch, lift clear of the rim, then press straight down into the ash.
            Quaternion bundle=Quaternion.Slerp(hold,shrinePlantedIncenseRoot.rotation,carry);
            V ash=shrinePlantedIncenseRoot.TransformPoint(AshDepth);
            V stem=V.Lerp(rightRest,eye.TransformPoint(0,-.155f,.35f),rise);
            stem=V.Lerp(stem,ash+V.up*(.113f*(1-press)),carry)
                +(right*.06f+V.up*.052f)*Mathf.Sin(Mathf.PI*carry);
            if(!shrineOffered)threeIncenseModel.SetPositionAndRotation(stem,bundle);

            if(lower>=1)return;
            Quaternion pinch=BipHandRotation(forward-right*.33f-V.up*.18f,right+V.up*.48f);
            Quaternion rest=BipHandRotation(forward-V.up*.52f,right);
            rightArmActive=true;
            rightHandRotW=Quaternion.Slerp(Quaternion.Slerp(pinch,rightPose,Ramp(t,1.98f,2.68f)),rest,lower);
            V wrist=stem+bundle*V.up*.066f-pinch*PinchOffset*1.04f;
            wrist+=release*(right*.09f-forward*.083f+V.up*.025f);
            wrist=V.Lerp(wrist,prayer+right*palmOffset,join)
                +(right*.085f-V.up*.042f)*Mathf.Sin(Mathf.PI*join);
            rightHandTargetW=V.Lerp(wrist,rightRest,lower);
            rightShoulderCam=new V(.19f,-.21f,.025f);
            V stretch=eye.InverseTransformPoint(rightHandTargetW)-rightShoulderCam;
            rightShoulderCam+=stretch.normalized*Mathf.Clamp(stretch.magnitude-.45f,0,.055f);
            // Keep the forearm above the projecting front lip as the sticks go down.
            // Lead with the elbow out to the side, then tuck it back in for prayer.
            float clearLedge=Ramp(t,.65f,1.29f)*(1-Ramp(t,2.08f,2.62f));
            V outside=eye.position+right*.48f-forward*.075f-V.up*.17f;
            rightElbowHintW=V.Lerp(eye.TransformPoint(.31f,-.42f,.09f),outside,clearLedge);
            rightFingerPose=t>2.23f&&lower<.65f?FingerPose.Sampeah:release>.05f?FingerPose.Relaxed:FingerPose.CoffeePinch;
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
