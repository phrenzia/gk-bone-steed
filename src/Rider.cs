using System;
using System.Linq;
using UnityEngine;

namespace GKBoneSteed
{
    /// <summary>
    /// Puts the steed under the Keeper: a sprite between the Keeper's legs (order -10) and body (order 0),
    /// lifts the Keeper's sprites into the saddle, and swaps the Keeper's shadow for the steed's.
    /// </summary>
    public class Rider : MonoBehaviour
    {
        static float Ppu => 48f / Mathf.Max(0.5f, Plugin.CfgScale.Value); // the game's characters use 48 px per unit; the steed is drawn larger
        const int SteedOrder = -5;

        Transform _character, _hero;
        SpriteRenderer _steed, _shadow, _playerShadow, _top, _legs;
        Vector3 _heroBase;
        bool _lifted;
        float _anim;
        int _frame;
        bool _wasMoving;
        View _view = View.Side;
        bool _flip;
        string _lastZone;

        // --- the Keeper's upper body: held in its standing pose while riding, so his arms don't swing
        readonly System.Collections.Generic.Dictionary<string, Sprite> _idleTop = new System.Collections.Generic.Dictionary<string, Sprite>();
        static readonly System.Text.RegularExpressions.Regex TopName = new System.Text.RegularExpressions.Regex(@"_([A-Z])_top_", System.Text.RegularExpressions.RegexOptions.Compiled);
        Sprite[] _allSprites;
        Sprite _holdTop;
        bool _riding;
        string _lastTopName;

        void OnEnable() { Camera.onPreCull += HoldPose; }
        void OnDisable() { Camera.onPreCull -= HoldPose; }

        /// <summary>Runs after every LateUpdate, just before drawing: put the standing pose back over the walk frame.</summary>
        void HoldPose(Camera cam)
        {
            if (_riding && _holdTop != null && _top != null && _top.sprite != _holdTop) _top.sprite = _holdTop;
        }

        Sprite IdleTopFor(Sprite current)
        {
            if (current == null) return null;
            var m = TopName.Match(current.name);
            if (!m.Success) return null;
            string dir = m.Groups[1].Value;
            if (_idleTop.TryGetValue(dir, out var s) && s != null) return s;
            // never seen him stand facing this way yet: look the sprite up by name
            if (_allSprites == null) _allSprites = Resources.FindObjectsOfTypeAll<Sprite>();
            string want = "_idle_" + dir + "_top_01";
            s = _allSprites.FirstOrDefault(x => x != null && x.name.EndsWith(want) && x.name.StartsWith(current.name.Substring(0, 3)))
                ?? _allSprites.FirstOrDefault(x => x != null && x.name.EndsWith(want));
            if (s != null) _idleTop[dir] = s;
            else Plugin.Log.LogWarning("No standing pose found for '" + current.name + "'");
            return s;
        }

        public static bool Indoors { get; private set; }
        public static string Zone { get; private set; } = "";

        void LateUpdate()
        {
            try { Tick(); }
            catch (Exception e) { Plugin.Log.LogWarning("Rider: " + e.Message); Detach(); }
        }

