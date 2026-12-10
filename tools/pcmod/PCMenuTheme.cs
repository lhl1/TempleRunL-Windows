using System;
using UnityEngine;

namespace TempleRunPCMod
{
    public static class PCMenuTheme
    {
        private static bool s_initialized = false;
        private static Font s_uiFont = null;
        private static bool s_cjkSupported = false;

        private static Texture2D s_texBackdrop;
        private static Texture2D s_texPanel;
        private static Texture2D s_texCard;
        private static Texture2D s_texBtnNormal;
        private static Texture2D s_texBtnHover;
        private static Texture2D s_texBtnActive;
        private static Texture2D s_texTabNormal;
        private static Texture2D s_texTabSelected;
        private static Texture2D s_texToggleOn;
        private static Texture2D s_texToggleOff;
        private static Texture2D s_texSliderBg;
        private static Texture2D s_texSliderThumb;
        private static Texture2D s_texCornerNormal;
        private static Texture2D s_texCornerHover;
        private static Texture2D s_texToastBg;
        private static Texture2D s_texHintBg;

        private static GUISkin s_skin;
        public static GUIStyle StyleWindow;
        public static GUIStyle StyleCard;
        public static GUIStyle StyleTitle;
        public static GUIStyle StyleSectionHeader;
        public static GUIStyle StyleLabel;
        public static GUIStyle StyleLabelMuted;
        public static GUIStyle StyleLabelCenter;
        public static GUIStyle StyleButton;
        public static GUIStyle StyleButtonAccent;
        public static GUIStyle StyleButtonDanger;
        public static GUIStyle StyleTab;
        public static GUIStyle StyleTabActive;
        public static GUIStyle StyleToggleOn;
        public static GUIStyle StyleToggleOff;
        public static GUIStyle StyleCornerButton;
        public static GUIStyle StyleCornerDanger;
        public static GUIStyle StyleToast;
        public static GUIStyle StyleHud;
        public static GUIStyle StyleHintBar;

        private static int s_lastFontSize = -1;

        public static bool IsCJKSupported
        {
            get { return s_cjkSupported; }
        }

        public static float GetUiScale()
        {
            float sx = (float)Screen.width / 540f;
            float sy = (float)Screen.height / 760f;
            return Mathf.Clamp(Mathf.Min(sx, sy), 0.78f, 1.32f);
        }

