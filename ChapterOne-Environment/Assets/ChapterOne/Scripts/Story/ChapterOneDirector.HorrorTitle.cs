using System;
using ThatNight.ChapterOne.Remake;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class ChapterOneDirector
    {
        static float HorrorHash2D(int x, int y)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263;
                n = (n ^ (n >> 13)) * 1274126177;
                return ((n ^ (n >> 16)) & 0x7FFFFFFF) / 2147483647f;
            }
        }

        static float HorrorNoise2D(float x, float y)
        {
            int xi = Mathf.FloorToInt(x);
            int yi = Mathf.FloorToInt(y);
            float xf = x - xi;
            float yf = y - yi;
            float u = xf * xf * (3f - 2f * xf);
            float v = yf * yf * (3f - 2f * yf);
            float a = HorrorHash2D(xi, yi);
            float b = HorrorHash2D(xi + 1, yi);
            float c = HorrorHash2D(xi, yi + 1);
            float d = HorrorHash2D(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        static Texture2D GetScaryKhmerTitleTex(out float logicalW, out float logicalH)
        {
            if (_scaryKhmerTitleTex != null)
            {
                logicalW = _scaryKhmerLogicalW;
                logicalH = _scaryKhmerLogicalH;
                return _scaryKhmerTitleTex;
            }

            // Use thinner Khmer BodyAndSubtitle strokes (not thick RoyalMuol) then erode & roughen into tall, slender, jagged horror glyphs
            var plate = KhmerShapedTextRenderer.GetOrCreatePlate(
                "យប់នេះ",
                KhmerFontRole.BodyAndSubtitle,
                fontSize: 68,
                maxWidth: 760,
                topColor: Color.white,
                bottomColor: Color.white,
                centered: true);

            if (!plate.IsValid || plate.Texture == null)
            {
                logicalW = 280f;
                logicalH = 120f;
                return null;
            }

            int w = plate.Texture.width;
            int h = plate.Texture.height;
            Color32[] src = plate.Texture.GetPixels32();

            // Auto-detect tight inked glyph bounds so overflowing blood attaches directly to the real bottom of "យប់នេះ"
            int minX = w, maxX = 0, minY = h, maxY = 0;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a > 24)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
            if (maxX <= minX || maxY <= minY)
            {
                minX = 0; maxX = w - 1; minY = 0; maxY = h - 1;
            }
            const int pad = 6;
            int cropX0 = Mathf.Max(0, minX - pad);
            int cropX1 = Mathf.Min(w - 1, maxX + pad);
            int cropY0 = Mathf.Max(0, minY - pad);
            int cropY1 = Mathf.Min(h - 1, maxY + pad);
            int cw = cropX1 - cropX0 + 1;
            int ch = cropY1 - cropY0 + 1;
            Color32[] dst = new Color32[cw * ch];
            _scaryKhmerAlphaMask = new byte[cw * ch];
            _scaryKhmerBloodBuffer = new Color32[cw * ch];
            _scaryKhmerLastFlowTime = -99f;

            // Sample alpha helper in full source coordinates with bounds clamping
            float SampleAlpha(float sx, float sy)
            {
                int ix = Mathf.Clamp(Mathf.RoundToInt(sx), 0, w - 1);
                int iy = Mathf.Clamp(Mathf.RoundToInt(sy), 0, h - 1);
                return src[iy * w + ix].a / 255f;
            }

            for (int cy = 0; cy < ch; cy++)
            {
                int y = cropY0 + cy;
                float v = cy / (float)Mathf.Max(1, ch - 1); // 0=real glyph bottom, 1=real glyph top
                // Sharp, tall, slender horror wobble (more thin & scary while keeping Khmer vowels crisp!)
                float rowTremor = (HorrorNoise2D(y * 0.28f, 3.1f) - 0.5f) * 1.95f
                                + (HorrorNoise2D(y * 0.66f, 11.7f) - 0.5f) * 0.90f;
                for (int cx = 0; cx < cw; cx++)
                {
                    int x = cropX0 + cx;
                    float fineX = (HorrorNoise2D(x * 0.34f, y * 0.34f) - 0.5f) * 1.15f;
                    float fineY = (HorrorNoise2D(x * 0.26f + 19f, y * 0.26f) - 0.5f) * 0.90f;
                    float sx = x + rowTremor + fineX;
                    float sy = y + fineY;

                    // Stronger horizontal stroke thinning for genuinely thin, tall, eerie razor-like Khmer glyphs
                    // matching the slender horror style of "THAT NIGHT" while protecting fine Khmer vowels & diacritics!
                    float aC  = SampleAlpha(sx, sy);
                    float aL1 = SampleAlpha(sx - 1.25f, sy);
                    float aR1 = SampleAlpha(sx + 1.25f, sy);
                    float aL2 = SampleAlpha(sx - 2.35f, sy);
                    float aR2 = SampleAlpha(sx + 2.35f, sy);
                    float aU1 = SampleAlpha(sx, sy + 1.4f);
                    float aD1 = SampleAlpha(sx, sy - 1.4f);
                    float erode1 = Mathf.Min(aC, Mathf.Min(aL1, aR1));
                    float erode2 = Mathf.Min(erode1, Mathf.Min(aL2, aR2));
                    float isVerticalStem = Mathf.Min(aU1, aD1);
                    float thinBody = Mathf.Lerp(Mathf.Lerp(aC, erode1, 0.52f), erode2, isVerticalStem * 0.74f);

                    float chipNoise = HorrorNoise2D(x * 0.48f + 7.3f, y * 0.48f + 2.9f) * 0.65f
                                    + HorrorNoise2D(x * 1.05f, y * 1.05f) * 0.35f;
                    float roughThreshold = 0.31f + chipNoise * 0.22f;
                    float alpha = Mathf.Clamp01((thinBody - roughThreshold) * 6.2f);

                    if (alpha <= 0.01f)
                    {
                        dst[cy * cw + cx] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Rich, haunting horror RED letter body (dry crimson skin surface before liquid blood pours over it!)
                    float grain = HorrorNoise2D(x * 0.30f, y * 0.16f);
                    float crack = HorrorNoise2D(x * 0.78f + 5f, y * 0.20f);
                    float darkCrack = crack < 0.22f ? 0.56f : 1.0f;
                    float redCore = Mathf.Lerp(0.76f, 0.95f, v * 0.48f + grain * 0.52f) * darkCrack;

                    byte aByte = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255);
                    _scaryKhmerAlphaMask[cy * cw + cx] = aByte;
                    dst[cy * cw + cx] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(redCore * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((redCore * 0.075f) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((redCore * 0.080f) * 255f), 0, 255),
                        aByte);
                }
            }

            _scaryKhmerTitleTex = new Texture2D(cw, ch, TextureFormat.RGBA32, false)
            {
                name = "ScaryThinTallKhmerTitle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            _scaryKhmerTitleTex.SetPixels32(dst);
            _scaryKhmerTitleTex.Apply(false, true);

            _scaryKhmerBloodTex = new Texture2D(cw, ch, TextureFormat.RGBA32, false)
            {
                name = "ScaryThinTallKhmerBloodPour",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            UpdateSurfaceBloodFlowTexture(_scaryKhmerBloodTex, _scaryKhmerAlphaMask, _scaryKhmerBloodBuffer, cw, ch, pourProgress: 0.05f, flowTime: 0f, seedOffset: 1.7f);

            // Taller, thinner, razor-sharp scary horror proportions!
            float scaleToLogical = plate.LogicalWidth / Mathf.Max(1f, w);
            _scaryKhmerLogicalW = cw * scaleToLogical * 0.94f;
            _scaryKhmerLogicalH = ch * scaleToLogical * 1.78f;
            logicalW = _scaryKhmerLogicalW;
            logicalH = _scaryKhmerLogicalH;
            return _scaryKhmerTitleTex;
        }

        static void PlotJaggedHorrorStroke(float[] mask, int w, int h, Vector2 p0, Vector2 p1, float halfThick, float seed)
        {
            float dist = Vector2.Distance(p0, p1);
            int steps = Mathf.Max(12, Mathf.CeilToInt(dist * 1.75f));
            Vector2 dir = dist > 0.001f ? (p1 - p0) / dist : Vector2.up;
            Vector2 perp = new Vector2(-dir.y, dir.x);

            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                // Hand-scratched rough jitter perpendicular to stroke (scary & non-smooth, tuned for easy instant reading!)
                float n1 = HorrorNoise2D(u * 12.0f + seed, seed * 1.7f) - 0.5f;
                float n2 = HorrorNoise2D(u * 28.0f + seed * 3.1f, u * 4.8f) - 0.5f;
                float wobble = n1 * 1.9f + n2 * 0.9f;

                float endPinch = Mathf.Lerp(0.72f, 1.0f, Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI));
                float thickNoise = 0.78f + HorrorNoise2D(u * 20.0f + seed * 5.3f, 8.4f) * 0.42f;
                float r = Mathf.Max(1.22f, halfThick * endPinch * thickNoise);

                Vector2 c = Vector2.Lerp(p0, p1, u) + perp * wobble;
                int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - r - 2f));
                int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(c.x + r + 2f));
                int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - r - 2f));
                int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(c.y + r + 2f));

                for (int py = minY; py <= maxY; py++)
                {
                    float dy = py - c.y;
                    for (int px = minX; px <= maxX; px++)
                    {
                        float dx = px - c.x;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float chip = (HorrorNoise2D(px * 0.52f + seed, py * 0.52f) - 0.5f) * 0.95f;
                        float a = Mathf.Clamp01((r + chip - d) * 1.75f);
                        if (a > mask[py * w + px]) mask[py * w + px] = a;
                    }
                }
            }
        }

        static Texture2D GetScaryThatNightTex()
        {
            if (_scaryThatNightTex != null) return _scaryThatNightTex;

            // High-resolution procedural thin, tall, rough scary typography for "THAT NIGHT" — optimized for instant clear readability!
            const int w = 780, h = 188;
            float[] mask = new float[w * h];

            void Stroke(float x0, float y0, float gw, float gh, float ax, float ay, float bx, float by, float thick, float seed)
            {
                PlotJaggedHorrorStroke(
                    mask, w, h,
                    new Vector2(x0 + ax * gw, y0 + ay * gh),
                    new Vector2(x0 + bx * gw, y0 + by * gh),
                    thick, seed);
            }

            char[] chars = { 'T', 'H', 'A', 'T', ' ', 'N', 'I', 'G', 'H', 'T' };
            float cursorX = 68f;
            for (int idx = 0; idx < chars.Length; idx++)
            {
                char ch = chars[idx];
                if (ch == ' ')
                {
                    cursorX += 52f;
                    continue;
                }

                float gw = ch == 'I' ? 20f : 42f;
                float gh = 152f + (HorrorHash2D(idx, 17) - 0.5f) * 14f; // Razor-thin, tall, terrifying horror lettering!
                float y0 = 18f + (HorrorHash2D(idx, 29) - 0.5f) * 6f;
                float lean = (HorrorHash2D(idx, 43) - 0.5f) * 0.055f;
                float th = 3.0f; // Slender at full title height, with enough surface to show running blood.
                float s = idx * 17.3f + 3.1f;

                switch (ch)
                {
                    case 'T':
                        Stroke(cursorX, y0, gw, gh, -0.05f, 0.96f, 1.05f, 0.98f, th * 1.05f, s + 1f);
                        Stroke(cursorX, y0, gw, gh, 0.50f + lean, 0.97f, 0.49f - lean, 0.02f, th, s + 2f);
                        Stroke(cursorX, y0, gw, gh, -0.04f, 0.96f, -0.09f, 0.88f, th * 0.72f, s + 3f);
                        Stroke(cursorX, y0, gw, gh, 1.04f, 0.98f, 1.08f, 0.89f, th * 0.72f, s + 4f);
                        Stroke(cursorX, y0, gw, gh, 0.34f, 0.03f, 0.66f, 0.02f, th * 0.70f, s + 5f);
                        break;
                    case 'H':
                        Stroke(cursorX, y0, gw, gh, 0.10f + lean, 0.99f, 0.09f - lean, 0.01f, th, s + 1f);
                        Stroke(cursorX, y0, gw, gh, 0.90f + lean, 1.00f, 0.91f - lean, 0.02f, th, s + 2f);
                        Stroke(cursorX, y0, gw, gh, 0.09f, 0.52f, 0.92f, 0.55f, th * 0.94f, s + 3f);
                        break;
                    case 'A':
                        Stroke(cursorX, y0, gw, gh, 0.50f, 1.01f, 0.04f, 0.01f, th, s + 1f);
                        Stroke(cursorX, y0, gw, gh, 0.50f, 1.01f, 0.96f, 0.01f, th, s + 2f);
                        Stroke(cursorX, y0, gw, gh, 0.18f, 0.38f, 0.84f, 0.40f, th * 0.90f, s + 3f);
                        break;
                    case 'N':
                        Stroke(cursorX, y0, gw, gh, 0.08f, 0.01f, 0.10f + lean, 1.00f, th, s + 1f);
                        Stroke(cursorX, y0, gw, gh, 0.10f + lean, 0.98f, 0.90f - lean, 0.02f, th * 0.96f, s + 2f);
                        Stroke(cursorX, y0, gw, gh, 0.90f - lean, 0.01f, 0.92f, 1.01f, th, s + 3f);
                        break;
                    case 'I':
                        Stroke(cursorX, y0, gw, gh, 0.50f + lean, 0.99f, 0.49f - lean, 0.02f, th * 1.05f, s + 1f);
                        Stroke(cursorX, y0, gw, gh, 0.16f, 0.98f, 0.84f, 0.99f, th * 0.74f, s + 2f);
                        Stroke(cursorX, y0, gw, gh, 0.18f, 0.02f, 0.82f, 0.01f, th * 0.74f, s + 3f);
                        break;
                    case 'G':
                        Stroke(cursorX, y0, gw, gh, 0.92f, 0.92f, 0.52f, 1.00f, th * 0.96f, s + 1f);
                        Stroke(cursorX, y0, gw, gh, 0.52f, 1.00f, 0.10f, 0.84f, th, s + 2f);
                        Stroke(cursorX, y0, gw, gh, 0.10f, 0.84f, 0.08f, 0.14f, th, s + 3f);
                        Stroke(cursorX, y0, gw, gh, 0.08f, 0.14f, 0.52f, 0.01f, th, s + 4f);
                        Stroke(cursorX, y0, gw, gh, 0.52f, 0.01f, 0.92f, 0.14f, th, s + 5f);
                        Stroke(cursorX, y0, gw, gh, 0.92f, 0.14f, 0.92f, 0.48f, th, s + 6f);
                        Stroke(cursorX, y0, gw, gh, 0.94f, 0.48f, 0.52f, 0.46f, th * 0.92f, s + 7f);
                        break;
                }

                cursorX += gw + 25f;
            }

            Color32[] px = new Color32[w * h];
            _scaryThatNightAlphaMask = new byte[w * h];
            _scaryThatNightBloodBuffer = new Color32[w * h];
            _scaryThatNightLastFlowTime = -99f;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float a = mask[y * w + x];
                    if (a <= 0.02f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }
                    float nBreak = HorrorNoise2D(x * 0.48f, y * 0.28f);
                    float crack = HorrorNoise2D(x * 0.86f + 13f, y * 0.18f);
                    float roughA = Mathf.Clamp01((a - (0.10f + nBreak * 0.15f)) * 4.8f);
                    if (roughA <= 0.01f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Rich horror RED thin letters (dry crimson surface before glossy blood pours continuously over it!)
                    float darkVein = crack < 0.22f ? 0.56f : 1.0f;
                    float redCore = Mathf.Lerp(0.76f, 0.95f, v * 0.48f + nBreak * 0.52f) * darkVein;

                    byte aByte = (byte)Mathf.Clamp(Mathf.RoundToInt(roughA * 255f), 0, 255);
                    _scaryThatNightAlphaMask[y * w + x] = aByte;
                    px[y * w + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(redCore * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((redCore * 0.075f) * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt((redCore * 0.080f) * 255f), 0, 255),
                        aByte);
                }
            }

            _scaryThatNightTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "ScaryThinTallThatNightTitle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            _scaryThatNightTex.SetPixels32(px);
            _scaryThatNightTex.Apply(false, true);

            _scaryThatNightBloodTex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "ScaryThinTallThatNightBloodPour",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            UpdateSurfaceBloodFlowTexture(_scaryThatNightBloodTex, _scaryThatNightAlphaMask, _scaryThatNightBloodBuffer, w, h, pourProgress: 0.05f, flowTime: 0f, seedOffset: 9.3f);
            return _scaryThatNightTex;
        }

        /// <summary>
        /// Renders liquid blood on the surface of each character, with highlights travelling down the glyphs.
        /// </summary>
        static void UpdateSurfaceBloodFlowTexture(
            Texture2D targetTex,
            byte[] alphaMask,
            Color32[] buffer,
            int w,
            int h,
            float pourProgress,
            float flowTime,
            float seedOffset)
        {
            if (!targetTex || alphaMask == null || buffer == null) return;

            // Per-column advancing shower pour-front so liquid drenches from top edge downward in uneven streams
            float[] colFront = new float[w];
            float[] colStream = new float[w];
            for (int x = 0; x < w; x++)
            {
                float xn = x / (float)Mathf.Max(1, w - 1);
                float broad = HorrorNoise2D(xn * 12.0f + seedOffset, 2.3f);
                float fingers = HorrorNoise2D(xn * 36.0f + seedOffset * 2.1f, 7.9f);
                float lag = broad * 0.24f + fingers * 0.14f;
                colFront[x] = pourProgress * 1.42f - lag;
                // Persistent vertical shower-stream channels along the letter surface
                colStream[x] = Mathf.Sin(xn * 62f + broad * 4.5f + seedOffset) * 0.5f + 0.5f;
            }

            float scrollA = flowTime * 0.58f;
            float scrollB = flowTime * 0.96f;

            for (int y = 0; y < h; y++)
            {
                // Texture2D y=h-1 is TOP of character (0.0), y=0 is BOTTOM of character (1.0)
                float fromTop = 1f - (y / (float)Mathf.Max(1, h - 1));
                int rowOff = y * w;
                for (int x = 0; x < w; x++)
                {
                    int idx = rowOff + x;
                    byte baseA = alphaMask[idx];
                    if (baseA == 0)
                    {
                        buffer[idx] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float depthBehindFront = colFront[x] - fromTop;
                    if (depthBehindFront <= -0.02f)
                    {
                        buffer[idx] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float wetEnv = Mathf.Clamp01((depthBehindFront + 0.02f) / 0.06f);
                    // Leading glossy liquid meniscus wave pouring down the letter surface
                    float leadingRim = Mathf.Clamp01(1f - Mathf.Abs(depthBehindFront - 0.022f) / 0.036f);

                    // Continuously cascading vertical liquid streams & thin undulating shower sheets OVER the red text!
                    float xn = x / (float)Mathf.Max(1, w - 1);
                    float meander = (HorrorNoise2D(xn * 14f + seedOffset, (fromTop - scrollA) * 5.2f) - 0.5f) * 0.035f;
                    float rivuletA = HorrorNoise2D((xn + meander) * 44f + seedOffset, (fromTop - scrollA) * 6.8f);
                    float rivuletB = HorrorNoise2D((xn - meander * 0.7f) * 78f + seedOffset * 1.9f, (fromTop - scrollB) * 9.5f);
                    float sheetWave = Mathf.Sin((fromTop - scrollA * 1.15f) * 26f + rivuletA * 4.2f) * 0.5f + 0.5f;

                    // Thick wet blood rivulet body (darkens the red letter beneath like wet liquid over skin!)
                    float streamMask = Mathf.Clamp01((rivuletA * 0.62f + colStream[x] * 0.38f - 0.34f) * 2.5f);
                    // Moving beads give each vertical stream a visible downward flow after the initial pour.
                    float beadPhase = Mathf.Repeat(fromTop - flowTime * 0.31f + xn * 0.17f + seedOffset * 0.03f, 0.29f);
                    float movingBead = Mathf.Clamp01(1f - Mathf.Abs(beadPhase - 0.055f) / 0.055f) * streamMask;
                    float rippleHighlight = Mathf.Pow(Mathf.Clamp01(rivuletB * 0.58f + sheetWave * 0.42f), 3.4f) * (0.45f + 0.55f * streamMask);
                    float specular = Mathf.Clamp01(leadingRim * 0.72f + rippleHighlight * 0.85f + movingBead * 1.15f);

                    // Dark wet venous blood sheet + bright glossy wet specular highlight on the liquid surface!
                    float darkWetAlpha = wetEnv * (0.42f + streamMask * 0.52f);
                    float outAlpha = Mathf.Clamp01(Mathf.Max(darkWetAlpha, wetEnv * specular * 0.92f));

                    // Dark liquid blood tint shifts cleanly to bright wet scarlet-pink specular sheen on the wave crests
                    float r = Mathf.Lerp(0.30f, 1.00f, specular);
                    float g = Mathf.Lerp(0.004f, 0.32f, specular * specular);
                    float b = Mathf.Lerp(0.008f, 0.29f, specular * specular);

                    byte outA = (byte)Mathf.Clamp(Mathf.RoundToInt(baseA * outAlpha), 0, 255);
                    buffer[idx] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255),
                        outA);
                }
            }

            targetTex.SetPixels32(buffer);
            targetTex.Apply(false, false);
        }

        static Texture2D GetBloodGlowTex()
        {
            if (_bloodGlowTex) return _bloodGlowTex;
            const int sz = 64;
            _bloodGlowTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x / (float)(sz - 1)) * 2f - 1f;
                    float dy = (y / (float)(sz - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.3f);
                    px[y * sz + x] = new Color(0.55f, 0.01f, 0.02f, a);
                }
            }
            _bloodGlowTex.SetPixels(px);
            _bloodGlowTex.Apply(false, true);
            return _bloodGlowTex;
        }

        static void DrawScaryBloodOnCharacterTitle(
            Rect rect,
            Texture2D baseLetterTex,
            Texture2D bloodOnBodyTex,
            byte[] alphaMask,
            Color32[] bloodBuf,
            ref float lastFlowTime,
            float pourProg,
            float flowTime,
            float seedOffset,
            float alpha,
            Color tint)
        {
            if (!baseLetterTex) return;

            // Continuously update the surface liquid-blood flow at ~25 Hz so streams cascade over the red letters like shower water over skin!
            if (bloodOnBodyTex && alphaMask != null && Mathf.Abs(flowTime - lastFlowTime) >= 0.04f)
            {
                lastFlowTime = flowTime;
                UpdateSurfaceBloodFlowTexture(bloodOnBodyTex, alphaMask, bloodBuf, bloodOnBodyTex.width, bloodOnBodyTex.height, pourProg, flowTime, seedOffset);
            }

            // A single narrow shadow preserves the thin letter silhouette.
            GUI.color = new Color(0.01f, 0.00f, 0.00f, 0.90f * alpha);
            GUI.DrawTexture(new Rect(rect.x + 1.5f, rect.y + 2f, rect.width, rect.height), baseLetterTex);

            // 2. Extra-thin, tall, jagged horror RED characters
            GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
            GUI.DrawTexture(rect, baseLetterTex);

            // Glossy blood moves across the face of every glyph, like water running over skin.
            if (bloodOnBodyTex)
            {
                GUI.color = new Color(tint.r, tint.g, tint.b, alpha * 0.94f);
                GUI.DrawTexture(rect, bloodOnBodyTex);
            }
            DrawBloodRunoff(rect, alphaMask, baseLetterTex.width, baseLetterTex.height,
                pourProg, flowTime, seedOffset, alpha);
        }

        static void DrawBloodRunoff(Rect rect, byte[] mask, int width, int height,
            float pour, float time, float seed, float alpha)
        {
            if (mask == null || pour < 0.38f) return;
            float strength = Mathf.Clamp01((pour - 0.38f) / 0.35f) * alpha;
            float dropScale = rect.height / 225f;
            for (int i = 0; i < 18; i++)
            {
                int cx = Mathf.Clamp(Mathf.RoundToInt((i + 0.5f) * width / 18f), 0, width - 1);
                int inkX = -1;
                int bottomY = height;
                for (int dx = -7; dx <= 7; dx++)
                {
                    int x = cx + dx;
                    if (x < 0 || x >= width) continue;
                    for (int y = 0; y < height; y++)
                    {
                        if (mask[y * width + x] < 90) continue;
                        if (y < bottomY) { bottomY = y; inkX = x; }
                        break;
                    }
                }
                if (inkX < 0) continue;

                float cycle = Mathf.Repeat(time * 0.46f + i * 0.37f + seed * 0.08f, 1f);
                float dropAlpha = strength * Mathf.Sin(cycle * Mathf.PI);
                float xPos = rect.x + (inkX + 0.5f) / width * rect.width;
                float glyphBottom = rect.y + (1f - (bottomY + 0.5f) / height) * rect.height;
                float beadY = glyphBottom + cycle * 55f * dropScale;
                float tail = (7f + 12f * cycle) * dropScale;
                float stroke = 2.1f * dropScale;
                GUI.color = new Color(0.64f, 0.015f, 0.025f, dropAlpha * 0.85f);
                GUI.DrawTexture(new Rect(xPos, beadY - tail, stroke, tail), Texture2D.whiteTexture);
                GUI.color = new Color(0.95f, 0.08f, 0.09f, dropAlpha);
                GUI.DrawTexture(new Rect(xPos - 1.2f * dropScale, beadY - 1.5f * dropScale,
                    4.5f * dropScale, 6f * dropScale), Texture2D.whiteTexture);
            }
        }

        void DrawHorrorBloodDrippingTitleOverlay(float scale)
        {
            // 1. Live 80% Black Atmospheric Overlay (keeps top-down haunted forest & flashlights eerily visible underneath!)
            if (horrorTitleBackdropAlpha > 0.004f)
            {
                GUI.color = new Color(0.01f, 0.005f, 0.008f, Mathf.Clamp01(horrorTitleBackdropAlpha));
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            if (horrorTitleTextAlpha <= 0.004f) return;

            var prev = GUI.matrix;
            float ta = Mathf.Clamp01(horrorTitleTextAlpha);
            float t = horrorTitleAnimTime;

            // Slow looming approach with unstable horror tremble — stays fully loaded without disappearing until screen off!
            float zoom = Mathf.Lerp(0.96f, 1.06f, Mathf.Clamp01(t / 7.8f));
            float driftY = Mathf.Sin(t * 0.9f) * 1.2f;
            float shakeX = Mathf.Sin(t * 18.7f) * 2.7f + Mathf.Sin(t * 42.1f) * 0.95f;
            float shakeY = Mathf.Sin(t * 23.3f) * 1.9f + Mathf.Sin(t * 36.8f) * 0.65f;

            float sw = Screen.width / scale;
            float sh = Screen.height / scale;
            Vector2 pivot = new(sw * 0.5f, sh * 0.44f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale)
                       * Matrix4x4.Translate(new Vector3(pivot.x + shakeX, pivot.y + driftY + shakeY, 0f))
                       * Matrix4x4.Scale(new Vector3(zoom, zoom, 1f))
                       * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));

            // 2. Soft dark crimson aura behind text so thin scary characters stay effortless to read over the overhead forest!
            GUI.color = new Color(0.02f, 0.004f, 0.006f, 0.66f * ta);
            GUI.DrawTexture(new Rect(sw * 0.5f - 390f, sh * 0.16f, 780f, 360f), GetBloodGlowTex());
            GUI.color = new Color(0.62f, 0.015f, 0.022f, 0.32f * ta);
            GUI.DrawTexture(new Rect(sw * 0.5f - 350f, sh * 0.19f, 700f, 320f), GetBloodGlowTex());
            GUI.color = Color.white;

            Texture2D khmerTex = GetScaryKhmerTitleTex(out float khW, out float khH);
            Texture2D engTex = GetScaryThatNightTex();

            float khmerScale = Mathf.Min(1.65f, sw * 0.82f / Mathf.Max(1f, khW));
            khW *= khmerScale;
            khH *= khmerScale;
            float engW = Mathf.Min(820f, sw * 0.82f);
            float engH = 225f * (engW / 820f);
            float khmerY = (sh - khH - engH - 18f) * 0.46f;
            float engY = khmerY + khH + 18f;

            // Shower-like continuous liquid blood flow over the red characters:
            // Starts drenching "យប់នេះ" at t=0.35s, cascades onto "THAT NIGHT" at t=1.10s, and keeps continuously streaming downward!
            float khPour = Mathf.Clamp01((t - 0.35f) / 2.8f);
            khPour = khPour * khPour * (3f - 2f * khPour);
            float enPour = Mathf.Clamp01((t - 1.10f) / 3.0f);
            enPour = enPour * enPour * (3f - 2f * enPour);

            // 3. Extra-thin, tall, scary RED Khmer Title "យប់នេះ" with glossy liquid blood streaming OVER the surface!
            if (khmerTex != null)
            {
                Rect khRect = new Rect(sw * 0.5f - khW * 0.5f, khmerY, khW, khH);
                DrawScaryBloodOnCharacterTitle(
                    khRect, khmerTex, _scaryKhmerBloodTex, _scaryKhmerAlphaMask, _scaryKhmerBloodBuffer,
                    ref _scaryKhmerLastFlowTime, khPour, t, seedOffset: 1.7f, ta, Color.white);
            }

            // 4. Extra-thin, tall, scary RED English Title "THAT NIGHT" with glossy liquid blood streaming OVER the surface!
            if (engTex != null)
            {
                Rect enRect = new Rect(sw * 0.5f - engW * 0.5f, engY, engW, engH);
                DrawScaryBloodOnCharacterTitle(
                    enRect, engTex, _scaryThatNightBloodTex, _scaryThatNightAlphaMask, _scaryThatNightBloodBuffer,
                    ref _scaryThatNightLastFlowTime, enPour, t, seedOffset: 9.3f, ta, Color.white);
            }

            GUI.color = Color.white;
            GUI.matrix = prev;
        }

        /// <summary>
        /// Stamps the active ending blood-dripping title overlay (and final screen-off black fade)
        /// directly onto the active RenderTexture during automated visual-review captures.
        /// </summary>
        public void StampHorrorBloodTitleOntoActiveRT(int w, int h)
        {
            float scale = Mathf.Min(w / 1280f, h / 720f);
            float sw = w / scale;
            float sh = h / scale;
            float ta = Mathf.Clamp01(horrorTitleTextAlpha);
            float t = horrorTitleAnimTime;

            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, w, h, 0f);

            if (horrorTitleBackdropAlpha > 0.004f)
            {
                Graphics.DrawTexture(
                    new Rect(0f, 0f, w, h),
                    Texture2D.whiteTexture,
                    new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0,
                    new Color(0.01f, 0.005f, 0.008f, Mathf.Clamp01(horrorTitleBackdropAlpha) * 0.5f));
            }

            if (ta > 0.004f)
            {
                Texture2D khmerTex = GetScaryKhmerTitleTex(out float khW, out float khH);
                Texture2D engTex = GetScaryThatNightTex();

                float khmerScale = Mathf.Min(1.65f, sw * 0.82f / Mathf.Max(1f, khW));
                khW *= khmerScale;
                khH *= khmerScale;
                float engW = Mathf.Min(820f, sw * 0.82f);
                float engH = 225f * (engW / 820f);
                float khmerY = (sh - khH - engH - 18f) * 0.46f;
                float engY = khmerY + khH + 18f;

                float khPour = Mathf.Clamp01((t - 0.35f) / 2.8f);
                khPour = khPour * khPour * (3f - 2f * khPour);
                float enPour = Mathf.Clamp01((t - 1.10f) / 3.0f);
                enPour = enPour * enPour * (3f - 2f * enPour);

                if (_scaryKhmerBloodTex && _scaryKhmerAlphaMask != null)
                {
                    _scaryKhmerLastFlowTime = t;
                    UpdateSurfaceBloodFlowTexture(_scaryKhmerBloodTex, _scaryKhmerAlphaMask, _scaryKhmerBloodBuffer,
                        _scaryKhmerBloodTex.width, _scaryKhmerBloodTex.height, khPour, t, 1.7f);
                }
                if (_scaryThatNightBloodTex && _scaryThatNightAlphaMask != null)
                {
                    _scaryThatNightLastFlowTime = t;
                    UpdateSurfaceBloodFlowTexture(_scaryThatNightBloodTex, _scaryThatNightAlphaMask, _scaryThatNightBloodBuffer,
                        _scaryThatNightBloodTex.width, _scaryThatNightBloodTex.height, enPour, t, 9.3f);
                }

                // Graphics.DrawTexture modulates by 2x color in Unity's internal GUI blit shader, so multiply alpha/tint by 0.5f.
                Color fullTint = new Color(0.5f, 0.5f, 0.5f, 0.5f * ta);
                Color bloodTint = new Color(0.5f, 0.5f, 0.5f, 0.47f * ta);
                if (khmerTex != null)
                {
                    Rect r = new Rect((sw * 0.5f - khW * 0.5f) * scale, khmerY * scale, khW * scale, khH * scale);
                    Graphics.DrawTexture(r, khmerTex, new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0, fullTint);
                    if (_scaryKhmerBloodTex)
                        Graphics.DrawTexture(r, _scaryKhmerBloodTex, new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0, bloodTint);
                }
                if (engTex != null)
                {
                    Rect r = new Rect((sw * 0.5f - engW * 0.5f) * scale, engY * scale, engW * scale, engH * scale);
                    Graphics.DrawTexture(r, engTex, new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0, fullTint);
                    if (_scaryThatNightBloodTex)
                        Graphics.DrawTexture(r, _scaryThatNightBloodTex, new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0, bloodTint);
                }
            }

            if (fade > 0.005f)
            {
                Graphics.DrawTexture(
                    new Rect(0f, 0f, w, h),
                    Texture2D.whiteTexture,
                    new Rect(0f, 0f, 1f, 1f), 0, 0, 0, 0,
                    new Color(0f, 0f, 0f, Mathf.Clamp01(fade) * 0.5f));
            }

            GL.PopMatrix();
        }
    }
}
