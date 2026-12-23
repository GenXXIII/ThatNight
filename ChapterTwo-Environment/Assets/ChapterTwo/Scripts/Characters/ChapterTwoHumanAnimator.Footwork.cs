using UnityEngine;

namespace ThatNight.ChapterTwo
{
    public sealed partial class ChapterTwoHumanAnimator
    {
        struct Contact
        {
            internal bool planted;
            internal Vector3 position;
            internal Quaternion rotation;
        }
        Contact leftContact, rightContact;
        float contactWeight, strideBlend;
        internal bool OnSteps;
        internal Vector3 StairLeft,StairRight;

        void ResetContacts()
        {
            leftContact=rightContact=default;
            contactWeight=0;
            strideBlend=0;
        }

        void UpdateFootContacts(bool turning,float dt)
        {
            if(!IsWalking && !CanPivot)
            {
                ResetContacts();
                return;
            }
            strideBlend = Mathf.MoveTowards(strideBlend, IsWalking ? 1f : 0f, dt * (IsWalking ? 12f : 7f));
            float target = turning
                ? Mathf.InverseLerp(.02f, .16f, smoothedSpeed)
                : Mathf.InverseLerp(.04f, .45f, smoothedSpeed);
            contactWeight=Mathf.MoveTowards(contactWeight,target,dt*(target>contactWeight?10f:6f));
            if(OnSteps)contactWeight=1;
            if(contactWeight<=0){ ResetContacts();return; }
            float phase=gaitPhase/(2*Mathf.PI);
            Support(ref leftContact,lThigh,lCalf,lFoot,phase,-1,turning);
            Support(ref rightContact,rThigh,rCalf,rFoot,Mathf.Repeat(phase+.5f,1),1,turning);
        }

        // Aim the ankle ahead of the hip before touchdown. The previous frame's
        // solved ankle is already behind the hip and cannot be used as a new landing.
        float WalkStride => Mathf.Lerp(.68f, isMale ? 1.20f : 1.12f,
            Mathf.InverseLerp(.35f, 1.38f, smoothedSpeed));

        void Support(ref Contact foot,Transform hip,Transform knee,Transform ankle,float phase,int side,bool turning)
        {
            Transform toe = side < 0 ? lToe : rToe;
            if(!hip || !knee || !ankle || !toe) return;

            float stride = (WalkStride * strideBlend) / transform.lossyScale.y;
            float reach = Mathf.Min(.247f, stride * .218f);
            float swing = Mathf.InverseLerp(.55f, 1f, phase);
            float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f,.96f,phase));
            float rise = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.39f,.58f,phase));
            float roll = rise * (1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(.64f,.88f,phase)));
            float heel = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.85f,.98f,phase))
                       + 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.09f,phase));
            float lift = Mathf.Sin(Mathf.PI * swing);
            float forward = reach - Mathf.Min(.54f,phase) * stride;
            if(phase > .55f)
                forward = Mathf.Lerp(forward,reach + stride * (1-phase),travel);

            // Roll over the ball of the foot, then clear the ground in mid-swing.
            float y = .106f + .058f*roll + lift * (turning ? .028f : .038f);
            Vector3 position = transform.TransformPoint(side*(.093f+.014f*lift),y,forward);
            Vector3 toeAxis = transform.TransformDirection(new Vector3(side*.14f,-.73f,1));
            Quaternion flat = Quaternion.FromToRotation(toe.position-ankle.position,toeAxis)*ankle.rotation;
            Quaternion rotation = Quaternion.AngleAxis(23f*roll-9f*heel,transform.right)*flat;
            if(phase < .54f)
            {
                if(!foot.planted)
                {
                    foot.position = position;
                    foot.rotation = flat;
                    foot.planted = true;
                }
                float pin = 1 - rise;
                position = Vector3.Lerp(position,foot.position,pin);
                rotation = Quaternion.Slerp(rotation,foot.rotation,pin * (1-heel));
            }
            else foot.planted = false;
            if(OnSteps)
            {
                foot.planted=false;
                position=(side<0?StairLeft:StairRight)+transform.right*(side*.093f)+Vector3.up*(.106f*transform.lossyScale.y);
                rotation=flat;
            }
            rotation = Quaternion.Slerp(ankle.rotation,rotation,contactWeight);

            Vector3 offset=position-hip.position;
            float a=Vector3.Distance(hip.position,knee.position);
            float b=Vector3.Distance(knee.position,ankle.position);
            if(a<.01f||b<.01f||offset.sqrMagnitude<.001f)return;
            float length=Mathf.Clamp(offset.magnitude,Mathf.Abs(a-b)+.002f,(a+b)*.994f);
            var axis=offset.normalized;
            float projection=(a*a-b*b+length*length)/(2*length);
            float bend=Mathf.Sqrt(Mathf.Max(0,a*a-projection*projection));
            var pole=Vector3.ProjectOnPlane(transform.forward+side*.065f*transform.right,axis).normalized;
            Vector3 desiredKnee=hip.position+axis*projection+pole*bend;
            Quaternion upper=Quaternion.FromToRotation(knee.position-hip.position,desiredKnee-hip.position);
            hip.rotation=Quaternion.Slerp(Quaternion.identity,upper,contactWeight)*hip.rotation;
            Quaternion lower=Quaternion.FromToRotation(ankle.position-knee.position,position-knee.position);
            knee.rotation=Quaternion.Slerp(Quaternion.identity,lower,contactWeight)*knee.rotation;
            ankle.rotation=rotation;
        }
    }
}
