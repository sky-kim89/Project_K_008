using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Explored-map texture (1 px per cell) with live markers. Used by the always-on HUD minimap and the
    // full map popup; the owner decides what a click means (camera jump or move order).
    // cellPixels 0 fits the whole map; above 0 shows a window around the camera at that many px per cell.
    public sealed class SoulMinimap : MonoBehaviour, IPointerClickHandler
    {
        static readonly Color Unknown = new Color(.03f, .035f, .06f, 1f);
        static readonly Color Floor = new Color(.45f, .34f, .22f, 1f);
        static readonly Color Wall = new Color(.22f, .22f, .24f, 1f);
        static readonly Color ExitColor = new Color(1f, .82f, .3f, 1f);
        static readonly Color LavaColor = new Color(.95f, .38f, .1f, 1f);
        static readonly Color DoorColor = new Color(.62f, .42f, .2f, 1f);

        public Action<Vector2Int> OnCellClicked;

        SoulGameplayController controller;
        SoulWorldView world;
        RawImage image;
        Texture2D texture;
        RectTransform markers;
        readonly List<Image> pool = new List<Image>();
        RectTransform view;
        int revision = -1, logged;
        bool exitShown;
        Color32[] pixels;
        float markerScale = 1, cellPixels;
        Rect window; // shown map area (map coords, y down)
        SoulDungeonSession painted; // whose exploration the texture holds: each party (and floor) its own

        public static SoulMinimap Create(Transform parent, SoulGameplayController controller, SoulWorldView world, float markerScale = 1, float cellPixels = 0)
        {
            var rect = SoulUi.Rect("Minimap", parent);
            SoulUi.Stretch(rect);
            var minimap = rect.gameObject.AddComponent<SoulMinimap>();
            minimap.controller = controller;
            minimap.world = world;
            minimap.markerScale = markerScale;
            minimap.cellPixels = cellPixels;
            minimap.Build();
            return minimap;
        }

        // Another party (or floor) on screen: the pooled map popup keeps its minimap, so it starts over for it.
        public void Bind(SoulGameplayController controller, SoulWorldView world)
        {
            this.controller = controller;
            this.world = world;
        }

        void Reset(SoulDungeonSession session)
        {
            painted = session;
            pixels = null;
            logged = 0;
            revision = -1;
            var map = session.Map;
            if (texture == null || texture.width != map.Width || texture.height != map.Height)
            {
                if (texture != null) Destroy(texture);
                texture = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                image.texture = texture;
            }
            window = new Rect(0, 0, map.Width, map.Height);
            image.uvRect = new Rect(0, 0, 1, 1);
            var aspect = image.GetComponent<AspectRatioFitter>();
            if (aspect != null) aspect.aspectRatio = map.Width / (float)map.Height;
        }

        void Build()
        {
            var map = controller.Session.Map;
            texture = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            window = new Rect(0, 0, map.Width, map.Height);
            var fitter = SoulUi.Rect("Fit", transform);
            SoulUi.Stretch(fitter, 4);
            if (cellPixels > 0) fitter.gameObject.AddComponent<RectMask2D>(); // markers past the window edge
            else
            {
                var aspect = fitter.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                aspect.aspectRatio = map.Width / (float)map.Height;
            }
            image = fitter.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            markers = SoulUi.Rect("Markers", fitter);
            SoulUi.Stretch(markers);
            // camera view: four thin edges (an Outline effect would fill the whole quad)
            view = SoulUi.Rect("View", markers);
            foreach (var edge in new[] { (Vector2.zero, new Vector2(1, 0)), (new Vector2(0, 1), Vector2.one), (Vector2.zero, new Vector2(0, 1)), (new Vector2(1, 0), Vector2.one) })
            {
                var line = SoulUi.Panel("Edge", view, new Color(1, 1, 1, .85f));
                line.raycastTarget = false;
                line.rectTransform.anchorMin = edge.Item1;
                line.rectTransform.anchorMax = edge.Item2;
                line.rectTransform.sizeDelta = new Vector2(2, 2);
            }
        }

        void OnDestroy() { if (texture != null) Destroy(texture); }

        void Update()
        {
            var session = controller != null ? controller.Session : null;
            if (session == null) return;
            if (session != painted) Reset(session);
            if (revision != session.ExploreRevision || exitShown != session.ExitKnown) Paint(session);
            var size = ((RectTransform)image.transform).rect.size;
            var map = session.Map;
            if (size.x <= 0 || size.y <= 0) return;
            if (cellPixels > 0) Frame(map, size);
            int used = 0;
            // plain monsters are red dots; everything else is its own icon (drawn later = on top)
            if (!session.Wave && !session.Duel)
                foreach (var exit in session.Exits)
                    if (session.IsExitKnown(exit)) Marker(ref used, map.Center(exit), SoulIconSet.Ui("exit"), Color.white, 20, size);
            foreach (var thing in session.Interactables)
                if (!thing.Used && session.Knows(thing)) Marker(ref used, thing.Position, SoulSprites.Object(thing.Kind), Color.white, 16, size);
            foreach (var stage in session.HiddenStages)
                if (session.Knows(stage)) Marker(ref used, stage.Rect.center, SoulIconSet.Category(SoulPatternCategory.Encounter), stage.Found ? new Color(1, 1, 1, .55f) : Color.white, 20, size);
            foreach (var chest in session.Chests)
                if (!chest.Opened && session.Knows(chest)) Marker(ref used, chest.Position, SoulIconSet.Ui("vault"), Color.white, 16, size);
            foreach (var monster in session.Monsters)
                if (monster.Alive && !monster.Data.Guardian && session.Knows(monster)) Marker(ref used, monster.Position, null, SoulUi.Bad, 7, size);
            foreach (var monster in session.Monsters)
                if (monster.Alive && monster.Data.Guardian && session.Knows(monster)) // guardians show through the fog for a pathfinder
                    Marker(ref used, monster.Position, SoulIconSet.Ui("kills"), Color.white, 24, size);
            var selected = controller.SelectedMercenary;
            foreach (var hero in session.Mercenaries)
                if (hero.Alive && hero != selected) Marker(ref used, hero.Position, SoulIconSet.Job(hero.Job) ?? SoulIconSet.Ui("dot_hero"), Color.white, 18, size);
            if (selected != null && selected.Alive && session.Mercenaries.Contains(selected))
                Marker(ref used, selected.Position, SoulIconSet.Job(selected.Job) ?? SoulIconSet.Ui("dot_hero"), Color.white, 24, size);
            for (int i = used; i < pool.Count; i++) pool[i].enabled = false;

            if (world != null)
            {
                var rect = world.ViewRect; // map coords, y down
                view.anchorMin = view.anchorMax = Vector2.zero;
                view.pivot = new Vector2(0, 1);
                view.anchoredPosition = ToLocal(rect.min, size);
                view.sizeDelta = new Vector2(rect.width / window.width * size.x, rect.height / window.height * size.y);
                view.SetAsLastSibling();
            }
        }

        // Window around the camera centre, kept inside the map; a map smaller than the window is zoomed up to fill it.
        void Frame(SoulMap map, Vector2 size)
        {
            float scale = Mathf.Max(cellPixels, size.x / map.Width, size.y / map.Height);
            float width = size.x / scale, height = size.y / scale;
            var center = world != null ? world.ViewRect.center : new Vector2(map.Width / 2f, map.Height / 2f);
            window = new Rect(Mathf.Clamp(center.x - width / 2, 0, map.Width - width), Mathf.Clamp(center.y - height / 2, 0, map.Height - height), width, height);
            image.uvRect = new Rect(window.xMin / map.Width, 1 - window.yMax / map.Height, width / map.Width, height / map.Height);
        }

        Vector2 ToLocal(Vector2 position, Vector2 size) =>
            new Vector2((position.x - window.xMin) / window.width * size.x, (1 - (position.y - window.yMin) / window.height) * size.y);

        // icon null: a round dot of that colour
        void Marker(ref int used, Vector2 position, Sprite icon, Color color, float pixels, Vector2 size)
        {
            if (used >= pool.Count)
            {
                var dot = SoulUi.Panel("Dot", markers, Color.white, true);
                dot.raycastTarget = false;
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.zero;
                dot.preserveAspect = false; // (pooled images keep old settings) false = a dot
                pool.Add(dot);
            }
            var marker = pool[used++];
            marker.enabled = true;
            if (icon != null && marker.sprite != icon) { marker.sprite = icon; marker.type = Image.Type.Simple; marker.preserveAspect = true; }
            else if (icon == null && marker.preserveAspect) { marker.sprite = null; marker.preserveAspect = false; SoulUi.Round(marker); }
            marker.color = color;
            marker.rectTransform.sizeDelta = Vector2.one * pixels * markerScale;
            marker.rectTransform.anchoredPosition = ToLocal(position, size);
        }

        // First call paints everything unknown; later calls only the tiles explored since (append-only log).
        void Paint(SoulDungeonSession session)
        {
            revision = session.ExploreRevision;
            exitShown = session.ExitKnown;
            var map = session.Map;
            if (pixels == null)
            {
                pixels = new Color32[map.Width * map.Height];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Unknown;
            }
            var log = session.ExploreLog;
            for (; logged < log.Count; logged++) PaintCell(session, new Vector2Int(log[logged] % map.Width, log[logged] / map.Width));
            foreach (var exit in session.Exits) PaintCell(session, exit);
            texture.SetPixels32(pixels);
            texture.Apply();
        }

        void PaintCell(SoulDungeonSession session, Vector2Int cell)
        {
            var map = session.Map;
            var tile = map.Tile(cell);
            Color color = session.IsExit(cell) && session.IsExitKnown(cell) && !session.Duel ? ExitColor
                : !session.IsExplored(cell) ? Unknown
                : tile == SoulTile.Lava ? LavaColor
                : tile == SoulTile.HiddenDoor ? (map.IsDiscovered(cell) ? DoorColor : Wall)
                : map.Open(cell) ? Floor : Wall;
            pixels[(map.Height - 1 - cell.y) * map.Width + cell.x] = color; // texture rows go bottom-up
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            var rect = (RectTransform)image.transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out var local)) return;
            var size = rect.rect.size;
            var map = controller.Session.Map;
            float u = (local.x - rect.rect.xMin) / size.x, v = (local.y - rect.rect.yMin) / size.y;
            if (u < 0 || u > 1 || v < 0 || v > 1) return;
            OnCellClicked?.Invoke(new Vector2Int(Mathf.Clamp((int)(window.xMin + u * window.width), 0, map.Width - 1), Mathf.Clamp((int)(window.yMin + (1 - v) * window.height), 0, map.Height - 1)));
        }
    }
}
