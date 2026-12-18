using System.Collections.Generic;
using UnityEngine;
using ThatNight.ChapterOne;

namespace ThatNight.ChapterTwo
{
    /// <summary>
    /// Spawns and manages all rigged 82-bone Bip01 characters for Chapter 2's opening cinematic:
    /// Opharn, Coworker 1, Coworker 2, Team Leader, 4 Background Office Investigators,
    /// and the Security Guard in the exterior guard booth.
    /// </summary>
    public sealed class ChapterTwoCastManager
    {
        public ChapterTwoHumanAnimator Protagonist { get; private set; }
        public ChapterTwoHumanAnimator Coworker1 { get; private set; }
        public ChapterTwoHumanAnimator Coworker2 { get; private set; }
        public ChapterTwoHumanAnimator TeamLeader { get; private set; }
        public ChapterTwoHumanAnimator SecurityGuard { get; private set; }
        public ChapterTwoHumanAnimator AuntMother { get; private set; }
        public readonly List<ChapterTwoHumanAnimator> OfficeStaff = new();

        public GameObject HeldPhone { get; private set; }
        public GameObject HeldBag { get; private set; }
        public GameObject HeldPhoto { get; private set; }
        public GameObject HeldFlashlight { get; private set; }
        public GameObject HeldCoffeeCup { get; private set; }

        readonly List<GameObject> spawned = new();
        readonly List<Material> createdMats = new();
        readonly GameObject malePrefab;
        readonly GameObject femalePrefab;

        public ChapterTwoCastManager(GameObject maleTemplatePrefab, GameObject femaleTemplatePrefab)
        {
            malePrefab = maleTemplatePrefab ?? Resources.Load<GameObject>("ChapterTwo/Prefabs/MaleBase");
            femalePrefab = femaleTemplatePrefab ?? Resources.Load<GameObject>("ChapterTwo/Prefabs/FemaleBase");

            Protagonist = SpawnActor("Opharn", true, ChapterTwoCharStyle.Protagonist, ChapterTwoSpeaker.Protagonist, 0.1f, KhmerCharacterStyle.GuestMale4_YoungCousinOlive);
            Coworker1   = SpawnActor("Ch2_Coworker1_Male", true, ChapterTwoCharStyle.Coworker1_Male, ChapterTwoSpeaker.Coworker1, 1.3f, KhmerCharacterStyle.GuestMale2_YoungFriendNavy);
            Coworker2   = SpawnActor("Ch2_Coworker2_Female", false, ChapterTwoCharStyle.Coworker2_Female, ChapterTwoSpeaker.Coworker2, 2.4f, KhmerCharacterStyle.GuestFemale3_PeacockBobFriend);
            TeamLeader    = SpawnActor("Ch2_TeamLeader", true, ChapterTwoCharStyle.TeamLeader, ChapterTwoSpeaker.TeamLeader, 3.1f, KhmerCharacterStyle.GuestMale5_SeniorUncleGlasses);
            SecurityGuard = SpawnActor("Ch2_SecurityGuard", true, ChapterTwoCharStyle.SecurityGuard, null, 4.2f);
            AuntMother    = SpawnActor("Ch2_AuntMother_BrideMom", false, ChapterTwoCharStyle.AuntMother, ChapterTwoSpeaker.Aunt, 5.1f);
            if (AuntMother) AuntMother.gameObject.SetActive(false);

            // 4 Background Investigators working at desks in the Office Room
            for (int i = 0; i < 4; i++)
            {
                bool male = (i % 2 == 0);
                var staff = SpawnActor(
                    $"Ch2_OfficeInvestigator_{i + 1}",
                    male,
                    male ? ChapterTwoCharStyle.OfficeStaff_Male : ChapterTwoCharStyle.OfficeStaff_Female,
                    null,
                    0.8f + i * 1.17f);
                if (staff) OfficeStaff.Add(staff);
            }

            BuildProtagonistHeldProps();
        }

        internal ChapterTwoHumanAnimator ReturningActor(string name, bool male, KhmerCharacterStyle costume, float phase, ChapterTwoSpeaker? role=null)
            => SpawnActor(name,male,default,role,phase,costume);

