using UnityEngine;

namespace ThatNight.ChapterOne
{
    public sealed partial class NokiaHandPhone
    {
        [Header("3D LCD Screen")]
        GameObject lcdRoot;
        Material lcdMat;
        TextMesh lcdBody;
        Material[] cachedScreenMats;
        float lastGlowIntensity = -1f;
        Color lastLcdColor = Color.clear;
        PhoneState lastLcdState = (PhoneState)(-1);
        int lastLcdSec = -1;
        bool lcdInitialized;
        GUIStyle cachedThoughtStyle;
        GUIStyle cachedPromptStyle;
        readonly float[] audioSamples = new float[64];

        static readonly Color LcdHeldColor = new(0.42f, 0.75f, 0.38f);
        static readonly Color LcdOffColor = new(0.18f, 0.28f, 0.15f);
        static readonly Color LcdTextActiveColor = new(0.05f, 0.12f, 0.04f);
        static readonly Color LcdTextDimColor = new(0.12f, 0.20f, 0.10f, 0.4f);

        public void EnsureLcdScreen()
        {
            if (lcdRoot == null)
            {
                var existing = transform.Find("Nokia 3D LCD Display");
                if (existing != null)
                {
                    lcdRoot = existing.gameObject;
                }
                else
                {
                    lcdRoot = new GameObject("Nokia 3D LCD Display");
                    lcdRoot.transform.SetParent(transform, false);
                    lcdRoot.transform.localPosition = new Vector3(0f, 0.0205f, 0.018f);
                    lcdRoot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    quad.name = "LCD Backlight Quad";
                    quad.transform.SetParent(lcdRoot.transform, false);
                    quad.transform.localPosition = Vector3.zero;
                    quad.transform.localRotation = Quaternion.identity;
                    quad.transform.localScale = new Vector3(0.040f, 0.030f, 1f);
                    var col = quad.GetComponent<Collider>();
                    if (col != null) Destroy(col);

                    var shader = Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
                    lcdMat = new Material(shader) { color = new Color(0.40f, 0.65f, 0.35f) };
                    quad.GetComponent<MeshRenderer>().sharedMaterial = lcdMat;

                    var bodyGo = new GameObject("Body");
                    bodyGo.transform.SetParent(lcdRoot.transform, false);
                    bodyGo.transform.localPosition = Vector3.zero;
                    bodyGo.transform.localRotation = Quaternion.identity;
                    bodyGo.transform.localScale = Vector3.one * 0.00075f;
                    lcdBody = bodyGo.AddComponent<TextMesh>();
                    lcdBody.text = "INCOMING CALL\nBrother";
                    lcdBody.fontSize = 44;
                    lcdBody.fontStyle = FontStyle.Bold;
                    lcdBody.alignment = TextAlignment.Center;
                    lcdBody.anchor = TextAnchor.MiddleCenter;
                    lcdBody.color = LcdTextActiveColor;
                }
            }

            if (!lcdMat && lcdRoot != null)
            {
                var mr = lcdRoot.GetComponentInChildren<MeshRenderer>();
                if (mr != null) lcdMat = mr.material;
            }

            if (lcdRoot != null)
            {
                for (int i = lcdRoot.transform.childCount - 1; i >= 0; i--)
                {
                    var child = lcdRoot.transform.GetChild(i);
                    if (child.name != "Body" && child.name != "LCD Backlight Quad")
                    {
                        if (Application.isPlaying) Destroy(child.gameObject);
                        else DestroyImmediate(child.gameObject);
                    }
                }
            }

            if (!lcdBody && lcdRoot != null)
            {
                var b = lcdRoot.transform.Find("Body");
                if (b != null) lcdBody = b.GetComponent<TextMesh>();
            }

            if (lcdBody != null)
            {
                lcdBody.fontSize = 44;
                lcdBody.fontStyle = FontStyle.Bold;
                lcdBody.alignment = TextAlignment.Center;
                lcdBody.anchor = TextAnchor.MiddleCenter;
                lcdBody.color = LcdTextActiveColor;
                lcdBody.transform.localPosition = Vector3.zero;
                lcdBody.transform.localScale = Vector3.one * 0.00075f;
            }
            lcdInitialized = true;
        }

        void Update3DLcdScreen()
        {
            if (!lcdInitialized || lcdBody == null) EnsureLcdScreen();
            if (lcdBody == null) return;

            int totalSec = (int)callTimer;
            if (currentState == lastLcdState && (currentState != PhoneState.InCall || totalSec == lastLcdSec))
                return;

            lastLcdState = currentState;
            lastLcdSec = totalSec;

            if (currentState == PhoneState.Ringing || currentState == PhoneState.InspectingCall)
            {
                lcdBody.gameObject.SetActive(true);
                lcdBody.text = "INCOMING CALL\n" + callerName;
            }
            else if (currentState == PhoneState.InCall)
            {
                lcdBody.gameObject.SetActive(true);
                lcdBody.text = $"CALL\n{callerName}\n{totalSec / 60:00}:{totalSec % 60:00}";
            }
            else if (currentState == PhoneState.Ended)
            {
                lcdBody.gameObject.SetActive(true);
                lcdBody.text = $"HUNG UP\n{callerName}\n{totalSec / 60:00}:{totalSec % 60:00}";
            }
            else
            {
                lcdBody.gameObject.SetActive(false);
            }
        }

