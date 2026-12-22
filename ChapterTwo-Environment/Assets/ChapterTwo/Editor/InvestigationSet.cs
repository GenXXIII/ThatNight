using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo.Editor
{
    // Authoring only. Build and playback never regenerate the map.
    public static partial class InvestigationSet
    {
        public const string Path = "Assets/ChapterTwo/Scenes/UnderTheRoots.unity";
        const string Art = "Assets/ChapterTwo/Materials/Roots/";
        const string Shared = "Assets/ChapterOne/";
        static Transform group;
        static RootsDirector d;
        static ChapterTwoSharedArtAssets plants;
        static System.Random rng;
        static Material ink, chalk, brass, oak, teak, glass, linen, scarlet, concrete, green, soil, clay, steel, bulb, bark;
        static float R(float lo,float hi) => lo+(hi-lo)*(float)rng.NextDouble();
        static Color ColorOf(string hex) { ColorUtility.TryParseHtmlString("#"+hex,out Color color); return color; }
        static T Load<T>(string path) where T:UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing "+path);
        static Material SharedMat(string n) => Load<Material>(Shared+"Materials/"+n+".mat");
        static Material Mat(string name,string hex,float smooth=0.22f,float metal=0f,string tex=null,float repeat=1,float emission=0)
        {
            string path=Art+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m) return m;
            m=new Material(Shader.Find("Standard")){name=name,color=ColorOf(hex),enableInstancing=true};
            m.SetFloat("_Glossiness",smooth);
            m.SetFloat("_Metallic",metal);
            if(tex!=null)
            {
                m.mainTexture=Load<Texture2D>("Assets/ChapterTwo/Resources/ChapterTwo/Textures/"+tex+".png");
                m.mainTextureScale=V.one*repeat;
            }
            if(emission>0){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",m.color*emission); }
            AssetDatabase.CreateAsset(m,path);
            return m;
        }
        static void Palette()
        {
            if(!AssetDatabase.IsValidFolder(Art.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/ChapterTwo/Materials","Roots");
            ink=Mat("Carbon","25292c",.44f); chalk=Mat("Limewash","ddd1b9"); brass=Mat("Brushed gold","e8af50",.56f,.54f);
            linen=Mat("Ivory","f9e5bf"); scarlet=Mat("Lacquer","a02822",.34f); steel=Mat("Pewter","95a0a6",.58f,.5f);
            green=Mat("Lotus leaf","34533d"); glass=Mat("Smoked blue","344c5d",.84f,.46f);
            bulb=Mat("Tungsten","ffcc84",.3f,0,null,1,1.65f);
            teak=SharedMat("Weathered teak");oak=SharedMat("Dark hardwood"); concrete=SharedMat("Weathered trough cement");
            soil=SharedMat("Packed brown soil"); clay=SharedMat("Old clay tiles"); bark=SharedMat("Rough bark");
            plants=new ChapterTwoSharedArtAssets{
                TreeMesh=Load<Mesh>(Shared+"Forest/Meshes/RealisticJungleTree.asset"),
                ShrubMesh=Load<Mesh>(Shared+"Forest/Meshes/TropicalShrub.asset"),
                SugarPalmMesh=Load<Mesh>("Assets/ChapterTwo/Meshes/KhmerSugarPalm.asset"),
                BarkMat=bark,RoughBarkMat=bark,MangoLeafMat=SharedMat("Mango leaves"),
                ShrubMat=Load<Material>(Shared+"Forest/Materials/Tropical understory shrub.mat"),
                ChapterOneHousePrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Shared+"Models/Environment/House.prefab"),
                PackedSoilMat=soil,DarkHardwoodMat=oak,WeatheredTeakMat=teak,OldClayTilesMat=clay
            };
        }

        static Transform Group(string name,V pos=default,Transform parent=null)
        {
            Transform t=new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition=pos; return t;
        }
        static Transform Part(string name,V p,V size,Material mat,PrimitiveType shape=PrimitiveType.Cube,bool solid=false,Transform parent=null)
        {
            var go=GameObject.CreatePrimitive(shape);
            go.name=name;
            var t=go.transform; t.SetParent(parent?parent:group,false);
            t.localPosition=p; t.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=mat;
            if(!solid) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return t;
        }
        static Transform Box(string name,V p,V size,Material mat,bool solid=false,Transform parent=null) =>
            Part(name,p,size,mat,PrimitiveType.Cube,solid,parent);
        static Transform Ball(string name,V p,V size,Material mat,Transform parent=null) =>
            Part(name,p,size,mat,PrimitiveType.Sphere,false,parent);
        static Transform Drum(string name,V p,float width,float height,Material m,Transform parent=null) =>
            Part(name,p,new V(width,height/2,width),m,PrimitiveType.Cylinder,false,parent);
        static Transform Rod(string name,V a,V b,float diameter,Material m,Transform parent=null)
        {
            var t=Drum(name,(a+b)/2,diameter,(a-b).magnitude,m,parent);
            t.localRotation=Quaternion.FromToRotation(V.up,b-a);
            return t;
        }
        static Transform Print(string texture,V pos,float w,float h,float angle=0,Transform parent=null,float glow=0)
        {
            var panel=Part(texture,pos,new V(w,h,1),Mat(texture,"ffffff",.15f,0,texture,1,glow),PrimitiveType.Quad,false,parent);
            panel.localEulerAngles=new V(0,angle,0);
            return panel;
        }
        static Light Lamp(V p,string hex,float power,float range,Transform parent=null)
        {
            var l=Group("Pool of light",p,parent?parent:group).gameObject.AddComponent<Light>();
            l.type=LightType.Point; l.color=ColorOf(hex); l.intensity=power; l.range=range; return l;
        }
        static void Plant(V p,float size=1)
        {
            Drum("Glazed pot",p+V.up*.22f*size,.45f*size,.46f*size,ink);
            Drum("Rim",p+V.up*.425f*size,.48f*size,.04f*size,brass);
            plants.SpawnShrub(group,"Fern",p+V.up*.39f*size,size*.62f,R(0,360));
        }
        static void Barrier(V pos,V size)
        {
            var wall=Group("Boundary",pos,group).gameObject.AddComponent<BoxCollider>();wall.size=size;
        }

        [MenuItem("THAT NIGHT/Chapter 2/Rebuild Under the Roots scene")]
        public static void Rebuild()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Requires Edit Mode.");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            rng=new System.Random(2006);Palette();
            var root=Group("CHAPTER II  |  The Missing Cousin");
            d=root.gameObject.AddComponent<RootsDirector>();
            d.story=root.gameObject.AddComponent<ChapterTwoNarrative>();
            var cam=Group("Investigator",new V(-13,4,-28));
            cam.gameObject.tag="MainCamera";cam.LookAt(new V(0,4,-8));
            d.view=cam.gameObject.AddComponent<Camera>();d.view.nearClipPlane=.035f;d.view.farClipPlane=540;
            cam.gameObject.AddComponent<AudioListener>();
            d.grade=cam.gameObject.AddComponent<ChapterTwoCameraGrade>();d.grade.gradeMaterial=SharedMat("Camera grade");
            d.player=cam.gameObject.AddComponent<ChapterTwoFirstPersonController>();
            d.player.useSceneGround=true;
            d.sun=Group("Sun and moon").gameObject.AddComponent<Light>();
            d.sun.type=LightType.Directional;d.sun.shadows=LightShadows.Soft;d.sun.intensity=1.02f;
            d.sun.transform.rotation=Quaternion.Euler(38,-32,0);
            RenderSettings.skybox=EnsureDaytimeSkyMaterial(); RenderSettings.sun=d.sun;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.64f,.72f,.84f);RenderSettings.ambientEquatorColor=new Color(.52f,.49f,.45f);
            RenderSettings.ambientGroundColor=new Color(.32f,.29f,.26f);
            MissingCousinSets();
            group=d.yard=Group("03   |   Chapter One wedding and forest");Wedding(); Finish(); Architecture();
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,Path)) throw new Exception("Could not save scene");
            Debug.Log("REBUILT UnderTheRoots.unity successfully.");
        }
    }
}
