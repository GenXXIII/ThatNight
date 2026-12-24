using System.Collections;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        enum Surface { Dirt, Wood, Tile, Leaves }
        readonly AudioClip[,] shoes=new AudioClip[4,4];
        AudioClip keyClick, keyEnter, gunShotClip, gunDryFireClip, gunReloadClip, bulletImpactClip;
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
            gunShotClip=MakeGunShotClip();
            gunDryFireClip=MakeGunDryFireClip();
            gunReloadClip=MakeGunReloadClip();
            bulletImpactClip=MakeBulletImpactClip();
        }

        void DisposeSound()
        {
            if(keyClick)Destroy(keyClick);
            if(keyEnter)Destroy(keyEnter);
            if(gunShotClip)Destroy(gunShotClip);
            if(gunDryFireClip)Destroy(gunDryFireClip);
            if(gunReloadClip)Destroy(gunReloadClip);
            if(bulletImpactClip)Destroy(bulletImpactClip);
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

        static AudioClip MakeGunShotClip()
        {
            const int hz=22050;
            int len=(int)(hz*0.72f);
            var clip=AudioClip.Create("Pistol9mmShot",len,1,hz,false);
            var data=new float[len];
            var rng=new System.Random(9091);
            float lp=0f,tailLp=0f;
            for(int i=0;i<len;i++)
            {
                float t=i/(float)hz;
                float n=(float)rng.NextDouble()*2f-1f;
                lp+=.55f*(n-lp);
                tailLp+=.12f*(n-tailLp);
                // Sharp initial crack + deep low-mid muzzle blast + distant forest night echo tail
                float crack=n*Mathf.Exp(-t*185f)*1.35f;
                float thump=Mathf.Sin(t*2f*Mathf.PI*Mathf.Lerp(175f,58f,Mathf.Min(1f,t*14f)))*Mathf.Exp(-t*32f)*.88f;
                float blast=lp*Mathf.Exp(-t*22f)*.92f;
                float tail=tailLp*Mathf.Exp(-t*5.4f)*.30f;
                float s=crack+thump+blast+tail;
                data[i]=(float)System.Math.Tanh(s*1.25f)*.92f;
            }
            // Add subtle outdoor reflection echoes
            int d1=(int)(hz*.085f),d2=(int)(hz*.195f);
            for(int i=len-1;i>=d1;i--)
            {
                float e=data[i-d1]*.24f+(i>=d2?data[i-d2]*.12f:0f);
                data[i]=Mathf.Clamp(data[i]+e,-.96f,.96f);
            }
            clip.SetData(data,0);
            return clip;
        }

        static AudioClip MakeGunDryFireClip()
        {
            const int hz=22050;
            int len=(int)(hz*0.09f);
            var clip=AudioClip.Create("PistolDryFire",len,1,hz,false);
            var data=new float[len];
            var rng=new System.Random(412);
            for(int i=0;i<len;i++)
            {
                float t=i/(float)hz;
                float n=(float)rng.NextDouble()*2f-1f;
                float click=(Mathf.Sin(t*2f*Mathf.PI*1950f)+.5f*Mathf.Sin(t*2f*Mathf.PI*3400f))*Mathf.Exp(-t*160f);
                float body=n*Mathf.Exp(-t*220f)*.45f;
                data[i]=Mathf.Clamp((click+body)*.75f,-.9f,.9f);
            }
            clip.SetData(data,0);
            return clip;
        }

        static AudioClip MakeGunReloadClip()
        {
            const int hz=22050;
            int len=(int)(hz*0.95f);
            var clip=AudioClip.Create("PistolReload",len,1,hz,false);
            var data=new float[len];
            var rng=new System.Random(847);
            for(int i=0;i<len;i++)
            {
                float t=i/(float)hz;
                float n=(float)rng.NextDouble()*2f-1f;
                float s=0f;
                // Beat 1 (~0.18s): magazine seat click
                if(t>=.18f && t<.36f)
                {
                    float u=t-.18f;
                    s+=(n*.4f+Mathf.Sin(u*2f*Mathf.PI*620f)*.5f)*Mathf.Exp(-u*55f);
                }
                // Beat 2 (~0.56s): metallic slide pull & snap forward
                if(t>=.56f && t<.86f)
                {
                    float u=t-.56f;
                    s+=(n*.55f+Mathf.Sin(u*2f*Mathf.PI*1420f)*.42f)*Mathf.Exp(-u*48f);
                }
                if(t>=.70f && t<.92f)
                {
                    float u=t-.70f;
                    s+=(n*.65f+Mathf.Sin(u*2f*Mathf.PI*2100f)*.55f)*Mathf.Exp(-u*75f);
                }
                data[i]=Mathf.Clamp(s*.82f,-.92f,.92f);
            }
            clip.SetData(data,0);
            return clip;
        }

        static AudioClip MakeBulletImpactClip()
        {
            const int hz=22050;
            int len=(int)(hz*0.14f);
            var clip=AudioClip.Create("BulletImpact",len,1,hz,false);
            var data=new float[len];
            var rng=new System.Random(551);
            float lp=0f;
            for(int i=0;i<len;i++)
            {
                float t=i/(float)hz;
                float n=(float)rng.NextDouble()*2f-1f;
                lp+=.35f*(n-lp);
                float thud=Mathf.Sin(t*2f*Mathf.PI*145f)*Mathf.Exp(-t*55f)*.65f;
                data[i]=Mathf.Clamp((lp*Mathf.Exp(-t*42f)+thud)*.85f,-.9f,.9f);
            }
            clip.SetData(data,0);
            return clip;
        }

        void PlayGunShotSound()
        {
            if(!effects||!gunShotClip)return;
            effects.pitch=Random.Range(.95f,1.05f);
            effects.PlayOneShot(gunShotClip,.80f);
            effects.pitch=1f;
        }

        void PlayGunDryFireSound()
        {
            if(!effects||!gunDryFireClip)return;
            effects.pitch=Random.Range(.96f,1.04f);
            effects.PlayOneShot(gunDryFireClip,.46f);
            effects.pitch=1f;
        }

        void PlayGunReloadSound()
        {
            if(!effects||!gunReloadClip)return;
            effects.pitch=1f;
            effects.PlayOneShot(gunReloadClip,.54f);
        }

        void PlayBulletImpactSound(float vol)
        {
            if(!effects||!bulletImpactClip)return;
            effects.pitch=Random.Range(.88f,1.12f);
            effects.PlayOneShot(bulletImpactClip,vol);
            effects.pitch=1f;
        }

        void TickFootfalls()
        {
            if(!man||!steps)return;
            bool moved=playing ? player.Footfall!=previousPlayer : man.Footfall!=previousActor;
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