        public static void EnsureInitialized()
        {
            if (s_initialized && s_skin != null && s_texPanel != null)
            {
                UpdateScaledFontSizes();
                return;
            }
            s_initialized = true;

            try
            {
                s_uiFont = Resources.GetBuiltinResource(typeof(Font), "Arial.ttf") as Font;
                if (s_uiFont != null)
                {
                    s_uiFont.fontNames = new string[] {
                        "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Segoe UI", "Arial"
                    };
                    s_uiFont.RequestCharactersInTexture("显示画质控制音频存档退出 TempleRun", 16);
                    s_cjkSupported = s_uiFont.HasCharacter('显');
                    Debug.Log("[TempleRunPC] Dynamic CJK font supported = " + s_cjkSupported);
                }
            }
            catch (Exception ex)
            {
                Debug.Log("[TempleRunPC] Font init warning: " + ex.Message);
            }

            s_texBackdrop     = MakeSolid(new Color(0.03f, 0.02f, 0.015f, 0.68f));
            s_texPanel        = MakeBordered(new Color(0.11f, 0.085f, 0.06f, 0.96f), new Color(0.76f, 0.58f, 0.22f, 0.95f), 2);
            s_texCard         = MakeBordered(new Color(0.16f, 0.125f, 0.09f, 0.94f), new Color(0.45f, 0.34f, 0.16f, 0.75f), 1);
            s_texBtnNormal    = MakeBordered(new Color(0.24f, 0.18f, 0.12f, 0.96f), new Color(0.60f, 0.45f, 0.20f, 0.90f), 1);
            s_texBtnHover     = MakeBordered(new Color(0.35f, 0.26f, 0.16f, 0.98f), new Color(0.92f, 0.74f, 0.32f, 1.0f), 1);
            s_texBtnActive    = MakeBordered(new Color(0.68f, 0.45f, 0.13f, 1.0f), new Color(1.0f, 0.85f, 0.42f, 1.0f), 1);
            s_texTabNormal    = MakeBordered(new Color(0.18f, 0.14f, 0.10f, 0.95f), new Color(0.42f, 0.32f, 0.17f, 0.8f), 1);
            s_texTabSelected  = MakeBordered(new Color(0.62f, 0.41f, 0.12f, 1.0f), new Color(0.96f, 0.80f, 0.36f, 1.0f), 1);
            s_texToggleOn     = MakeBordered(new Color(0.22f, 0.48f, 0.19f, 0.98f), new Color(0.55f, 0.88f, 0.42f, 0.95f), 1);
            s_texToggleOff    = MakeBordered(new Color(0.26f, 0.18f, 0.14f, 0.92f), new Color(0.52f, 0.38f, 0.24f, 0.80f), 1);
            s_texSliderBg     = MakeBordered(new Color(0.08f, 0.06f, 0.04f, 0.95f), new Color(0.45f, 0.34f, 0.18f, 0.8f), 1);
            s_texSliderThumb  = MakeBordered(new Color(0.84f, 0.62f, 0.22f, 1.0f), new Color(1.0f, 0.90f, 0.55f, 1.0f), 1);
            s_texCornerNormal = MakeBordered(new Color(0.12f, 0.09f, 0.06f, 0.84f), new Color(0.78f, 0.60f, 0.24f, 0.88f), 1);
            s_texCornerHover  = MakeBordered(new Color(0.26f, 0.19f, 0.11f, 0.94f), new Color(0.98f, 0.80f, 0.38f, 1.0f), 1);
            s_texToastBg      = MakeBordered(new Color(0.10f, 0.08f, 0.05f, 0.90f), new Color(0.88f, 0.68f, 0.25f, 0.95f), 1);
            s_texHintBg       = MakeSolid(new Color(0.04f, 0.03f, 0.02f, 0.55f));

            s_skin = ScriptableObject.CreateInstance<GUISkin>();
            s_skin.hideFlags = HideFlags.HideAndDontSave;
            s_skin.font = s_uiFont;

            s_skin.horizontalSlider.normal.background = s_texSliderBg;
            s_skin.horizontalSlider.border = new RectOffset(2, 2, 2, 2);
            s_skin.horizontalSlider.fixedHeight = 14f;
            s_skin.horizontalSlider.margin = new RectOffset(4, 4, 6, 6);
            s_skin.horizontalSliderThumb.normal.background = s_texSliderThumb;
            s_skin.horizontalSliderThumb.hover.background = s_texSliderThumb;
            s_skin.horizontalSliderThumb.active.background = s_texSliderThumb;
            s_skin.horizontalSliderThumb.border = new RectOffset(2, 2, 2, 2);
            s_skin.horizontalSliderThumb.fixedWidth = 16f;
            s_skin.horizontalSliderThumb.fixedHeight = 18f;

            s_skin.verticalScrollbar.normal.background = s_texSliderBg;
            s_skin.verticalScrollbar.border = new RectOffset(2, 2, 2, 2);
            s_skin.verticalScrollbar.fixedWidth = 12f;
            s_skin.verticalScrollbarThumb.normal.background = s_texBtnActive;
            s_skin.verticalScrollbarThumb.border = new RectOffset(2, 2, 2, 2);
            s_skin.verticalScrollbarThumb.fixedWidth = 12f;

            StyleWindow = new GUIStyle();
            StyleWindow.normal.background = s_texPanel;
            StyleWindow.border = new RectOffset(4, 4, 4, 4);
            StyleWindow.padding = new RectOffset(14, 14, 12, 12);

            StyleCard = new GUIStyle();
            StyleCard.normal.background = s_texCard;
            StyleCard.border = new RectOffset(3, 3, 3, 3);
            StyleCard.padding = new RectOffset(10, 10, 8, 8);
            StyleCard.margin = new RectOffset(0, 0, 4, 6);

            StyleTitle = MakeTextStyle(18, FontStyle.Bold, new Color(1.0f, 0.84f, 0.36f), TextAnchor.MiddleLeft);
            StyleSectionHeader = MakeTextStyle(14, FontStyle.Bold, new Color(0.98f, 0.78f, 0.32f), TextAnchor.MiddleLeft);
            StyleLabel = MakeTextStyle(13, FontStyle.Normal, new Color(0.95f, 0.91f, 0.82f), TextAnchor.MiddleLeft);
            StyleLabel.wordWrap = true;
            StyleLabelMuted = MakeTextStyle(12, FontStyle.Normal, new Color(0.75f, 0.69f, 0.58f), TextAnchor.MiddleLeft);
            StyleLabelMuted.wordWrap = true;
            StyleLabelCenter = MakeTextStyle(13, FontStyle.Normal, new Color(0.95f, 0.91f, 0.82f), TextAnchor.MiddleCenter);
            StyleLabelCenter.wordWrap = true;

            StyleButton = MakeButtonStyle(s_texBtnNormal, s_texBtnHover, s_texBtnActive, new Color(0.98f, 0.94f, 0.84f), 13, FontStyle.Normal);
            StyleButtonAccent = MakeButtonStyle(s_texTabSelected, s_texBtnActive, s_texBtnHover, Color.white, 13, FontStyle.Bold);
            StyleButtonDanger = MakeButtonStyle(
                MakeBordered(new Color(0.45f, 0.12f, 0.10f, 0.96f), new Color(0.85f, 0.30f, 0.25f, 0.95f), 1),
                MakeBordered(new Color(0.62f, 0.16f, 0.13f, 0.98f), new Color(1.0f, 0.42f, 0.36f, 1.0f), 1),
                s_texBtnActive, Color.white, 13, FontStyle.Bold);

            StyleTab = MakeButtonStyle(s_texTabNormal, s_texBtnHover, s_texTabSelected, new Color(0.88f, 0.82f, 0.68f), 13, FontStyle.Bold);
            StyleTabActive = MakeButtonStyle(s_texTabSelected, s_texTabSelected, s_texBtnActive, Color.white, 13, FontStyle.Bold);

            StyleToggleOn = MakeButtonStyle(s_texToggleOn, s_texToggleOn, s_texBtnActive, Color.white, 12, FontStyle.Bold);
            StyleToggleOff = MakeButtonStyle(s_texToggleOff, s_texBtnHover, s_texBtnActive, new Color(0.85f, 0.78f, 0.68f), 12, FontStyle.Normal);

            StyleCornerButton = MakeButtonStyle(s_texCornerNormal, s_texCornerHover, s_texBtnActive, new Color(1.0f, 0.88f, 0.48f), 13, FontStyle.Bold);
            StyleCornerDanger = MakeButtonStyle(
                MakeBordered(new Color(0.32f, 0.08f, 0.07f, 0.88f), new Color(0.82f, 0.32f, 0.28f, 0.90f), 1),
                MakeBordered(new Color(0.55f, 0.14f, 0.12f, 0.96f), new Color(1.0f, 0.45f, 0.40f, 1.0f), 1),
                s_texBtnActive, new Color(1.0f, 0.90f, 0.88f), 13, FontStyle.Bold);

            StyleToast = MakeTextStyle(13, FontStyle.Bold, new Color(1.0f, 0.88f, 0.48f), TextAnchor.MiddleCenter);
            StyleToast.normal.background = s_texToastBg;
            StyleToast.border = new RectOffset(3, 3, 3, 3);
            StyleToast.padding = new RectOffset(14, 14, 7, 7);

            StyleHud = MakeTextStyle(13, FontStyle.Bold, new Color(1.0f, 0.93f, 0.70f), TextAnchor.MiddleLeft);
            StyleHud.normal.background = s_texHintBg;
            StyleHud.padding = new RectOffset(8, 8, 4, 4);

            StyleHintBar = MakeTextStyle(12, FontStyle.Normal, new Color(0.95f, 0.90f, 0.78f, 0.92f), TextAnchor.MiddleCenter);
            StyleHintBar.wordWrap = true;
            StyleHintBar.normal.background = s_texHintBg;
            StyleHintBar.padding = new RectOffset(8, 8, 3, 3);

            s_skin.label = StyleLabel;
            s_skin.button = StyleButton;
            s_skin.textField.font = s_uiFont;
            s_skin.textField.normal.background = s_texSliderBg;
            s_skin.textField.normal.textColor = new Color(1.0f, 0.94f, 0.80f);
            s_skin.textField.border = new RectOffset(2, 2, 2, 2);
            s_skin.textField.padding = new RectOffset(6, 6, 4, 4);

            UpdateScaledFontSizes();
        }

