using UnityEngine;

namespace ThatNight.ChapterOne.Remake
{
    public enum PictureTransitionStyle
    {
        CountFruitsGoldenSweep,  // #6  ពិធីរាប់ផ្លែឈើ — warm golden horizontal sunlight sweep
        BetelLeafWarmDrift,      // #7  ពិធីពិសាស្លា — soft emerald-gold welcoming dissolve
        RingDiamondLensGlint,    // #8  ពិធីបំពាក់ចិញ្ចៀន — radiant diamond starburst glint + intimate push-in
        ScissorsDiagonalSnip,    // #9  ពិធីកាត់សក់បង្កក់សិរី — angled twin scissor-cut blades snapping cleanly open
        CurtainPartingReveal,    // #10 ពិធីបើកវាំងនន — twin crimson-gold ceremonial curtains parting left & right!
        SompeahReverentIris,     // #11 ពិធីសំពះផ្ទឹម — sacred golden radial iris bloom + calm reverent bow-drift
        PopilCandleOrbitGlow,    // #12 ពិធីបង្វិលពពិល — flickering Popil candlelight orb orbiting around frame + smoke veil
        RedThreadRibbonWrap,     // #13 ពិធីចងដៃ — twin crimson blessing threads gliding inward from left & right
        ArecaBlossomCascade,     // #14 ពិធីបាចផ្កាស្លា — ivory-gold blossom cascade falling top-to-bottom + reverse breath
        GoldenSbaiSilkTrail      // #15 ពិធីព្រះថោងតោងស្បៃនាងនាគ — flowing golden Sbai silk sheen trailing across lens
    }

    /// <summary>
    /// Event-Specific AAA Optical Cinema Transition Engine for all 10 Khmer Wedding Ceremony snapshots (#6–#15):
    /// Every ceremony photo uses a bespoke multi-layer optical transition crafted directly around its ritual!
    /// </summary>
    public sealed class RemakePictureOverlay : MonoBehaviour
    {
        static Texture2D cachedVignetteTex;
        static Texture2D cachedFlareStreakTex;
        static Texture2D cachedRadialBloomTex;
        static Texture2D cachedSoftCurtainTex;
        static Texture2D cachedDiamondStarTex;
        static Texture2D cachedThreadRibbonTex;
        static Texture2D cachedBlossomCascadeTex;

        Texture2D activeTex;
        bool ownsActiveTex;

        GameObject quadGo;
        Material quadMat;
        GameObject vignetteGo;
        Material vignetteMat;
        GameObject fxQuadGo;
        Material fxMat;
        GameObject fxQuad2Go;
        Material fxMat2;
        GameObject bladeAGo;
        GameObject bladeBGo;
        Material bladeMat;

        float elapsed;
        float duration;
        float zoomStart = 1.04f;
        float zoomEnd = 1.11f;
        Vector2 panDir = Vector2.zero;
        PictureTransitionStyle style = PictureTransitionStyle.CountFruitsGoldenSweep;
        bool active;

        public bool IsShowing => active && activeTex != null;

