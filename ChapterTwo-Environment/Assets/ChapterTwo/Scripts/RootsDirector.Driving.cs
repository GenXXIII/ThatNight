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
            var trimRenderer=sedan.Find("Trim")?.GetComponent<Renderer>();
            var rearRenderer=sedan.Find("Rear lights")?.GetComponent<Renderer>();
            if(!trimRenderer||!rearRenderer)return;
            var trim=Node(sedan,"Road trim",V.zero);
            var chrome=trimRenderer.sharedMaterial;
            var red=rearRenderer.sharedMaterial;
            var plate=new Material(Shader.Find("Standard"));
            plate.mainTexture=Resources.Load<Texture2D>("ChapterTwo/Textures/Car_KhmerPlate");
            plate.SetFloat("_Glossiness",.20f);
            villageMats.Add(plate);
            Box(trim,new V(0,.692f,-2.046f),new V(.48f,.157f,.022f),chrome);
            Box(trim,new V(0,.692f,-2.06f),new V(.435f,.135f,.008f),plate);
            Box(trim,new V(0,.486f,-2.06f),new V(1.78f,.088f,.11f),chrome);
            Box(trim,new V(0,.82f,-2.045f),new V(.82f,.021f,.016f),barrelMetal);
            Box(trim,new V(0,.991f,-1.068f),new V(1.6f,.104f,.16f),gunDark);
            for(int side=-1;side<=1;side+=2)
            {
                Box(trim,new V(side*.886f,.59f,-.117f),new V(.04f,.045f,2.52f),chrome);
                Box(trim,new V(side*.891f,.704f,-.30f),new V(.021f,.43f,.011f),gunDark);
                for(int i=0;i<2;i++)
                    Box(trim,new V(side*.911f,.842f,-1.19f+i*1.08f),new V(.027f,.034f,.158f),barrelMetal);
                for(int row=0;row<3;row++)
                    Box(trim,new V(side*.626f,.72f+row*.045f,-2.078f),new V(.40f,.022f,.016f),red);
                Box(trim,new V(side*.59f,1.11f,-.922f),new V(.37f,.22f,.145f),gunDark);
            }
            BatchRigidParts(trim);
            CabinGlass();
        }

        void CabinGlass()
        {
            // Outward-facing panes keep the driver's line of sight clear. The upper
            // corners land on the roof rails and the lower edge follows the doors.
            var window=Node(sedan,"Tinted cabin glass",V.zero).gameObject;
            var mesh=new Mesh{name="Sedan exterior glazing"};
            mesh.vertices=new[]{
                new V(-.803f,.95f,-1.48f),new V(-.803f,1.55f,-1.02f),
                new V(-.803f,1.55f,.42f),new V(-.803f,.95f,.89f),
                new V(.803f,.95f,-1.48f),new V(.803f,1.55f,-1.02f),
                new V(.803f,1.55f,.42f),new V(.803f,.95f,.89f)};
            mesh.triangles=new[]{0,2,1,0,3,2, 4,5,6,4,6,7, 0,1,5,0,5,4, 3,7,6,3,6,2};
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            gearMeshes.Add(mesh);
            window.AddComponent<MeshFilter>().sharedMesh=mesh;
            var glass=new Material(Shader.Find("Standard")){color=new Color(.078f,.125f,.16f)};
            glass.SetFloat("_Glossiness",.64f);
            glass.SetFloat("_Metallic",.23f);
            villageMats.Add(glass);
            var renderer=window.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=glass;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
