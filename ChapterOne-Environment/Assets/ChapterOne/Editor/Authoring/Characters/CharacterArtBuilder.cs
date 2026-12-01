using System.IO;
using UnityEditor;
using UnityEngine;

namespace ThatNight.ChapterOne.Editor
{
    public static partial class CharacterArtBuilder
    {
        const string MatFolder = "Assets/ChapterOne/Gameplay/Materials/";
        const string MeshFolder = "Assets/ChapterOne/Gameplay/Meshes/";

        public static Material SkinTan, SkinFair, SkinElder;
        public static Material DarkHair, GrayHair, ShavedHead;
        public static Material KhmerGoldSilk, KhmerCrimsonSilk, KhmerEmeraldSilk, KhmerLotusSilk, KhmerIvorySilk, KhmerRoyalPurple;
        public static Material SaffronMonkRobe, AcharWhiteCeremonial;
        public static Material CharcoalTrousers, FormalBlackShoe, TraditionalSandal;
        public static Material CambodianKramaRed, CambodianKramaBlue;
        public static Material GoldJewelry, JadeBangle, JasmineFlower;
        public static Material FlashlightMetal, FlashlightGlass;
        public static Material Shirt, Pants, Skin, Hair, Shoe, Metal, Glass;

        public static void Prepare()
        {
            Directory.CreateDirectory(MatFolder);
            Directory.CreateDirectory(MeshFolder);

            SkinTan   = Mat("Skin Khmer Tan", new Color(0.72f, 0.51f, 0.38f), 0.28f);
            SkinFair  = Mat("Skin Khmer Fair", new Color(0.78f, 0.58f, 0.44f), 0.25f);
            SkinElder = Mat("Skin Khmer Elder", new Color(0.66f, 0.46f, 0.33f), 0.32f);
            Skin = SkinTan;

            DarkHair   = Mat("Hair Jet Black", new Color(0.025f, 0.020f, 0.018f), 0.4f);
            GrayHair   = Mat("Hair Khmer Elder", new Color(0.28f, 0.27f, 0.26f), 0.25f);
            ShavedHead = Mat("Head Monk Shaved", new Color(0.68f, 0.48f, 0.36f), 0.2f);
            Hair = DarkHair;

            KhmerGoldSilk     = Mat("Khmer Silk Royal Gold", new Color(0.88f, 0.72f, 0.20f), 0.55f);
            KhmerCrimsonSilk  = Mat("Khmer Silk Crimson", new Color(0.70f, 0.16f, 0.22f), 0.5f);
            KhmerEmeraldSilk  = Mat("Khmer Silk Emerald", new Color(0.14f, 0.45f, 0.28f), 0.5f);
            KhmerLotusSilk    = Mat("Khmer Silk Lotus Pink", new Color(0.85f, 0.45f, 0.55f), 0.45f);
            KhmerIvorySilk    = Mat("Khmer Silk Ivory", new Color(0.92f, 0.90f, 0.84f), 0.4f);
            KhmerRoyalPurple  = Mat("Khmer Silk Royal Purple", new Color(0.44f, 0.18f, 0.48f), 0.5f);
            Shirt = KhmerIvorySilk;

            SaffronMonkRobe      = Mat("Monk Saffron Civara", new Color(0.86f, 0.48f, 0.08f), 0.18f);
            AcharWhiteCeremonial = Mat("Achar White Ceremonial", new Color(0.95f, 0.95f, 0.93f), 0.3f);

            CharcoalTrousers  = Mat("Formal Trousers Charcoal", new Color(0.18f, 0.19f, 0.21f), 0.15f);
            FormalBlackShoe   = Mat("Formal Leather Shoes", new Color(0.04f, 0.04f, 0.04f), 0.5f);
            TraditionalSandal = Mat("Traditional Sandals", new Color(0.24f, 0.16f, 0.11f), 0.12f);
            Pants = CharcoalTrousers;
            Shoe = FormalBlackShoe;

            CambodianKramaRed  = Mat("Cambodian Krama Red Pattern", new Color(0.78f, 0.22f, 0.22f), 0.15f);
            CambodianKramaBlue = Mat("Cambodian Krama Blue Pattern", new Color(0.22f, 0.38f, 0.62f), 0.15f);

            GoldJewelry   = Mat("Khmer Antique Gold", new Color(0.92f, 0.78f, 0.22f), 0.85f);
            JadeBangle    = Mat("Khmer Jade Bangle", new Color(0.22f, 0.62f, 0.42f), 0.75f);
            JasmineFlower = Mat("Khmer Jasmine Garland", new Color(0.96f, 0.96f, 0.92f), 0.1f);

            FlashlightMetal = Mat("Flashlight Black Metal", new Color(0.07f, 0.08f, 0.075f), 0.6f);
            FlashlightGlass = Mat("Flashlight Lens Glass", new Color(0.7f, 0.74f, 0.67f), 0.9f);
            Metal = FlashlightMetal;
            Glass = FlashlightGlass;
        }