        static Texture2D GetVignetteTex()
        {
            if (cachedVignetteTex) return cachedVignetteTex;
            const int sz = 128;
            cachedVignetteTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float ny = (y / (float)(sz - 1)) * 2f - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x / (float)(sz - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 1.15f);
                    float edge = Mathf.Clamp01((r - 0.56f) / 0.70f);
                    px[y * sz + x] = new Color(0.02f, 0.012f, 0.010f, edge * edge * 0.52f);
                }
            }
            cachedVignetteTex.SetPixels(px);
            cachedVignetteTex.Apply(false, true);
            return cachedVignetteTex;
        }

        static Texture2D GetFlareStreakTex()
        {
            if (cachedFlareStreakTex) return cachedFlareStreakTex;
            const int sz = 128;
            cachedFlareStreakTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float v = (y / (float)(sz - 1)) * 2f - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float u = (x / (float)(sz - 1)) * 2f - 1f;
                    float diag = Mathf.Abs(u * 0.82f + v * 0.34f);
                    float a = Mathf.Clamp01((Mathf.Exp(-diag * diag * 18f) + Mathf.Exp(-diag * diag * 3.8f) * 0.55f) * Mathf.Clamp01(1f - Mathf.Abs(v) * 0.22f));
                    px[y * sz + x] = new Color(1f, 0.96f, 0.84f, a);
                }
            }
            cachedFlareStreakTex.SetPixels(px);
            cachedFlareStreakTex.Apply(false, true);
            return cachedFlareStreakTex;
        }

        static Texture2D GetRadialBloomTex()
        {
            if (cachedRadialBloomTex) return cachedRadialBloomTex;
            const int sz = 128;
            cachedRadialBloomTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float ny = (y / (float)(sz - 1)) * 2f - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x / (float)(sz - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    px[y * sz + x] = new Color(1f, 0.96f, 0.86f, Mathf.Pow(Mathf.Clamp01(1f - r), 1.95f));
                }
            }
            cachedRadialBloomTex.SetPixels(px);
            cachedRadialBloomTex.Apply(false, true);
            return cachedRadialBloomTex;
        }

        static Texture2D GetDiamondStarTex()
        {
            if (cachedDiamondStarTex) return cachedDiamondStarTex;
            const int sz = 128;
            cachedDiamondStarTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float ny = (y / (float)(sz - 1)) * 2f - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x / (float)(sz - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float core = Mathf.Exp(-r * r * 14f);
                    float rayH = Mathf.Exp(-ny * ny * 85f) * Mathf.Exp(-nx * nx * 2.4f);
                    float rayV = Mathf.Exp(-nx * nx * 85f) * Mathf.Exp(-ny * ny * 2.4f);
                    float d1 = (nx + ny) * 0.707f;
                    float d2 = (nx - ny) * 0.707f;
                    float rayDiag = (Mathf.Exp(-d1 * d1 * 65f) + Mathf.Exp(-d2 * d2 * 65f)) * Mathf.Exp(-r * r * 3.8f) * 0.55f;
                    float a = Mathf.Clamp01(core + (rayH + rayV) * 0.72f + rayDiag);
                    px[y * sz + x] = new Color(1f, 0.98f, 0.90f, a);
                }
            }
            cachedDiamondStarTex.SetPixels(px);
            cachedDiamondStarTex.Apply(false, true);
            return cachedDiamondStarTex;
        }

        static Texture2D GetSoftCurtainTex()
        {
            if (cachedSoftCurtainTex) return cachedSoftCurtainTex;
            const int sz = 64;
            cachedSoftCurtainTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float v = y / (float)(sz - 1);
                float fv = Mathf.Sin(v * Mathf.PI);
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)(sz - 1);
                    float fu = Mathf.Sin(u * Mathf.PI);
                    float pleat = 0.84f + 0.16f * Mathf.Sin(u * 28f);
                    px[y * sz + x] = new Color(1f, 1f, 1f, Mathf.Pow(fu * fv, 0.65f) * pleat);
                }
            }
            cachedSoftCurtainTex.SetPixels(px);
            cachedSoftCurtainTex.Apply(false, true);
            return cachedSoftCurtainTex;
        }

        static Texture2D GetThreadRibbonTex()
        {
            if (cachedThreadRibbonTex) return cachedThreadRibbonTex;
            const int w = 128, h = 64;
            cachedThreadRibbonTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float wave = Mathf.Sin(u * Mathf.PI * 3f) * 0.12f;
                    float dist = Mathf.Abs(ny - wave);
                    float cord = Mathf.Exp(-dist * dist * 55f);
                    float glow = Mathf.Exp(-dist * dist * 7f) * 0.42f;
                    float end = Mathf.Sin(u * Mathf.PI);
                    px[y * w + x] = new Color(1f, 0.92f, 0.88f, Mathf.Clamp01((cord + glow) * Mathf.Pow(end, 0.4f)));
                }
            }
            cachedThreadRibbonTex.SetPixels(px);
            cachedThreadRibbonTex.Apply(false, true);
            return cachedThreadRibbonTex;
        }

        static Texture2D GetBlossomCascadeTex()
        {
            if (cachedBlossomCascadeTex) return cachedBlossomCascadeTex;
            const int sz = 128;
            cachedBlossomCascadeTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[sz * sz];
            // Soft cluster of 14 scattered luminous ivory-gold Pka Sla blossom bokeh orbs
            Vector3[] orbs = {
                new(0.16f, 0.22f, 0.08f), new(0.32f, 0.65f, 0.09f), new(0.50f, 0.35f, 0.10f), new(0.68f, 0.74f, 0.08f),
                new(0.84f, 0.28f, 0.09f), new(0.24f, 0.82f, 0.07f), new(0.42f, 0.14f, 0.07f), new(0.62f, 0.48f, 0.08f),
                new(0.76f, 0.86f, 0.07f), new(0.88f, 0.60f, 0.08f), new(0.12f, 0.54f, 0.07f), new(0.54f, 0.82f, 0.08f),
                new(0.36f, 0.42f, 0.06f), new(0.74f, 0.18f, 0.07f)
            };
            for (int y = 0; y < sz; y++)
            {
                float v = y / (float)(sz - 1);
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)(sz - 1);
                    float a = 0f;
                    for (int k = 0; k < orbs.Length; k++)
                    {
                        float dx = u - orbs[k].x;
                        float dy = v - orbs[k].y;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / orbs[k].z;
                        if (d < 1f) a = Mathf.Max(a, Mathf.Pow(1f - d, 1.45f));
                    }
                    px[y * sz + x] = new Color(1f, 0.96f, 0.76f, Mathf.Clamp01(a));
                }
            }
            cachedBlossomCascadeTex.SetPixels(px);
            cachedBlossomCascadeTex.Apply(false, true);
            return cachedBlossomCascadeTex;
        }

        GameObject MakeLayerQuad(string goName, Shader sh, out Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = goName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            mat = new Material(sh);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        void EnsureQuads()
        {
            if (quadGo != null) return;
            Shader spriteSh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent") ?? Shader.Find("Unlit/Texture");
            quadGo     = MakeLayerQuad("ClayfacePictureCinemaQuad", spriteSh, out quadMat);
            vignetteGo = MakeLayerQuad("ClayfacePictureVignetteQuad", spriteSh, out vignetteMat);
            fxQuadGo   = MakeLayerQuad("ClayfacePictureOpticalFxA", spriteSh, out fxMat);
            fxQuad2Go  = MakeLayerQuad("ClayfacePictureOpticalFxB", spriteSh, out fxMat2);
            bladeAGo   = MakeLayerQuad("ClayfaceEventCurtainBladeA", spriteSh, out bladeMat);
            bladeBGo   = MakeLayerQuad("ClayfaceEventCurtainBladeB", spriteSh, out var dummyMat);
            if (dummyMat) Destroy(dummyMat);
            bladeBGo.GetComponent<MeshRenderer>().sharedMaterial = bladeMat;
            vignetteMat.mainTexture = GetVignetteTex();
        }

        public void ShowTexture(Texture2D tex, float dur, PictureTransitionStyle transitionStyle, Vector2 pan, float zStart = 1.04f, float zEnd = 1.11f, bool takeOwnership = true)
        {
            EnsureQuads();
            ReleaseOwnedTexture();
            activeTex = tex;
            ownsActiveTex = takeOwnership && tex != null;
            duration = Mathf.Max(0.24f, dur);
            elapsed = 0f;
            style = transitionStyle;
            panDir = pan;
            if (transitionStyle == PictureTransitionStyle.ArecaBlossomCascade || transitionStyle == PictureTransitionStyle.CurtainPartingReveal)
            {
                zoomStart = Mathf.Max(zStart, zEnd);
                zoomEnd = Mathf.Min(zStart, zEnd);
            }
            else
            {
                zoomStart = zStart;
                zoomEnd = zEnd;
            }
            active = activeTex != null;

            if (active && quadMat != null)
            {
                quadMat.mainTexture = activeTex;
                quadGo.SetActive(true);
                vignetteGo.SetActive(true);
                SyncQuadToCamera();
            }
            else
            {
                Hide();
            }
        }

        void ReleaseOwnedTexture()
        {
            if (ownsActiveTex && activeTex != null)
                Destroy(activeTex);
            ownsActiveTex = false;
        }

        public void Hide()
        {
            active = false;
            ReleaseOwnedTexture();
            activeTex = null;
            if (quadGo)     quadGo.SetActive(false);
            if (vignetteGo) vignetteGo.SetActive(false);
            if (fxQuadGo)   fxQuadGo.SetActive(false);
            if (fxQuad2Go)  fxQuad2Go.SetActive(false);
            if (bladeAGo)   bladeAGo.SetActive(false);
            if (bladeBGo)   bladeBGo.SetActive(false);
        }

        void OnDestroy()
        {
            ReleaseOwnedTexture();
            if (quadMat)     Destroy(quadMat);
            if (vignetteMat) Destroy(vignetteMat);
            if (fxMat)       Destroy(fxMat);
            if (fxMat2)      Destroy(fxMat2);
            if (bladeMat)    Destroy(bladeMat);
        }

        public void Advance(float dt)
        {
            if (!active) return;
            elapsed += dt;
            if (elapsed >= duration)
            {
                Hide();
                return;
            }
            SyncQuadToCamera();
        }

        void LateUpdate()
        {
            if (active) SyncQuadToCamera();
        }

        void SyncQuadToCamera()
        {
            if (!active || quadGo == null || activeTex == null) return;
            var cam = Camera.main;
            if (cam == null) return;

            float dist = Mathf.Max(cam.nearClipPlane + 0.18f, 0.42f);
            float frustumH = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float frustumW = frustumH * cam.aspect;

            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float inDur  = Mathf.Min(0.24f, duration * 0.22f);
            float outDur = Mathf.Min(0.20f, duration * 0.18f);
            float inT  = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, inDur));
            float outT = Mathf.Clamp01((duration - elapsed) / Mathf.Max(0.001f, outDur));

            float inEase  = 1f - Mathf.Pow(1f - inT, 3.0f);
            float outEase = 1f - Mathf.Pow(1f - outT, 2.6f);
            float photoAlpha = Mathf.Clamp01(Mathf.Min(inEase, outEase));
            float kbU = Mathf.Lerp(u, u * u * (3f - 2f * u), 0.35f);
            float zoom = Mathf.Lerp(zoomStart, zoomEnd, kbU);

            float rollDeg = 0f;
            Vector2 panOff = panDir * (kbU - 0.5f) * (frustumW * 0.048f);

            // Event-specific photographic lens motion
            switch (style)
            {
                case PictureTransitionStyle.CountFruitsGoldenSweep:
                    panOff.y += Mathf.Lerp(-0.020f, 0.016f, kbU) * frustumH;
                    break;
                case PictureTransitionStyle.BetelLeafWarmDrift:
                    panOff.x += Mathf.Sin(kbU * Mathf.PI) * frustumW * 0.012f;
                    break;
                case PictureTransitionStyle.RingDiamondLensGlint:
                    zoom = Mathf.Lerp(1.03f, 1.13f, kbU);
                    break;
                case PictureTransitionStyle.ScissorsDiagonalSnip:
                    rollDeg = (1f - inEase) * -2.2f;
                    zoom += (1f - inEase) * 0.045f;
                    break;
                case PictureTransitionStyle.CurtainPartingReveal:
                    zoom = Mathf.Lerp(1.10f, 1.03f, kbU);
                    break;
                case PictureTransitionStyle.SompeahReverentIris:
                    panOff.y += Mathf.Lerp(0.018f, -0.015f, kbU) * frustumH;
                    break;
                case PictureTransitionStyle.PopilCandleOrbitGlow:
                    rollDeg = Mathf.Sin(kbU * Mathf.PI * 2f) * 0.55f;
                    break;
                case PictureTransitionStyle.RedThreadRibbonWrap:
                    zoom = Mathf.Lerp(1.03f, 1.10f, kbU);
                    break;
                case PictureTransitionStyle.ArecaBlossomCascade:
                    panOff.y += Mathf.Lerp(0.022f, -0.022f, kbU) * frustumH;
                    break;
                case PictureTransitionStyle.GoldenSbaiSilkTrail:
                    float leadSettle = 1f - Mathf.Exp(-7.5f * inT);
                    panOff.x -= (1f - leadSettle) * frustumW * 0.14f;
                    rollDeg = Mathf.Lerp(1.2f, -0.25f, kbU);
                    break;
            }

            float imgAspect = (float)activeTex.width / Mathf.Max(1, activeTex.height);
            float quadW = cam.aspect > imgAspect ? frustumW * zoom : (frustumH * zoom) * imgAspect;
            float quadH = cam.aspect > imgAspect ? (frustumW * zoom) / imgAspect : frustumH * zoom;

            float warmKiss = (style == PictureTransitionStyle.RingDiamondLensGlint || style == PictureTransitionStyle.CountFruitsGoldenSweep || style == PictureTransitionStyle.SompeahReverentIris)
                ? (1f + (1f - inEase) * 0.22f)
                : 1f;
            quadMat.color = new Color(warmKiss, warmKiss * 0.99f, warmKiss * 0.96f, photoAlpha);

            Quaternion camRot = cam.transform.rotation;
            quadGo.transform.position = cam.transform.position + cam.transform.forward * dist + cam.transform.right * panOff.x + cam.transform.up * panOff.y;
            quadGo.transform.rotation = camRot * Quaternion.Euler(0f, 0f, rollDeg);
            quadGo.transform.localScale = new Vector3(quadW, quadH, 1f);

            // Delicate 35mm cinema radial vignette
            if (vignetteGo && vignetteMat)
            {
                vignetteGo.SetActive(true);
                vignetteGo.transform.position = cam.transform.position + cam.transform.forward * (dist - 0.006f);
                vignetteGo.transform.rotation = camRot;
                vignetteGo.transform.localScale = new Vector3(frustumW * 1.04f, frustumH * 1.04f, 1f);
                vignetteMat.color = new Color(1f, 1f, 1f, photoAlpha * 0.90f);
            }

            // Hide optional layers by default before applying the event's custom optical transition
            if (fxQuadGo)  fxQuadGo.SetActive(false);
            if (fxQuad2Go) fxQuad2Go.SetActive(false);
            if (bladeAGo)  bladeAGo.SetActive(false);
            if (bladeBGo)  bladeBGo.SetActive(false);

            float fxIn  = Mathf.Clamp01(1f - elapsed / Mathf.Max(0.001f, inDur * 1.45f));
            float fxOut = Mathf.Clamp01(1f - (duration - elapsed) / Mathf.Max(0.001f, outDur * 1.25f));
            float fxAmp = Mathf.Max(fxIn * fxIn, fxOut * fxOut);
            float sweep = fxIn >= fxOut ? (1f - fxIn) : fxOut;
            Vector3 fxBasePos = cam.transform.position + cam.transform.forward * (dist - 0.014f);

            switch (style)
            {
                // #6 ពិធីរាប់ផ្លែឈើ: Warm golden tray sunlight sweep left -> right
                case PictureTransitionStyle.CountFruitsGoldenSweep:
                    if (fxAmp > 0.015f)
                    {
                        fxQuadGo.SetActive(true);
                        fxMat.mainTexture = GetFlareStreakTex();
                        fxMat.color = new Color(1.00f, 0.82f, 0.34f, fxAmp * 0.62f);
                        fxQuadGo.transform.position = fxBasePos + cam.transform.right * Mathf.Lerp(-frustumW * 0.48f, frustumW * 0.48f, sweep);
                        fxQuadGo.transform.rotation = camRot;
                        fxQuadGo.transform.localScale = new Vector3(frustumW * 1.25f, frustumH * 1.25f, 1f);
                    }
                    break;

                // #7 ពិធីពិសាស្លា: Soft emerald-gold betel leaf halo welcoming dissolve
                case PictureTransitionStyle.BetelLeafWarmDrift:
                    if (fxAmp > 0.015f)
                    {
                        fxQuadGo.SetActive(true);
                        fxMat.mainTexture = GetSoftCurtainTex();
                        fxMat.color = new Color(0.42f, 0.68f, 0.36f, fxAmp * 0.42f);
                        fxQuadGo.transform.position = fxBasePos + cam.transform.right * Mathf.Lerp(frustumW * 0.25f, -frustumW * 0.25f, sweep);
                        fxQuadGo.transform.rotation = camRot;
                        fxQuadGo.transform.localScale = new Vector3(frustumW * 1.30f, frustumH * 1.30f, 1f);
                    }
                    break;

                // #8 ពិធីបំពាក់ចិញ្ចៀន: Radiant diamond-ring starburst lens glint expanding from center
                case PictureTransitionStyle.RingDiamondLensGlint:
                    if (fxAmp > 0.015f)
                    {
                        fxQuadGo.SetActive(true);
                        fxMat.mainTexture = GetDiamondStarTex();
                        fxMat.color = new Color(1.00f, 0.94f, 0.72f, fxAmp * 0.78f);
                        float sc = Mathf.Lerp(0.42f, 1.35f, sweep);
                        fxQuadGo.transform.position = fxBasePos;
                        fxQuadGo.transform.rotation = camRot * Quaternion.Euler(0f, 0f, sweep * 24f);
                        fxQuadGo.transform.localScale = new Vector3(frustumW * sc, frustumW * sc, 1f);
                    }
                    break;

                // #9 ពិធីកាត់សក់បង្កក់សិរី: Angled twin mechanical scissor blades snapping cleanly apart on the diagonal!
                case PictureTransitionStyle.ScissorsDiagonalSnip:
                {
                    float open = Mathf.Min(inEase, outEase);
                    if (1f - open > 0.015f)
                    {
                        bladeMat.mainTexture = null;
                        bladeMat.color = new Color(0.05f, 0.04f, 0.03f, 0.94f);
                        Quaternion diagRot = camRot * Quaternion.Euler(0f, 0f, -24f);
                        Vector3 diagUp = diagRot * Vector3.up;
                        float sep = Mathf.Lerp(frustumH * 0.28f, frustumH * 0.92f, open);
                        bladeAGo.SetActive(true);
                        bladeBGo.SetActive(true);
                        bladeAGo.transform.position = fxBasePos + diagUp * sep;
                        bladeBGo.transform.position = fxBasePos - diagUp * sep;
                        bladeAGo.transform.rotation = diagRot;
                        bladeBGo.transform.rotation = diagRot;
                        bladeAGo.transform.localScale = new Vector3(frustumW * 1.45f, frustumH * 0.58f, 1f);
                        bladeBGo.transform.localScale = new Vector3(frustumW * 1.45f, frustumH * 0.58f, 1f);
                    }
                    break;
                }

                // #10 ពិធីបើកវាំងនន: Twin crimson-and-gold ceremonial curtains physically parting LEFT and RIGHT from center!
                case PictureTransitionStyle.CurtainPartingReveal:
                {
                    float open = Mathf.Min(inEase, outEase);
                    if (1f - open > 0.015f)
                    {
                        bladeMat.mainTexture = GetSoftCurtainTex();
                        bladeMat.color = new Color(0.62f, 0.08f, 0.12f, 0.92f);
                        float xSep = Mathf.Lerp(frustumW * 0.24f, frustumW * 0.88f, open);
                        bladeAGo.SetActive(true);
                        bladeBGo.SetActive(true);
                        bladeAGo.transform.position = fxBasePos - cam.transform.right * xSep;
                        bladeBGo.transform.position = fxBasePos + cam.transform.right * xSep;
                        bladeAGo.transform.rotation = camRot;
                        bladeBGo.transform.rotation = camRot;
                        bladeAGo.transform.localScale = new Vector3(frustumW * 0.68f, frustumH * 1.18f, 1f);
                        bladeBGo.transform.localScale = new Vector3(frustumW * 0.68f, frustumH * 1.18f, 1f);
                    }
                    break;
                }

                // #11 ពិធីសំពះផ្ទឹម: Sacred warm golden temple-halo iris blooming softly from center
                case PictureTransitionStyle.SompeahReverentIris:
                    if (fxAmp > 0.015f)
                    {
                        fxQuadGo.SetActive(true);
                        fxMat.mainTexture = GetRadialBloomTex();
                        fxMat.color = new Color(1.00f, 0.88f, 0.52f, fxAmp * 0.60f);
                        float sc = Mathf.Lerp(0.65f, 1.55f, sweep);
                        fxQuadGo.transform.position = fxBasePos;
                        fxQuadGo.transform.rotation = camRot;
                        fxQuadGo.transform.localScale = new Vector3(frustumW * sc, frustumH * sc, 1f);
                    }
                    break;

                // #12 ពិធីបង្វិលពពិល: Clean warm amber fade transition ONLY — zero shining orb or glare blocking the photo!
                case PictureTransitionStyle.PopilCandleOrbitGlow:
                {
                    if (fxAmp > 0.015f)
                    {
                        fxQuadGo.SetActive(true);
                        fxMat.mainTexture = GetSoftCurtainTex();
                        fxMat.color = new Color(0.88f, 0.56f, 0.16f, fxAmp * 0.16f);
                        fxQuadGo.transform.position = fxBasePos;
                        fxQuadGo.transform.rotation = camRot;
                        fxQuadGo.transform.localScale = new Vector3(frustumW * 1.15f, frustumH * 1.15f, 1f);
                    }
                    break;
                }

                // #13 ពិធីចងដៃ: Twin luminous crimson blessing-thread ribbons gliding inward from left & right!
                case PictureTransitionStyle.RedThreadRibbonWrap:
                    if (fxAmp > 0.015f)
                    {
                        float xOff = Mathf.Lerp(frustumW * 0.42f, frustumW * 0.04f, sweep);
                        fxQuadGo.SetActive(true);
                        fxQuad2Go.SetActive(true);
                        fxMat.mainTexture = GetThreadRibbonTex();
                        fxMat2.mainTexture = GetThreadRibbonTex();
                        Color threadCol = new(0.88f, 0.10f, 0.14f, fxAmp * 0.76f);
                        fxMat.color = threadCol;
                        fxMat2.color = threadCol;
                        fxQuadGo.transform.position  = fxBasePos - cam.transform.right * xOff + cam.transform.up * (frustumH * 0.06f);
                        fxQuad2Go.transform.position = fxBasePos + cam.transform.right * xOff - cam.transform.up * (frustumH * 0.06f);
                        fxQuadGo.transform.rotation  = camRot * Quaternion.Euler(0f, 0f, 6f);
                        fxQuad2Go.transform.rotation = camRot * Quaternion.Euler(0f, 0f, -6f);
                        fxQuadGo.transform.localScale  = new Vector3(frustumW * 0.95f, frustumH * 0.32f, 1f);
                        fxQuad2Go.transform.localScale = new Vector3(frustumW * 0.95f, frustumH * 0.32f, 1f);
                    }
                    break;

                // #14 ពិធីបាចផ្កាស្លា: Luminous ivory-gold areca blossom bokeh cascading downward top -> bottom!
                case PictureTransitionStyle.ArecaBlossomCascade:
                {
                    float cascadeAlpha = Mathf.Clamp01(photoAlpha * 0.45f + fxAmp * 0.45f);
                    fxQuadGo.SetActive(true);
                    fxMat.mainTexture = GetBlossomCascadeTex();
                    fxMat.color = new Color(1.00f, 0.95f, 0.72f, cascadeAlpha);
                    fxQuadGo.transform.position = fxBasePos + cam.transform.up * Mathf.Lerp(frustumH * 0.24f, -frustumH * 0.28f, u);
                    fxQuadGo.transform.rotation = camRot;
                    fxQuadGo.transform.localScale = new Vector3(frustumW * 1.18f, frustumH * 1.28f, 1f);
                    break;
                }

                // #15 ពិធីព្រះថោងតោងស្បៃនាងនាគ: Flowing golden Sbai silk sheen gliding diagonally across lens!
                case PictureTransitionStyle.GoldenSbaiSilkTrail:
                    if (fxAmp > 0.015f)
                    {
                        fxQuadGo.SetActive(true);
                        fxMat.mainTexture = GetFlareStreakTex();
                        fxMat.color = new Color(0.98f, 0.78f, 0.26f, fxAmp * 0.68f);
                        fxQuadGo.transform.position = fxBasePos + cam.transform.right * Mathf.Lerp(-frustumW * 0.50f, frustumW * 0.50f, sweep);
                        fxQuadGo.transform.rotation = camRot * Quaternion.Euler(0f, 0f, 16f);
                        fxQuadGo.transform.localScale = new Vector3(frustumW * 1.32f, frustumH * 1.32f, 1f);
                    }
                    break;
            }
        }

        // Kept as lightweight no-op for UI bridge compatibility
        public void DrawInsideLetterbox(Rect viewRect) { }
    }
}
