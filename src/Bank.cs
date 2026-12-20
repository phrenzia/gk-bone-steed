using System.Collections.Generic;
using UnityEngine;

namespace GKBoneSteed
{
    /// <summary>The mount slot left of the hotbar, and the mount bank that opens above it.</summary>
    public class Bank
    {
        public bool Open;
        public Rect SlotRect, PanelRect;   // screen pixels, for input blocking
        Rect _toolbar;
        float _nextMeasure;
        float _previewT;

        // colours close to the game's dark hotbar and the parchment panels
        static readonly Color SlotEdge = Hex("17120D"), SlotFill = Hex("2E2924"), SlotRim = Hex("6C6253"), Gold = Hex("E9C46A");
        static readonly Color Parch = Hex("E9DCBF"), Parch2 = Hex("F4EBD6"), Rule = Hex("CDBB94"), Ink = Hex("2B2118"), Ink2 = Hex("5C4A36"), Dark = Hex("3A2E22"), Rust = Hex("8A3B12");

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public void Draw()
        {
            if (Time.unscaledTime >= _nextMeasure)
            {
                _nextMeasure = Time.unscaledTime + 1f;
                try { _toolbar = Hud.ScreenRectOf(GUIElements.me.hud.toolbar.keyboard.transform); } catch { _toolbar = Rect.zero; }
            }
            if (_toolbar.width < 10) { SlotRect = PanelRect = Rect.zero; return; }

            float k = Screen.height / 1080f;
            float size = Mathf.Round(_toolbar.height * 0.7f);
            SlotRect = new Rect(_toolbar.x - 14 * k - size, _toolbar.y + (_toolbar.height - size) / 2f, size, size);
            DrawSlot(SlotRect, k);
            if (Open) DrawPanel(k); else PanelRect = Rect.zero;
        }

        void DrawSlot(Rect r, float k)
        {
            bool indoors = Rider.Indoors, hover = r.Contains(Event.current.mousePosition);
            Fill(r, Plugin.Gear != 0 ? Gold : SlotEdge);
            Fill(Inset(r, 3 * k), hover && !indoors ? Color.Lerp(SlotFill, SlotRim, 0.35f) : SlotFill);
            Fill(new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, 2 * k), SlotRim);

            var icon = SteedArt.Get(View.Side, Plugin.Gear == 3 ? 3 : 2, 0, 48f);
            var area = Inset(r, 7 * k);
            var old = GUI.color;
            GUI.color = indoors ? new Color(0.45f, 0.45f, 0.45f, 0.55f) : Color.white;
            DrawSprite(area, icon);
            GUI.color = old;

            Label(new Rect(r.x + 4 * k, r.yMax - 17 * k, r.width - 7 * k, 15 * k), Plugin.CfgMountKey.Value.ToString(), Mathf.RoundToInt(12 * k), indoors ? new Color(0.6f, 0.6f, 0.6f) : Parch2, FontStyle.Bold, TextAnchor.LowerRight);

            if (hover)
            {
                string tip = indoors ? "Mount bank · can't ride indoors" : Plugin.Gear == 0 ? "Mount bank (" + Plugin.CfgMountKey.Value + ")" : "Riding: " + GaitName(Plugin.Gear);
                Tooltip(new Vector2(r.x, r.y - 30 * k), tip, k);
            }
            if (Click(r)) Open = !Open;
        }

        void DrawPanel(float k)
        {
            float w = 330 * k, h = 262 * k;
            var r = new Rect(Mathf.Max(8, SlotRect.center.x - w / 2f), SlotRect.y - 12 * k - h, w, h);
            PanelRect = r;
            Fill(new Rect(r.x, r.y + 4 * k, r.width, r.height), new Color(0, 0, 0, 0.5f));
            Fill(r, SlotEdge);
            Fill(Inset(r, 2 * k), Parch);
            float x = r.x + 14 * k, y = r.y + 10 * k, iw = r.width - 28 * k;

            Label(new Rect(x, y, iw, 26 * k), "Mount bank", Mathf.RoundToInt(18 * k), Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            if (Button(new Rect(x + iw - 26 * k, y + 2 * k, 26 * k, 22 * k), "\u00D7", Dark, Parch, k)) Open = false;
            y += 32 * k;

            // the bone steed card
            var card = new Rect(x, y, iw, 150 * k);
            Fill(card, Rule);
            Fill(Inset(card, 1), Parch2);
            _previewT += Time.unscaledDeltaTime;
            int pg = Plugin.Gear == 3 ? 3 : 2;
            int frame = (int)(_previewT * (pg == 3 ? 13f : 8f)) % SteedArt.Frames;
            var prev = new Rect(card.x + 8 * k, card.y + 8 * k, 120 * k, 88 * k);
            Fill(prev, Hex("1C2131"));
            Fill(new Rect(prev.x, prev.yMax - 10 * k, prev.width, 10 * k), Hex("3D3125"));
            var old = GUI.color;
            GUI.color = Rider.Indoors ? new Color(0.5f, 0.5f, 0.5f, 0.7f) : Color.white;
            DrawSprite(new Rect(prev.x + 4 * k, prev.y + 2 * k, prev.width - 8 * k, prev.height - 6 * k), SteedArt.Get(View.Side, pg, frame, 48f));
            GUI.color = old;

            float tx = prev.xMax + 10 * k, tw = card.xMax - 8 * k - tx;
            Label(new Rect(tx, card.y + 8 * k, tw, 22 * k), "Bone steed", Mathf.RoundToInt(16 * k), Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            Label(new Rect(tx, card.y + 30 * k, tw, 66 * k), "A horse skeleton raised in the morgue. Gallops wreathed in blue soul-fire.", Mathf.RoundToInt(12 * k), Ink2, FontStyle.Normal, TextAnchor.UpperLeft, true);

            float by = card.y + 104 * k, bw = (card.width - 24 * k) / 2f;
            bool indoors = Rider.Indoors;
            if (GaitButton(new Rect(card.x + 8 * k, by, bw, 38 * k), "Trot", "normal speed · 1", Plugin.Gear == 2, indoors, k) || (!indoors && Input.GetKeyDown(KeyCode.Alpha1))) Plugin.SetGear(2);
            if (GaitButton(new Rect(card.x + 16 * k + bw, by, bw, 38 * k), "Gallop", "3x speed · 2", Plugin.Gear == 3, indoors, k) || (!indoors && Input.GetKeyDown(KeyCode.Alpha2))) Plugin.SetGear(3);
            y += card.height + 8 * k;

            // footer: dismount / indoors note / room for more mounts
            if (indoors)
                Label(new Rect(x, y, iw, 22 * k), "You can't ride indoors. Step outside to mount.", Mathf.RoundToInt(12 * k), Rust, FontStyle.Bold, TextAnchor.MiddleLeft);
            else if (Plugin.Gear != 0)
            {
                if (Button(new Rect(x, y, 110 * k, 26 * k), "Dismount", Dark, Parch, k)) Plugin.SetGear(0);
                Label(new Rect(x + 118 * k, y, iw - 118 * k, 26 * k), "Shift+" + Plugin.CfgMountKey.Value + " also gets off", Mathf.RoundToInt(11 * k), Ink2, FontStyle.Normal, TextAnchor.MiddleLeft);
            }
            else
                Label(new Rect(x, y, iw, 26 * k), "Pick a gait to mount. More mounts can go here later.", Mathf.RoundToInt(11 * k), Ink2, FontStyle.Italic, TextAnchor.MiddleLeft);

            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) { Open = false; Event.current.Use(); }
            // swallow clicks on the panel so they never reach the game
            if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) Event.current.Use();
        }