        void UpdateDisplayLighting()
        {
            if (isHeld)
            {
                SetBacklight(true, 0.45f);
                SetScreenGlow(1.2f);
                SetLcdColors(LcdHeldColor, LcdTextActiveColor);
                return;
            }

            if (currentState == PhoneState.Ringing)
            {
                UpdateRingtoneLighting();
                return;
            }

            SetBacklight(false, 0f);
            SetScreenGlow(0f);
            SetLcdColors(LcdOffColor, null);
        }

        void UpdateRingtoneLighting()
        {
            if (ringSource != null && ringSource.isPlaying)
            {
                ringSource.GetOutputData(audioSamples, 0);
                float sum = 0f;
                for (int i = 0; i < audioSamples.Length; i++) sum += Mathf.Abs(audioSamples[i]);
                float loudness = Mathf.Clamp01((sum / audioSamples.Length) * 70f);

                if (loudness > 0.03f)
                {
                    float lightIntensity = Mathf.Clamp(loudness, 0.35f, 1.2f);
                    SetBacklight(true, lightIntensity * 1.5f);
                    SetScreenGlow(lightIntensity * 4.5f);
                    SetLcdColors(LcdHeldColor * (0.85f + lightIntensity * 0.35f), new Color(0.08f, 0.16f, 0.06f));
                    return;
                }
            }

            SetBacklight(false, 0f);
            SetScreenGlow(0f);
            SetLcdColors(LcdOffColor, LcdTextDimColor);
        }

        void SetBacklight(bool on, float intensity)
        {
            if (!keypadBacklight) return;
            if (keypadBacklight.enabled != on) keypadBacklight.enabled = on;
            if (Mathf.Abs(keypadBacklight.intensity - intensity) > 0.005f) keypadBacklight.intensity = intensity;
        }

        void SetLcdColors(Color bg, Color? text)
        {
            if (lcdMat != null && bg != lastLcdColor)
            {
                lastLcdColor = bg;
                lcdMat.color = bg;
            }
            if (text.HasValue && lcdBody && lcdBody.color != text.Value)
                lcdBody.color = text.Value;
        }

        void SetScreenGlow(float intensity)
        {
            if (!screenRenderer) return;
            if (Mathf.Abs(intensity - lastGlowIntensity) < 0.015f) return;
            lastGlowIntensity = intensity;

            if (cachedScreenMats == null) cachedScreenMats = screenRenderer.materials;
            Color glow = new Color(0.35f, 0.95f, 0.35f) * intensity;
            bool emit = intensity > 0.01f;
            if (cachedScreenMats.Length > 4 && cachedScreenMats[4] != null)
            {
                cachedScreenMats[4].SetColor("_EmissionColor", glow);
                if (emit) cachedScreenMats[4].EnableKeyword("_EMISSION");
                else cachedScreenMats[4].DisableKeyword("_EMISSION");
            }
            if (cachedScreenMats.Length > 8 && cachedScreenMats[8] != null)
            {
                cachedScreenMats[8].SetColor("_EmissionColor", glow * 0.4f);
                if (emit) cachedScreenMats[8].EnableKeyword("_EMISSION");
                else cachedScreenMats[8].DisableKeyword("_EMISSION");
            }
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(thoughtText) && !isHeld) return;

            if (cachedThoughtStyle == null)
            {
                cachedThoughtStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Italic,
                    alignment = TextAnchor.MiddleCenter
                };
                cachedThoughtStyle.normal.textColor = new Color(0.95f, 0.90f, 0.75f);

                cachedPromptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var prev = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);

            float sw = Screen.width / scale, sh = Screen.height / scale;

            if (!string.IsNullOrEmpty(thoughtText))
            {
                const float tw = 440f, th = 40f;
                float tx = (sw - tw) * 0.5f, ty = sh - 145f;
                GUI.color = new Color(0.04f, 0.05f, 0.04f, 0.88f);
                GUI.DrawTexture(new Rect(tx - 12f, ty - 6f, tw + 24f, th + 12f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(tx, ty, tw, th), "“" + thoughtText + "”", cachedThoughtStyle);
            }

            if (isHeld)
            {
                if (currentState == PhoneState.InspectingCall)
                    DrawBottomPill(sw, sh, 420f, new Color(0.04f, 0.05f, 0.04f, 0.85f), new Color(0.96f, 0.92f, 0.75f), "[Left Click] Answer Call   •   [Right Click] Put Back");
                else if (currentState == PhoneState.Ended)
                    DrawBottomPill(sw, sh, 320f, new Color(0.05f, 0.04f, 0.04f, 0.85f), new Color(1f, 0.90f, 0.70f), "[Right Click] Put back on table");
            }

            GUI.matrix = prev;
        }

        void DrawBottomPill(float sw, float sh, float pillW, Color bg, Color textCol, string text)
        {
            const float pillH = 34f;
            float px = (sw - pillW) * 0.5f, py = sh - 75f;
            GUI.color = bg;
            GUI.DrawTexture(new Rect(px - 10f, py - 4f, pillW + 20f, pillH + 8f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            cachedPromptStyle.normal.textColor = textCol;
            GUI.Label(new Rect(px, py, pillW, pillH), text, cachedPromptStyle);
        }
    }
}