        public static Material Mat(string name, Color color, float smoothness = 0.2f)
        {
            string path = MatFolder + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(mat, path);
            mat.color = color;
            mat.SetFloat("_Glossiness", smoothness);
            mat.enableInstancing = true;
            return mat;
        }

        static Material EnsureCharacterPbrMat(string fileName, string texPath, string normPath, Color tint)
        {
            string path = MatFolder + fileName;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(Shader.Find("Standard"));
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var norm = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
            if (tex) mat.mainTexture = tex;
            if (norm) { mat.SetTexture("_BumpMap", norm); mat.EnableKeyword("_NORMALMAP"); }
            mat.color = tint;
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        public static Transform Group(string name, Transform parent, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        public static Transform Part(string name, Transform parent, Vector3 position, Vector3 scale,
                                     Material material, PrimitiveType type = PrimitiveType.Capsule)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (material) go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        static Transform Limb(string name, Transform parent, Vector3 position, Material upperMat, Material lowerMat, Material footMat, bool isLeg)
        {
            var joint = Group(name, parent, position);
            Part(name + " upper", joint, new Vector3(0f, -0.20f, 0f), new Vector3(isLeg ? 0.16f : 0.11f, 0.21f, isLeg ? 0.17f : 0.12f), upperMat);
            Part(name + " lower", joint, new Vector3(0f, -0.56f, 0.015f), new Vector3(isLeg ? 0.13f : 0.085f, 0.19f, isLeg ? 0.14f : 0.09f), lowerMat);

            if (isLeg)
                Part("Shoe", joint, new Vector3(0f, -0.82f, 0.075f), new Vector3(0.14f, 0.09f, 0.28f), footMat, PrimitiveType.Cube);
            else
                Part("Hand", joint, new Vector3(0f, -0.77f, 0.025f), new Vector3(0.085f, 0.13f, 0.06f), lowerMat, PrimitiveType.Sphere);

            Merge(joint);
            return joint;
        }

        public static Transform FindChildRecursive(Transform parent, string name)
        {
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                var result = FindChildRecursive(parent.GetChild(i), name);
                if (result != null) return result;
            }
            return null;
        }

        public static MotherNPC KhmerMother(Transform root)
        {
            var mother = root.gameObject.AddComponent<MotherNPC>();
            mother.displayName = "Mother";

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Mother/Female_Adult_01.fbx");
            if (prefab != null)
            {
                var instance = Object.Instantiate(prefab, root);
                instance.name = "Realistic Humanoid Mother";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;

                var smr = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    var bodyMat = EnsureCharacterPbrMat("MotherBody.mat", "Assets/ChapterOne/Characters/Mother/f001_body_color.tga", "Assets/ChapterOne/Characters/Mother/f001_body_normal.tga", new Color(0.92f, 0.88f, 0.84f));
                    var headMat = EnsureCharacterPbrMat("MotherHead.mat", "Assets/ChapterOne/Characters/Mother/f001_head_color.tga", "Assets/ChapterOne/Characters/Mother/f001_head_normal.tga", new Color(0.92f, 0.88f, 0.84f));
                    smr.sharedMaterials = new[] { bodyMat, headMat, CharacterMaterialRepair.OpacityMaterial(true) };
                }

                mother.head = FindChildRecursive(instance.transform, "Bip01 Head");
                mother.lUpperArm = FindChildRecursive(instance.transform, "Bip01 L UpperArm");
                mother.rUpperArm = FindChildRecursive(instance.transform, "Bip01 R UpperArm");
                mother.lForearm = FindChildRecursive(instance.transform, "Bip01 L Forearm");
                mother.rForearm = FindChildRecursive(instance.transform, "Bip01 R Forearm");
                SetNaturalRestingArms(mother.lUpperArm, mother.rUpperArm, mother.lForearm, mother.rForearm);
            }

            var col = root.gameObject.GetComponent<CapsuleCollider>() ?? root.gameObject.AddComponent<CapsuleCollider>();
            col.height = 1.72f; col.radius = 0.28f; col.center = Vector3.up * 0.86f;
            return mother;
        }

