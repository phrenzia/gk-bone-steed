using System;
using System.Collections.Generic;
using UnityEngine;

namespace GKBoneSteed
{
    public enum View { Side, Front, Back }

    /// <summary>
    /// The bone steed, drawn in code as pixel art (no image files to ship).
    /// Side view faces right (flip for left). Gait 2 = trot, gait 3 = gallop with blue soul-fire.
    /// </summary>
    public static class SteedArt
    {
        public const int SideW = 60, SideH = 44, FrontW = 30, FrontH = 44;
        public const int Frames = 6;

        // where the rider's hips sit, in canvas pixels from the top-left
        public static readonly Vector2Int SaddleSide = new Vector2Int(27, 15);
        public static readonly Vector2Int SaddleFront = new Vector2Int(15, 16);

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Bone = C("E6DFC9"), BoneHi = C("F8F3E3"), BoneSh = C("B5AC93"), BoneDk = C("80786A");
        static readonly Color32 Line = C("2A2622"), Socket = C("1A1714");
        static readonly Color32 Eye = C("7FD8FF"), EyeHot = C("E4F8FF");
        static readonly Color32 Fire = C("3FB6F2"), FireMid = C("86D7FF"), FireCore = C("E4F8FF");

        static Color32 C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Rider's legs (trousers and boots), drawn on the steed while mounted.</summary>
        static readonly Color32 Pants = C("8A7660"), PantsSh = C("6A5846"), BootC = C("4A3628"), Iron = C("A8AAB2"), Rein = C("3A2618");

        // idle: standing still, breathing, head dipping, tail swishing
        static bool _idle;

        public static Sprite Get(View v, int gait, int frame, float ppu, bool idle = false, bool rider = false)
        {
            frame = ((frame % Frames) + Frames) % Frames;
            string key = v + "|" + gait + "|" + frame + "|" + ppu + "|" + idle + "|" + rider;
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            var cv = v == View.Side ? new Canvas(SideW, SideH) : new Canvas(FrontW, FrontH);
            float ph = frame / (float)Frames * Mathf.PI * 2f;
            _idle = idle;
            if (v == View.Side) DrawSide(cv, gait, ph, frame);
            else if (v == View.Front) DrawFront(cv, gait, ph, frame);
            else DrawBack(cv, gait, ph, frame);
            if (rider) RiderLegs(cv, v, gait, frame, idle);
            cv.Outline(Line);
            s = cv.ToSprite(ppu, "bonesteed_" + key);
            Cache[key] = s;
            return s;
        }

