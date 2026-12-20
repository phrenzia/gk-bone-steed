using System.Text;
using UnityEngine;

namespace GKBoneSteed
{
    /// <summary>Development aid: logs how the player is built (transforms, sprite renderers, sorting, zone).</summary>
    public static class Probe
    {
        public static void DumpPlayer()
        {
            var p = MainGame.me?.player;
            if (p == null) { Plugin.Log.LogInfo("Probe: no player"); return; }
            var sb = new StringBuilder("Probe: player '" + p.name + "' pos=" + p.transform.position + " scale=" + p.transform.lossyScale
                + " zone=" + p.GetMyWorldZoneId() + "\n");
            Walk(p.transform, 0, sb);
            var cam = MainGame.me.world_cam;
            if (cam != null) sb.Append("world_cam ortho=" + cam.orthographicSize + " pixelH=" + cam.pixelHeight + "\n");
            sb.Append("screen ").Append(Screen.width).Append("x").Append(Screen.height).Append('\n');
            try
            {
                var tb = GUIElements.me.hud.toolbar.keyboard;
                sb.Append("toolbar active=").Append(tb.gameObject.activeInHierarchy).Append(" screenRect=").Append(Hud.ScreenRectOf(tb.transform)).Append('\n');
            }
            catch (System.Exception e) { sb.Append("toolbar: " + e.Message + "\n"); }
            Plugin.Log.LogInfo(sb.ToString());
        }

        static void Walk(Transform t, int depth, StringBuilder sb)
        {
            if (depth > 6) return;
            sb.Append(new string(' ', depth * 2)).Append(t.name).Append(" active=").Append(t.gameObject.activeSelf)
              .Append(" lp=").Append(t.localPosition.ToString("F2")).Append(" ls=").Append(t.localScale.ToString("F2"));
            var sr = t.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sb.Append(" [SR sprite=").Append(sr.sprite ? sr.sprite.name : "null");
                if (sr.sprite) sb.Append(" ppu=").Append(sr.sprite.pixelsPerUnit).Append(" rect=").Append(sr.sprite.rect).Append(" pivot=").Append(sr.sprite.pivot);
                sb.Append(" layer=").Append(sr.sortingLayerName).Append(" order=").Append(sr.sortingOrder).Append(" flipX=").Append(sr.flipX)
                  .Append(" mat=").Append(sr.sharedMaterial ? sr.sharedMaterial.name : "null").Append(" bounds=").Append(sr.bounds.size).Append("]");
            }
            if (t.GetComponent<Animator>() != null) sb.Append(" [Animator]");
            sb.Append('\n');
            for (int i = 0; i < t.childCount; i++) Walk(t.GetChild(i), depth + 1, sb);
        }
    }
}