        private static void UpdateScaledFontSizes()
        {
            float scale = GetUiScale();
            int baseSz = Mathf.RoundToInt(13f * scale);
            if (baseSz == s_lastFontSize) return;
            s_lastFontSize = baseSz;

            if (StyleTitle != null) StyleTitle.fontSize = Mathf.RoundToInt(18f * scale);
            if (StyleSectionHeader != null) StyleSectionHeader.fontSize = Mathf.RoundToInt(14f * scale);
            if (StyleLabel != null) StyleLabel.fontSize = Mathf.RoundToInt(13f * scale);
            if (StyleLabelMuted != null) StyleLabelMuted.fontSize = Mathf.RoundToInt(12f * scale);
            if (StyleLabelCenter != null) StyleLabelCenter.fontSize = Mathf.RoundToInt(13f * scale);
            if (StyleButton != null) StyleButton.fontSize = Mathf.RoundToInt(13f * scale);
            if (StyleButtonAccent != null) StyleButtonAccent.fontSize = Mathf.RoundToInt(13f * scale);
            if (StyleButtonDanger != null) StyleButtonDanger.fontSize = Mathf.RoundToInt(13f * scale);
            if (StyleTab != null) StyleTab.fontSize = Mathf.RoundToInt(12.5f * scale);
            if (StyleTabActive != null) StyleTabActive.fontSize = Mathf.RoundToInt(12.5f * scale);
            if (StyleToggleOn != null) StyleToggleOn.fontSize = Mathf.RoundToInt(12f * scale);
            if (StyleToggleOff != null) StyleToggleOff.fontSize = Mathf.RoundToInt(12f * scale);
            if (StyleCornerButton != null) StyleCornerButton.fontSize = Mathf.RoundToInt(13f * scale);
            if (StyleCornerDanger != null) StyleCornerDanger.fontSize = Mathf.RoundToInt(13f * scale);
            if (StyleToast != null) StyleToast.fontSize = Mathf.RoundToInt(13f * scale);
            if (StyleHud != null) StyleHud.fontSize = Mathf.RoundToInt(12.5f * scale);
            if (StyleHintBar != null) StyleHintBar.fontSize = Mathf.RoundToInt(11.5f * scale);
            if (s_skin != null && s_skin.textField != null) s_skin.textField.fontSize = Mathf.RoundToInt(13f * scale);
        }

