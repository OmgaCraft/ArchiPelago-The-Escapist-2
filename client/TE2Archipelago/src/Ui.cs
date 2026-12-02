using System.Collections.Generic;
using UnityEngine;

namespace TE2Archipelago
{
    /// <summary>Thème graphique du mod (IMGUI) : fenêtre sombre, cartes, barres de progression, pastilles.</summary>
    public static class Ui
    {
        public static readonly Color Background = Hex(0x1B1F27);
        public static readonly Color Card = Hex(0x252B36);
        public static readonly Color CardLight = Hex(0x2F3744);
        public static readonly Color Accent = Hex(0x9B6BFF);
        public static readonly Color AccentDark = Hex(0x6B45C0);
        public static readonly Color Good = Hex(0x56C97B);
        public static readonly Color Info = Hex(0x4FA3E8);
        public static readonly Color Warn = Hex(0xF0A24B);
        public static readonly Color Bad = Hex(0xE5645A);
        public static readonly Color Muted = Hex(0x8B93A3);
        public static readonly Color Text = Hex(0xE8EAEF);

        public static GUIStyle Window, Title, Heading, Label, Small, Button, ButtonPrimary, ButtonDanger, Field, CardBox, Pill, Toast, Banner, Row;

        private static readonly Dictionary<uint, Texture2D> s_Textures = new Dictionary<uint, Texture2D>();
        private static bool s_Built;

        public static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }

        public static string HexString(Color color)
        {
            return ((int)(color.r * 255f)).ToString("X2") + ((int)(color.g * 255f)).ToString("X2") + ((int)(color.b * 255f)).ToString("X2");
        }

        public static string Colored(string text, Color color)
        {
            return "<color=#" + HexString(color) + ">" + text + "</color>";
        }

        public static Texture2D Tex(Color color)
        {
            uint key = (uint)(color.r * 255f) << 24 | (uint)(color.g * 255f) << 16 | (uint)(color.b * 255f) << 8 | (uint)(color.a * 255f);
            Texture2D texture;
            if (!s_Textures.TryGetValue(key, out texture) || texture == null)
            {
                texture = new Texture2D(1, 1, TextureFormat.ARGB32, false);
                texture.SetPixel(0, 0, color);
                texture.Apply();
                texture.hideFlags = HideFlags.HideAndDontSave;
                s_Textures[key] = texture;
            }
            return texture;
        }

        private static GUIStyle Make(GUIStyle basis, Color background, Color text, int size, FontStyle fontStyle = FontStyle.Normal,
            TextAnchor alignment = TextAnchor.MiddleLeft, int padding = 6)
        {
            GUIStyle style = new GUIStyle(basis);
            style.normal.background = background.a > 0f ? Tex(background) : null;
            style.normal.textColor = text;
            style.hover.background = style.normal.background;
            style.hover.textColor = text;
            style.active.background = style.normal.background;
            style.active.textColor = text;
            style.focused.background = style.normal.background;
            style.focused.textColor = text;
            style.onNormal.background = style.normal.background;
            style.onNormal.textColor = text;
            style.fontSize = size;
            style.fontStyle = fontStyle;
            style.alignment = alignment;
            style.richText = true;
            style.wordWrap = false;
            style.padding = new RectOffset(padding, padding, padding / 2, padding / 2);
            style.border = new RectOffset(0, 0, 0, 0);
            return style;
        }

        private static GUIStyle ButtonStyle(Color normal, Color hover, Color active)
        {
            GUIStyle style = Make(GUI.skin.button, normal, Text, 14, FontStyle.Bold, TextAnchor.MiddleCenter, 12);
            style.hover.background = Tex(hover);
            style.active.background = Tex(active);
            style.padding = new RectOffset(12, 12, 7, 7);
            style.margin = new RectOffset(2, 2, 3, 3);
            return style;
        }

