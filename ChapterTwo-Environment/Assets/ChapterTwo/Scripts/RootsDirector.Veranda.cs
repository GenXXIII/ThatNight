using System.Collections;
using UnityEngine;
using V=UnityEngine.Vector3;
using Mode=ThatNight.ChapterTwo.Ch2AnimMode;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        const int StairCount=12;
        static V StairPoint(float step)=>new(0,.12f+step*.2f,-7.16f+step*.28f);

        IEnumerator AuntWalk(string name,V eye,params V[] route)
        {
            if(skip)yield break;
            var aunt=cast.AuntMother;
            var lengths=new float[route.Length];
            for(int i=1;i<route.Length;i++)lengths[i]=lengths[i-1]+V.Distance(route[i-1],route[i]);
            float length=lengths[lengths.Length-1];
            V At(float distance)
            {
                int i=1;
                while(i<route.Length-1 && distance>lengths[i])i++;
                return V.Lerp(route[i-1],route[i],Mathf.InverseLerp(lengths[i-1],lengths[i],distance));
            }
            var start=aunt.transform.rotation;
            aunt.mode=Mode.WalkNatural;
            aunt.PrimeWalk(.6f);
            int last=aunt.Footfall;
            yield return Shot(name,length/1.19f+.55f,t=>{
                float u=Mathf.Clamp01((t-.08f)/.92f);
                float d=length*(u<.12f?u*u/.24f:u>.88f?.88f-(1-u)*(1-u)/.24f:u-.06f)/.88f;
                V pos=At(d);
                V heading=V.ProjectOnPlane(At(d+.45f)-At(d-.25f),V.up);
                if(heading.sqrMagnitude>.0001f)
                    aunt.transform.rotation=Quaternion.Slerp(start,Quaternion.LookRotation(heading),Ramp(t,0,.17f));
                aunt.transform.position=pos;
                aunt.lookWorldPos=pos+aunt.transform.forward*1.7f+V.up*1.37f;
                if(last!=aunt.Footfall)
                {
                    last=aunt.Footfall;
                    var clip=shoes[(int)(pos.y>2?Surface.Wood:Surface.Dirt),shoeIndex++%4];
                    if(clip&&!review)steps.PlayOneShot(clip,.32f);
                }
                float close=Mathf.InverseLerp(4.7f,2.2f,V.Distance(eye,pos));
                Look(eye,pos+V.up*Mathf.Lerp(.94f,1.19f,close),Mathf.Lerp(30,43,close));
            });
            aunt.mode=Mode.StandingConverse;
            aunt.lookWorldPos=eye;
        }

        IEnumerator OnStairs(bool ascending,V eye)
        {
            if(skip)yield break;
            var aunt=cast.AuntMother;
            Quaternion heading=homeFrame.rotation*Quaternion.Euler(0,ascending?0:180,0);
            Quaternion initial=aunt.transform.rotation;
            int last=0;
            aunt.mode=Mode.WalkNatural;
            yield return Shot(ascending?"26J_Climb":"26J_Descend",6.3f,t=>{
                float phase=Mathf.Clamp01((t-.075f)/.925f)*(StairCount+1);
                int index=Mathf.Min((int)phase,StairCount);
                float f=phase-index;
                V Step(int i)=>homeFrame.TransformPoint(StairPoint(ascending?i:StairCount-i));
                V old=Step(Mathf.Max(0,index-1)),support=Step(index),next=Step(Mathf.Min(index+1,StairCount));
                // Lift before advancing up a riser. On descent reach out before lowering the foot.
                V moving=V.Lerp(old,next,Ramp(f,ascending?.25f:0,ascending?1:.75f));
                moving.y=Mathf.Lerp(old.y,next.y,Ramp(f,ascending?0:.32f,ascending?.68f:1))+.063f*Mathf.Sin(f*Mathf.PI);
                V centre=V.Lerp((old+support)*.5f,(support+next)*.5f,f)-V.up*(.055f*Mathf.Sin(Mathf.PI*t));
                aunt.transform.SetPositionAndRotation(centre,Quaternion.Slerp(initial,heading,Ramp(t,0,.074f)));
                aunt.lookWorldPos=next+heading*V.forward*.94f+V.up*.52f;
                aunt.StairLeft=index%2==0?moving:support;
                aunt.StairRight=index%2==0?support:moving;
                aunt.OnSteps=t>.074f&&t<1;
                if(index!=last)
                {
                    last=index;
                    var clip=shoes[(int)Surface.Wood,shoeIndex++%4];
                    if(clip&&!review)steps.PlayOneShot(clip,.33f);
                }
                Look(eye,centre+V.up*.96f,29);
            });
            aunt.OnSteps=false;
            aunt.mode=Mode.StandingConverse;
        }

        IEnumerator FetchPacket(V playerEye,V meet,V shelf)
        {
            allowGlance=false;
            var aunt=cast.AuntMother;
            V foot=homeFrame.TransformPoint(StairPoint(0));
            V landing=homeFrame.TransformPoint(StairPoint(StairCount));
            V cabinet=homeFrame.TransformPoint(.24f,2.52f,-2.48f);
            V side=homeFrame.TransformPoint(-4.6f,2.1f,-8.37f);
            V close=homeFrame.TransformPoint(1.02f,4.04f,-3.29f);
            yield return AuntWalk("26J_ToStairs",playerEye,meet,homeFrame.TransformPoint(0,.02f,-7.96f),foot);
            yield return OnStairs(true,side);
            yield return AuntWalk("26J_Landing",side,landing,cabinet);
            if(skip)yield break;
            var target=Target("Reach for packet",aunt.RightHandBone.position);
            V rest=target.position;
            Quaternion start=aunt.transform.rotation;
            aunt.rightHandIkTarget=target;
            aunt.lookWorldPos=shelf;
            yield return Shot("26J_FetchIncense",2.25f,t=>{
                float reach=Ramp(t,.12f,.51f);
                float lift=Ramp(t,.55f,.93f);
                aunt.transform.rotation=Quaternion.Slerp(start,homeFrame.rotation*Quaternion.Euler(0,24,0),Ramp(t,0,.34f));
                V packet=shelf+V.up*(.18f*lift)-homeFrame.forward*(.24f*lift);
                incensePackModel.position=packet;
                target.position=V.Lerp(rest,packet-homeFrame.forward*.075f,reach);
                Look(close,V.Lerp(Head(aunt),packet,.5f+.27f*reach),27);
            },null,.67f);
            aunt.rightHandIkTarget=null;
            Destroy(target.gameObject);
            if(skip)yield break;
            receivingIncense=true;
            incenseReceiveT=-1;
            yield return AuntWalk("26J_Return",side,cabinet,landing);
            yield return OnStairs(false,side);
            yield return AuntWalk("26J_Carry",playerEye,foot,homeFrame.TransformPoint(0,.02f,-7.96f),meet);
            Quaternion face=Quaternion.LookRotation(V.ProjectOnPlane(playerEye-meet,V.up));
            start=aunt.transform.rotation;
            yield return Shot("26J_Offer",.82f,t=>{
                aunt.transform.rotation=Quaternion.Slerp(start,face,Ease(t));
                Look(playerEye,meet+V.up*Mathf.Lerp(1.19f,1.38f,Ease(t)),31+7*Ease(t));
            });
            allowGlance=true;
        }
    }
}