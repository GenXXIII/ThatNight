using System.Collections;
using System.IO;
using UnityEngine;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        bool openingFilm;
        int filmFrame;

        // Optional deterministic Windows preview. Log dialogue cues against the captured frames.
        IEnumerator RecordOpening()
        {
            string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","Captures","OpeningFilm"));
            Directory.CreateDirectory(output);
            Time.captureFramerate=24;
            const int width=1024, height=576;
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var previous=view.targetTexture;

            var frameTexture=new Texture2D(width,height,TextureFormat.RGB24,false);
            var end=new WaitForEndOfFrame();
            while(openingFilm)
            {
                yield return end;
                if(!openingFilm) break;
                var active=RenderTexture.active;
                view.targetTexture=target;
                view.Render();
                view.targetTexture=previous;
                RenderTexture.active=target;
                ChapterTwoCameraRig.DrawFilmOverlay(taskHint,fade);
                frameTexture.ReadPixels(new Rect(0,0,width,height),0,0,false);
                RenderTexture.active=active;
                File.WriteAllBytes(Path.Combine(output,$"{filmFrame++:D5}.jpg"),frameTexture.EncodeToJPG(93));
            }
            view.targetTexture=previous;
            target.Release();
            Destroy(target);
            Destroy(frameTexture);
            Time.captureFramerate=0;
        }
    }
}