        public static string GaitName(int g) => g == 3 ? "gallop (3x)" : "trot (normal speed)";

        // ---------- small IMGUI helpers ----------
        static readonly Dictionary<Color, Texture2D> Tex = new Dictionary<Color, Texture2D>();
        static readonly Dictionary<string, GUIStyle> Styles = new Dictionary<string, GUIStyle>();

        static Rect Inset(Rect r, float d) => new Rect(r.x + d, r.y + d, r.width - 2 * d, r.height - 2 * d);

        static void Fill(Rect r, Color c)
        {
            if (!Tex.TryGetValue(c, out var t) || t == null)
            {
                t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                t.SetPixel(0, 0, c); t.Apply(); Tex[c] = t;
            }
            GUI.DrawTexture(r, t);
        }

        static void DrawSprite(Rect area, Sprite s)
        {
            if (s == null) return;
            float sw = s.rect.width, sh = s.rect.height;
            float scale = Mathf.Min(area.width / sw, area.height / sh); // fill the box
            var r = new Rect(area.center.x - sw * scale / 2f, area.yMax - sh * scale, sw * scale, sh * scale);
            GUI.DrawTexture(r, s.texture);
        }

        static GUIStyle S(int size, Color c, FontStyle fs, TextAnchor a, bool wrap)
        {
            string key = size + "|" + c + "|" + fs + "|" + a + "|" + wrap;
            if (Styles.TryGetValue(key, out var st)) return st;
            st = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fs, alignment = a, wordWrap = wrap, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), richText = false };
            st.normal.textColor = c;
            Styles[key] = st;
            return st;
        }

        static void Label(Rect r, string t, int size, Color c, FontStyle fs = FontStyle.Normal, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
            => GUI.Label(r, t, S(size, c, fs, a, wrap));

        static bool Click(Rect r)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { e.Use(); return true; }
            return false;
        }

        static bool Button(Rect r, string text, Color bg, Color fg, float k)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Fill(r, hover ? Color.Lerp(bg, Color.white, 0.12f) : bg);
            Label(r, text, Mathf.RoundToInt(13 * k), fg, FontStyle.Bold, TextAnchor.MiddleCenter);
            return Click(r);
        }

        static bool GaitButton(Rect r, string title, string sub, bool on, bool disabled, float k)
        {
            bool hover = !disabled && r.Contains(Event.current.mousePosition);
            Fill(r, on ? Rust : disabled ? Hex("CFC3A6") : hover ? Hex("4A3C2D") : Dark);
            var fg = disabled ? Hex("9A8F78") : Parch2;
            Label(new Rect(r.x, r.y + 3 * k, r.width, 18 * k), title, Mathf.RoundToInt(14 * k), fg, FontStyle.Bold, TextAnchor.MiddleCenter);
            Label(new Rect(r.x, r.y + 20 * k, r.width, 15 * k), sub, Mathf.RoundToInt(11 * k), fg, FontStyle.Normal, TextAnchor.MiddleCenter);
            if (disabled) { if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition)) Event.current.Use(); return false; }
            return Click(r);
        }

        static void Tooltip(Vector2 at, string tip, float k)
        {
            var st = S(Mathf.RoundToInt(12 * k), Parch2, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            var size = st.CalcSize(new GUIContent(tip));
            var r = new Rect(at.x, at.y, size.x + 16 * k, 24 * k);
            Fill(r, SlotEdge);
            Fill(Inset(r, 1), Dark);
            GUI.Label(r, tip, st);
        }
    }
}