        void Tick()
        {
            var player = MainGame.me != null ? MainGame.me.player : null;
            if (player == null || !MainGame.game_started) { Detach(); return; }
            if (_character == null || _character.root != player.transform.root) Attach(player);
            if (_character == null) return;

            // where are we? indoors means no riding
            Zone = player.GetMyWorldZoneId() ?? "";
            if (Zone != _lastZone) { _lastZone = Zone; Plugin.Log.LogInfo("Zone: '" + Zone + "'"); }
            Indoors = Plugin.IsIndoorZone(Zone);
            if (Indoors && Plugin.Gear != 0) Plugin.Dismount();

            var ch = MainGame.me.player_char;
            bool busy = ch != null && ch.anim_state != CharAnimState.Idle && ch.anim_state != CharAnimState.Walking;
            // using a tool, fishing, fighting...: off the steed, and it stays off until the mount key is pressed again
            if (busy && Plugin.Gear != 0) Plugin.Dismount();
            bool show = Plugin.Gear != 0;
            if (!show) { _riding = false; Lower(); return; }

            // direction -> view
            switch (ch.anim_direction)
            {
                case Direction.Left: _view = View.Side; _flip = true; break;
                case Direction.Right: _view = View.Side; _flip = false; break;
                case Direction.Up: _view = View.Back; _flip = false; break;
                case Direction.Down: _view = View.Front; _flip = false; break;
            }

            // animate while moving
            bool moving = ch.anim_state == CharAnimState.Walking;
            float fps = 6f + 3.5f * Plugin.CfgSpeed.Value; // gallop pace follows the speed
            if (moving != _wasMoving) { _anim = 0f; _wasMoving = moving; }
            _anim += Time.deltaTime * (moving ? fps : 2.2f); // idle: slow breathing loop
            _frame = (int)_anim % SteedArt.Frames;
            bool idle = !moving;

            // remember his standing pose per facing; while walking, hold it so he grips the reins instead of swinging his arms
            _riding = true;
            if (_top != null)
            {
                var cur = _top.sprite;
                if (cur != null && cur != _holdTop)
                {
                    if (cur.name != _lastTopName) { _lastTopName = cur.name; }
                    if (!moving && cur.name.Contains("_idle_")) { var mm = TopName.Match(cur.name); if (mm.Success) _idleTop[mm.Groups[1].Value] = cur; }
                }
                _holdTop = cur != null && cur != _holdTop ? IdleTopFor(cur) : _holdTop;
            }

            _steed.sprite = SteedArt.Get(_view, Plugin.Gear, _frame, Ppu, idle, rider: true);
            // the game mirrors the whole character for one side; undo that so the steed faces where we walk
            bool mirrored = _character.lossyScale.x < 0;
            _steed.flipX = _flip != mirrored;
            _steed.enabled = true;
            _steed.sortingLayerID = _top.sortingLayerID;
            // facing the camera, the steed's head and chest are in front of the rider (but behind his head)
            _steed.sortingOrder = _view == View.Front ? 5 : SteedOrder;
            float groundY = Plugin.CfgGroundY.Value;
            // the game sorts the Keeper's parts by depth: legs 0.03, body 0.02, head 0.00
            _steed.transform.localPosition = new Vector3(0f, groundY, _view == View.Front ? 0.01f : 0.025f);

            _shadow.enabled = true;
            _shadow.sprite = ShadowSprite(_view);
            _shadow.transform.localPosition = new Vector3(0f, groundY + 1f / Ppu, 0.03f);
            if (_playerShadow != null) _playerShadow.enabled = false;
            if (_legs != null) _legs.enabled = false; // his walking legs; the steed sprite draws him astride

            // lift the Keeper into the saddle; side view sits a little behind the middle
            var saddle = _view == View.Side ? SteedArt.SaddleSide : SteedArt.SaddleFront;
            int w = _view == View.Side ? SteedArt.SideW : SteedArt.FrontW;
            int h = _view == View.Side ? SteedArt.SideH : SteedArt.FrontH;
            float saddleUp = (h - saddle.y) / Ppu;                 // saddle height above the ground
            float dx = (saddle.x - w / 2f) / Ppu * (_flip ? -1f : 1f) * (_character.lossyScale.x < 0 ? -1f : 1f);
            float bob = SteedArt.Bob(Plugin.Gear, _frame, idle) / Ppu;
            float lift = saddleUp - Plugin.CfgHipHeight.Value - bob;
            _hero.localPosition = _heroBase + new Vector3(dx, lift, 0f);
            _lifted = true;
        }

        void Attach(WorldGameObject player)
        {
            Detach();
            _character = player.transform.Find("content/character");
            _hero = _character != null ? _character.Find("char_hero") : null;
            if (_hero == null) { _character = null; return; }
            _heroBase = _hero.localPosition;
            _top = _hero.Find("top")?.GetComponent<SpriteRenderer>();
            _playerShadow = _hero.Find("shadow")?.GetComponent<SpriteRenderer>();
            _legs = _hero.Find("bottom")?.GetComponent<SpriteRenderer>();

            var go = new GameObject("bone steed");
            go.transform.SetParent(_character, false);
            _steed = go.AddComponent<SpriteRenderer>();
            if (_top != null) _steed.sharedMaterial = _top.sharedMaterial; // lit like the Keeper
            _steed.enabled = false;

            var sg = new GameObject("bone steed shadow");
            sg.transform.SetParent(_character, false);
            _shadow = sg.AddComponent<SpriteRenderer>();
            if (_playerShadow != null) { _shadow.sharedMaterial = _playerShadow.sharedMaterial; _shadow.sortingLayerID = _playerShadow.sortingLayerID; }
            _shadow.enabled = false;
            Plugin.Log.LogInfo("Steed attached to the player.");
        }

        void Lower()
        {
            _riding = false;
            if (_steed != null) _steed.enabled = false;
            if (_shadow != null) _shadow.enabled = false;
            if (_playerShadow != null) _playerShadow.enabled = true;
            if (_legs != null) _legs.enabled = true;
            if (_lifted && _hero != null) { _hero.localPosition = _heroBase; _lifted = false; }
        }

        void Detach()
        {
            Lower();
            if (_steed != null) Destroy(_steed.gameObject);
            if (_shadow != null) Destroy(_shadow.gameObject);
            _steed = _shadow = null;
            _character = _hero = null;
        }

        static Sprite _shSide, _shFront;
        static Sprite ShadowSprite(View v)
        {
            if (v == View.Side) return _shSide != null ? _shSide : (_shSide = Ellipse(44, 8));
            return _shFront != null ? _shFront : (_shFront = Ellipse(22, 10));
        }

        static Sprite Ellipse(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f - w / 2f) / (w / 2f), ny = (y + 0.5f - h / 2f) / (h / 2f);
                    t.SetPixel(x, y, nx * nx + ny * ny <= 1f ? new Color(0, 0, 0, 0.45f) : new Color(0, 0, 0, 0));
                }
            t.Apply();
            var s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Ppu);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }
    }
}
