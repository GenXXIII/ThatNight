using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        // The body atlas already has a woven shirt and a skin island at each wrist.
        // Turn the shirt back over its own edge just below the elbow.
        void RolledCuff(Transform fore,Transform hand)
        {
            if(!fore||!hand||!fpsSkinMat)return;
            var axis=(hand.position-fore.position).normalized;
            var across=V.Cross(axis,hand.up).normalized;
            var up=V.Cross(axis,across);
            float length=V.Distance(fore.position,hand.position);
            Vector2[] profile={
                new(.46f,.039f),new(.47f,.048f),new(.49f,.051f),
                new(.52f,.051f),new(.53f,.049f),new(.54f,.051f),
                new(.63f,.048f),new(.66f,.047f),new(.67f,.045f),
                new(.68f,.047f),new(.71f,.046f),new(.72f,.043f),
                new(.72f,.032f),new(.69f,.031f)
            };
            const int count=32;
            var verts=new V[profile.Length*(count+1)];
            var uv=new Vector2[verts.Length];
            var tri=new int[(profile.Length-1)*count*6];
            int index=0;
            for(int i=0;i<profile.Length;i++)
            for(int j=0;j<=count;j++)
            {
                int k=i*(count+1)+j;
                float a=2*Mathf.PI*(j%count)/count;
                float fold=.0017f*Mathf.Sin(a*4+i*.14f)+.0011f*Mathf.Cos(a*7);
                V ring=across*Mathf.Cos(a)+up*Mathf.Sin(a);
                V p=axis*(length*profile[i].x+.003f*Mathf.Sin(2*a)) + ring*(profile[i].y+fold);
                verts[k]=fore.InverseTransformVector(p);
                uv[k]=new Vector2(.36f+.26f*j/count,.79f+profile[i].x*.13f);
                if(i==0||j==count)continue;
                int b=k-count-1;
                tri[index++]=b;tri[index++]=b+1;tri[index++]=k;
                tri[index++]=k;tri[index++]=b+1;tri[index++]=k+1;
            }
            var mesh=new Mesh{name="Rolled shirt cuff",vertices=verts,uv=uv,triangles=tri};
            mesh.RecalculateNormals();
            gearMeshes.Add(mesh);
            var sleeve=new GameObject("Turned cuff");
            sleeve.transform.SetParent(fore,false);
            sleeve.AddComponent<MeshFilter>().sharedMesh=mesh;
            var fabric=sleeve.AddComponent<MeshRenderer>();
            fabric.sharedMaterial=fpsSkinMat;
            fabric.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Absolute angles from the palm, in proximal, middle and distal order.
        // Matching the contact surface this way avoids adding a second curl to the
        // imported little finger and keeps the thumb opposite the working fingers.
        static V GripJoint(FingerPose pose,int f,int j,bool left,float breath)
        {
            float sign=left?-1:1;
            float fan=(1.5f-f)*sign;
            Vector3 angles;
            switch(pose)
            {
                case FingerPose.Wheel:
                case FingerPose.Kettle:
                case FingerPose.TorchFist:
                    angles=new V(39,104,163)+new V(3,3,2)*f;
                    if(f==3)angles+=new V(-6,6,9);
                    if(pose==FingerPose.Wheel)angles+=new V(0,-3,-6);
                    fan*=.016f;
                    break;
                case FingerPose.Cup:
                    // Only the index and middle fingers enter the small loop.
                    angles=f<2?new V(32,102,159):new V(51,119,168);
                    fan*=.035f;
                    break;
                case FingerPose.CoffeePinch:
                case FingerPose.Pinch:
                case FingerPose.Sachet:
                    angles=f==0?new V(19,81,145):f==1?new V(29,84,127):
                        f==2?new V(37,96,139):new V(42,107,149);
                    if(pose==FingerPose.Sachet&&f>0)angles-=new V(9,21,25);
                    fan*=.028f;
                    break;
                case FingerPose.Phone:
                    angles=new V(14,46,74)+new V(3,4,4)*f;
                    fan*=.078f;
                    break;
                case FingerPose.OpenPalm:
                    angles=new V(2,6,9)+new V(1,1,1)*f;
                    fan*=.15f;
                    break;
                case FingerPose.Hook:
                case FingerPose.SupportWrap:
                    angles=new V(23,78,122)+new V(3,4,5)*f;
                    fan*=.037f;
                    break;
                case FingerPose.ScreenTap:
                    angles=f==0?new V(1,5,9):new V(29,83,127)+new V(3,4,4)*f;
                    fan*=.024f;
                    break;
                default:
                    angles=new V(10,27,36)+new V(3,6,6)*f+V.one*breath;
                    fan*=.075f;
                    break;
            }
            float angle=angles[j]*Mathf.Deg2Rad;
            return new V(-Mathf.Cos(angle),Mathf.Sin(angle),fan);
        }

        static V GripThumb(FingerPose pose,int joint,bool left)
        {
            float s=left?-1:1;
            if(pose==FingerPose.CoffeePinch||pose==FingerPose.Pinch||pose==FingerPose.Sachet)
                return joint==0?new V(-1,.44f,.33f*s):joint==1?new V(-1,.22f,-.18f*s):new V(-1,.12f,-.44f*s);
            if(pose==FingerPose.Cup||pose==FingerPose.Wheel||pose==FingerPose.Kettle||pose==FingerPose.TorchFist)
                return joint==0?new V(-.87f,.55f,.54f*s):joint==1?new V(-.87f,.53f,-.35f*s):new V(-.27f,.23f,-s);
            if(pose==FingerPose.OpenPalm)return new V(-1,.12f,(joint==0?.86f:.28f)*s);
            return new V(-1,joint==0?.49f:.38f,(joint==0?.61f:.07f)*s);
        }
    }
}
