using UnityEngine;
using V=UnityEngine.Vector3;
using static ThatNight.ChapterTwo.VillageMotorbike;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        // The 18.2 cm wheel has a tilted steering column. Use its moving rim
        // as the grip reference, independent of the player's free look.
        void WheelHands()
        {
            if(!wheelInView)return;
            var wheel=wheelInView;
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                float release=Ramp(wheelRelease,i*.27f,.73f+i*.27f);
                if(release>=1)continue;
                float angle=(39+2*Mathf.Sin(Time.time*1.3f+i))*Mathf.Deg2Rad;
                V radial=wheel.TransformDirection(side*Mathf.Cos(angle),Mathf.Sin(angle),0);
                V contact=wheel.position+radial*.182f;
                V fingers=(wheel.forward-radial*.26f).normalized;
                Quaternion grip=BipHandRotation(fingers,radial);
                V wrist=contact-grip*new V(-.078f,.03f,0)*1.04f;
                V rest=sedan.TransformPoint(-.375f+side*.24f,.68f,-.018f);
                wrist=V.Lerp(wrist,rest,release)-sedan.forward*(.048f*Mathf.Sin(release*Mathf.PI));
                Quaternion relax=BipHandRotation(sedan.forward-sedan.up,sedan.right*side);
                V elbow=sedan.TransformPoint(-.375f+side*.33f,.76f,-.095f);
                V shoulder=view.transform.InverseTransformPoint(sedan.TransformPoint(-.375f+side*.19f,1.053f,-.25f));
                if(i==0)
                {
                    leftArmActive=true;leftShoulderCam=shoulder;
                    leftHandTargetW=wrist;leftElbowHintW=elbow;
                    leftHandRotW=Quaternion.Slerp(grip,relax,release);
                    leftFingerPose=release>.12f?FingerPose.Relaxed:FingerPose.Wheel;
                }
                else
                {
                    rightArmActive=true;rightShoulderCam=shoulder;
                    rightHandTargetW=wrist;rightElbowHintW=elbow;
                    rightHandRotW=Quaternion.Slerp(grip,relax,release);
                    rightFingerPose=release>.12f?FingerPose.Relaxed:FingerPose.Wheel;
                }
            }
        }

        void FinishSedan()
        {
            if(!sedan)return;
            ChapterTwoRealisticSedan.BuildOrUpgrade(sedan,villageMats);
        }
    }
}
