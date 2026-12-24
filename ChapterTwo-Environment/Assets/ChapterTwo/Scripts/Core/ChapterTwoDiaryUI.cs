using ThatNight.ChapterOne;
using UnityEngine;

namespace ThatNight.ChapterTwo
{
    public sealed class ChapterTwoDiaryUI
    {
        public enum ViewState
        {
            Closed,
            BookPreview,
            ReadingText
        }

        public ViewState State { get; private set; } = ViewState.Closed;
        public bool IsLetter => letter;
        public bool IsOpen => State != ViewState.Closed;
        public bool HasReadText { get; private set; }

        Texture2D bookTexture;
        Texture2D openPageTexture;
        Texture2D notePaperTexture;
        Texture2D solidTex;
        GUIStyle titleStyle;
        GUIStyle engStyle;
        GUIStyle hintStyle;
        bool letter;
        string message, translation;
        float openTime;

        const string DiaryTitleKh = "កំណត់ហេតុរបស់ បុប្ផា";

        // Full continuous Khmer-only diary entry fitting cleanly on one normal book page:
        // childhood with Opharn and Aunt (Mom), finding the antique gold necklace at the big tree behind the house,
        // and how uneasy and frightened she felt when approaching her wedding day.
        const string DiaryBodyKh =
            "តាំងពីតូចមក ខ្ញុំធំដឹងក្ដីនៅក្នុងផ្ទះឈើភូមិស្វាយជ្រំនេះ ជាមួយម៉ាក់ និងបងអូផាន់។ " +
            "ពេលនៅក្មេង ពួកយើងតែងតែរត់លេងជុំវិញផ្ទះ និងជួយម៉ាក់រៀបចំការងារផ្ទះយ៉ាងសប្បាយរីករាយ " +
            "ហើយបងអូផាន់តែងតែមើលថែខ្ញុំដូចប្អូនស្រីបង្កើតជានិច្ច។ " +
            "ក្រោយមក ថ្ងៃមួយខ្ញុំបានដើរលេងចូលទៅក្នុងព្រៃក្រោយផ្ទះ រហូតដល់ក្រោមដើមឈើធំមួយ។ " +
            "នៅក្បែរគល់ និងឫសដើមឈើធំនោះ ខ្ញុំបានប្រទះឃើញខ្សែកមាសចាស់មួយខ្សែដែលស្អាតប្លែកខុសពីធម្មតា " +
            "ទើបខ្ញុំរើសយកវាមកទុកនៅផ្ទះ។ " +
            "ប៉ុន្តែចាប់តាំងពីពេលជិតដល់ថ្ងៃមង្គលការមក ខ្ញុំចាប់ផ្ដើមមានអារម្មណ៍ភ័យខ្លាច និងមិនសូវស្រួលចិត្តសោះ។ " +
            "ពេលយប់ឡើង ខ្ញុំតែងតែដេកមិនលក់ សុបិនអាក្រក់ និងឮសំឡេងមនុស្សស្រីយំចេញពីក្នុងព្រៃក្រោយផ្ទះ " +
            "ហើយមានអារម្មណ៍ដូចជាមានអ្នកណាម្នាក់កំពុងឈរមើលខ្ញុំពីក្រោយរហូត។ " +
            "ខ្ញុំខ្លាចខ្លាំងណាស់ ហើយចង់យកខ្សែកនេះទៅដាក់នៅក្រោមដើមឈើធំក្រោយផ្ទះវិញ " +
            "មុនពេលមានរឿងអាក្រក់កើតឡើង។";

        public void Letter(string kh, string en)
        {
            letter = true;
            message = kh;
            translation = en;
            if (!notePaperTexture) notePaperTexture = CreatePaperSheet(580, 320, ruled: false);
            HasReadText = false;
            State = ViewState.ReadingText;
            openTime = Time.unscaledTime;
        }

        public void Open()
        {
            letter = false;
            if (!bookTexture) bookTexture = CreateNormalClosedBook();
            if (!openPageTexture) openPageTexture = CreateNormalOpenBookPage();
            HasReadText = false;
            State = ViewState.BookPreview;
            openTime = Time.unscaledTime;
        }

        public void CloseImmediate()
        {
            State = ViewState.Closed;
        }

        public void ShowReadingTextForReview()
        {
            if (State == ViewState.Closed) Open();
            if (!openPageTexture) openPageTexture = CreateNormalOpenBookPage();
            State = ViewState.ReadingText;
            HasReadText = true;
        }