        /// <summary>Vertical bob in canvas pixels for this frame (the rider moves with it).</summary>
        public static int Bob(int gait, int frame, bool idle = false)
        {
            if (idle) return frame >= 2 && frame <= 4 ? 1 : 0; // slow breathing
            float ph = frame / (float)Frames * Mathf.PI * 2f;
            return gait == 3 ? Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(ph)) * 2f) : Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(ph)) * 1f);
        }

        // ---------------------------------------------------------------- side
        static void DrawSide(Canvas c, int gait, float ph, int frame)
        {
            bool fast = gait == 3;
            int bob = Bob(gait, frame, _idle);
            int top = 14 - bob;          // spine line
            const int ground = 42;

            // far legs first (drawn darker), then body, then near legs
            float amp = _idle ? 0f : fast ? 0.75f : 0.45f;
            float[] k = fast ? new[] { 0f, 0.6f, Mathf.PI, Mathf.PI + 0.6f } : new[] { 0f, Mathf.PI, Mathf.PI, 0f };
            int[] hipX = { 15, 18, 39, 42 };
            float lph = _idle ? Mathf.PI : ph; // standing: legs straight
            for (int i = 0; i < 4; i += 2) Leg(c, hipX[i + 1], top + 7, ground, lph + k[i + 1] * (_idle ? 0 : 1), amp, true);

            // tail: a short chain of vertebrae
            int swish = _idle ? Mathf.RoundToInt(Mathf.Sin(ph) * 1.5f) : 0;
            for (int i = 0; i < 4; i++) c.Disc(11 - i * 2 + (i >= 2 ? swish : 0), top + 2 + i * 2, 1, BoneSh);

            // pelvis
            c.Fill(12, top, 9, 7, Bone);
            c.Fill(15, top + 3, 3, 2, Clear);
            // spine with vertebra bumps
            c.Fill(12, top, 34, 3, Bone);
            for (int x = 13; x < 45; x += 3) c.Set(x, top - 1, BoneHi);
            // ribcage: ribs with see-through gaps
            for (int x = 22; x <= 40; x += 3)
            {
                int len = 9 - Math.Abs(x - 31) / 3;
                for (int y = 0; y < len; y++) { c.Set(x, top + 3 + y, Bone); c.Set(x + 1, top + 3 + y, y > len - 3 ? BoneSh : Bone); }
            }
            c.Fill(22, top + 11, 20, 1, BoneSh); // sternum
            // shoulder blade
            c.Fill(38, top, 6, 6, Bone);

            // neck: vertebrae rising to the head
            int headDrop = _idle ? (frame >= 3 ? 2 : frame >= 1 ? 1 : 0) : fast ? 3 : 0;
            for (int i = 0; i < 6; i++) c.Disc(44 + i, top + 1 - i * 2 + headDrop / 2, 2, i % 2 == 0 ? Bone : BoneSh);

            // skull
            int hx = 47, hy = top - 12 + headDrop;
            c.Fill(hx, hy, 7, 7, Bone);              // cranium
            c.Fill(hx + 1, hy - 2, 2, 2, Bone);       // ear
            c.Fill(hx + 6, hy + 3, 6, 4, Bone);       // snout
            c.Fill(hx + 6, hy + 7, 6, 1, BoneSh);     // jaw line
            for (int x = hx + 6; x < hx + 12; x += 2) c.Set(x, hy + 8, BoneHi); // teeth
            c.Fill(hx + 3, hy + 2, 3, 3, Socket);     // eye socket
            c.Set(hx + 4, hy + 3, fast ? EyeHot : Eye);
            if (fast) c.Set(hx + 5, hy + 3, Eye);
            c.Set(hx + 11, hy + 4, Socket);           // nostril

            for (int i = 0; i < 4; i += 2) Leg(c, hipX[i], top + 7, ground, lph + k[i] * (_idle ? 0 : 1), amp, false);

            c.Shade(Bone, BoneSh, BoneHi);
            c.Outline(Line);

            if (fast)
            {
                // soul-fire mane along the neck and on the tail, flickering per frame
                for (int i = 0; i < 6; i++)
                {
                    int h = 3 + (int)(2.5f + 2.5f * Mathf.Sin(ph * 2f + i * 1.3f));
                    int fx = 43 + i - 1, fy = top - i * 2 + headDrop / 2 - 2;
                    Flame(c, fx - 1, fy, h, true);
                }
                for (int i = 0; i < 3; i++) Flame(c, 9 - i * 2, top + 5 + i * 2, 3 + (int)(1.5f + 1.5f * Mathf.Sin(ph * 2 + i)), true);
                // hoof wisps trailing behind
                if (!_idle) foreach (int hip in hipX)
                    for (int j = 1; j <= 3; j++) c.Blend(hip - 4 - j * 2, ground - (j % 2), new Color32(Fire.r, Fire.g, Fire.b, (byte)(170 - j * 45)));
            }
        }

        /// <summary>The Keeper's legs astride the steed: one leg and boot on the near side in profile, both legs seen head-on.</summary>
        static void RiderLegs(Canvas c, View v, int gait, int frame, bool idle)
        {
            int top = 14 - Bob(gait, frame, idle);
            if (v == View.Side)
            {
                // thigh forward along the ribs, shin down, boot in a stirrup
                c.Thick(SaddleSide.x - 1, top + 1, SaddleSide.x + 5, top + 6, 5, Pants);
                c.Thick(SaddleSide.x + 5, top + 6, SaddleSide.x + 4, top + 13, 4, Pants);
                c.Fill(SaddleSide.x + 3, top + 7, 1, 6, PantsSh);
                c.Fill(SaddleSide.x + 2, top + 13, 6, 3, BootC);
                c.Fill(SaddleSide.x + 1, top + 16, 7, 1, Iron);  // stirrup
                c.Fill(SaddleSide.x + 4, top + 3, 1, 13, new Color32(Iron.r, Iron.g, Iron.b, 160)); // stirrup strap
                // reins: from his hands, just in front of the saddle, to the jaw
                int drop = idle ? (frame >= 3 ? 2 : frame >= 1 ? 1 : 0) : gait == 3 ? 3 : 0;
                int jx = 47 + 7, jy = top - 12 + drop + 7;
                c.Thick(SaddleSide.x + 7, top - 3, jx, jy, 1, Rein);            }
            else
            {
                // reins run from his hands down to either side of the skull
                if (v == View.Front) { c.Thick(10, top - 2, 12, top + 3, 1, Rein); c.Thick(19, top - 2, 17, top + 3, 1, Rein); }                // both legs hang down either side of the ribcage, knees out, boots in stirrups
                for (int side = 0; side < 2; side++)
                {
                    int x = side == 0 ? 2 : FrontW - 5, dir = side == 0 ? -1 : 1;
                    c.Fill(x, top + 1, 3, 6, Pants);              // thigh
                    c.Fill(x + (side == 0 ? 0 : 2), top + 1, 1, 6, PantsSh);
                    c.Fill(x + dir, top + 6, 3, 5, Pants);        // shin, knee bent outward
                    c.Fill(x + dir - (side == 0 ? 0 : 1), top + 11, 4, 2, BootC);
                    c.Fill(x + dir - 1, top + 13, 5, 1, Iron);
                }
            }
        }
        static void Leg(Canvas c, int hipX, int hipY, int ground, float ph, float amp, bool far)
        {
            float s = Mathf.Sin(ph);
            float a1 = amp * s;                              // thigh swing
            float lift = Mathf.Max(0f, Mathf.Cos(ph)) * amp; // bend the knee while the leg comes forward
            int len1 = 7, len2 = ground - hipY - len1 - 1;
            var knee = new Vector2(hipX + Mathf.Sin(a1) * len1, hipY + Mathf.Cos(a1) * len1);
            float a2 = a1 - lift * 1.6f;
            var foot = new Vector2(knee.x + Mathf.Sin(a2) * len2, knee.y + Mathf.Cos(a2) * len2);
            var col = far ? BoneDk : Bone;
            c.Thick(hipX, hipY, knee.x, knee.y, 3, col);
            c.Thick(knee.x, knee.y, foot.x, foot.y, 2, col);
            c.Disc(Mathf.RoundToInt(knee.x), Mathf.RoundToInt(knee.y), 1, far ? BoneDk : BoneHi);
            c.Fill(Mathf.RoundToInt(foot.x) - 1, Mathf.RoundToInt(foot.y), 4, 2, far ? Socket : BoneDk); // hoof
        }

        static void Flame(Canvas c, int x, int baseY, int h, bool streamBack)
        {
            for (int y = 0; y < h; y++)
            {
                int dx = streamBack ? -(y / 2) : 0;
                var col = y < h / 3 ? FireCore : y < (2 * h) / 3 ? FireMid : Fire;
                byte a = (byte)Mathf.Clamp(255 - y * 30, 90, 255);
                c.Blend(x + dx, baseY - y, new Color32(col.r, col.g, col.b, a));
                if (y < h - 1) c.Blend(x + dx + 1, baseY - y, new Color32(Fire.r, Fire.g, Fire.b, (byte)(a / 2)));
            }
        }

        // ---------------------------------------------------------------- front (moving down)
        static void DrawFront(Canvas c, int gait, float ph, int frame)
        {
            bool fast = gait == 3;
            int bob = Bob(gait, frame, _idle), top = 14 - bob;
            const int ground = 42;
            int liftL = _idle ? 0 : Mathf.RoundToInt(Mathf.Max(0, Mathf.Sin(ph)) * (fast ? 4 : 2));
            int liftR = _idle ? 0 : Mathf.RoundToInt(Mathf.Max(0, -Mathf.Sin(ph)) * (fast ? 4 : 2));
            // front legs, set wide at the shoulders, with knee joints
            FrontLeg(c, 6, top + 9, ground - liftL);
            FrontLeg(c, 21, top + 9, ground - liftR);
            // shoulders and chest: a wide ribcage seen head-on
            c.Fill(4, top + 1, 22, 9, Bone);
            c.Fill(3, top + 2, 2, 5, Bone); c.Fill(25, top + 2, 2, 5, Bone);
            for (int y = top + 3; y < top + 9; y += 3) { c.Fill(6, y, 7, 1, Clear); c.Fill(17, y, 7, 1, Clear); }
            c.Fill(14, top + 1, 2, 9, BoneSh); // sternum
            // long skull toward the viewer, low in front of the chest
            int hy = top - 1 + (fast ? 2 : 0) + (_idle && frame >= 3 ? 1 : 0); // head carried low so the rider's chest shows above it
            c.Fill(13, hy - 2, 4, 4, BoneSh);           // neck behind the skull
            c.Fill(10, hy, 10, 6, Bone);                // cranium
            c.Fill(10, hy - 2, 2, 2, Bone); c.Fill(18, hy - 2, 2, 2, Bone); // ears
            c.Fill(12, hy + 6, 6, 6, Bone);             // snout
            c.Fill(11, hy + 2, 3, 3, Socket); c.Fill(16, hy + 2, 3, 3, Socket);
            c.Set(12, hy + 3, fast ? EyeHot : Eye); c.Set(17, hy + 3, fast ? EyeHot : Eye);
            c.Set(13, hy + 10, Socket); c.Set(16, hy + 10, Socket);
            c.Fill(13, hy + 12, 4, 1, BoneHi);          // teeth
            c.Shade(Bone, BoneSh, BoneHi);
            c.Outline(Line);
            if (fast)
                for (int i = 0; i < 4; i++) Flame(c, 9 + i * 4, hy - 2, 3 + (int)(1.5f + 1.5f * Mathf.Sin(ph * 2 + i)), false);
        }

        static void FrontLeg(Canvas c, int x, int topY, int footY)
        {
            int knee = topY + (footY - topY) / 2;
            c.Fill(x, topY, 3, knee - topY, Bone);
            c.Fill(x - 1, knee - 1, 5, 3, BoneHi);       // knee joint
            c.Fill(x, knee + 2, 3, footY - knee - 3, Bone);
            c.Fill(x - 1, footY - 1, 5, 2, BoneDk);      // hoof
        }
        // ---------------------------------------------------------------- back (moving up)
        static void DrawBack(Canvas c, int gait, float ph, int frame)
        {
            bool fast = gait == 3;
            int bob = Bob(gait, frame, _idle), top = 14 - bob;
            const int ground = 42;
            int liftL = _idle ? 0 : Mathf.RoundToInt(Mathf.Max(0, Mathf.Sin(ph)) * (fast ? 4 : 2));
            int liftR = _idle ? 0 : Mathf.RoundToInt(Mathf.Max(0, -Mathf.Sin(ph)) * (fast ? 4 : 2));
            // head peeks over the far end
            c.Fill(12, top - 6 + (fast ? 2 : 0), 6, 5, BoneSh);
            c.Fill(12, top - 8 + (fast ? 2 : 0), 2, 2, BoneSh); c.Fill(16, top - 8 + (fast ? 2 : 0), 2, 2, BoneSh);
            // hind legs
            c.Fill(8, top + 9, 4, ground - top - 9 - liftL, Bone); c.Fill(7, ground - 1 - liftL, 6, 2, BoneDk);
            c.Fill(18, top + 9, 4, ground - top - 9 - liftR, Bone); c.Fill(17, ground - 1 - liftR, 6, 2, BoneDk);
            // pelvis seen from behind, with the hip holes
            c.Fill(6, top, 18, 10, Bone);
            c.Fill(9, top + 3, 3, 3, Clear); c.Fill(18, top + 3, 3, 3, Clear);
            // tail
            int swishB = _idle ? Mathf.RoundToInt(Mathf.Sin(ph) * 1.5f) : 0;
            for (int i = 0; i < 4; i++) c.Disc(15 + (i >= 2 ? swishB : 0), top + 9 + i * 2, 1, BoneSh);
            c.Shade(Bone, BoneSh, BoneHi);
            c.Outline(Line);
            if (fast) for (int i = 0; i < 3; i++) Flame(c, 14 + i, top + 16, 3 + (int)(1.5f + 1.5f * Mathf.Sin(ph * 2 + i)), false);
        }

        // ---------------------------------------------------------------- tiny raster
        class Canvas
        {
            public readonly int W, H;
            readonly Color32[] px;
            public Canvas(int w, int h) { W = w; H = h; px = new Color32[w * h]; }

            bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
            Color32 Get(int x, int y) => In(x, y) ? px[(H - 1 - y) * W + x] : Clear;
            public void Set(int x, int y, Color32 c) { if (In(x, y)) px[(H - 1 - y) * W + x] = c; }

            public void Blend(int x, int y, Color32 c)
            {
                if (!In(x, y)) return;
                var d = Get(x, y);
                float a = c.a / 255f, da = d.a / 255f, oa = a + da * (1 - a);
                if (oa <= 0) return;
                Set(x, y, new Color32(
                    (byte)((c.r * a + d.r * da * (1 - a)) / oa), (byte)((c.g * a + d.g * da * (1 - a)) / oa),
                    (byte)((c.b * a + d.b * da * (1 - a)) / oa), (byte)(oa * 255)));
            }

            public void Fill(int x, int y, int w, int h, Color32 c) { for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Set(x + i, y + j, c); }
            public void Disc(int cx, int cy, int r, Color32 c) { for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++) if (x * x + y * y <= r * r + r) Set(cx + x, cy + y, c); }

            public void Thick(float x0, float y0, float x1, float y1, int t, Color32 c)
            {
                int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0))) + 1;
                for (int i = 0; i <= n; i++)
                {
                    float f = i / (float)n;
                    int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, f)), y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, f));
                    Fill(x - t / 2, y, t, 1, c);
                }
            }

            /// <summary>Bottom edges of bone get a shadow, top edges a highlight (only on base bone pixels).</summary>
            public void Shade(Color32 baseC, Color32 shade, Color32 hi)
            {
                var copy = (Color32[])px.Clone();
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        var c = copy[(H - 1 - y) * W + x];
                        if (!Same(c, baseC)) continue;
                        bool below = y + 1 >= H || copy[(H - 1 - (y + 1)) * W + x].a == 0;
                        bool above = y - 1 < 0 || copy[(H - 1 - (y - 1)) * W + x].a == 0;
                        if (below) Set(x, y, shade); else if (above) Set(x, y, hi);
                    }
            }

            /// <summary>1px dark outline around everything drawn so far.</summary>
            public void Outline(Color32 line)
            {
                var copy = (Color32[])px.Clone();
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        if (copy[(H - 1 - y) * W + x].a != 0) continue;
                        bool edge = false;
                        for (int dy = -1; dy <= 1 && !edge; dy++)
                            for (int dx = -1; dx <= 1 && !edge; dx++)
                            {
                                if ((dx == 0) == (dy == 0)) continue; // 4-neighbourhood
                                int nx = x + dx, ny = y + dy;
                                if (nx >= 0 && ny >= 0 && nx < W && ny < H && copy[(H - 1 - ny) * W + nx].a > 200) edge = true;
                            }
                        if (edge) Set(x, y, line);
                    }
            }

            static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

            public Sprite ToSprite(float ppu, string name)
            {
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave, name = name };
                t.SetPixels32(px);
                t.Apply();
                // pivot at the bottom centre, like the game's characters
                var s = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), ppu, 0, SpriteMeshType.FullRect);
                s.name = name;
                s.hideFlags = HideFlags.HideAndDontSave;
                return s;
            }
        }
    }
}
