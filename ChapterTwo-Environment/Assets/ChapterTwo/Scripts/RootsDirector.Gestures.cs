using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        bool finalGrip,showingLead,sawTree,sawJewel,reviewAim,stirring;
        float aim,gestureClock;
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

        void CheckLead(V eye)
        {
            if(review||player.Aiming||Input.GetMouseButton(0)||Cursor.lockState!=CursorLockMode.Locked)return;
            Focus item=!foundLetter?Focus.Letter:entrance<1?Focus.Entrance:!openedCase?Focus.Case:
                bedroom<1?Focus.Bedroom:!readDiary?Focus.Journal:Focus.None;
            if(item==Focus.None||studied.Contains(item))return;
            V d=Aim(item)-eye;
            if(d.magnitude>5.4f||d.magnitude<1.8f||V.Dot(view.transform.forward,d.normalized)<.32f)return;
            if(Physics.Raycast(eye,d.normalized,d.magnitude-.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return;
            studied.Add(item);
            StartCoroutine(Study(Aim(item),item==Focus.Journal?28:39));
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

        void StartDoor()
        {
            float fraction=dragging==Focus.Entrance?entrance:bedroom;
            if(fraction<.01f)effects.PlayOneShot(doorStop,.39f);
            hingeAudio.clip=doorCreak;
            hingeAudio.volume=.58f;
            hingeAudio.pitch=dragging==Focus.Entrance?.71f:.87f;
            hingeAudio.time=.015f+fraction*.37f;
            hingeAudio.Play();
        }

        void ReleaseDoor()
        {
            hingeAudio.Stop();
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
            float u=Mathf.Clamp01(gestureClock/.68f);
            reachAmount=Ease(u*2.4f)*(1-Ease((u-.62f)/.38f));
            if(u<1)return;
            var item=handling;
            handling=Focus.None;
            player.LockAction(false);
            Examine(item);
        }

        void DeskHands()
        {
            // Keep hands completely hidden until the player holds Left Mouse Button to type
            bool holding=typing&&(review||Input.GetMouseButton(0));
            typeRaise=Mathf.MoveTowards(typeRaise,holding?1f:0f,Time.deltaTime*(holding?7.2f:8.0f));
            bool visible=typeRaise>0.01f;
            float lift=Ease(typeRaise);
            for(int i=0;i<2;i++)
            {
                var hand=i==0?typeLeft:typeRight;
                Show(hand,visible);
                if(!visible)continue;
                float side=i==0?-1f:1f;
                // Realistic alternating keystrokes across home/top keyboard rows
                float phase=Time.time*16.5f+i*Mathf.PI;
                float keyStrike=holding?Mathf.Pow(Mathf.Max(0f,Mathf.Sin(phase)),1.6f):0f;
                float rowShift=Mathf.Sin(Time.time*(3.1f+i*0.9f)+i*1.7f);
                float colShift=Mathf.Cos(Time.time*(4.3f-i*0.7f)+i*2.3f);
                float dropOffset=(1f-lift)*0.15f;
                V keyPos=DeskPoint(
                    side*(0.095f+0.022f*colShift),
                    0.876f-0.013f*keyStrike-dropOffset,
                    0.342f+0.018f*rowShift-dropOffset*0.65f);
                hand.position=keyPos;
                hand.rotation=screen.parent.rotation*Quaternion.Euler(
                    12f+8f*keyStrike+(1f-lift)*24f,
                    -side*(8f+4f*colShift),
                    side*(86f-5f*keyStrike));
                hand.GetComponent<MeshFilter>().sharedMesh=keyStrike>0.42f?tapHand:open;
            }
        }

        void Gesture()
        {
            if(finalGrip)
            {
                Show(reach,true);
                reach.localPosition=new V(.089f,-.085f,.368f);
                reach.localRotation=Quaternion.Euler(-18,-30,-64);
                reach.GetComponent<MeshFilter>().sharedMesh=curled;
                return;
            }
            if(stirring)
            {
                var spoon=coffeeMug.Find("Spoon");
                reach.SetPositionAndRotation(spoon.position+spoon.up*.072f+new V(.065f,.025f,-.083f),
                    Quaternion.Euler(14,-19,38));
                reach.GetComponent<MeshFilter>().sharedMesh=curled;
                Show(reach,true);return;
            }
            var item=dragging!=Focus.None?dragging:handling;
            if(playing&&handling==Focus.None)
                reachAmount=Mathf.MoveTowards(reachAmount,dragging!=Focus.None?1:0,Time.deltaTime*5);
            Show(reach,reachAmount>.001f&&!diaryUI.IsOpen&&panel==Panel.None);
            if(!reach.gameObject.activeSelf)return;
            float grip=Ease(reachAmount);
            V end=new(.06f,-.023f,.389f);
            float roll=71;
            if(item!=Focus.None)
            {
                var local=view.transform.InverseTransformPoint(Aim(item));
                end+=V.ClampMagnitude(new V(local.x,local.y,0)*.24f,.12f);
                if(item==Focus.Entrance||item==Focus.Bedroom)
                {
                    float swing=Ease(item==Focus.Entrance?entrance:bedroom);
                    end+=new V((item==Focus.Entrance?1:-1)*.135f*swing,.02f,.12f*swing);
                    roll=25-46*swing;
                }
                if(item==Focus.Mirror) {end.x+=.09f*Mathf.Sin(gestureClock*8);roll=8;}
                if(item==Focus.Case)end.y+=.09f*Ease(gestureClock*2);
                if(item==Focus.Save)end.x+=.05f*Mathf.Sin(gestureClock*14);
                if(item==Focus.Letter||item==Focus.Journal)roll=42;
            }
            reach.localPosition=V.Lerp(new V(.23f,-.32f,.24f),end,grip);
            reach.localRotation=Quaternion.Euler(-10,-20,roll);
            reach.GetComponent<MeshFilter>().sharedMesh=grip>.76f&&item!=Focus.Mirror?tapHand:open;
        }
    }
}