        /// <summary>
        /// Processes mouse-only controls: Left-Click opens book to read, Right-Click steps back (Text -> Book -> Put Down).
        /// Returns true on the exact frame the diary/letter is put back down.
        /// </summary>
        public bool TickInput()
        {
            if (State == ViewState.Closed) return false;
            if (Time.unscaledTime - openTime < 0.16f) return false;

            if (letter && (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Escape)))
            {
                CloseImmediate();
                return true;
            }
            if (Input.GetMouseButtonDown(0))
            {
                if (State == ViewState.BookPreview)
                {
                    State = ViewState.ReadingText;
                    HasReadText = true;
                }
            }
            else if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
            {
                if (State == ViewState.ReadingText)
                {
                    State = ViewState.BookPreview;
                }
                else if (State == ViewState.BookPreview)
                {
                    State = ViewState.Closed;
                    return true;
                }
            }
            return false;
        }

        public void DrawGUI()
        {
            if (State == ViewState.Closed) return;
            GUI.depth = -15;
            EnsureStyles();

            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var prev = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float sw = Screen.width / scale;
            float sh = Screen.height / scale;

            // Soft darkened focus backdrop behind the book
            GUI.color = new Color(0f, 0f, 0f, 0.46f);
            GUI.DrawTexture(new Rect(0f, 0f, sw, sh), solidTex);
            GUI.color = Color.white;

            if (State == ViewState.BookPreview && !letter)
            {
                if (!bookTexture) bookTexture = CreateNormalClosedBook();
                float bookH = sh * 0.72f;
                float aspect = (float)bookTexture.width / bookTexture.height;
                float bookW = bookH * aspect;
                Rect bookRect = new((sw - bookW) * 0.5f, (sh - bookH) * 0.5f - 10f, bookW, bookH);

                // Soft ambient drop shadow behind the closed book
                GUI.color = new Color(0f, 0f, 0f, 0.42f);
                GUI.DrawTexture(new Rect(bookRect.x + 12f, bookRect.y + 14f, bookRect.width, bookRect.height), solidTex);
                GUI.color = Color.white;
                GUI.DrawTexture(bookRect, bookTexture, ScaleMode.ScaleToFit, true);

                // Clean subtle Khmer title embossed on the front cover
                KhmerShapedTextRenderer.DrawPlate(
                    new Vector2(bookRect.x + bookRect.width * 0.53f, bookRect.y + bookRect.height * 0.25f),
                    DiaryTitleKh, KhmerFontRole.PageText, 18, Mathf.RoundToInt(bookRect.width * 0.72f),
                    new Color(0.86f, 0.75f, 0.52f, 0.94f), new Color(0.76f, 0.64f, 0.42f, 0.94f), 1f, true);
            }
            else if (State == ViewState.ReadingText)
            {
                if (letter)
                {
                    DrawLetterSheet(sw, sh);
                }
                else
                {
                    DrawNormalBookPage(sw, sh);
                }
            }

            GUI.color = Color.white;
            hintStyle.normal.textColor = new Color(0.95f, 0.92f, 0.85f, 0.92f);
            string hint = letter
                ? "Right-click to put the letter down"
                : State == ViewState.BookPreview
                    ? "Left-click to open     /     Right-click to put back"
                    : "Right-click to close the book";
            GUI.Label(new Rect(0, sh - 38f, sw, 26f), hint, hintStyle);
            GUI.matrix = prev;
        }