        public static GroomNPC KhmerGroom(Transform root)
        {
            var groom = root.gameObject.AddComponent<GroomNPC>();
            groom.displayName = "Groom";

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Groom/Male_Adult_01.fbx");
            if (prefab != null)
            {
                var instance = Object.Instantiate(prefab, root);
                instance.name = "Realistic Humanoid Groom";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;

                var smr = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    var bodyMat = EnsureCharacterPbrMat("GroomBody.mat", "Assets/ChapterOne/Characters/Groom/m002_body_color.tga", "Assets/ChapterOne/Characters/Groom/m002_body_normal.tga", new Color(0.92f, 0.88f, 0.84f));
                    var headMat = EnsureCharacterPbrMat("GroomHead.mat", "Assets/ChapterOne/Characters/Groom/m002_head_color.tga", "Assets/ChapterOne/Characters/Groom/m002_head_normal.tga", new Color(0.92f, 0.88f, 0.84f));
                    smr.sharedMaterials = new[] { bodyMat, headMat, CharacterMaterialRepair.OpacityMaterial(false) };
                }

                groom.head = FindChildRecursive(instance.transform, "Bip01 Head");
                groom.lUpperArm = FindChildRecursive(instance.transform, "Bip01 L UpperArm");
                groom.rUpperArm = FindChildRecursive(instance.transform, "Bip01 R UpperArm");
                groom.lForearm = FindChildRecursive(instance.transform, "Bip01 L Forearm");
                groom.rForearm = FindChildRecursive(instance.transform, "Bip01 R Forearm");
                SetNaturalRestingArms(groom.lUpperArm, groom.rUpperArm, groom.lForearm, groom.rForearm);
            }

            var col = root.gameObject.GetComponent<CapsuleCollider>() ?? root.gameObject.AddComponent<CapsuleCollider>();
            col.height = 1.80f; col.radius = 0.30f; col.center = Vector3.up * 0.90f;
            return groom;
        }

        public static FirstPersonBody Player(EnvironmentCamera camera, Transform root)
        {
            var light = camera.GetComponent<ForestExploration>()?.flashlight;
            if (light) light.transform.SetParent(camera.transform, true);
            var oldHands = camera.transform.Find("First person hands"); if (oldHands) Object.DestroyImmediate(oldHands.gameObject);
            var oldAnimatedHands = camera.transform.Find("First Person Animated Hands"); if (oldAnimatedHands) Object.DestroyImmediate(oldAnimatedHands.gameObject);

            var body = camera.GetComponent<FirstPersonBody>() ?? camera.gameObject.AddComponent<FirstPersonBody>();

            foreach (var b in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (b != null && b.name == "Player visible body") Object.DestroyImmediate(b);

            body.lowerBody = Group("Player visible body", root, Vector3.zero);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ChapterOne/Characters/Mother/Female_Adult_01.fbx");
            if (prefab != null)
            {
                var humanInstance = Object.Instantiate(prefab, body.lowerBody);
                humanInstance.name = "Bride Full 3D Human Character";
                humanInstance.transform.localPosition = Vector3.zero;
                humanInstance.transform.localRotation = Quaternion.identity;

                var smr = humanInstance.GetComponentInChildren<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    var brideBodyMat = EnsureCharacterPbrMat("BrideMorningBody.mat", "Assets/ChapterOne/Characters/Mother/f001_body_color.tga", "Assets/ChapterOne/Characters/Mother/f001_body_normal.tga", new Color(0.96f, 0.92f, 0.88f));
                    var invisibleShader = Shader.Find("ThatNight/Invisible");
                    var invisibleMat = invisibleShader != null ? new Material(invisibleShader) : CharacterMaterialRepair.OpacityMaterial(true);
                    smr.sharedMaterials = new[] { brideBodyMat, invisibleMat, invisibleMat };
                }

                Transform rWrist = FindChildRecursive(humanInstance.transform, "Bip01 R Hand");
                if (rWrist)
                {
                    var bangle = Part("Bridal Gold Bangle", rWrist, Vector3.zero, new Vector3(0.062f, 0.022f, 0.062f), GoldJewelry, PrimitiveType.Cylinder);
                    bangle.localEulerAngles = new Vector3(90f, 0f, 0f);
                }
            }

            body.explorer = camera.GetComponent<ForestExploration>();
            return body;
        }

        static void SetNaturalRestingArms(Transform lUpper, Transform rUpper, Transform lFore, Transform rFore)
        {
            if (lUpper) lUpper.localEulerAngles = new Vector3(5.35f, 277.5f, 354.74f);
            if (rUpper) rUpper.localEulerAngles = new Vector3(354.65f, 82.5f, 354.74f);
            if (lFore) lFore.localEulerAngles = new Vector3(1.08f, 352.0f, 2.98f);
            if (rFore) rFore.localEulerAngles = new Vector3(358.92f, 8.0f, 2.98f);
        }

        static void Merge(Transform root)
        {
            ModelCombiner.CombineModel(root, false);
            var f = root.GetComponent<MeshFilter>();
            if (!f) return;
            string id = root.name.Replace(" ", "_") + "_" + root.GetInstanceID();
            AssetDatabase.CreateAsset(f.sharedMesh, AssetDatabase.GenerateUniqueAssetPath(MeshFolder + id + ".asset"));
        }
    }
}
