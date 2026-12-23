using System.Collections;
using System.IO;
using UnityEngine;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        bool openingFilm,recordInserts,insertActive;
        int filmFrame;

        // Optional deterministic Windows preview. Log dialogue cues against the captured frames.
        IEnumerator RecordOpening()=>RecordFrames("OpeningFilm",false);

        // Optional real-time inserts for the accelerated review. Isolate them from full takes.
        void BeginInsert(string name)
        {
            insertActive=true;
            StartCoroutine(RecordFrames("Review"+name,true));
        }

        IEnumerator RecordFrames(string folder,bool insert)
        {
            string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","Captures",folder));
            Directory.CreateDirectory(output);
            Time.captureFramerate=24;
            const int width=1024, height=576;
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var previous=view.targetTexture;

            var frameTexture=new Texture2D(width,height,TextureFormat.RGB24,false);
            var end=new WaitForEndOfFrame();
            int count=0;
            bool Recording()=>insert?insertActive:openingFilm;
            while(Recording())
            {
                yield return end;
                if(!Recording())break;
                var active=RenderTexture.active;
                view.targetTexture=target;
                view.Render();
                view.targetTexture=previous;
                RenderTexture.active=target;
                ChapterTwoCameraRig.DrawFilmOverlay(taskHint,fade);
                frameTexture.ReadPixels(new Rect(0,0,width,height),0,0,false);
                RenderTexture.active=active;
                File.WriteAllBytes(Path.Combine(output,$"{count++:D5}.jpg"),frameTexture.EncodeToJPG(93));
                if(!insert)filmFrame=count;
            }
            if(insert)Debug.Log($"REVIEW_INSERT {folder} {count}");
            view.targetTexture=previous;
            target.Release();
            Destroy(target);
            Destroy(frameTexture);
            Time.captureFramerate=0;
        }
    }
}
