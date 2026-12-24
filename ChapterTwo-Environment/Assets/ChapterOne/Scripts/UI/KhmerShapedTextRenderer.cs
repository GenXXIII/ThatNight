using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ThatNight.ChapterOne
{
    public enum KhmerFontRole
    {
        RoyalMuolTitle,     // Khmer OS Muol Light -> Khmer OS Muol -> MoolBoran -> Khmer UI
        CeremonyHeader,     // Khmer OS Battambang -> Khmer UI -> Leelawadee UI (Bold)
        PageText,
        BodyAndSubtitle     // Khmer OS Battambang -> Khmer OS Siemreap -> Khmer UI -> Leelawadee UI
    }

    /// <summary>
    /// Native Windows GDI / Uniscribe OpenType Khmer complex-script text shaper and renderer.
    /// Renders 100% authentic Khmer ligatures, subscript consonants (ជើងអក្សរ), stacked diacritics,
    /// and royal អក្សរមូល (Muol) headers into cached, 2x-supersampled, drop-shadowed RGBA32 Texture2D plates
    /// so OnGUI displays cinema-grade Khmer typography with zero broken glyphs and zero per-frame GC.
    /// </summary>
    public static class KhmerShapedTextRenderer
    {
        public readonly struct ShapedPlate
        {
            public readonly Texture2D Texture;
            public readonly int LogicalWidth;
            public readonly int LogicalHeight;

            public ShapedPlate(Texture2D tex, int w, int h)
            {
                Texture = tex;
                LogicalWidth = w;
                LogicalHeight = h;
            }

            public bool IsValid => Texture != null && LogicalWidth > 0 && LogicalHeight > 0;
        }

        struct CacheKey : IEquatable<CacheKey>
        {
            public string Text;
            public KhmerFontRole Role;
            public int FontSize;
            public int MaxWidth;
            public uint TopColorRgba;
            public uint BottomColorRgba;
            public bool Centered;

            public bool Equals(CacheKey other) =>
                Role == other.Role &&
                FontSize == other.FontSize &&
                MaxWidth == other.MaxWidth &&
                TopColorRgba == other.TopColorRgba &&
                BottomColorRgba == other.BottomColorRgba &&
                Centered == other.Centered &&
                string.Equals(Text, other.Text, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is CacheKey k && Equals(k);

            public override int GetHashCode()
            {
                unchecked
                {
                    int h = Text != null ? Text.GetHashCode() : 0;
                    h = (h * 397) ^ (int)Role;
                    h = (h * 397) ^ FontSize;
                    h = (h * 397) ^ MaxWidth;
                    h = (h * 397) ^ (int)TopColorRgba;
                    h = (h * 397) ^ (int)BottomColorRgba;
                    h = (h * 397) ^ (Centered ? 1 : 0);
                    return h;
                }
            }
        }

        const int MaxCachedPlates = 128;
        static readonly Dictionary<CacheKey, ShapedPlate> Cache = new();
        static readonly Queue<CacheKey> CacheOrder = new();
        static readonly Dictionary<KhmerFontRole, string> ResolvedFontFaces = new();

        public static void ClearCache()
        {
            foreach (var kv in Cache)
            {
                if (kv.Value.Texture != null)
                    UnityEngine.Object.DestroyImmediate(kv.Value.Texture);
            }
            Cache.Clear();
            CacheOrder.Clear();
        }

        /// <summary>
        /// Draws a shaped Khmer/bilingual text plate in OnGUI at logical (1280x720-scaled) coordinates.
        /// Returns the drawn logical height in pixels so multi-line stacks lay out cleanly.
        /// </summary>
        public static float DrawPlate(
            Vector2 position,
            string text,
            KhmerFontRole role,
            int fontSize,
            int maxWidth,
            Color topColor,
            Color bottomColor,
            float alpha = 1f,
            bool centered = false)
        {
            if (string.IsNullOrEmpty(text) || alpha <= 0.004f)
                return 0f;

            var plate = GetOrCreatePlate(text, role, fontSize, maxWidth, topColor, bottomColor, centered);
            if (!plate.IsValid)
                return 0f;

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            float drawX = centered ? (position.x - plate.LogicalWidth * 0.5f) : position.x;
            GUI.DrawTexture(new Rect(drawX, position.y, plate.LogicalWidth, plate.LogicalHeight), plate.Texture, ScaleMode.ScaleToFit, true);
            GUI.color = prev;
            return plate.LogicalHeight;
        }

        public static ShapedPlate GetOrCreatePlate(
            string text,
            KhmerFontRole role,
            int fontSize,
            int maxWidth,
            Color topColor,
            Color bottomColor,
            bool centered)
        {
            if (string.IsNullOrEmpty(text))
                return default;

            Color32 cTop = topColor;
            Color32 cBot = bottomColor;
            var key = new CacheKey
            {
                Text = text,
                Role = role,
                FontSize = Mathf.Clamp(fontSize, 10, 96),
                MaxWidth = Mathf.Clamp(maxWidth, 64, 1600),
                TopColorRgba = PackColor32(cTop),
                BottomColorRgba = PackColor32(cBot),
                Centered = centered
            };

            if (Cache.TryGetValue(key, out var existing) && existing.IsValid)
                return existing;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var created = RenderWin32ShapedPlate(key.Text, key.Role, key.FontSize, key.MaxWidth, cTop, cBot, key.Centered);
            if (created.IsValid)
            {
                while (CacheOrder.Count >= MaxCachedPlates)
                {
                    var oldest = CacheOrder.Dequeue();
                    if (Cache.TryGetValue(oldest, out var oldPlate))
                    {
                        if (oldPlate.Texture != null)
                            UnityEngine.Object.DestroyImmediate(oldPlate.Texture);
                        Cache.Remove(oldest);
                    }
                }
                Cache[key] = created;
                CacheOrder.Enqueue(key);
                return created;
            }
#endif
            return default;
        }

        static uint PackColor32(Color32 c) =>
            ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a;

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        const int TRANSPARENT = 1;
        const int ANTIALIASED_QUALITY = 4;
        const uint DT_LEFT = 0x00000000;
        const uint DT_CENTER = 0x00000001;
        const uint DT_WORDBREAK = 0x00000010;
        const uint DT_CALCRECT = 0x00000400;
        const uint DT_NOPREFIX = 0x00000800;
        const int FW_NORMAL = 400;
        const int FW_SEMIBOLD = 600;
        const int FW_BOLD = 700;
        const int DEFAULT_CHARSET = 1;

        [StructLayout(LayoutKind.Sequential)]
        struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors;
        }

        [DllImport("gdi32.dll", ExactSpelling = true)]
        static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        static extern bool GdiFlush();

        [DllImport("gdi32.dll", ExactSpelling = true)]
        static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        static extern int SetBkMode(IntPtr hdc, int iBkMode);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        static extern uint SetTextColor(IntPtr hdc, uint crColor);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFO pbmi, uint iUsage, out IntPtr ppvBits, IntPtr hSection, uint dwOffset);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern IntPtr CreateFontW(
            int nHeight, int nWidth, int nEscapement, int nOrientation, int fnWeight,
            uint fdwItalic, uint fdwUnderline, uint fdwStrikeOut, uint fdwCharSet,
            uint fdwOutputPrecision, uint fdwClipPrecision, uint fdwQuality,
            uint fdwPitchAndFamily, string lpszFace);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int GetTextFaceW(IntPtr hdc, int c, System.Text.StringBuilder lpName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern int DrawTextW(IntPtr hdc, string lpchText, int cchText, ref RECT lprc, uint dwDTFormat);

        static string ResolveInstalledFace(IntPtr hdc, KhmerFontRole role)
        {
            if (ResolvedFontFaces.TryGetValue(role, out var cachedFace))
                return cachedFace;

            string[] candidates = role switch
            {
                KhmerFontRole.RoyalMuolTitle => new[] { "Khmer OS Muol Light", "Khmer OS Muol", "MoolBoran", "Khmer UI", "Leelawadee UI" },
                KhmerFontRole.CeremonyHeader => new[] { "Khmer OS Battambang", "Noto Sans Khmer", "Khmer UI", "Leelawadee UI" },
                _                            => new[] { "Khmer OS Battambang", "Khmer OS Siemreap", "Noto Sans Khmer", "Khmer UI", "Leelawadee UI" }
            };

            var sb = new System.Text.StringBuilder(128);
            for (int i = 0; i < candidates.Length; i++)
            {
                string want = candidates[i];
                IntPtr testFont = CreateFontW(-32, 0, 0, 0, FW_NORMAL, 0, 0, 0, DEFAULT_CHARSET, 0, 0, ANTIALIASED_QUALITY, 0, want);
                if (testFont == IntPtr.Zero) continue;
                IntPtr old = SelectObject(hdc, testFont);
                sb.Clear();
                GetTextFaceW(hdc, sb.Capacity, sb);
                SelectObject(hdc, old);
                DeleteObject(testFont);
                string actual = sb.ToString();
                if (string.Equals(actual, want, StringComparison.OrdinalIgnoreCase))
                {
                    ResolvedFontFaces[role] = want;
                    return want;
                }
            }

            string fallback = role == KhmerFontRole.RoyalMuolTitle ? "MoolBoran" : "Leelawadee UI";
            ResolvedFontFaces[role] = fallback;
            return fallback;
        }

        static ShapedPlate RenderWin32ShapedPlate(
            string text,
            KhmerFontRole role,
            int logicalFontSize,
            int logicalMaxWidth,
            Color32 topCol,
            Color32 botCol,
            bool centered)
        {
            // 2x supersampling for razor-sharp Khmer subscripts & diacritics
            const int ss = 2;
            int pxFontHeight = logicalFontSize * ss;
            int pxMaxW = logicalMaxWidth * ss;
            int padX = 12 * ss;
            int padTop = 10 * ss;
            int padBot = 12 * ss;

            IntPtr hdc = CreateCompatibleDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero) return default;

            IntPtr hFont = IntPtr.Zero;
            IntPtr hDib = IntPtr.Zero;
            IntPtr oldFont = IntPtr.Zero;
            IntPtr oldBmp = IntPtr.Zero;

            try
            {
                string face = ResolveInstalledFace(hdc, role);
                int weight = role == KhmerFontRole.CeremonyHeader ? FW_BOLD
                           : (role == KhmerFontRole.RoyalMuolTitle ? FW_NORMAL : FW_SEMIBOLD);
                // MoolBoran encodes smaller nominal em height than Khmer OS Muol; boost slightly if MoolBoran was chosen
                if (role == KhmerFontRole.RoyalMuolTitle && string.Equals(face, "MoolBoran", StringComparison.OrdinalIgnoreCase))
                    pxFontHeight = Mathf.RoundToInt(pxFontHeight * 1.32f);

                hFont = CreateFontW(-pxFontHeight, 0, 0, 0, weight, 0, 0, 0, DEFAULT_CHARSET, 0, 0, ANTIALIASED_QUALITY, 0, face);
                if (hFont == IntPtr.Zero) return default;

                oldFont = SelectObject(hdc, hFont);
                SetBkMode(hdc, TRANSPARENT);
                SetTextColor(hdc, 0x00FFFFFF);

                uint align = centered ? DT_CENTER : DT_LEFT;
                RECT calcRect = new RECT { Left = 0, Top = 0, Right = pxMaxW, Bottom = 0 };
                int calcH = DrawTextW(hdc, text, text.Length, ref calcRect, DT_CALCRECT | DT_WORDBREAK | DT_NOPREFIX | align);
                int textW = Mathf.Clamp(calcRect.Right - calcRect.Left, 16, pxMaxW);
                int textH = Mathf.Clamp(Mathf.Max(calcH, calcRect.Bottom - calcRect.Top), 16, 2048);

                int bmpW = ((textW + padX * 2 + 3) / 4) * 4;
                int bmpH = ((textH + padTop + padBot + 3) / 4) * 4;

                var bmi = new BITMAPINFO
                {
                    bmiHeader = new BITMAPINFOHEADER
                    {
                        biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(),
                        biWidth = bmpW,
                        biHeight = -bmpH, // Top-down DIB (row 0 = top)
                        biPlanes = 1,
                        biBitCount = 32,
                        biCompression = 0
                    }
                };

                hDib = CreateDIBSection(hdc, ref bmi, 0, out IntPtr bitsPtr, IntPtr.Zero, 0);
                if (hDib == IntPtr.Zero || bitsPtr == IntPtr.Zero) return default;

                oldBmp = SelectObject(hdc, hDib);

                RECT drawRect = new RECT
                {
                    Left = padX,
                    Top = padTop,
                    Right = bmpW - padX,
                    Bottom = bmpH - padBot
                };
                DrawTextW(hdc, text, text.Length, ref drawRect, DT_WORDBREAK | DT_NOPREFIX | align);

                int byteLen = bmpW * bmpH * 4;
                byte[] rawBgra = new byte[byteLen];
                GdiFlush();
                Marshal.Copy(bitsPtr, rawBgra, 0, byteLen);

                // Downsample 2x -> 1x coverage alpha buffer
                int outW = bmpW / ss;
                int outH = bmpH / ss;
                float[] cov = new float[outW * outH];
                for (int oy = 0; oy < outH; oy++)
                {
                    int sy0 = oy * 2;
                    int sy1 = sy0 + 1;
                    for (int ox = 0; ox < outW; ox++)
                    {
                        int sx0 = ox * 2;
                        int sx1 = sx0 + 1;
                        int p00 = (sy0 * bmpW + sx0) * 4;
                        int p10 = (sy0 * bmpW + sx1) * 4;
                        int p01 = (sy1 * bmpW + sx0) * 4;
                        int p11 = (sy1 * bmpW + sx1) * 4;
                        float sum = (rawBgra[p00] + rawBgra[p00 + 1] + rawBgra[p00 + 2]
                                   + rawBgra[p10] + rawBgra[p10 + 1] + rawBgra[p10 + 2]
                                   + rawBgra[p01] + rawBgra[p01 + 1] + rawBgra[p01 + 2]
                                   + rawBgra[p11] + rawBgra[p11 + 1] + rawBgra[p11 + 2]) / (12f * 255f);
                        cov[oy * outW + ox] = Mathf.Clamp01(sum * 1.12f);
                    }
                }

                // Bake crisp cinema outline + soft downward shadow + vertical color gradient into Unity bottom-up Color32[]
                Color32[] pixels = new Color32[outW * outH];
                int outlineR = role == KhmerFontRole.RoyalMuolTitle ? 2 : 1;
                for (int oy = 0; oy < outH; oy++)
                {
                    float gradT = outH > 1 ? (float)oy / (outH - 1) : 0f;
                    float fgR = Mathf.Lerp(topCol.r, botCol.r, gradT) / 255f;
                    float fgG = Mathf.Lerp(topCol.g, botCol.g, gradT) / 255f;
                    float fgB = Mathf.Lerp(topCol.b, botCol.b, gradT) / 255f;

                    int dstRow = (outH - 1 - oy) * outW; // Flip top-down oy to Unity bottom-up texture row
                    for (int ox = 0; ox < outW; ox++)
                    {
                        float fgA = cov[oy * outW + ox];

                        if(role==KhmerFontRole.PageText)
                        {
                            pixels[dstRow+ox]=new Color(fgR,fgG,fgB,fgA);
                            continue;
                        }
                        // Dilated crisp dark outline around glyph
                        float maxNeighbor = 0f;
                        for (int dy = -outlineR; dy <= outlineR; dy++)
                        {
                            int ny = oy + dy;
                            if (ny < 0 || ny >= outH) continue;
                            int rowOff = ny * outW;
                            for (int dx = -outlineR; dx <= outlineR; dx++)
                            {
                                if (dx * dx + dy * dy > outlineR * outlineR + 1) continue;
                                int nx = ox + dx;
                                if (nx < 0 || nx >= outW) continue;
                                float c = cov[rowOff + nx];
                                if (c > maxNeighbor) maxNeighbor = c;
                            }
                        }

                        // Soft drop shadow offset (dx = -1, dy = -2 in source coords)
                        float drop = 0f;
                        int sy = oy - 2;
                        int sx = ox - 1;
                        if (sy >= 0 && sy < outH && sx >= 0 && sx < outW)
                            drop = cov[sy * outW + sx] * 0.68f;

                        float bgA = Mathf.Clamp01(Mathf.Max(maxNeighbor * 0.94f, drop));
                        float outA = fgA + bgA * (1f - fgA);
                        if (outA <= 0.002f)
                        {
                            pixels[dstRow + ox] = new Color32(0, 0, 0, 0);
                            continue;
                        }

                        // Subtle dark-warm bronze shadow behind RoyalMuolTitle; pure cinema black behind subtitles
                        float shR = role == KhmerFontRole.RoyalMuolTitle ? 0.05f : 0.01f;
                        float shG = role == KhmerFontRole.RoyalMuolTitle ? 0.03f : 0.01f;
                        float shB = 0.01f;

                        float premulR = fgR * fgA + shR * bgA * (1f - fgA);
                        float premulG = fgG * fgA + shG * bgA * (1f - fgA);
                        float premulB = fgB * fgA + shB * bgA * (1f - fgA);

                        byte rByte = (byte)Mathf.Clamp(Mathf.RoundToInt((premulR / outA) * 255f), 0, 255);
                        byte gByte = (byte)Mathf.Clamp(Mathf.RoundToInt((premulG / outA) * 255f), 0, 255);
                        byte bByte = (byte)Mathf.Clamp(Mathf.RoundToInt((premulB / outA) * 255f), 0, 255);
                        byte aByte = (byte)Mathf.Clamp(Mathf.RoundToInt(outA * 255f), 0, 255);
                        pixels[dstRow + ox] = new Color32(rByte, gByte, bByte, aByte);
                    }
                }

                var tex = new Texture2D(outW, outH, TextureFormat.RGBA32, false)
                {
                    name = $"KhmerPlate_{role}_{logicalFontSize}",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                return new ShapedPlate(tex, outW, outH);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[KhmerShapedTextRenderer] Failed rendering '{text}': {ex.Message}");
                return default;
            }
            finally
            {
                if (oldBmp != IntPtr.Zero) SelectObject(hdc, oldBmp);
                if (oldFont != IntPtr.Zero) SelectObject(hdc, oldFont);
                if (hDib != IntPtr.Zero) DeleteObject(hDib);
                if (hFont != IntPtr.Zero) DeleteObject(hFont);
                if (hdc != IntPtr.Zero) DeleteDC(hdc);
            }
        }
#endif
    }
}
