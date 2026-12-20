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
        public bool IsLetter=>letter;
        public bool IsOpen => State != ViewState.Closed;
        public bool HasReadText { get; private set; }

        Texture2D bookTexture;
        Texture2D solidTex;
        GUIStyle titleStyle;
        GUIStyle engStyle;
        GUIStyle hintStyle;
        bool letter;
        string message,translation;
        public void Letter(string kh,string en)
        {
            letter=true;message=kh;translation=en;
            HasReadText=false;State=ViewState.ReadingText;
            openTime=Time.unscaledTime;
        }
        float openTime;

        const string DiaryTitleKh = "កំណត់ហេតុរបស់ បុប្ផា  —  ២០០៦";
        const string DiaryTitleEn = "Bopha's Diary  —  2006";

        static readonly string[] ParagraphsKh =
        {
            "នៅផ្ទះឈើលើទួលក្នុងភូមិស្វាយជ្រំ ខ្ញុំចូលចិត្តអង្គុយមើលស្រែជាមួយគាត់។ ខ្ញុំស្រឡាញ់ពេលគាត់ច្រៀងខុសទំនុក ហើយងាកមកញញឹមដាក់ខ្ញុំ។",
            "ថ្ងៃមួយ ខ្ញុំនិងអនាគតស្វាមីដើរលេងក្នុងព្រៃក្រោយផ្ទះ។ ខ្ញុំជំពប់ឫសដើមឈើធំ ហើយឃើញក្អមមួយកប់ក្រោមឫសភ្លោះ។",
            "ខ្ញុំបើកក្អមឃើញខ្សែកមាសមានបន្តោងថ្មខ្មៅ។ ខ្ញុំយកវាមកផ្ទះ។ វាស្អាតណាស់ តែពេលកាន់វា ខ្ញុំមានអារម្មណ៍ដូចជាមានគេឈរពីក្រោយ។",
            "ខ្ញុំចង់ពាក់វាពេលយើងកាត់នំយប់នេះ។ បើខ្ញុំនៅតែឮសំឡេងនោះ ខ្ញុំនឹងដើរតាមផ្លូវព្រៃក្រោយផ្ទះ យកវាទៅដាក់កន្លែងដើមវិញ។"
        };

        static readonly string[] ParagraphsEn =
        {
            "At our wooden house in Svay Chrum, we sit and watch the rice fields from the hill. I love how he gets the words of a song wrong, then turns to see if I’m smiling.",
            "My fiancé and I took a walk in the woods behind our house. I tripped over the roots of the giant tree. A clay pot lay half buried between them.",
            "I opened it and found a gold necklace with a black stone pendant. I took it home. It’s beautiful. But when I hold it, I can almost feel someone standing behind me.",
            "I’ll wear it when we cut our wedding cake tonight. If I hear that voice again, I’ll take the forest path behind the house and put it back."
        };

        public void Open()
        {
            letter=false;
            if (!bookTexture) bookTexture = ClosedBook();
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
            State = ViewState.ReadingText;
            HasReadText = true;
        }

        /// <summary>
        /// Processes mouse-only controls: Left-Click reads, Right-Click steps back (Text -> Book -> Put Down).
        /// Returns true on the exact frame the diary is put back down.
        /// </summary>
        public bool TickInput()
        {
            if (State == ViewState.Closed) return false;
            // Small debounce so the opening Left-Click does not instantly jump to ReadingText on the same frame
            if (Time.unscaledTime - openTime < 0.16f) return false;

            if(letter&&(Input.GetMouseButtonDown(1)||Input.GetMouseButtonDown(0)||Input.GetKeyDown(KeyCode.Escape)))
            {CloseImmediate();return true;}
            if (Input.GetMouseButtonDown(0))
            {
                if (State == ViewState.BookPreview)
                {
                    State = ViewState.ReadingText;
                    HasReadText = true;
                }
            }
            else if (Input.GetMouseButtonDown(1))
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
            GUI.depth=-15;
            EnsureStyles();

            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var prev = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float sw = Screen.width / scale;
            float sh = Screen.height / scale;

            // 1. 20% Black translucent full-screen background (matches reference reading layout)
            GUI.color = new Color(0f, 0f, 0f, 0.20f);
            GUI.DrawTexture(new Rect(0f, 0f, sw, sh), solidTex);

            // 2. Centered Diary Book Preview (with subtle ~10% dark atmospheric tint so it sits naturally in night light)
            float bookH = sh * 0.72f;
            float aspect = (bookTexture && bookTexture.height > 0) ? (float)bookTexture.width / bookTexture.height : 1.55f;
            float bookW = Mathf.Min(sw * 0.78f, bookH * aspect);
            bookH = bookW / aspect;
            Rect bookRect = new((sw - bookW) * 0.5f, (sh - bookH) * 0.5f - 12f, bookW, bookH);

            if (bookTexture && State==ViewState.BookPreview)
            {
                GUI.color = new Color(0.90f, 0.89f, 0.87f, 1f); // ~10% subtle atmospheric shadow darken
                GUI.DrawTexture(bookRect, bookTexture, ScaleMode.ScaleToFit, true);
            }

            if(State==ViewState.ReadingText)
            {
                GUI.color=Color.white;
                const float colW=760f;
                float x=(sw-colW)*0.5f;
                var textCol=new Color(0.96f,0.95f,0.92f,1f);
                var subCol=new Color(0.90f,0.88f,0.83f,0.96f);
                var shadowCol=new Color(0f,0f,0f,0.88f);

                void DrawShadowedLabel(Rect r,GUIContent content,GUIStyle style,Color col)
                {
                    style.normal.textColor=shadowCol;
                    GUI.Label(new Rect(r.x+1f,r.y+1.2f,r.width,r.height),content,style);
                    style.normal.textColor=col;
                    GUI.Label(r,content,style);
                }

                void DrawParagraph(string kh,string en,ref float cy)
                {
                    cy+=KhmerShapedTextRenderer.DrawPlate(new Vector2(x,cy),kh,KhmerFontRole.PageText,
                        15,Mathf.RoundToInt(colW),textCol,textCol,1f,false);
                    cy+=2f;
                    var content=new GUIContent(en);
                    float h=engStyle.CalcHeight(content,colW);
                    DrawShadowedLabel(new Rect(x,cy,colW,h),content,engStyle,subCol);
                    cy+=h+18f;
                }

                if(letter)
                {
                    float y=sh*0.34f;
                    var tContent=new GUIContent("Bopha's Letter");
                    float th=titleStyle.CalcHeight(tContent,colW);
                    DrawShadowedLabel(new Rect(x,y,colW,th),tContent,titleStyle,textCol);
                    y+=th+22f;
                    DrawParagraph(message,translation,ref y);
                }
                else
                {
                    float y=56f;
                    // Centered Title Block matching the document reference layout
                    y+=KhmerShapedTextRenderer.DrawPlate(new Vector2(sw*0.5f,y),DiaryTitleKh,KhmerFontRole.PageText,
                        18,Mathf.RoundToInt(colW),textCol,textCol,1f,true);
                    y+=2f;
                    var tContent=new GUIContent(DiaryTitleEn);
                    float th=titleStyle.CalcHeight(tContent,colW);
                    DrawShadowedLabel(new Rect(x,y,colW,th),tContent,titleStyle,textCol);
                    y+=th+22f;

                    // Clean single-column left-aligned paragraphs with generous spacing
                    for(int i=0;i<ParagraphsKh.Length;i++)
                        DrawParagraph(ParagraphsKh[i],ParagraphsEn[i],ref y);
                }
            }
            GUI.color=Color.white;
            hintStyle.normal.textColor=new Color(0.95f,0.92f,0.85f,0.92f);
            string hint=letter?"Right-click to put the letter down":State==ViewState.BookPreview?
                "Left-click to read     /     Right-click to put it back":"Right-click to close the book";
            GUI.Label(new Rect(0,sh-41,sw,28),hint,hintStyle);
            GUI.matrix=prev;
        }

        // Hidden Windows players have no readable swap chain. Draw the same shaped
        // diary text over the camera frame in the review render target.
        internal void CaptureReview(string directory,string name)
        {
            string path=System.IO.Path.Combine(directory,name+".png");
            if(!System.IO.File.Exists(path))return;
            var frame=new Texture2D(2,2,TextureFormat.RGB24,false);
            var old=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1280,720,0);
            try
            {
                frame.LoadImage(System.IO.File.ReadAllBytes(path));
                Graphics.Blit(frame,rt);
                RenderTexture.active=rt;
                GL.PushMatrix();
                GL.LoadPixelMatrix(0,1280,720,0);
                try
                {
                    var tint=new Color(.5f,.5f,.5f,.39f);
                    Graphics.DrawTexture(new Rect(0,0,1280,720),Texture2D.blackTexture,new Rect(0,0,1,1),0,0,0,0,tint);
                    if(State==ViewState.BookPreview)
                    {
                        float h=518,w=Mathf.Min(998,h*bookTexture.width/bookTexture.height);
                        h=w*bookTexture.height/bookTexture.width;
                        Graphics.DrawTexture(new Rect(640-w/2,348-h/2,w,h),bookTexture);
                    }
                    if(State==ViewState.ReadingText)
                    {
                        var dim=new Color(0f,0f,0f,0.20f);
                        Graphics.DrawTexture(new Rect(0,0,1280,720),Texture2D.blackTexture,new Rect(0,0,1,1),0,0,0,0,dim);
                        float y=60f;
                        void Print(string text,int size,bool centered)
                        {
                            var p=KhmerShapedTextRenderer.GetOrCreatePlate(text,KhmerFontRole.PageText,size,760,Color.white,Color.white,centered);
                            if(!p.IsValid)return;
                            float px=centered?(1280f-p.LogicalWidth)*0.5f:260f;
                            Graphics.DrawTexture(new Rect(px,y,p.LogicalWidth,p.LogicalHeight),p.Texture);
                            y+=p.LogicalHeight+4f;
                        }
                        Print(letter?message:DiaryTitleKh,18,true);Print(letter?translation:DiaryTitleEn,15,true);
                        y+=16f;
                        for(int i=0;!letter&&i<ParagraphsKh.Length;i++)
                        {
                            Print(ParagraphsKh[i],15,false);Print(ParagraphsEn[i],14,false);
                            y+=14f;
                        }
                    }
                }
                finally{GL.PopMatrix();}
                frame.ReadPixels(new Rect(0,0,1280,720),0,0);
                frame.Apply();
                System.IO.File.WriteAllBytes(path,frame.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=old;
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
                font = f, fontSize = 20, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter, wordWrap = true,
                padding = new RectOffset(0, 0, 0, 0)
            };
            titleStyle.normal.textColor = new Color(0.96f, 0.95f, 0.92f, 1f);
            engStyle = new GUIStyle(GUI.skin.label)
            {
                font=f,fontSize=15,alignment=TextAnchor.UpperLeft,wordWrap=true,
                padding=new RectOffset(0,0,0,0)
            };
            engStyle.normal.textColor=new Color(0.92f,0.90f,0.85f,0.96f);
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                font = f, fontSize = 13, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            hintStyle.normal.textColor = new Color(0.96f, 0.92f, 0.82f, 0.95f);
        }

        internal void Dispose()
        {
            if(bookTexture)Object.Destroy(bookTexture);
        }

        // Match the burgundy binding, brass corners, gold spine and ribbon on the bed.
        static Texture2D ClosedBook()
        {
            const int w=420,h=570;
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true);
            var pixels=new Color32[w*h];
            var rng=new System.Random(2006);
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                int u=Mathf.Abs(x-219),v=Mathf.Abs(y-299);
                int edge=Mathf.Min(Mathf.Min(x,419-x),Mathf.Min(569-y,y-28));
                Color c=new(.37f,.093f,.084f);
                if(y<28)c=x>290&&x<322&&y>16-Mathf.Abs(x-306)?new Color(.8f,.12f,.08f):Color.clear;
                else if(x<13||u+v>438||edge==15||edge==19||u+v==81||u+v==85||
                    Mathf.Abs(Mathf.Sqrt(u*u+v*v)-39-11*Mathf.Cos(8*Mathf.Atan2(v,u)))<2||u*u+v*v<104)
                    c=new Color(.95f,.72f,.36f);
                float k=(float)rng.NextDouble()*.19f+.9f;
                if(x>23&&x<32||edge<4)k*=.53f;
                pixels[y*w+x]=new Color(c.r*k,c.g*k,c.b*k,c.a);
            }
            tex.SetPixels32(pixels);tex.Apply();return tex;
        }
    }
}
