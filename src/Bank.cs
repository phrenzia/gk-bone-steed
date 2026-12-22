using System.Collections.Generic;
using UnityEngine;

namespace GKBoneSteed
{
    /// <summary>The steed slot left of the hotbar. Clicking it does the same as the mount key.</summary>
    public class Bank
    {
        public Rect SlotRect;   // screen pixels, for input blocking
        Rect _toolbar;
        float _nextMeasure;

        // colours close to the game's dark hotbar
        static readonly Color SlotEdge = Hex("17120D"), SlotFill = Hex("2E2924"), SlotRim = Hex("6C6253"), Gold = Hex("E9C46A");
        static readonly Color Parch2 = Hex("F4EBD6"), Dark = Hex("3A2E22");

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public void Draw()
        {
            if (Time.unscaledTime >= _nextMeasure)
            {
                _nextMeasure = Time.unscaledTime + 1f;
                try { _toolbar = Hud.ScreenRectOf(GUIElements.me.hud.toolbar.keyboard.transform); } catch { _toolbar = Rect.zero; }
            }
            if (_toolbar.width < 10) { SlotRect = Rect.zero; return; }

            float k = Mathf.Max(1, Mathf.Min(Screen.height / 1080, Screen.width / 1280)); // like the game's HUD: same pixel size up to 1440p
            Hud.Slots(_toolbar, k, out float size, out float gap);
            SlotRect = new Rect(_toolbar.x - gap - size, _toolbar.y + (_toolbar.height - size) / 2f, size, size);
            DrawSlot(SlotRect, k);
        }

        void DrawSlot(Rect r, float k)
        {
            bool indoors = Rider.Indoors, riding = Plugin.Gear != 0, hover = r.Contains(Event.current.mousePosition);
            Fill(r, riding ? Gold : SlotEdge);
            Fill(Inset(r, 3 * k), hover && !indoors ? Color.Lerp(SlotFill, SlotRim, 0.35f) : SlotFill);
            Fill(new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, 2 * k), SlotRim);

            var icon = SteedArt.Get(View.Side, Plugin.Riding, 0, 48f);
            var old = GUI.color;
            GUI.color = indoors ? new Color(0.45f, 0.45f, 0.45f, 0.55f) : Color.white;
            DrawSprite(Inset(r, 7 * k), icon);
            GUI.color = old;

            Label(new Rect(r.x + 4 * k, r.yMax - 17 * k, r.width - 7 * k, 15 * k), Plugin.CfgMountKey.Value.ToString(), Mathf.RoundToInt(12 * k),
                indoors ? new Color(0.6f, 0.6f, 0.6f) : Parch2, FontStyle.Bold, TextAnchor.LowerRight);

            if (hover)
            {
                string key = Plugin.CfgMountKey.Value.ToString();
                string tip = indoors ? "Bone steed · can't ride indoors" : riding ? "Get off the bone steed (" + key + ")" : "Ride the bone steed (" + key + ")";
                Tooltip(new Vector2(r.x, r.y - 30 * k), tip, k);
            }

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                e.Use();
                if (riding) Plugin.Dismount(); else Plugin.Mount();
            }
        }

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
            float scale = Mathf.Min(area.width / sw, area.height / sh);
            var r = new Rect(area.center.x - sw * scale / 2f, area.yMax - sh * scale, sw * scale, sh * scale);
            GUI.DrawTexture(r, s.texture);
        }

        static GUIStyle S(int size, Color c, FontStyle fs, TextAnchor a)
        {
            string key = size + "|" + c + "|" + fs + "|" + a;
            if (Styles.TryGetValue(key, out var st)) return st;
            st = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fs, alignment = a, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0), richText = false };
            st.normal.textColor = c;
            Styles[key] = st;
            return st;
        }

        static void Label(Rect r, string t, int size, Color c, FontStyle fs, TextAnchor a) => GUI.Label(r, t, S(size, c, fs, a));

        static void Tooltip(Vector2 at, string tip, float k)
        {
            var st = S(Mathf.RoundToInt(12 * k), Parch2, FontStyle.Bold, TextAnchor.MiddleCenter);
            var size = st.CalcSize(new GUIContent(tip));
            var r = new Rect(at.x, at.y, size.x + 16 * k, 24 * k);
            r.x = Mathf.Max(4, Mathf.Min(r.x, Screen.width - r.width - 4));
            Fill(r, SlotEdge);
            Fill(Inset(r, 1), Dark);
            GUI.Label(r, tip, st);
        }
    }
}