        ChapterTwoHumanAnimator SpawnActor(string name, bool isMale, ChapterTwoCharStyle style, ChapterTwoSpeaker? role, float phase, KhmerCharacterStyle? costume=null)
        {
            var tpl = isMale ? malePrefab : (femalePrefab ? femalePrefab : malePrefab);
            if (!tpl)
            {
                Debug.LogError($"[ChapterTwoCastManager] Missing prefab template for {name}");
                return null;
            }
            var go = Object.Instantiate(tpl);
            go.name = name;
            go.SetActive(true);
            foreach (var c in go.GetComponentsInChildren<MonoBehaviour>(true)) { c.enabled = false; Object.Destroy(c); }
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) { a.enabled = false; Object.Destroy(a); }
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) { col.enabled = false; Object.Destroy(col); }
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr) continue;
                smr.enabled = true;
                smr.updateWhenOffscreen = true;
                smr.forceMatrixRecalculationPerRender = true;
            }

            if (costume.HasValue) KhmerCharacterStyler.ApplyStyle(go, costume.Value, createdMats);
            else ChapterTwoCharacterStyler.ApplyStyle(go, style, createdMats);
            var anim = go.AddComponent<ChapterTwoHumanAnimator>();
            anim.Initialize(maleRig: isMale, phase: phase);
            anim.dialogueRole = role;
            spawned.Add(go);
            return anim;
        }

        void BuildProtagonistHeldProps()
        {
            if (!Protagonist || !Protagonist.RightHandBone) return;

            // 1. Handheld 2006 Nokia keypad phone attached to right hand
            HeldPhone = new GameObject("Ch2_HeldNokia2006");
            HeldPhone.transform.SetParent(Protagonist.RightHandBone, false);
            HeldPhone.transform.localPosition = new Vector3(-0.055f, 0.034f, 0f);
            HeldPhone.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
            var bodyMat = MakeMat(new Color(0.10f, 0.12f, 0.18f), 0.48f, 0.25f);
            var lcdMat = MakeMat(new Color(0.38f, 0.68f, 0.42f), 0.65f, 0.05f);
            lcdMat.EnableKeyword("_EMISSION");
            lcdMat.SetColor("_EmissionColor", new Color(0.24f, 0.62f, 0.30f) * 0.42f);
            AddPrim(HeldPhone.transform, "PhoneBody", Vector3.zero, new Vector3(0.045f, 0.110f, 0.018f), bodyMat);
            AddPrim(HeldPhone.transform, "PhoneLcd", new Vector3(0f, 0.022f, 0.0098f), new Vector3(0.034f, 0.034f, 0.003f), lcdMat);
            var trim = MakeMat(new Color(0.42f, 0.46f, 0.49f), 0.34f, 0.45f);
            AddPrim(HeldPhone.transform, "Earpiece", new Vector3(0f, 0.045f, 0.0095f), new Vector3(0.018f, 0.003f, 0.002f), trim);
            for (int i = -1; i <= 1; i++)
            {
                AddPrim(HeldPhone.transform, "Keypad", new Vector3(0f, -0.025f + 0.012f * i, 0.01f),
                    new Vector3(0.034f, 0.006f, 0.002f), trim);
                if (i != 0) AddPrim(HeldPhone.transform, "Side trim", new Vector3(i * 0.0225f, 0f, 0f),
                    new Vector3(0.002f, 0.104f, 0.006f), trim);
            }
            HeldPhone.SetActive(false);
            Protagonist.handset=HeldPhone.transform;

            // 2. Dark Leather Investigator Messenger Bag carried in right hand
            HeldBag = new GameObject("Ch2_HeldLeatherBag");
            HeldBag.transform.SetParent(Protagonist.RightHandBone, false);
            HeldBag.transform.localPosition = new Vector3(-0.07f, -0.02f, -0.22f);
            HeldBag.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            var leather = MakeMat(new Color(0.14f, 0.10f, 0.07f), 0.32f, 0.05f);
            var brass = MakeMat(new Color(0.82f, 0.68f, 0.30f), 0.82f, 0.80f);
            AddPrim(HeldBag.transform, "BagBody", new Vector3(0f, -0.17f, 0f), new Vector3(0.11f, 0.29f, 0.39f), leather);
            AddPrim(HeldBag.transform, "BagFlap", new Vector3(0.056f, -0.10f, 0f), new Vector3(0.015f, 0.15f, 0.38f), leather);
            AddPrim(HeldBag.transform, "BagHandle", new Vector3(0f, -0.01f, 0f), new Vector3(0.025f, 0.04f, 0.14f), leather);
            AddPrim(HeldBag.transform, "BuckleL", new Vector3(0.065f, -0.16f, -0.10f), new Vector3(0.01f, 0.032f, 0.028f), brass);
            AddPrim(HeldBag.transform, "BuckleR", new Vector3(0.065f, -0.16f,  0.10f), new Vector3(0.01f, 0.032f, 0.028f), brass);
            HeldBag.SetActive(false);

            // 3. Framed Cousin Bopha Photograph held clearly facing outward so both Protagonist & camera see Bopha's smiling portrait!
            HeldPhoto = new GameObject("Ch2_HeldCousinPhoto");
            HeldPhoto.transform.SetParent(Protagonist.RightHandBone, false);
            HeldPhoto.transform.localPosition = new Vector3(-0.085f, 0.045f, 0.02f);
            HeldPhoto.transform.localRotation = Quaternion.Euler(14f, 0f, -90f);
            var wood = MakeMat(new Color(0.24f, 0.14f, 0.08f), 0.42f, 0.05f);
            var photoTex = Resources.Load<Texture2D>("ChapterTwo/Textures/Photo_CousinBopha");
            var photoMat = MakeMat(Color.white, 0.45f, 0f);
            if (photoTex) photoMat.mainTexture = photoTex;
            AddPrim(HeldPhoto.transform, "PhotoFrame", Vector3.zero, new Vector3(0.165f, 0.210f, 0.014f), wood);
            // Put portrait cleanly on BOTH sides of the thin frame so over-shoulder AND reverse-angle close-ups always reveal Bopha's face!
            var pFront = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pFront.name = "PhotoPrintFront";
            pFront.transform.SetParent(HeldPhoto.transform, false);
            pFront.transform.localPosition = new Vector3(0f, 0f, -0.0085f);
            pFront.transform.localScale = new Vector3(0.142f, 0.184f, 1f);
            Object.Destroy(pFront.GetComponent<Collider>());
            pFront.GetComponent<MeshRenderer>().sharedMaterial = photoMat;
            var pBack = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pBack.name = "PhotoPrintBack";
            pBack.transform.SetParent(HeldPhoto.transform, false);
            pBack.transform.localPosition = new Vector3(0f, 0f, 0.0085f);
            pBack.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            pBack.transform.localScale = new Vector3(0.142f, 0.184f, 1f);
            Object.Destroy(pBack.GetComponent<Collider>());
            pBack.GetComponent<MeshRenderer>().sharedMaterial = photoMat;
            HeldPhoto.SetActive(false);

            // 4. Handheld Tactical/Village Flashlight for Protagonist's night walk to the police-taped wedding house!
            HeldFlashlight = new GameObject("Ch2_HeldFlashlight");
            HeldFlashlight.transform.SetParent(Protagonist.RightHandBone, false);
            HeldFlashlight.transform.localPosition = new Vector3(-0.075f, 0.01f, 0.02f);
            HeldFlashlight.transform.localRotation = Quaternion.Euler(14f, -90f, 0f);
            var flBody = MakeMat(new Color(0.11f, 0.12f, 0.14f), 0.58f, 0.65f);
            var flLens = MakeMat(new Color(1.0f, 0.96f, 0.84f), 0.90f, 0.0f);
            flLens.EnableKeyword("_EMISSION");
            flLens.SetColor("_EmissionColor", new Color(1.0f, 0.94f, 0.78f) * 2.8f);
            AddPrim(HeldFlashlight.transform, "FlBarrel", Vector3.zero, new Vector3(0.042f, 0.042f, 0.22f), flBody);
            AddPrim(HeldFlashlight.transform, "FlHead",   new Vector3(0f, 0f, 0.125f), new Vector3(0.058f, 0.058f, 0.05f), flBody);
            AddPrim(HeldFlashlight.transform, "FlLens",   new Vector3(0f, 0f, 0.152f), new Vector3(0.048f, 0.048f, 0.008f), flLens);
            var flSpotGo = new GameObject("FlSpotBeam");
            flSpotGo.transform.SetParent(HeldFlashlight.transform, false);
            flSpotGo.transform.localPosition = new Vector3(0f, 0f, 0.17f);
            var flSpot = flSpotGo.AddComponent<Light>();
            flSpot.type = LightType.Spot;
            flSpot.color = new Color(1.0f, 0.95f, 0.82f);
            flSpot.intensity = 3.8f;
            flSpot.range = 34f;
            flSpot.spotAngle = 48f;
            flSpot.shadows = LightShadows.None;
            HeldFlashlight.SetActive(false);

            // 5. Ceramic 2006 office coffee mug with dark coffee & teaspoon for the Coffee Pantry scene
            HeldCoffeeCup = new GameObject("Ch2_HeldCoffeeCup");
            HeldCoffeeCup.transform.SetParent(Protagonist.RightHandBone, false);
            HeldCoffeeCup.transform.localPosition = new Vector3(-0.072f, 0.032f, 0.015f);
            HeldCoffeeCup.transform.localRotation = Quaternion.Euler(0f, 0f, -86f);
            var ceramicMat = MakeMat(new Color(0.93f, 0.90f, 0.84f), 0.72f, 0.04f);
            var coffeeMat = MakeMat(new Color(0.14f, 0.07f, 0.04f), 0.85f, 0.02f);
            var mugBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mugBody.name = "MugBody";
            mugBody.transform.SetParent(HeldCoffeeCup.transform, false);
            mugBody.transform.localPosition = Vector3.zero;
            mugBody.transform.localScale = new Vector3(0.078f, 0.048f, 0.078f);
            Object.Destroy(mugBody.GetComponent<Collider>());
            mugBody.GetComponent<MeshRenderer>().sharedMaterial = ceramicMat;
            var mugLiquid = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mugLiquid.name = "CoffeeLiquid";
            mugLiquid.transform.SetParent(HeldCoffeeCup.transform, false);
            mugLiquid.transform.localPosition = new Vector3(0f, 0.042f, 0f);
            mugLiquid.transform.localScale = new Vector3(0.068f, 0.004f, 0.068f);
            Object.Destroy(mugLiquid.GetComponent<Collider>());
            mugLiquid.GetComponent<MeshRenderer>().sharedMaterial = coffeeMat;
            AddPrim(HeldCoffeeCup.transform, "MugHandle", new Vector3(0.045f, 0f, 0f), new Vector3(0.022f, 0.056f, 0.014f), ceramicMat);
            HeldCoffeeCup.SetActive(false);
        }

        public void SetHeldProps(bool phone, bool bag, bool photo, bool flashlight = false, bool coffeeCup = false)
        {
            if (HeldPhone) HeldPhone.SetActive(phone);
            if (HeldBag) HeldBag.SetActive(bag);
            if (HeldPhoto) HeldPhoto.SetActive(photo);
            if (HeldFlashlight) HeldFlashlight.SetActive(flashlight);
            if (HeldCoffeeCup) HeldCoffeeCup.SetActive(coffeeCup);
        }

        public void SnapAllPosesImmediate()
        {
            if (Protagonist && Protagonist.gameObject.activeInHierarchy) Protagonist.SnapPoseImmediate();
            if (Coworker1 && Coworker1.gameObject.activeInHierarchy) Coworker1.SnapPoseImmediate();
            if (Coworker2 && Coworker2.gameObject.activeInHierarchy) Coworker2.SnapPoseImmediate();
            if (TeamLeader && TeamLeader.gameObject.activeInHierarchy) TeamLeader.SnapPoseImmediate();
            if (SecurityGuard && SecurityGuard.gameObject.activeInHierarchy) SecurityGuard.SnapPoseImmediate();
            if (AuntMother && AuntMother.gameObject.activeInHierarchy) AuntMother.SnapPoseImmediate();
            foreach (var s in OfficeStaff)
                if (s && s.gameObject.activeInHierarchy) s.SnapPoseImmediate();
        }

        public void HideAllOfficeCast()
        {
            if (Coworker1) Coworker1.gameObject.SetActive(false);
            if (Coworker2) Coworker2.gameObject.SetActive(false);
            if (TeamLeader) TeamLeader.gameObject.SetActive(false);
            if (SecurityGuard) SecurityGuard.gameObject.SetActive(false);
            foreach (var s in OfficeStaff) if (s) s.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            foreach (var go in spawned) if (go) Object.Destroy(go);
            spawned.Clear();
            KhmerCharacterStyler.ClearMaterialCache();
            OfficeStaff.Clear();
            foreach (var m in createdMats) if (m) Object.Destroy(m);
            createdMats.Clear();
        }

        Material MakeMat(Color c, float gloss, float metal)
        {
            var m = new Material(Shader.Find("Standard")) { color = c };
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metal);
            createdMats.Add(m);
            return m;
        }

        static void AddPrim(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col) Object.Destroy(col);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}