        public static GUISkin BeginSkin()
        {
            EnsureInitialized();
            GUISkin prev = GUI.skin;
            GUI.skin = s_skin;
            return prev;
        }

        public static void DrawBackdrop(Rect r)
        {
            if (s_texBackdrop != null) GUI.DrawTexture(r, s_texBackdrop);
        }

        private static GUIStyle MakeTextStyle(int sz, FontStyle fs, Color col, TextAnchor align)
        {
            GUIStyle st = new GUIStyle();
            st.font = s_uiFont;
            st.fontSize = sz;
            st.fontStyle = fs;
            st.alignment = align;
            st.normal.textColor = col;
            st.richText = false;
            return st;
        }

        private static GUIStyle MakeButtonStyle(Texture2D norm, Texture2D hov, Texture2D act, Color textCol, int sz, FontStyle fs)
        {
            GUIStyle st = new GUIStyle();
            st.font = s_uiFont;
            st.fontSize = sz;
            st.fontStyle = fs;
            st.alignment = TextAnchor.MiddleCenter;
            st.wordWrap = true;
            st.border = new RectOffset(3, 3, 3, 3);
            st.padding = new RectOffset(8, 8, 5, 5);
            st.margin = new RectOffset(2, 2, 2, 2);
            st.normal.background = norm;
            st.normal.textColor = textCol;
            st.hover.background = hov;
            st.hover.textColor = Color.white;
            st.active.background = act;
            st.active.textColor = Color.white;
            return st;
        }

        private static Texture2D MakeSolid(Color c)
        {
            Texture2D t = new Texture2D(1, 1, TextureFormat.ARGB32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private static Texture2D MakeBordered(Color fill, Color border, int borderPx)
        {
            int sz = 16;
            Texture2D t = new Texture2D(sz, sz, TextureFormat.ARGB32, false);
            t.hideFlags = HideFlags.HideAndDontSave;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    bool isBorder = (x < borderPx || y < borderPx || x >= sz - borderPx || y >= sz - borderPx);
                    t.SetPixel(x, y, isBorder ? border : fill);
                }
            }
            t.Apply();
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }
    }
}
