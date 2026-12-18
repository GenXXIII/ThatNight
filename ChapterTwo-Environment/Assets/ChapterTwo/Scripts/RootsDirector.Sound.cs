using System.Collections;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        enum Surface { Dirt, Wood, Tile, Leaves }
        readonly AudioClip[,] shoes=new AudioClip[4,4];
        AudioClip keyClick, keyEnter;
        int previousPlayer, previousActor, shoeIndex;
        Surface surface=Surface.Wood;

        void PrepareFootfalls()
        {
            var kinds=new[]{"Dirt","Planks","Tile","Leaves"};
            for(int n=0;n<4;n++)
                for(int i=0;i<4;i++)
                    shoes[n,i]=Resources.Load<AudioClip>("ChapterTwo/Audio/Foley/"+kinds[n]+i);
            keyClick=MakeKeyClick(false);
            keyEnter=MakeKeyClick(true);
        }

        void DisposeSound()
        {
            if(keyClick)Destroy(keyClick);
            if(keyEnter)Destroy(keyEnter);
        }

        static AudioClip MakeKeyClick(bool enter)
        {
            const int hz=22050;
            int len=enter?1500:780;
            var clip=AudioClip.Create(enter?"KeyEnter":"KeyClick",len,1,hz,false);
            var data=new float[len];
            var rng=new System.Random(enter?307:193);
            float lp=0,hp=0;
            for(int i=0;i<len;i++)
            {
                float t=i/(float)hz;
                float n=(float)rng.NextDouble()*2-1;
                lp+=.32f*(n-lp);
                hp+=.09f*(n-hp);
                float env=Mathf.Exp(-t*(enter?75f:145f));
                float thud=enter?Mathf.Sin(t*2*Mathf.PI*240f)*Mathf.Exp(-t*55f)*.55f:0f;
                data[i]=Mathf.Clamp(((lp-hp)*1.3f+thud)*env,-.9f,.9f);
            }
            clip.SetData(data,0);
            return clip;
        }

        void PlayKeyTap(bool enter=false)
        {
            if(!effects)return;
            var clip=enter?keyEnter:keyClick;
            if(!clip)return;
            effects.pitch=enter?1f:(.94f+.14f*Mathf.Abs(Mathf.Sin(Time.time*43f)));
            effects.PlayOneShot(clip,enter?.46f:.34f);
            effects.pitch=1f;
        }

        void TickFootfalls()
        {
            if(!man||!steps)return;
            bool moved=playing||officeWalk ? player.Footfall!=previousPlayer : man.Footfall!=previousActor;
            previousActor=man.Footfall;previousPlayer=player.Footfall;
            if(!moved || diaryUI.IsOpen || ending)return;
            Surface floor=playing ? (inForest?Surface.Leaves:player.OnWood?Surface.Wood:Surface.Dirt) : surface;
            bool brisk=playing&&player.Pace>3;
            shoeIndex=(shoeIndex+1)%4;
            var clip=shoes[(int)floor,shoeIndex];
            if(!clip)return;
            steps.pitch=1+(brisk?.08f:0)+.032f*Mathf.Sin(Time.time*17);
            steps.panStereo=shoeIndex%2==0?-.09f:.09f;
            steps.PlayOneShot(clip,(brisk?.88f:.66f)*(story.IsVoiceAudioPlaying?.62f:1));
        }
    }
}
