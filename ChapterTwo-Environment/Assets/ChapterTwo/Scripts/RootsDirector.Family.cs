using ThatNight.ChapterOne;
using UnityEngine;
using V=UnityEngine.Vector3;
using Mode=ThatNight.ChapterTwo.Ch2AnimMode;
using Mood=ThatNight.ChapterTwo.Ch2Emotion;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        RenderTexture printTexture;
        Material printPaper;

        // Load the baked 2010 Svay Chrum family photograph of the actual cast (1:1 parity with Edit Mode & zero startup stutter),
        // with automatic live-capture fallback if the static texture is ever missing.
        void CaptureFamilyPrint()
        {
            var baked2010 = Resources.Load<Texture2D>("ChapterTwo/Textures/Photo_FamilySvayChrum2010");
            Texture targetTex = baked2010;

            if (!targetTex)
            {
                Show(yard,false);Show(road,true);
                SetDay(.93f);
                cam.SetGrade(0,.045f,1.09f);
                // Four years earlier at home (Svay Chrum, 2010). Plain clothes, with the same face textures as the present-day cast.
                var sister=cast.ReturningActor("Bopha, 2010",false,KhmerCharacterStyle.GuestFemale1_EmeraldBridesmaid,.36f);
                var brother=cast.ReturningActor("Opharn, 2010",true,KhmerCharacterStyle.GuestMale2_YoungFriendNavy,.25f);
                void Younger(ChapterTwoHumanAnimator who,string face,float height)
                {
                    who.transform.localScale=new V(.91f,height,.93f);
                    foreach(var skin in who.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        if(skin.bones.Length<40||skin.sharedMaterials.Length<2)continue;
                        var slot=skin.sharedMaterials;
                        var material=new Material(slot[1]);
                        material.mainTexture=Resources.Load<Texture2D>("Characters/"+face+"_Head");
                        slot[1]=material;skin.sharedMaterials=slot;
                    }
                }
                Younger(brother,"GuestM4",.944f);
                Younger(sister,"Bride",.883f);
                var aunt=cast.AuntMother;
                Show(aunt.transform,true);
                V p=road.position+CanalPoint(12)+V.right*6.55f;
                V eye=p+new V(-2.89f,1.464f,0);
                Place(brother,p+new V(.07f,0,-.394f),-71,Mode.IdleOffice,Mood.Joyful);
                Place(aunt,p+new V(-.06f,0,0),-91,Mode.IdleOffice,Mood.Joyful);
                Place(sister,p+new V(.015f,0,.388f),-108,Mode.IdleOffice,Mood.Joyful);
                foreach(var subject in new[]{aunt,brother,sister})
                {
                    subject.lookWorldPos=eye;
                    subject.SnapPoseImmediate();
                }
                var key=Practical(p+new V(-1.67f,2.61f,-.97f),new Color(1,.88f,.73f),1.78f,5);
                var fill=Practical(p+new V(-1.31f,1.63f,1.18f),new Color(.89f,.93f,1),.99f,3);
                var prior=view.targetTexture;
                var active=RenderTexture.active;
                printTexture=new RenderTexture(1200,900,24){name="Opharn, Auntie and Bopha 2010",antiAliasing=2};
                var negative=RenderTexture.GetTemporary(1200,900,24);
                var faded=new Material(Resources.Load<Shader>("ChapterTwo/Print2001"));
                view.targetTexture=negative;
                view.aspect=4f/3;
                view.transform.position=eye;
                view.transform.LookAt(p+V.up*1.31f);
                cam.SetLens(58,3.14f,.45f,.64f);
                try
                {
                    view.Render();
                    Graphics.Blit(negative,printTexture,faded);
                    if(review)
                    {
                        RenderTexture.active=printTexture;
                        var photo=new Texture2D(1200,900,TextureFormat.RGB24,false);
                        photo.ReadPixels(new Rect(0,0,1200,900),0,0);
                        photo.Apply();
                        System.IO.Directory.CreateDirectory(cam.CaptureOutputDir);
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(cam.CaptureOutputDir,"Family.png"),photo.EncodeToPNG());
                        Destroy(photo);
                    }
                }
                finally
                {
                    view.targetTexture=prior;
                    view.ResetAspect();
                    RenderTexture.active=active;
                    RenderTexture.ReleaseTemporary(negative);Destroy(faded);
                    Show(road,false);
                    foreach(var subject in new[]{sister,brother})
                    {
                        foreach(var skin in subject.GetComponentsInChildren<SkinnedMeshRenderer>())
                            if(skin.bones.Length>=40&&skin.sharedMaterials.Length>=2)Destroy(skin.sharedMaterials[1]);
                        Show(subject.transform,false);
                    }
                    Show(aunt.transform,false);
                    key.enabled=fill.enabled=false;
                    Destroy(key.gameObject);Destroy(fill.gameObject);
                }
                targetTex = printTexture;
            }

            // Ensure crisp smooth photographic finish (strip any stray PBR bump map so the 2010 print looks real!)
            printPaper = new Material(Shader.Find("Standard")) { name = "FamilyPhoto_SvayChrum2010", color = Color.white, enableInstancing = true };
            printPaper.SetFloat("_Glossiness", 0.34f);
            printPaper.SetFloat("_Metallic", 0f);
            printPaper.mainTexture = targetTex;
            printPaper.EnableKeyword("_EMISSION");
            printPaper.SetTexture("_EmissionMap", targetTex);
            printPaper.SetColor("_EmissionColor", Color.white * .52f);
            if (frame) frame.GetComponent<Renderer>().sharedMaterial = printPaper;

            var room=yard.Find("Investigation layout/Family room");
            if(room)
            {
                var copy=room.Find("Photo_CousinBopha");
                var surround=room.Find("Photograph frame");
                if(copy&&surround)
                {
                    copy.localScale=new V(.56f,.42f,1);
                    copy.GetComponent<Renderer>().sharedMaterial=printPaper;
                    surround.localScale=new V(.61f,.47f,.062f);
                }
            }
        }
    }
}
