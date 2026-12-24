using UnityEngine;
using static ThatNight.ChapterTwo.VillageMotorbike;
using V = UnityEngine.Vector3;

namespace ThatNight.ChapterTwo
{
    public sealed partial class RootsDirector
    {
        const int MagCapacity = 6;
        const int StartReserveAmmo = 0;
        const float FireCooldown = 0.58f;
        const float ReloadDuration = 1.15f;
        const float MuzzleFlashSeconds = 0.055f;

        int ammoMag = MagCapacity;
        int ammoReserve = StartReserveAmmo;
        float gunFireCooldown;
        float gunRecoil;
        float gunRecoilVel;
        float muzzleFlashTimer;
        float reloadTimer;
        float ammoPickupNoticeTimer;
        int ammoPickupNoticeAmount;
        bool reloadingGun;
        bool triggerHeld;
        bool triggerDryClicked;

        Transform muzzleFlashRoot;
        Light muzzleFlashLight;
        Material muzzleFlashMat;
        Material impactSparkMat;
        Texture2D pistolHudIcon;
        Texture2D bulletLoadedIcon;
        Texture2D bulletEmptyIcon;
        Texture2D hudCardGradTex;
        GUIStyle gunAmmoBigStyle;
        GUIStyle gunAmmoSubStyle;
        GUIStyle gunTagStyle;
        GUIStyle gunPillStyle;
        GUIStyle mapChipStyle;

        struct ImpactPuff
        {
            public Transform tr;
            public Renderer mr;
            public float age;
            public float life;
        }

        Transform impactPoolRoot;
        readonly ImpactPuff[] impactPuffs = new ImpactPuff[6];
        int impactCursor;

        void ResetGunAmmo()
        {
            ammoMag = MagCapacity;
            ammoReserve = StartReserveAmmo;
            reloadingGun = false;
            reloadTimer = 0f;
            gunFireCooldown = 0f;
            gunRecoil = 0f;
            gunRecoilVel = 0f;
            muzzleFlashTimer = 0f;
            ammoPickupNoticeTimer = 0f;
            triggerHeld = false;
            triggerDryClicked = false;
            if (player) { player.Scoped = false; player.FireSprintLock = 0f; }
            SetMuzzleFlashVisible(false);
        }

        void CollectAmmo(int amount)
        {
            if (amount <= 0) return;
            ammoReserve += amount;
            ammoPickupNoticeAmount = amount;
            ammoPickupNoticeTimer = 2.4f;
            PlayGunReloadSound();
        }

        void BuildGunEffects()
        {
            if (!gunModel) return;

            // Emissive warm-white muzzle flash star placed cleanly at the pistol barrel tip (uses Standard shader so always included in builds)
            muzzleFlashMat = new Material(Shader.Find("Standard")) { color = new Color(1f, 0.92f, 0.62f, 1f) };
            muzzleFlashMat.SetFloat("_Glossiness", 0f);
            muzzleFlashMat.EnableKeyword("_EMISSION");
            muzzleFlashMat.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.44f) * 3.4f);
            muzzleFlashRoot = Node(gunModel, "MuzzleFlash", new V(0f, .074f, .196f));
            for (int i = 0; i < 3; i++)
            {
                var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade.name = "FlashBlade_" + i;
                Destroy(blade.GetComponent<Collider>());
                blade.transform.SetParent(muzzleFlashRoot, false);
                blade.transform.localPosition = new V(0f, 0f, .022f);
                blade.transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f);
                blade.transform.localScale = new V(.009f, .072f, .052f);
                var mr = blade.GetComponent<Renderer>();
                mr.sharedMaterial = muzzleFlashMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "FlashCore";
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(muzzleFlashRoot, false);
            core.transform.localPosition = new V(0f, 0f, .010f);
            core.transform.localScale = new V(.032f, .032f, .048f);
            var cmr = core.GetComponent<Renderer>();
            cmr.sharedMaterial = muzzleFlashMat;
            cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            muzzleFlashLight = Node(muzzleFlashRoot, "MuzzleLight", new V(0f, 0f, .08f)).gameObject.AddComponent<Light>();
            muzzleFlashLight.type = LightType.Point;
            muzzleFlashLight.color = new Color(1f, .78f, .42f);
            muzzleFlashLight.range = 13.5f;
            muzzleFlashLight.intensity = 0f;
            muzzleFlashLight.shadows = LightShadows.None;
            muzzleFlashLight.enabled = false;
            muzzleFlashRoot.gameObject.SetActive(false);