        void DrawNormalBookPage(float sw, float sh)
        {
            if (!openPageTexture) openPageTexture = CreateNormalOpenBookPage();
            const float pageW = 640f;
            const float pageH = 592f;
            Rect bookRect = new((sw - pageW) * 0.5f, (sh - pageH) * 0.5f - 12f, pageW, pageH);

            // Soft drop shadow beneath the book
            GUI.color = new Color(0f, 0f, 0f, 0.46f);
            GUI.DrawTexture(new Rect(bookRect.x + 12f, bookRect.y + 14f, bookRect.width, bookRect.height), solidTex);
            GUI.color = Color.white;

            // Normal cream-paper notebook / diary page with realistic cover border & spine edge
            GUI.DrawTexture(bookRect, openPageTexture, ScaleMode.StretchToFill, true);

            // Khmer-only diary title and full continuous Khmer text on one single page
            float textX = bookRect.x + 76f;
            float textW = bookRect.width - 134f;
            Color inkTitle = new(0.18f, 0.12f, 0.08f, 0.96f);
            Color inkBody = new(0.15f, 0.12f, 0.09f, 0.95f);

            float y = bookRect.y + 48f;
            float titleH = KhmerShapedTextRenderer.DrawPlate(
                new Vector2(textX + textW * 0.5f, y),
                DiaryTitleKh, KhmerFontRole.PageText, 20, Mathf.RoundToInt(textW),
                inkTitle, inkTitle, 1f, true);
            y += titleH + 8f;

            // Thin subtle sepia ink divider line under the Khmer title
            GUI.color = new Color(0.42f, 0.33f, 0.24f, 0.42f);
            GUI.DrawTexture(new Rect(textX + 24f, y, textW - 48f, 1.5f), solidTex);
            GUI.color = Color.white;
            y += 18f;

            // Full continuous Khmer text on one page (auto-scales cleanly if font metrics run tall so it never overflows)
            int bodyMaxW = Mathf.RoundToInt(textW);
            float availH = (bookRect.yMax - 36f) - y;
            int bodySize = PickSinglePageFontSize(DiaryBodyKh, bodyMaxW, availH, inkBody);
            KhmerShapedTextRenderer.DrawPlate(
                new Vector2(textX, y),
                DiaryBodyKh, KhmerFontRole.PageText, bodySize, bodyMaxW,
                inkBody, inkBody, 1f, false);
        }

        static int PickSinglePageFontSize(string text, int maxWidth, float maxHeight, Color ink)
        {
            foreach (int sz in new[] { 16, 15, 14, 13, 12 })
            {
                var p = KhmerShapedTextRenderer.GetOrCreatePlate(text, KhmerFontRole.PageText, sz, maxWidth, ink, ink, false);
                if (!p.IsValid || p.LogicalHeight <= maxHeight) return sz;
            }
            return 12;
        }

        void DrawLetterSheet(float sw, float sh)
        {
            if (!notePaperTexture) notePaperTexture = CreatePaperSheet(580, 320, ruled: false);
            const float noteW = 620f;
            const float noteH = 310f;
            Rect r = new((sw - noteW) * 0.5f, (sh - noteH) * 0.5f - 10f, noteW, noteH);

            GUI.color = new Color(0f, 0f, 0f, 0.42f);
            GUI.DrawTexture(new Rect(r.x + 10f, r.y + 12f, r.width, r.height), solidTex);
            GUI.color = Color.white;
            GUI.DrawTexture(r, notePaperTexture, ScaleMode.StretchToFill, true);

            float x = r.x + 48f;
            float colW = r.width - 96f;
            Color inkDark = new(0.16f, 0.12f, 0.09f, 0.96f);
            Color inkSub = new(0.28f, 0.22f, 0.17f, 0.92f);

            float y = r.y + 40f;
            var tContent = new GUIContent("Bopha's Letter");
            float th = titleStyle.CalcHeight(tContent, colW);
            titleStyle.normal.textColor = inkDark;
            GUI.Label(new Rect(x, y, colW, th), tContent, titleStyle);
            y += th + 16f;

            y += KhmerShapedTextRenderer.DrawPlate(
                new Vector2(x, y), message, KhmerFontRole.PageText,
                16, Mathf.RoundToInt(colW), inkDark, inkDark, 1f, false);
            y += 8f;

            var content = new GUIContent(translation);
            float h = engStyle.CalcHeight(content, colW);
            engStyle.normal.textColor = inkSub;
            GUI.Label(new Rect(x, y, colW, h), content, engStyle);
        }

