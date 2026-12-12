using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Runtime uGUI builder for the Soul Mercenaries screens.
    //
    // The look (2026-11-14): flat graphite surfaces in a few steps of depth, thin quiet borders, one small rounded
    // corner everywhere (RoundedSprite, made here). Colour is kept for meaning, not decoration:
    //   blue   TabActive  — the thing to press / what is selected
    //   gold   Accent     — gold, levels, what is worth noticing
    //   green  Good / Confirm — ready, better, yes
    //   red    Bad        — wrong, missing, harmful (not for plain 나가기 / 닫기)
    //   violet Soul       — souls
    // Depth, back to front: Inset (wells: pictures, tiles) < PaneDark < PanelBg < HeaderBg < SlotBg (rows, chips).
    public static class SoulUi
    {
        public static readonly Color PanelBg = new Color(0.086f, 0.098f, 0.122f, .98f);
        public static readonly Color PanelBorder = new Color(0.215f, 0.240f, 0.290f, 1f);
        public static readonly Color HeaderBg = new Color(0.110f, 0.125f, 0.157f, 1f);
        public static readonly Color SlotBg = new Color(0.137f, 0.155f, 0.192f, 1f);
        public static readonly Color SlotHover = new Color(0.175f, 0.198f, 0.245f, 1f);
        public static readonly Color Inset = new Color(0.058f, 0.066f, 0.082f, 1f);
        public static readonly Color SelectedBg = new Color(0.110f, 0.165f, 0.270f, 1f);
        public static readonly Color SubText = new Color(0.66f, 0.69f, 0.75f, 1f);
        public static readonly Color SectionLbl = new Color(0.56f, 0.60f, 0.67f, 1f);
        public static readonly Color TabActive = new Color(0.235f, 0.435f, 0.820f, 1f);
        public static readonly Color TabInactive = new Color(0.170f, 0.192f, 0.235f, 1f);
        public static readonly Color Confirm = new Color(0.180f, 0.520f, 0.320f, 1f);
        public static readonly Color Accent = new Color(.96f, .76f, .33f, 1f);
        public static readonly Color Good = new Color(.40f, .80f, .50f, 1f);
        public static readonly Color Bad = new Color(.92f, .37f, .35f, 1f);
        public static readonly Color Soul = new Color(.72f, .55f, 1f, 1f);
        public static readonly Color HpColor = new Color(.86f, .27f, .27f, 1f);
        public static readonly Color StaminaColor = new Color(.93f, .76f, .25f, 1f);
        public static readonly Color ManaColor = new Color(.33f, .55f, .95f, 1f);

        // The building blocks come from the pool (SoulUiPool): recycled, not made anew, each time a screen rebuilds.
        public static RectTransform Rect(string name, Transform parent)
            => (RectTransform)SoulUiPool.Take(SoulUiPool.Kind.Rect, name, parent).transform;

        public static Image Panel(string name, Transform parent, Color color, bool round = false)
        {
            var image = SoulUiPool.Take(SoulUiPool.Kind.Image, name, parent).GetComponent<Image>();
            image.color = color;
            if (round) Round(image);
            return image;
        }

        public static void Round(Image image, float corner = 1f)
        {
            image.sprite = RoundedSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = corner; // < 1 = rounder corners, > 1 = tighter (thin bars)
        }

        // The one corner of the whole UI: a white rounded square (radius 10 at the 1080 reference), sliced, tinted by
        // the Image colour. Drawn once, in code, anti-aliased.
        static Sprite rounded;
        public static Sprite RoundedSprite
        {
            get
            {
                if (rounded != null) return rounded;
                const int size = 48, radius = 10, border = 14;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "SoulRounded", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave,
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float cx = Mathf.Clamp(x + .5f, radius, size - radius), cy = Mathf.Clamp(y + .5f, radius, size - radius);
                        float distance = Mathf.Sqrt((x + .5f - cx) * (x + .5f - cx) + (y + .5f - cy) * (y + .5f - cy));
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(radius - distance + .5f) * 255));
                    }
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
                rounded.name = "SoulRounded";
                rounded.hideFlags = HideFlags.HideAndDontSave;
                return rounded;
            }
        }

        // Rounded frame: a border-colored rounded image behind an inset rounded fill.
        public static RectTransform Framed(string name, Transform parent, Color fill, Color border, float thickness = 2f)
        {
            var frame = Panel(name, parent, border, true).rectTransform;
            var inner = Panel("Fill", frame, fill, true);
            inner.raycastTarget = false;
            Stretch(inner.rectTransform, thickness);
            return frame;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, string name = "Text")
        {
            var tmp = SoulUiPool.Take(SoulUiPool.Kind.Text, name, parent).GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = ReadableSize(size);
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        // A short label as it will be shown — its translation, so a pill sized for "추천" holds "Recommandé".
        public static string Shown(string label) => LocalizationManager.Instance != null ? LocalizationManager.Instance.LocalizeText(label) : label;

        // A pill's width for its label as shown (translated), measured in the label's own font and size, plus padding.
        //   max: the room there is — past it the label shrinks (down to 12) instead of running out of the pill.
        public static float PillWidth(TMP_Text label, string text, float padding, float min = 0, float max = 9999)
        {
            float need = Mathf.Ceil(label.GetPreferredValues(Shown(text)).x) + padding;
            if (need > max)
            {
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = Mathf.Min(12, label.fontSize);
                label.enableAutoSizing = true;
            }
            return Mathf.Clamp(need, min, max);
        }

        // One line that shrinks (down to `min`) instead of wrapping.
        public static void FitLine(TMP_Text text, float min)
        {
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = min;
            text.enableAutoSizing = true;
        }

        // A mercenary's name under or beside its face: one line that shrinks no further than a phone can read (NameMin),
        // then ends in "…". Its box wants NameHeight.
        public const float NameSize = 28, NameMin = 24, NameHeight = 38;

        public static TextMeshProUGUI Name(Transform parent, string text, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, float size = NameSize)
        {
            var name = Text(parent, text, size, color, align);
            name.fontSize = size;
            FitLine(name, Mathf.Min(size, NameMin));
            name.overflowMode = TextOverflowModes.Ellipsis;
            return name;
        }

        public const float TouchSize = 80;
        public static float ReadableSize(float size) => Mathf.Max(28, size * 1.15f);

        // Expand keeps the full landscape layout visible on wide phones and tablets.
        public static void ConfigureCanvas(Canvas canvas)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        public static void Fullscreen(RectTransform rect)
        {
            Stretch(rect);
            if (rect.GetComponent<SoulSafeArea>() == null) rect.gameObject.AddComponent<SoulSafeArea>();
        }

        public static RectTransform SafeRoot(Canvas canvas)
        {
            var root = Rect("SafeArea", canvas.transform);
            Fullscreen(root);
            return root;
        }

        public static Image Icon(Transform parent, Sprite sprite, float size, string name = "Icon")
        {
            var image = SoulUiPool.Take(SoulUiPool.Kind.Image, name, parent).GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = sprite != null;
            ((RectTransform)image.transform).sizeDelta = new Vector2(size, size);
            Layout(image.gameObject, size, size);
            return image;
        }

        static readonly string[] BackLabels = { "나가기", "닫기", "아니오", "취소" };

        // Every clickable soul element: a Button that plays the game's click sound (AudioManager). It carries
        // UIClickSfx's mark, so a popup's UIClickSfx.Bind does not give it a second sound.
        public static Button Clickable(GameObject target, bool back = false)
        {
            var button = target.AddComponent<Button>();
            target.AddComponent<UIClickSfxMark>();
            var key = back ? SfxKey.UI_Click_Back : SfxKey.UI_Click;
            button.onClick.AddListener(() => AudioManager.Instance?.Play(key));
            return button;
        }

        public static Button Button(Transform parent, string label, Color color, UnityAction onClick, float size = 22, Sprite icon = null)
        {
            size = ReadableSize(size);
            var image = Panel("Button", parent, color, true);
            var button = Clickable(image.gameObject, System.Array.IndexOf(BackLabels, label) >= 0);
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1);
            colors.pressedColor = new Color(.82f, .82f, .82f, 1);
            colors.disabledColor = new Color(.45f, .45f, .5f, .6f);
            colors.fadeDuration = 0; // rebuilt disabled: no flash of the enabled colour
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            var row = Rect("Content", image.transform);
            Stretch(row, 4);
            var layout = Horizontal(row.gameObject, 6);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandHeight = false;
            if (icon != null) Icon(row, icon, size * 1.3f);
            if (!string.IsNullOrEmpty(label))
            {
                var text = Text(row, label, size / 1.15f, Color.white, TextAlignmentOptions.Center, "Label");
                text.textWrappingMode = TextWrappingModes.Normal;
            }
            Layout(button.gameObject, -1, TouchSize);
            if (parent.TryGetComponent<HorizontalLayoutGroup>(out _) && parent.TryGetComponent<LayoutElement>(out var rowSize)
                && rowSize.preferredHeight >= 0 && rowSize.preferredHeight < TouchSize)
            {
                rowSize.minHeight = rowSize.preferredHeight = TouchSize;
            }
            return button;
        }

        // A square tile: the icon on a dark ground inside a frame (items: the grade colour).
        public static RectTransform Tile(Transform parent, Sprite sprite, float size, Color frame, float pad = 5)
        {
            var box = Framed("Tile", parent, Inset, frame, 2);
            Layout(box.gameObject, size, size);
            var icon = Icon(box, sprite, size - 2 * pad);
            Stretch(icon.rectTransform, pad);
            icon.raycastTarget = false;
            return box;
        }

        // A character portrait: the 64 px animation frame scaled so the body fills the box, cut by a mask.
        public static RectTransform Portrait(Transform parent, Sprite sprite, float size, Sprite fallback = null, float zoom = 3.1f, float lift = .62f)
        {
            var box = Framed("Portrait", parent, Inset, PanelBorder, 2);
            Layout(box.gameObject, size, size);
            if (sprite == null)
            {
                var icon = Icon(box, fallback, size - 10);
                Stretch(icon.rectTransform, 5);
                return box;
            }
            var mask = Rect("Mask", box);
            Stretch(mask, 2);
            mask.gameObject.AddComponent<RectMask2D>();
            var face = Icon(mask, sprite, 10, "Face");
            face.raycastTarget = false;
            var rect = face.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
            rect.sizeDelta = new Vector2(size * zoom, size * zoom);   // the body sits low in its frame (zoom 3.1: the face)
            var body = SoulPortraits.ShapeOf(sprite);                 // height and weight: taller, shorter, stouter
            SoulPortraits.Place(rect, body, -size * lift, size);
            return box;
        }

        // A compact dropdown (TMP): picks one of the options.
        public static TMP_Dropdown Dropdown(Transform parent, IList<string> options, int value, UnityAction<int> onChange, float size = 18)
        {
            var go = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            var dropdown = go.GetComponent<TMP_Dropdown>();
            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string>(options));
            dropdown.SetValueWithoutNotify(value);
            go.GetComponent<Image>().color = TabInactive;
            size = ReadableSize(size);
            dropdown.captionText.fontSize = size;
            dropdown.captionText.color = Color.white;
            dropdown.itemText.fontSize = size;
            dropdown.itemText.color = Color.white;
            dropdown.template.GetComponent<Image>().color = PanelBg;
            var toggle = dropdown.template.GetComponentInChildren<Toggle>(true);
            if (toggle != null)
            {
                var colors = toggle.colors;
                colors.normalColor = SlotBg; colors.highlightedColor = SlotHover; colors.selectedColor = TabActive; colors.pressedColor = TabActive;
                toggle.colors = colors;
                if (toggle.graphic != null) toggle.graphic.color = Accent;
            }
            foreach (var image in go.GetComponentsInChildren<Image>(true))
                if (image.name == "Arrow")
                {
                    image.sprite = SoulIconSet.Ui("fold");
                    image.enabled = image.sprite != null;
                    image.preserveAspect = true;
                    image.color = SubText;
                }
            var scrollbar = dropdown.template.GetComponentInChildren<Scrollbar>(true);
            if (scrollbar != null) scrollbar.GetComponent<Image>().color = SlotBg;
            if (toggle != null)
            {
                var item = (RectTransform)toggle.transform;
                item.sizeDelta = new Vector2(item.sizeDelta.x, TouchSize);
            }
            dropdown.template.sizeDelta = new Vector2(dropdown.template.sizeDelta.x, TouchSize * 4);
            Layout(go, -1, TouchSize);
            dropdown.RefreshShownValue();
            dropdown.onValueChanged.AddListener(onChange);
            return dropdown;
        }

        public static void SetLabel(Button button, string label)
        {
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null) text.text = label;
        }

        // Icon + value, the basic "image first" unit of every screen. Clickable when onClick is given.
        public static RectTransform Chip(Transform parent, Sprite icon, string value, Color color, float height = 40, UnityAction onClick = null, Color? background = null)
        {
            height = Mathf.Max(56, height);
            var image = Panel("Chip", parent, background ?? SlotBg, true);
            var rect = image.rectTransform;
            var layout = Horizontal(image.gameObject, 6, 5);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(6, 10, 4, 4);
            Layout(image.gameObject, -1, height);
            Icon(rect, icon, height - 8);
            var text = Text(rect, value, height * .5f, color);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            if (onClick != null)
            {
                image.raycastTarget = true;
                var button = Clickable(image.gameObject);
                button.onClick.AddListener(onClick);
            }
            else image.raycastTarget = false;
            return rect;
        }

        // A horizontal bar: returns the fill RectTransform, whose anchorMax.x is the ratio.
        public static RectTransform Bar(Transform parent, Color fill, float height)
        {
            var back = Panel("Bar", parent, new Color(0, 0, 0, .55f));
            Round(back, 3f); // thin bars need small corners
            back.raycastTarget = false;
            Layout(back.gameObject, -1, height);
            var fillImage = Panel("Fill", back.transform, fill);
            Round(fillImage, 3f);
            fillImage.raycastTarget = false;
            var fillRect = fillImage.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            return fillRect;
        }

        public static void SetRatio(RectTransform fill, float ratio)
            => fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);

        public static readonly Color LockedHp = new Color(.42f, .42f, .46f, .95f);

        // An HP bar over the full max HP: the share wounds lock is grey at the right end.
        public static void SetHp(RectTransform fill, SoulCombatant unit)
        {
            float locked = unit is SoulMercenary hero ? hero.LockedHp : 0;
            // a barrier that would run past the end widens the bar instead: 100 HP + 100 barrier = half red, half white
            float full = Mathf.Max(1, unit.Stats.Total(StatType.MaxHp) + locked, unit.Hp + locked + Mathf.Max(0, unit.Shield));
            SetRatio(fill, unit.Hp / full);
            var back = fill.parent;
            var mark = back.Find("Locked") as RectTransform;
            if (mark == null)
            {
                var image = Panel("Locked", back, LockedHp);
                Round(image, 3f);
                image.raycastTarget = false;
                mark = image.rectTransform;
                mark.offsetMin = mark.offsetMax = Vector2.zero;
            }
            mark.gameObject.SetActive(locked > 0);
            mark.anchorMin = new Vector2(1 - Mathf.Clamp01(locked / full), 0);
            mark.anchorMax = Vector2.one;
            // the barrier in white right after the HP
            var shieldMark = back.Find("Shield") as RectTransform;
            if (shieldMark == null)
            {
                var image = Panel("Shield", back, Color.white);
                Round(image, 3f);
                image.raycastTarget = false;
                shieldMark = image.rectTransform;
                shieldMark.offsetMin = shieldMark.offsetMax = Vector2.zero;
            }
            float from = Mathf.Clamp01(unit.Hp / full), shield = Mathf.Clamp(unit.Shield / full, 0, 1 - from);
            shieldMark.gameObject.SetActive(shield > 0);
            shieldMark.anchorMin = new Vector2(from, 0);
            shieldMark.anchorMax = new Vector2(from + shield, 1);
        }

        // Icon + bar + number in one row (HP / stamina / MP).
        public static RectTransform IconBar(Transform parent, Sprite icon, Color fill, float height, out TextMeshProUGUI value, float iconSize = 18)
        {
            iconSize = Mathf.Max(32, iconSize);
            var row = Rect("IconBar", parent);
            var layout = Horizontal(row.gameObject, 6);
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandHeight = false;
            Layout(row.gameObject, -1, Mathf.Max(height, iconSize));
            Icon(row, icon, Mathf.Max(height, iconSize));
            var bar = Bar(row, fill, height);
            Layout(bar.parent.gameObject, -1, height, 1);
            value = Text(row, "", Mathf.Max(14, height * .9f), SubText, TextAlignmentOptions.MidlineRight);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            Layout(value.gameObject, 130, -1);
            return bar;
        }

        public static VerticalLayoutGroup Vertical(GameObject go, float spacing, float padding = 0, bool expandWidth = true)
        {
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = expandWidth;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static HorizontalLayoutGroup Horizontal(GameObject go, float spacing, float padding = 0)
        {
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            return layout;
        }

        public static GridLayoutGroup Grid(GameObject go, Vector2 cell, Vector2 spacing)
        {
            var grid = go.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(Mathf.Max(80, cell.x), Mathf.Max(56, cell.y));
            grid.spacing = spacing;
            return grid;
        }

        // width/height < 0 leaves that axis to the layout; flexibleWidth 1 fills the row.
        public static LayoutElement Layout(GameObject go, float width, float height, float flexibleWidth = -1)
        {
            if (!go.TryGetComponent(out LayoutElement element)) element = go.AddComponent<LayoutElement>();
            if (go.GetComponent<Button>() != null)
            {
                if (width >= 0) width = Mathf.Max(TouchSize, width);
                if (height >= 0) height = Mathf.Max(TouchSize, height);
            }
            if (height >= 0 && go.TryGetComponent<TextMeshProUGUI>(out var text)) height = Mathf.Max(height, text.fontSize * 1.25f);
            if (width >= 0) { element.preferredWidth = width; element.minWidth = width; }
            if (height >= 0) { element.preferredHeight = height; element.minHeight = height; }
            if (flexibleWidth >= 0) element.flexibleWidth = flexibleWidth;
            return element;
        }

        public static RectTransform Row(Transform parent, float height, float spacing = 8)
        {
            var row = Rect("Row", parent);
            var layout = Horizontal(row.gameObject, spacing);
            layout.childAlignment = TextAnchor.MiddleLeft;
            // fixed height: a force-expanding row would otherwise report itself flexible and soak up spare space
            Layout(row.gameObject, -1, Mathf.Max(44, height)).flexibleHeight = 0;
            return row;
        }

        // Rows that wrap: a grid whose cells size to content is awkward in uGUI, so flowing chips use fixed cells.
        public static RectTransform Flow(Transform parent, Vector2 cell, float spacing = 6)
        {
            var flow = Rect("Flow", parent);
            Grid(flow.gameObject, cell, new Vector2(spacing, spacing)); // the parent layout reads its preferred height
            return flow;
        }

        // Vertical scroll list; returns the content that children should be added to.
        public static RectTransform Scroll(Transform parent, out ScrollRect scroll)
        {
            var root = Rect("Scroll", parent);
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = Rect("Viewport", root);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0); // receives drag/scroll
            var content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            Vertical(content.gameObject, 10, 6);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        public static void Stretch(RectTransform rect, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        public static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        // Everything under it goes back to the pool (what the pool did not make is destroyed, as before).
        public static void Clear(Transform parent) => SoulUiPool.ReleaseChildren(parent);

        public static Canvas OverlayCanvas(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            ConfigureCanvas(canvas);
            return canvas;
        }

        public static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);
        public static string Colored(string text, Color color) => $"<color=#{Hex(color)}>{text}</color>";
    }

    // Screen.safeArea can change after launch (rotation, cutouts, system navigation).
    sealed class SoulSafeArea : MonoBehaviour
    {
        Rect applied;
        Vector2 screen;
        void OnEnable() => Apply();
        void Update()
        {
            if (applied != Screen.safeArea || screen != new Vector2(Screen.width, Screen.height)) Apply();
        }
        void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            applied = Screen.safeArea;
            screen = new Vector2(Screen.width, Screen.height);
            var rect = (RectTransform)transform;
            rect.anchorMin = applied.min / screen;
            rect.anchorMax = applied.max / screen;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
