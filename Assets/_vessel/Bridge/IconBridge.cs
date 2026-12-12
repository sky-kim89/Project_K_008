namespace Vessel.Bridge
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// 아이콘 키 → Sprite. 카탈로그(VesselAssets.Icons)에서 찾음.
    /// 원작 SoulIconSet.Get(key)는 SpriteManager.Instance가 장면에 있어야 해서(확인: View/SoulIconSet.cs 20~25행)
    /// 이 장면에선 못 씀 — 같은 파일(3.Textures/Icons/SoulMercenaries/)을 메뉴가 카탈로그에 직접 넣는다.
    /// </summary>
    public sealed class IconBridge
    {
        readonly Dictionary<string, Sprite> map = new Dictionary<string, Sprite>();

        public IconBridge(VesselAssets catalog)
        {
            if (catalog == null || catalog.IconKeys == null || catalog.Icons == null) return;
            int n = Mathf.Min(catalog.IconKeys.Length, catalog.Icons.Length);
            for (int i = 0; i < n; i++)
                if (!string.IsNullOrEmpty(catalog.IconKeys[i]) && catalog.Icons[i] != null) map[catalog.IconKeys[i]] = catalog.Icons[i];
        }

        public Sprite Icon(string key)
        {
            Sprite s;
            return key != null && map.TryGetValue(key, out s) ? s : null;
        }

        /// <summary>IMGUI로 Sprite 그리기(아틀라스 안 좌표 고려).</summary>
        public static void Draw(Rect r, Sprite sprite, Color tint)
        {
            if (sprite == null) return;
            Texture2D tex = sprite.texture;
            Rect tr = sprite.textureRect;
            var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(r, tex, uv);
            GUI.color = old;
        }
    }
}