        public static void Build()
        {
            if (s_Built && Window != null && Window.normal.background != null)
            {
                return;
            }
            s_Built = true;
            GUIStyle box = GUI.skin.box;
            Window = Make(GUI.skin.window, Background, Text, 14, FontStyle.Normal, TextAnchor.UpperLeft, 14);
            Window.onNormal.background = Window.normal.background;
            Window.border = new RectOffset(0, 0, 0, 0);
            Title = Make(GUI.skin.label, new Color(0, 0, 0, 0), Text, 18, FontStyle.Bold);
            Heading = Make(GUI.skin.label, new Color(0, 0, 0, 0), Muted, 12, FontStyle.Bold, TextAnchor.MiddleLeft, 2);
            Label = Make(GUI.skin.label, new Color(0, 0, 0, 0), Text, 14, FontStyle.Normal, TextAnchor.MiddleLeft, 2);
            Small = Make(GUI.skin.label, new Color(0, 0, 0, 0), Muted, 12, FontStyle.Normal, TextAnchor.UpperLeft, 2);
            Small.wordWrap = true;
            Button = ButtonStyle(CardLight, Hex(0x3A4352), Hex(0x464F60));
            ButtonPrimary = ButtonStyle(AccentDark, Accent, Hex(0x7F57DB));
            ButtonDanger = ButtonStyle(Hex(0x5A2F2D), Bad, Hex(0xB04A42));
            Field = Make(GUI.skin.textField, Hex(0x14171D), Text, 14, FontStyle.Normal, TextAnchor.MiddleLeft, 8);
            Field.margin = new RectOffset(2, 2, 3, 3);
            Field.padding = new RectOffset(8, 8, 6, 6);
            CardBox = Make(box, Card, Text, 14, FontStyle.Normal, TextAnchor.UpperLeft, 10);
            CardBox.margin = new RectOffset(0, 0, 4, 4);
            CardBox.padding = new RectOffset(10, 10, 8, 8);
            Row = Make(box, CardLight, Text, 14, FontStyle.Normal, TextAnchor.MiddleLeft, 8);
            Row.margin = new RectOffset(0, 0, 2, 2);
            Row.padding = new RectOffset(8, 8, 5, 5);
            Pill = Make(box, CardLight, Text, 12, FontStyle.Bold, TextAnchor.MiddleCenter, 10);
            Toast = Make(box, new Color(0.10f, 0.12f, 0.16f, 0.88f), Text, 14, FontStyle.Normal, TextAnchor.MiddleLeft, 12);
            Banner = Make(box, new Color(0.10f, 0.12f, 0.16f, 0.9f), Text, 16, FontStyle.Bold, TextAnchor.MiddleCenter, 14);
        }

        /// <summary>Barre de progression avec un texte centré. fraction entre 0 et 1.</summary>
        public static void Bar(float fraction, string text, Color color, float height = 22f)
        {
            Rect rect = GUILayoutUtility.GetRect(10f, height, GUILayout.ExpandWidth(true));
            GUI.DrawTexture(rect, Tex(Hex(0x14171D)));
            float width = Mathf.Clamp01(fraction) * (rect.width - 4f);
            if (width > 0f)
            {
                GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, width, rect.height - 4f), Tex(color));
            }
            GUIStyle centered = new GUIStyle(Label);
            centered.alignment = TextAnchor.MiddleCenter;
            centered.fontSize = 12;
            centered.fontStyle = FontStyle.Bold;
            GUI.Label(rect, text, centered);
        }

        /// <summary>Barre à deux niveaux : valeur actuelle (pleine) et progression d'entraînement (pâle), plafond en marqueur.</summary>
        public static void StatBar(string label, float current, float trained, float cap, Color color)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, Label, GUILayout.Width(82f));
            Rect rect = GUILayoutUtility.GetRect(10f, 18f, GUILayout.ExpandWidth(true));
            GUI.DrawTexture(rect, Tex(Hex(0x14171D)));
            float inner = rect.width - 4f;
            Color pale = new Color(color.r, color.g, color.b, 0.35f);
            GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, Mathf.Clamp01(trained / 100f) * inner, rect.height - 4f), Tex(pale));
            GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, Mathf.Clamp01(current / 100f) * inner, rect.height - 4f), Tex(color));
            GUI.DrawTexture(new Rect(rect.x + 2f + Mathf.Clamp01(cap / 100f) * inner - 1f, rect.y, 2f, rect.height), Tex(Text));
            GUIStyle value = new GUIStyle(Label);
            value.alignment = TextAnchor.MiddleCenter;
            value.fontSize = 12;
            GUI.Label(rect, string.Format("{0:0} / {1:0}", Mathf.Min(trained, 100f), cap), value);
            GUILayout.EndHorizontal();
        }

        /// <summary>Petit carré de couleur (état d'une prison).</summary>
        public static void Swatch(Color color, float size = 12f)
        {
            Rect rect = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            rect.y += 3f;
            GUI.DrawTexture(rect, Tex(color));
        }
    }
}