            // Lightweight pooled dust/spark puffs for bullet raycast impacts
            impactSparkMat = new Material(Shader.Find("Standard")) { color = new Color(.92f, .84f, .64f, 1f) };
            impactSparkMat.EnableKeyword("_EMISSION");
            impactSparkMat.SetColor("_EmissionColor", new Color(1f, .68f, .28f) * 1.4f);
            impactPoolRoot = Node(transform, "BulletImpactPool", V.zero);
            for (int i = 0; i < impactPuffs.Length; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "ImpactPuff_" + i;
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(impactPoolRoot, false);
                go.transform.localScale = V.zero;
                var mr = go.GetComponent<Renderer>();
                mr.sharedMaterial = impactSparkMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.SetActive(false);
                impactPuffs[i] = new ImpactPuff { tr = go.transform, mr = mr, age = 1f, life = 0.22f };
            }
        }

        void ReleaseGunEffects()
        {
            if (impactPoolRoot) Destroy(impactPoolRoot.gameObject);
            if (muzzleFlashMat) Destroy(muzzleFlashMat);
            if (impactSparkMat) Destroy(impactSparkMat);
            if (pistolHudIcon) Destroy(pistolHudIcon);
            if (bulletLoadedIcon) Destroy(bulletLoadedIcon);
            if (bulletEmptyIcon) Destroy(bulletEmptyIcon);
            if (hudCardGradTex) Destroy(hudCardGradTex);
        }

        void SetMuzzleFlashVisible(bool visible)
        {
            if (muzzleFlashRoot && muzzleFlashRoot.gameObject.activeSelf != visible)
                muzzleFlashRoot.gameObject.SetActive(visible);
            if (muzzleFlashLight)
            {
                muzzleFlashLight.enabled = visible;
                if (!visible) muzzleFlashLight.intensity = 0f;
            }
        }

        float ReloadDipAmount()
        {
            if (!reloadingGun) return 0f;
            float u = Mathf.Clamp01(reloadTimer / ReloadDuration);
            return Mathf.Sin(u * Mathf.PI);
        }

        void TickGun(float dt)
        {
            // Decay recoil smoothly back to neutral
            gunRecoil = Mathf.SmoothDamp(gunRecoil, 0f, ref gunRecoilVel, 0.11f, 16f, dt);
            if (gunRecoil < 0.001f && Mathf.Abs(gunRecoilVel) < 0.01f) gunRecoil = gunRecoilVel = 0f;
            if (gunFireCooldown > 0f) gunFireCooldown = Mathf.Max(0f, gunFireCooldown - dt);
            if (ammoPickupNoticeTimer > 0f) ammoPickupNoticeTimer = Mathf.Max(0f, ammoPickupNoticeTimer - dt);

            // Fade muzzle flash & night point light
            if (muzzleFlashTimer > 0f)
            {
                muzzleFlashTimer -= dt;
                float u = Mathf.Clamp01(muzzleFlashTimer / MuzzleFlashSeconds);
                if (muzzleFlashLight) muzzleFlashLight.intensity = 6.2f * u * u;
                if (muzzleFlashTimer <= 0f) SetMuzzleFlashVisible(false);
            }

            // Animate active bullet impact puffs
            for (int i = 0; i < impactPuffs.Length; i++)
            {
                if (!impactPuffs[i].tr || !impactPuffs[i].tr.gameObject.activeSelf) continue;
                impactPuffs[i].age += dt;
                float u = impactPuffs[i].age / impactPuffs[i].life;
                if (u >= 1f)
                {
                    impactPuffs[i].tr.gameObject.SetActive(false);
                }
                else
                {
                    float s = Mathf.Lerp(.055f, .16f, u) * (1f - u * .85f);
                    impactPuffs[i].tr.localScale = V.one * Mathf.Max(.005f, s);
                    impactPuffs[i].tr.position += V.up * (dt * .28f);
                }
            }

            // Cancel reload cleanly if holstered or interacting
            if (reloadingGun && (!player.Sidearm || usingHand || activeOpening != null || activeBox != null || handling != Focus.None || !playing || visiting))
            {
                reloadingGun = false;
                reloadTimer = 0f;
            }

            if (reloadingGun)
            {
                reloadTimer += dt;
                if (reloadTimer >= ReloadDuration)
                {
                    int needed = Mathf.Min(MagCapacity - ammoMag, ammoReserve);
                    ammoMag += needed;
                    ammoReserve -= needed;
                    reloadingGun = false;
                    reloadTimer = 0f;
                }
                return;
            }

            bool readyToOperate = playing && !visiting && !review && !diaryUI.IsOpen && panel == Panel.None
                && !showingLead && !prayingAtShrine && !interviewing && !player.Busy
                && Cursor.lockState == CursorLockMode.Locked
                && player.Sidearm && HasGun(toEquip) && switchT >= 0.85f
                && !usingHand && activeOpening == null && activeBox == null && handling == Focus.None
                && pendingApproachFocus == Focus.None && pendingApproachOpening == null && pendingApproachBox == null;

            if (!readyToOperate)
            {
                if (triggerHeld)
                {
                    triggerHeld = false;
                    triggerDryClicked = false;
                    if (player) player.Scoped = false;
                }
                return;
            }

            // Reload with [R]
            if (Input.GetKeyDown(KeyCode.R) && ammoMag < MagCapacity && ammoReserve > 0)
            {
                triggerHeld = false;
                triggerDryClicked = false;
                StartGunReload();
                return;
            }

            // Hold Left-Mouse: raises into scope first (disabling Shift sprint), then fires while held,
            // and automatically unscopes the moment Left-Mouse is released.
            if (!triggerHeld)
            {
                if (Input.GetMouseButtonDown(0) && focus == Focus.None && hoveredOpening == null && hoveredChest == null)
                {
                    triggerHeld = true;
                    triggerDryClicked = false;
                    if (player)
                    {
                        player.Scoped = true;
                        player.FireSprintLock = 0.35f;
                    }
                }
            }

            if (triggerHeld)
            {
                if (!Input.GetMouseButton(0))
                {
                    // Released Left-Mouse -> automatically unscope
                    triggerHeld = false;
                    triggerDryClicked = false;
                    if (player) player.Scoped = false;
                }
                else
                {
                    if (player)
                    {
                        player.Scoped = true;
                        player.FireSprintLock = 0.25f;
                    }
                    // Wait until sights are cleanly raised into scope before firing
                    if (aim >= 0.88f && gunFireCooldown <= 0f)
                    {
                        if (ammoMag > 0)
                        {
                            FirePistol();
                        }
                        else if (!triggerDryClicked)
                        {
                            triggerDryClicked = true;
                            gunFireCooldown = 0.28f;
                            PlayGunDryFireSound();
                            if (ammoReserve > 0)
                            {
                                triggerHeld = false;
                                StartGunReload();
                            }
                        }
                    }
                }
            }
        }

        void StartGunReload()
        {
            if (reloadingGun || ammoMag >= MagCapacity || ammoReserve <= 0) return;
            if (player) player.Scoped = false;
            reloadingGun = true;
            reloadTimer = 0f;
            PlayGunReloadSound();
        }

        void FirePistol()
        {
            // Firing disables Shift sprint; every fired shot auto-scopes (releasing LMB unscopes).
            if (player) player.FireSprintLock = 0.55f;

            if (ammoMag <= 0)
            {
                gunFireCooldown = 0.28f;
                PlayGunDryFireSound();
                if (ammoReserve > 0) StartGunReload();
                return;
            }

            if (player) player.Scoped = true;
            ammoMag--;
            gunFireCooldown = FireCooldown;
            gunRecoil = Mathf.Min(1.35f, gunRecoil + 1.0f);
            muzzleFlashTimer = MuzzleFlashSeconds;

            if (muzzleFlashRoot)
            {
                muzzleFlashRoot.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                muzzleFlashRoot.localScale = V.one * Random.Range(.88f, 1.18f);
                SetMuzzleFlashVisible(true);
                if (muzzleFlashLight) muzzleFlashLight.intensity = 6.2f;
            }

            PlayGunShotSound();
            player.ApplyRecoilKick(1.55f, Random.Range(-.42f, .42f));

            // Ballistic raycast from optical axis (ignoring player's Ignore Raycast layer)
            int mask = ~(1 << LayerMask.NameToLayer("Ignore Raycast"));
            if (Physics.Raycast(view.transform.position, view.transform.forward, out var hit, 95f, mask, QueryTriggerInteraction.Ignore))
            {
                SpawnBulletImpact(hit.point + hit.normal * .025f);
                float atten = Mathf.Clamp01(1f - hit.distance / 45f);
                if (atten > .12f) PlayBulletImpactSound(atten * .36f);
            }
        }

        void SpawnBulletImpact(V worldPos)
        {
            int idx = impactCursor;
            impactCursor = (impactCursor + 1) % impactPuffs.Length;
            var slot = impactPuffs[idx];
            if (!slot.tr) return;
            slot.tr.position = worldPos;
            slot.tr.localScale = V.one * .065f;
            slot.tr.gameObject.SetActive(true);
            slot.age = 0f;
            slot.life = .22f;
            impactPuffs[idx] = slot;
        }

        Texture2D EnsureHudCardGrad()
        {
            if (hudCardGradTex) return hudCardGradTex;
            const int W = 128, H = 64;
            hudCardGradTex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float ny = y / (float)(H - 1); // 0 = bottom, 1 = top
                for (int x = 0; x < W; x++)
                {
                    float nx = x / (float)(W - 1);
                    // Sleek dark obsidian-slate glass gradient with subtle warm upper highlight
                    float sheen = Mathf.Pow(ny, 3.2f) * 0.042f;
                    float fadeX = Mathf.Lerp(1f, 0.84f, nx * nx);
                    float r = (0.044f + sheen * 1.10f) * fadeX;
                    float g = (0.050f + sheen * 1.00f) * fadeX;
                    float b = (0.056f + sheen * 0.82f) * fadeX;
                    float a = Mathf.Lerp(0.88f, 0.78f, nx * 0.7f);
                    px[y * W + x] = new Color(r, g, b, a);
                }
            }
            hudCardGradTex.SetPixels32(px);
            hudCardGradTex.Apply();
            return hudCardGradTex;
        }

        Texture2D EnsureBulletHudIcon(bool loaded)
        {
            if (loaded && bulletLoadedIcon) return bulletLoadedIcon;
            if (!loaded && bulletEmptyIcon) return bulletEmptyIcon;
            const int W = 24, H = 48;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[W * H];
            float cx = (W - 1) * 0.5f;
            for (int y = 0; y < H; y++)
            {
                float ny = y / (float)(H - 1); // 0 = base rim, 1 = nose tip
                float halfW;
                if (ny < 0.09f) halfW = 7.4f;                        // Base rim
                else if (ny < 0.14f) halfW = 6.0f;                   // Extractor groove
                else if (ny < 0.64f) halfW = 7.2f;                   // Straight 9mm brass casing
                else
                {
                    // Smooth ogive copper-jacketed bullet nose
                    float u = (ny - 0.64f) / 0.34f;
                    halfW = u >= 1f ? 0f : 7.0f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                }

                for (int x = 0; x < W; x++)
                {
                    float dx = x - cx;
                    float adx = Mathf.Abs(dx);
                    float edge = halfW - adx;
                    if (edge <= -0.6f || ny < 0.02f || ny > 0.98f) continue;
                    float aa = Mathf.Clamp01((edge + 0.6f) / 1.2f);
                    if (loaded)
                    {
                        float cyl = halfW > 0.5f ? Mathf.Clamp(dx / halfW, -1f, 1f) : 0f;
                        float spec = Mathf.Exp(-Mathf.Pow((cyl + 0.32f) * 3.4f, 2f));
                        float shade = Mathf.Lerp(0.56f, 1.04f, 0.5f - cyl * 0.42f);
                        bool isTip = ny >= 0.64f;
                        bool isGroove = ny >= 0.09f && ny < 0.14f;
                        Color baseCol = isTip
                            ? new Color(.84f, .49f, .24f, 1f)       // Copper jacketed nose
                            : isGroove
                                ? new Color(.50f, .39f, .17f, 1f)   // Extractor recess
                                : new Color(.90f, .73f, .33f, 1f);  // Warm gleaming brass
                        if (Mathf.Abs(ny - 0.64f) < 0.024f) shade *= 0.68f; // Crimp line
                        Color col = baseCol * shade + new Color(1f, .96f, .82f, 0f) * (spec * 0.34f);
                        col.a = aa;
                        px[y * W + x] = col;
                    }
                    else
                    {
                        bool border = edge < 2.0f || ny < 0.10f;
                        Color col = border
                            ? new Color(.62f, .64f, .66f, 0.72f * aa)
                            : new Color(.16f, .18f, .20f, 0.38f * aa);
                        px[y * W + x] = col;
                    }
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            if (loaded) bulletLoadedIcon = tex; else bulletEmptyIcon = tex;
            return tex;
        }

        Texture2D EnsurePistolHudIcon()
        {
            if (pistolHudIcon) return pistolHudIcon;
            const int W = 152, H = 84;
            pistolHudIcon = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[W * H];

            void BoxPx(int x0, int y0, int x1, int y1, Color col)
            {
                for (int y = Mathf.Max(0, y0); y <= Mathf.Min(H - 1, y1); y++)
                    for (int x = Mathf.Max(0, x0); x <= Mathf.Min(W - 1, x1); x++)
                        px[y * W + x] = col;
            }

            Color slideHi = new(.98f, .96f, .92f, 1f);
            Color slideMid = new(.88f, .87f, .84f, 1f);
            Color slideLow = new(.72f, .72f, .71f, 1f);
            Color frameCol = new(.68f, .68f, .67f, 1f);
            Color darkRecess = new(.22f, .24f, .27f, 1f);
            Color gripBody = new(.56f, .55f, .53f, 1f);
            Color gripCheck = new(.43f, .42f, .41f, 1f);
            Color sightGlow = new(1f, .95f, .74f, 1f);

            // Upper steel slide with top chamfer highlight and beveled belly
            BoxPx(28, 53, 134, 70, slideMid);
            BoxPx(30, 68, 132, 71, slideHi);
            BoxPx(28, 53, 134, 56, slideLow);
            // Tapered muzzle tip & recoil guide
            BoxPx(134, 57, 141, 66, slideHi);
            BoxPx(134, 54, 137, 57, frameCol);
            // Tritium night sights (rear + front)
            BoxPx(32, 71, 41, 76, slideHi);
            BoxPx(35, 73, 38, 75, sightGlow);
            BoxPx(122, 71, 129, 76, slideHi);
            BoxPx(124, 73, 127, 75, sightGlow);
            // Ejection port recess + extractor detail
            BoxPx(69, 60, 92, 68, darkRecess);
            BoxPx(71, 61, 90, 64, new Color(.36f, .37f, .39f, 1f));
            // 6 crisp rear slide serrations
            for (int s = 0; s < 6; s++)
            {
                int sx = 35 + s * 4;
                BoxPx(sx, 55, sx + 1, 68, darkRecess);
            }
            // Lower dust cover & accessory rail
            BoxPx(32, 44, 130, 52, frameCol);
            BoxPx(96, 44, 128, 46, darkRecess);
            BoxPx(106, 44, 110, 48, darkRecess);
            BoxPx(118, 44, 122, 48, darkRecess);
            // Beavertail tang at back of frame
            BoxPx(23, 47, 33, 52, frameCol);
            // Trigger guard & curved trigger shoe
            BoxPx(58, 28, 89, 32, frameCol);
            BoxPx(85, 30, 89, 44, frameCol);
            BoxPx(58, 30, 62, 44, frameCol);
            for (int ty = 34; ty <= 44; ty++)
            {
                int tx = 70 + Mathf.RoundToInt((44 - ty) * 0.25f);
                BoxPx(tx, ty, tx + 3, ty, slideHi);
            }
            // Contoured ergonomic pistol grip with subtle checkering + magazine baseplate
            for (int y = 10; y <= 44; y++)
            {
                int shift = Mathf.RoundToInt((44 - y) * 0.34f);
                int gx0 = 30 - shift;
                int gx1 = 57 - shift;
                Color rowCol = y < 14 ? slideMid : gripBody;
                BoxPx(gx0, y, gx1, y, rowCol);
                if (y >= 16 && y <= 40)
                {
                    BoxPx(gx0, y, gx0 + 2, y, slideLow);
                    for (int x = gx0 + 5; x <= gx1 - 4; x++)
                        if (((x + y) & 3) == 0) px[y * W + x] = gripCheck;
                }
            }
            // Extended mag baseplate bumper
            BoxPx(16, 7, 46, 10, slideHi);

            pistolHudIcon.SetPixels32(px);
            pistolHudIcon.Apply();
            return pistolHudIcon;
        }

        static void DrawCornerBrackets(Rect r, float len, float thick, Color c)
        {
            // Top-left
            Fill(new Rect(r.x, r.y, len, thick), c);
            Fill(new Rect(r.x, r.y, thick, len), c);
            // Top-right
            Fill(new Rect(r.xMax - len, r.y, len, thick), c);
            Fill(new Rect(r.xMax - thick, r.y, thick, len), c);
            // Bottom-left
            Fill(new Rect(r.x, r.yMax - thick, len, thick), c);
            Fill(new Rect(r.x, r.yMax - len, thick, len), c);
            // Bottom-right
            Fill(new Rect(r.xMax - len, r.yMax - thick, len, thick), c);
            Fill(new Rect(r.xMax - thick, r.yMax - len, thick, len), c);
        }

        // Compact Minimalist Bottom-Left Gun & Ammo HUD (gun icon + ammo only)
        void DrawGunHUD()
        {
            float scale = Mathf.Clamp(Screen.height / 780f, .74f, 1.85f);
            float cardW = 164f * scale;
            float cardH = 48f * scale;
            float padX = 18f * scale;
            float padY = Screen.height - 18f * scale - cardH;
            Rect card = new(padX, padY, cardW, cardH);

            bool equipped = player && player.Sidearm;
            bool empty = ammoMag == 0;
            float flashBoost = muzzleFlashTimer > 0f ? Mathf.Clamp01(muzzleFlashTimer / MuzzleFlashSeconds) : 0f;
            float alpha = equipped ? 0.96f : 0.70f;

            Color accent = !equipped
                ? new Color(.56f, .59f, .62f, .72f)
                : empty
                    ? new Color(.94f, .30f, .24f, .96f)
                    : amber;

            var prevCol = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(card, EnsureHudCardGrad(), ScaleMode.StretchToFill, true);
            if (flashBoost > 0.01f)
                Fill(card, new Color(1f, .80f, .36f, 0.16f * flashBoost));
            if (equipped && empty)
            {
                float pulse = 0.06f + 0.05f * Mathf.Sin(Time.unscaledTime * 5.2f);
                Fill(card, new Color(.85f, .16f, .14f, pulse));
            }
            GUI.color = prevCol;

            OutlineBox(card, 1f, new Color(accent.r, accent.g, accent.b, equipped ? .36f : .16f));
            Fill(new Rect(card.x, card.y, 2.5f * scale, card.height), accent);

            // Compact shaded 9mm pistol icon (with subtle recoil kick when firing)
            var icon = EnsurePistolHudIcon();
            float kickX = -gunRecoil * 4.5f * scale;
            float kickY = -gunRecoil * 1.5f * scale;
            float iconW = 54f * scale;
            float iconH = 30f * scale;
            Rect iconRect = new(card.x + 9f * scale + kickX, card.y + 9f * scale + kickY, iconW, iconH);
            GUI.color = equipped
                ? Color.Lerp(new Color(.96f, .94f, .89f, .98f), new Color(1f, .90f, .56f, 1f), flashBoost)
                : new Color(.64f, .67f, .70f, .62f);
            GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit, true);
            GUI.color = prevCol;

            // Hairline vertical divider
            Fill(new Rect(card.x + 69f * scale, card.y + 8f * scale, 1f, card.height - 16f * scale), new Color(1f, 1f, 1f, .14f));

            gunAmmoBigStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            gunAmmoSubStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            gunTagStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };

            float rightX = card.x + 77f * scale;
            gunAmmoBigStyle.fontSize = Mathf.RoundToInt(17f * scale);
            gunAmmoSubStyle.fontSize = Mathf.RoundToInt(11.5f * scale);

            // Clean ammo count (e.g. "6 / 0")
            Color magCol = empty
                ? new Color(.96f, .32f, .26f, alpha)
                : ammoMag <= 2
                    ? new Color(.98f, .76f, .32f, alpha)
                    : new Color(.98f, .96f, .91f, alpha);
            gunAmmoBigStyle.normal.textColor = magCol;
            GUI.Label(new Rect(rightX, card.y + 3f * scale, 32f * scale, 21f * scale), ammoMag.ToString(), gunAmmoBigStyle);

            gunAmmoSubStyle.normal.textColor = new Color(.68f, .67f, .61f, alpha);
            GUI.Label(new Rect(rightX + 18f * scale, card.y + 5f * scale, 56f * scale, 18f * scale), "/ " + ammoReserve.ToString(), gunAmmoSubStyle);

            // 6 compact gleaming brass 9mm cartridges
            var loadedTex = EnsureBulletHudIcon(true);
            var emptyTex = EnsureBulletHudIcon(false);
            float pipY = card.y + 25f * scale;
            float pipW = 8.5f * scale;
            float pipH = 16.5f * scale;
            float pipGap = 13.2f * scale;
            for (int i = 0; i < MagCapacity; i++)
            {
                float bx = rightX + i * pipGap;
                bool isLoaded = i < ammoMag;
                GUI.color = new Color(1f, 1f, 1f, isLoaded ? alpha : alpha * 0.68f);
                GUI.DrawTexture(new Rect(bx, pipY, pipW, pipH), isLoaded ? loadedTex : emptyTex, ScaleMode.ScaleToFit, true);
            }
            GUI.color = prevCol;

            // Minimal amber sweep bar along the bottom edge only while reloading
            if (reloadingGun)
            {
                float prog = Mathf.Clamp01(reloadTimer / ReloadDuration);
                Fill(new Rect(card.x + 2.5f * scale, card.yMax - 2.5f * scale, (card.width - 2.5f * scale) * prog, 2.5f * scale), amber);
            }

            // Tiny "+6" pickup toast neatly beside the bottom-left gun card when collecting bullets
            if (ammoPickupNoticeTimer > 0f)
            {
                float a = Mathf.Clamp01(ammoPickupNoticeTimer * 1.5f);
                float th = 24f * scale;
                Rect toast = new(card.xMax + 8f * scale, card.y + (card.height - th) * .5f, 56f * scale, th);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(toast, EnsureHudCardGrad(), ScaleMode.StretchToFill, true);
                GUI.color = prevCol;
                Fill(new Rect(toast.x, toast.y, 2.5f * scale, toast.height), new Color(amber.r, amber.g, amber.b, a));
                OutlineBox(toast, 1f, new Color(amber.r, amber.g, amber.b, .38f * a));
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(toast.x + 8f * scale, toast.y + 4f * scale, 8.5f * scale, 16f * scale), loadedTex, ScaleMode.ScaleToFit, true);
                GUI.color = prevCol;
                gunTagStyle.fontSize = Mathf.RoundToInt(11f * scale);
                gunTagStyle.normal.textColor = new Color(.98f, .86f, .52f, a);
                GUI.Label(new Rect(toast.x + 21f * scale, toast.y + 3f * scale, 32f * scale, 18f * scale),
                    "+" + ammoPickupNoticeAmount, gunTagStyle);
            }
        }

        // Sleek, unobtrusive Top-Right [M] Map & Task indicator (pulses softly when the Main Task updates)
        void DrawMapHudChip()
        {
            float scale = Mathf.Clamp(Screen.height / 780f, .74f, 1.85f);
            bool updated = objectiveFlash > 0.01f;
            float pulse = updated ? (0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f)) : 0f;

            float chipW = (updated ? 196f : 134f) * scale;
            float chipH = 34f * scale;
            Rect chip = new(Screen.width - 22f * scale - chipW, 18f * scale, chipW, chipH);

            var prevCol = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, updated ? 0.96f : 0.80f);
            GUI.DrawTexture(chip, EnsureHudCardGrad(), ScaleMode.StretchToFill, true);
            if (updated) Fill(chip, new Color(amber.r, amber.g, amber.b, 0.14f * pulse));
            GUI.color = prevCol;

            Color edgeCol = updated
                ? Color.Lerp(amber, new Color(1f, .95f, .76f), pulse * 0.5f)
                : new Color(.84f, .70f, .40f, .44f);
            OutlineBox(chip, 1f, edgeCol);
            DrawCornerBrackets(chip, 6f * scale, 1.5f * scale, new Color(edgeCol.r, edgeCol.g, edgeCol.b, updated ? .95f : .65f));

            // Mini [M] keycap
            float kSize = 22f * scale;
            Rect keyBox = new(chip.x + 8f * scale, chip.y + (chip.height - kSize) * 0.5f, kSize, kSize);
            Fill(keyBox, new Color(amber.r, amber.g, amber.b, updated ? .28f : .16f));
            OutlineBox(keyBox, 1f, new Color(amber.r, amber.g, amber.b, .78f));

            gunPillStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            gunPillStyle.fontSize = Mathf.RoundToInt(11f * scale);
            gunPillStyle.normal.textColor = updated ? Color.white : amber;
            GUI.Label(keyBox, "M", gunPillStyle);

            mapChipStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            mapChipStyle.fontSize = Mathf.RoundToInt(10.5f * scale);
            mapChipStyle.normal.textColor = updated ? new Color(1f, .94f, .76f) : new Color(.88f, .84f, .74f, .90f);
            string label = updated ? "MAIN TASK UPDATED" : "MAP  •  TASK";
            GUI.Label(new Rect(keyBox.xMax + 9f * scale, chip.y, chip.width - kSize - 20f * scale, chip.height), label, mapChipStyle);
        }
    }
}