        // Hidden Windows players have no readable swap chain. Draw the same redesigned
        // normal book and Khmer-only single-page text over the camera frame in review renders.
        internal void CaptureReview(string directory, string name)
        {
            string path = System.IO.Path.Combine(directory, name + ".png");
            if (!System.IO.File.Exists(path)) return;
            var frame = new Texture2D(2, 2, TextureFormat.RGB24, false);
            var old = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(1280, 720, 0);
            try
            {
                frame.LoadImage(System.IO.File.ReadAllBytes(path));
                Graphics.Blit(frame, rt);
                RenderTexture.active = rt;
                GL.PushMatrix();
                GL.LoadPixelMatrix(0, 1280, 720, 0);
                try
                {
                    var tint = new Color(.5f, .5f, .5f, .46f);
                    Graphics.DrawTexture(new Rect(0, 0, 1280, 720), Texture2D.blackTexture, new Rect(0, 0, 1, 1), 0, 0, 0, 0, tint);
                    if (State == ViewState.BookPreview && !letter)
                    {
                        if (!bookTexture) bookTexture = CreateNormalClosedBook();
                        float h = 518f, w = h * bookTexture.width / bookTexture.height;
                        Rect br = new(640f - w * 0.5f, 350f - h * 0.5f, w, h);
                        Graphics.DrawTexture(br, bookTexture);
                        var pTitle = KhmerShapedTextRenderer.GetOrCreatePlate(
                            DiaryTitleKh, KhmerFontRole.PageText, 18, Mathf.RoundToInt(w * 0.72f),
                            new Color(0.86f, 0.75f, 0.52f, 0.94f), new Color(0.76f, 0.64f, 0.42f, 0.94f), true);
                        if (pTitle.IsValid)
                            Graphics.DrawTexture(new Rect(br.x + br.width * 0.53f - pTitle.LogicalWidth * 0.5f, br.y + br.height * 0.25f, pTitle.LogicalWidth, pTitle.LogicalHeight), pTitle.Texture);
                    }
                    else if (State == ViewState.ReadingText && !letter)
                    {
                        if (!openPageTexture) openPageTexture = CreateNormalOpenBookPage();
                        Rect br = new(320f, 52f, 640f, 592f);
                        Graphics.DrawTexture(br, openPageTexture);
                        Color ink = new(0.16f, 0.12f, 0.09f, 0.96f);
                        float textX = br.x + 76f;
                        int textW = Mathf.RoundToInt(br.width - 134f);
                        float y = br.y + 48f;
                        var pTitle = KhmerShapedTextRenderer.GetOrCreatePlate(DiaryTitleKh, KhmerFontRole.PageText, 20, textW, ink, ink, true);
                        if (pTitle.IsValid)
                        {
                            Graphics.DrawTexture(new Rect(textX + (textW - pTitle.LogicalWidth) * 0.5f, y, pTitle.LogicalWidth, pTitle.LogicalHeight), pTitle.Texture);
                            y += pTitle.LogicalHeight + 26f;
                        }
                        float availH = (br.yMax - 36f) - y;
                        int bodySize = PickSinglePageFontSize(DiaryBodyKh, textW, availH, ink);
                        var pBody = KhmerShapedTextRenderer.GetOrCreatePlate(DiaryBodyKh, KhmerFontRole.PageText, bodySize, textW, ink, ink, false);
                        if (pBody.IsValid)
                            Graphics.DrawTexture(new Rect(textX, y, pBody.LogicalWidth, pBody.LogicalHeight), pBody.Texture);
                    }
                    else if (State == ViewState.ReadingText && letter)
                    {
                        if (!notePaperTexture) notePaperTexture = CreatePaperSheet(580, 320, ruled: false);
                        Rect nr = new(330f, 195f, 620f, 310f);
                        Graphics.DrawTexture(nr, notePaperTexture);
                        Color ink = new(0.16f, 0.12f, 0.09f, 0.96f);
                        var pKh = KhmerShapedTextRenderer.GetOrCreatePlate(message, KhmerFontRole.PageText, 16, 520, ink, ink, false);
                        if (pKh.IsValid)
                            Graphics.DrawTexture(new Rect(nr.x + 48f, nr.y + 92f, pKh.LogicalWidth, pKh.LogicalHeight), pKh.Texture);
                    }
                }
                finally { GL.PopMatrix(); }
                frame.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                frame.Apply();
                System.IO.File.WriteAllBytes(path, frame.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(frame);
            }
        }

        void EnsureStyles()
        {
            if (!solidTex) solidTex = Texture2D.whiteTexture;
            if (engStyle != null) return;
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = f, fontSize = 19, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter, wordWrap = true,
                padding = new RectOffset(0, 0, 0, 0)
            };
            engStyle = new GUIStyle(GUI.skin.label)
            {
                font = f, fontSize = 15, alignment = TextAnchor.UpperLeft, wordWrap = true,
                padding = new RectOffset(0, 0, 0, 0)
            };
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                font = f, fontSize = 13, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        internal void Dispose()
        {
            if (bookTexture) Object.Destroy(bookTexture);
            if (openPageTexture) Object.Destroy(openPageTexture);
            if (notePaperTexture) Object.Destroy(notePaperTexture);
        }

        // Clean, normal hardcover diary (warm burgundy-brown cloth/leather, stitched spine, subtle gold border, cream page block).
        static Texture2D CreateNormalClosedBook()
        {
            const int w = 420, h = 560;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)w;
                    // Right-side cream paper stack thickness (last 14px inside cover)
                    if (x >= w - 16 && y >= 10 && y < h - 10)
                    {
                        float pageLines = Mathf.Sin(x * 2.2f) * 0.03f;
                        float edgeShade = Mathf.Lerp(0.84f, 0.96f, (x - (w - 16)) / 16f);
                        float vEdge = Mathf.Min(y - 10, h - 10 - y) < 4 ? 0.82f : 1f;
                        px[y * w + x] = new Color((0.88f + pageLines) * edgeShade * vEdge, (0.83f + pageLines) * edgeShade * vEdge, (0.73f + pageLines) * edgeShade * vEdge, 1f);
                        continue;
                    }

                    // Subtle fine woven cloth / leather grain
                    float g1 = Mathf.PerlinNoise(nx * 28f + 1.4f, ny * 28f + 3.2f);
                    float g2 = Mathf.PerlinNoise(nx * 96f, ny * 96f);
                    float grain = (g1 - 0.5f) * 0.045f + (g2 - 0.5f) * 0.025f;

                    // Warm normal burgundy-brown hardcover
                    float r = 0.31f + grain;
                    float g = 0.11f + grain * 0.55f;
                    float b = 0.10f + grain * 0.50f;

                    // Left book spine rounding & hinge crease
                    if (x < 34)
                    {
                        float sp = x / 34f;
                        float curve = 0.68f + 0.34f * Mathf.Sin(sp * Mathf.PI * 0.85f);
                        r *= curve; g *= curve; b *= curve;
                    }
                    else if (x >= 34 && x <= 42)
                    {
                        float crease = 0.72f + 0.28f * Mathf.Abs(x - 38f) / 4f;
                        r *= crease; g *= crease; b *= crease;
                    }

                    // Soft dark edge bevel on cover perimeter
                    int coverRight = w - 17;
                    int edge = Mathf.Min(Mathf.Min(x, coverRight - x), Mathf.Min(y, h - 1 - y));
                    if (edge < 5)
                    {
                        float bev = Mathf.Lerp(0.58f, 1f, edge / 5f);
                        r *= bev; g *= bev; b *= bev;
                    }

                    // Simple clean blind-embossed / muted gold rectangular border inset
                    bool inBorderX = x >= 56 && x <= coverRight - 22;
                    bool inBorderY = y >= 26 && y <= h - 27;
                    bool onBorder = inBorderX && inBorderY && (x == 56 || x == 57 || x == coverRight - 22 || x == coverRight - 23 || y == 26 || y == 27 || y == h - 27 || y == h - 28);
                    if (onBorder)
                    {
                        r = Mathf.Lerp(r, 0.76f, 0.55f);
                        g = Mathf.Lerp(g, 0.62f, 0.55f);
                        b = Mathf.Lerp(b, 0.38f, 0.55f);
                    }

                    // Subtle bookmark ribbon peeking gently at bottom
                    if (y < 14 && x >= 270 && x <= 292)
                    {
                        r = 0.55f; g = 0.10f; b = 0.10f;
                    }

                    px[y * w + x] = new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), 1f);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        // Clean, normal diary notebook open page: dark hardcover margin, left binding shadow, layered cream paper edges,
        // natural warm ivory-cream paper texture, and faint horizontal notebook ruling lines.
        static Texture2D CreateNormalOpenBookPage()
        {
            const int w = 640, h = 592;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];

            const int coverPad = 14;
            const int stackRight = 10;
            const int stackBottom = 8;
            int pageL = coverPad + 10;
            int pageR = w - coverPad - stackRight;
            int pageB = coverPad + stackBottom;
            int pageT = h - coverPad;

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)w;

                    // Outer hardcover leather border peeking around the page
                    if (x < coverPad || x >= w - coverPad || y < coverPad || y >= h - coverPad)
                    {
                        float lg = (Mathf.PerlinNoise(nx * 40f, ny * 40f) - 0.5f) * 0.03f;
                        int ed = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                        float bev = ed < 4 ? Mathf.Lerp(0.55f, 1f, ed / 4f) : 1f;
                        px[y * w + x] = new Color((0.26f + lg) * bev, (0.10f + lg * 0.5f) * bev, (0.09f + lg * 0.5f) * bev, 1f);
                        continue;
                    }

                    // Left spiral/sewn binding spine shadow band
                    if (x < pageL)
                    {
                        float t = (x - coverPad) / (float)(pageL - coverPad);
                        float sh = Mathf.Lerp(0.45f, 0.78f, t);
                        px[y * w + x] = new Color(0.82f * sh, 0.77f * sh, 0.67f * sh, 1f);
                        continue;
                    }

                    // Right & bottom stacked paper page edges (gives normal physical book thickness)
                    if (x >= pageR || y < pageB)
                    {
                        float stripe = x >= pageR ? Mathf.Sin((x - pageR) * 2.4f) * 0.035f : Mathf.Sin((pageB - y) * 2.4f) * 0.035f;
                        float dim = 0.80f + stripe;
                        px[y * w + x] = new Color(0.89f * dim, 0.84f * dim, 0.74f * dim, 1f);
                        continue;
                    }

                    // Main warm cream diary paper surface
                    float p1 = Mathf.PerlinNoise(nx * 8f + 2.1f, ny * 8f + 5.7f);
                    float p2 = Mathf.PerlinNoise(nx * 46f, ny * 46f);
                    float grain = (p1 - 0.5f) * 0.035f + (p2 - 0.5f) * 0.018f;

                    float r = 0.945f + grain;
                    float g = 0.910f + grain * 0.95f;
                    float b = 0.835f + grain * 0.85f;

                    // Soft natural page curvature shadow near the left binding gutter
                    float fromSpine = (x - pageL) / 48f;
                    if (fromSpine < 1f)
                    {
                        float gutter = Mathf.Lerp(0.76f, 1f, Mathf.SmoothStep(0f, 1f, fromSpine));
                        r *= gutter; g *= gutter; b *= gutter;
                    }

                    // Very gentle warm aging vignette around page perimeter
                    float pxN = (x - pageL) / (float)(pageR - pageL);
                    float pyN = (y - pageB) / (float)(pageT - pageB);
                    float edgeDist = Mathf.Min(Mathf.Min(pxN, 1f - pxN), Mathf.Min(pyN, 1f - pyN));
                    if (edgeDist < 0.07f)
                    {
                        float edgeWarm = Mathf.Lerp(0.92f, 1f, edgeDist / 0.07f);
                        r *= edgeWarm; g *= edgeWarm * 0.995f; b *= edgeWarm * 0.98f;
                    }

                    // Faint horizontal notebook ruling lines in the writing area (top-down y inverted in Texture2D)
                    int topDownY = h - 1 - y;
                    if (topDownY >= 122 && topDownY <= h - 46 && x >= pageL + 42 && x <= pageR - 36)
                    {
                        int mod = (topDownY - 122) % 30;
                        if (mod == 0)
                        {
                            r = Mathf.Lerp(r, 0.64f, 0.22f);
                            g = Mathf.Lerp(g, 0.58f, 0.22f);
                            b = Mathf.Lerp(b, 0.50f, 0.22f);
                        }
                    }

                    px[y * w + x] = new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), 1f);
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        // Clean normal folded stationery paper sheet for Bopha's letter
        static Texture2D CreatePaperSheet(int w, int h, bool ruled)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)w;
                    float g1 = (Mathf.PerlinNoise(nx * 10f + 1.3f, ny * 10f + 4.1f) - 0.5f) * 0.036f;
                    float g2 = (Mathf.PerlinNoise(nx * 54f, ny * 54f) - 0.5f) * 0.016f;
                    float r = 0.94f + g1 + g2;
                    float g = 0.905f + g1 + g2;
                    float b = 0.825f + g1 + g2;

                    // Subtle horizontal fold crease across center of letter
                    float fold = Mathf.Abs(ny - 0.5f);
                    if (fold < 0.015f)
                    {
                        float crease = Mathf.Lerp(0.91f, 1f, fold / 0.015f);
                        r *= crease; g *= crease; b *= crease;
                    }

                    int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    if (edge < 4)
                    {
                        float bev = Mathf.Lerp(0.80f, 1f, edge / 4f);
                        r *= bev; g *= bev; b *= bev;
                    }

                    if (ruled && (y % 28 == 0))
                    {
                        r *= 0.94f; g *= 0.93f; b *= 0.91f;
                    }

                    px[y * w + x] = new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), 1f);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
