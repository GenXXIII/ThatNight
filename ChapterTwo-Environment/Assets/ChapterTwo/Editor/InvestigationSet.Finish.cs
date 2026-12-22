using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace ThatNight.ChapterTwo.Editor
{
    public static partial class InvestigationSet
    {
        // Regenerate only the prologue. The wedding scene contains hand-placed gameplay objects.
        [MenuItem("THAT NIGHT/Chapter 2/Rebuild Missing Cousin opening")]
        public static void RefreshOpening()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene=EditorSceneManager.OpenScene(Path);
            d=Object.FindFirstObjectByType<RootsDirector>();
            if (!d || !d.yard || !d.worldTree) throw new System.InvalidOperationException("Missing investigation");
            foreach(var set in new[]{d.office,d.road,d.festoons,d.sedan})
                if(set) Object.DestroyImmediate(set.gameObject);
            Palette();
            MissingCousinSets();
            ApplyOfficeEditLighting();
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene))throw new System.IO.IOException(Path);
        }

        public static void BuildOpening()
        {
            RefreshOpening();
            ChapterTwoBuild.Build();
        }

        static void MissingCousinSets()
        {
            rng=new System.Random(412);
            d.name="CHAPTER II  |  The Missing Cousin";
            group=d.office=Group("01  |  Phnom Penh field unit");
            Office();
            d.office.position=V.right*3500;
            group=d.road=Group("02  |  Family home in 2001");
            Road();
            d.road.position=V.right*3900;
            group=d.sedan=Group("04  |  Roadside sedan",new V(49.5f,0,-148));
            Sedan();
            d.sedan.gameObject.SetActive(false);
            d.paper=Mat("Evidence paper","eddfb9");
            d.velvet=Mat("Mulberry velvet","832233");
            group=d.festoons=Group("Wedding memory  |  strings of lights",new V(0,20.9f,-6.68f));
            var amber=Mat("Fairy light","ffbf69",.15f,0,null,1,2.5f);
            for(int j=0;j<4;j++)
            {
                V Bulb(float x)=>new V(x,2.64f+.056f*x*x+j*.11f,1.75f+j*1.68f);
                for(int i=-10;i<=10;i++)
                {
                    float x=i*.394f;
                    if(i>-10)Rod("Copper wire",Bulb(x-.394f),Bulb(x),.012f,oak);
                    Ball("Bulb",Bulb(x)-V.up*.045f,new V(.067f,.093f,.067f),i%4==0?bulb:amber);
                    if(i%5==0)for(int k=1;k<=5;k++)
                        Ball("Droplet",Bulb(x)-V.up*(.21f*k),V.one*.046f,amber);
                }
            }
            foreach(int side in new[]{-1,1})
            {
                V p=new V(1.8f*side,0,1.81f);
                Drum("Festival column",p+V.up*1.72f,.151f,3.49f,scarlet);
                for(int i=0;i<16;i++)
                {
                    var q=p+new V(R(-.18f,.18f),R(1.35f,2.62f),R(-.14f,.14f));
                    Ball("Bloom",q,V.one*R(.115f,.22f),i%3==0?scarlet:linen);
                }
                Lamp(p+V.up*2,"ffb65a",1.66f,4);
            }
            d.festoons.gameObject.SetActive(false);
            d.view.transform.position=new V(3498,1.6f,-1.5f);
            d.view.transform.LookAt(d.screen.position);
        }
        static void ApplyOfficeEditLighting()
        {
            if (d && d.sun)
            {
                d.sun.intensity = 1.02f;
                d.sun.color = new Color(1f, .94f, .86f);
                d.sun.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
            }
            RenderSettings.skybox = EnsureDaytimeSkyMaterial();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.64f, .72f, .84f);
            RenderSettings.ambientEquatorColor = new Color(.52f, .49f, .45f);
            RenderSettings.ambientGroundColor = new Color(.32f, .29f, .26f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.78f, .82f, .86f);
            RenderSettings.fogDensity = .0024f;
        }
        static void Finish() => d.hairMaterial=Mat("Silk","080607",.025f);
    }
}
