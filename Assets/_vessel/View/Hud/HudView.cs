namespace Vessel.View
{
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Meta;
    using Vessel.Core.Sim;
    using Vessel.Core.Skills;

    /// <summary>
    /// S06 게임 중 HUD (기획서 12.3) — M7b: 원작 HUD 방식(uGUI, 코드 조립, 원작 아이콘·색·둥근 판)으로.
    /// 위 전체 경험치 막대(레벨업 때 번쩍) · 왼쪽 위 [레벨 아이콘] Lv · 영혼 칸(영혼 아이콘 + Lv, 테두리 = 영혼 색) ·
    /// 가운데 타이머(정예·보스 30초 전 금색 깜빡임) + 다음 사건 · 오른쪽 위 [처치 아이콘] 처치 · [혼불 아이콘] 이번 판 혼불 ·
    /// 캐릭터 아래 체력 막대 · 30% 아래 붉은 테 · 왼쪽 아래 액티브 칸(아이콘 + 단계 점 A 파랑/B 주황 + 재사용 그늘 + 완성 반짝 + 합성 2색 테) ·
    /// 그 위 재능·패시브 작은 칸 + 단계 숫자 · 오른쪽 아래 구르기·필살기(준비되면 맥동) · 가운데 위 보스 막대 · 화면 밖 화살표 ·
    /// 가운데 알림 한 줄 · 머리 위 보상 글자(S10) · 판 끝 글자.
    /// **판을 열 때 한 번 다 지어 두고** 매 프레임은 값이 바뀐 것만 고침(글자는 숫자가 바뀔 때만 새로 — 프레임마다 문자열을 안 만듦).
    /// 카드로 얻거나 강화한 칸은 0.5초 커졌다 돌아옴(Pulse). 로직 없음 — 코어 값을 그리기만.
    /// </summary>
    public sealed class HudView
    {
        const float PulseTime = 0.5f, SlotSize = 76f, SlotGap = 16f, SmallSize = 42f;
        const int ArrowMax = 8, ToastMax = 6;

        sealed class SlotView
        {
            public RectTransform Rect, Cool;
            public Image Frame, Icon, FuseBand, Spark;
            public Image[] Pips;
            public TextMeshProUGUI Tag;
            public SkillDef Def;
            public int Level = -1;
            public Branch Branch;
            public float Pulse, CoolShown = -1f;
            public bool NoPips;
        }

        sealed class SmallView
        {
            public RectTransform Rect;
            public Image Icon, Fill;
            public TextMeshProUGUI Level;
            public object Def;
            public int Lv = -1;
            public float Pulse;
        }

        sealed class Arrow
        {
            public RectTransform Rect;
            public TextMeshProUGUI Head, Label;
        }

        public int BossId;               // BossSpawned 사건이 넣음(M6). 0 = 없음
        public bool KeyHints = true;

        readonly RectTransform root;
        readonly Canvas canvas;
        readonly IconBridge icons;

        RectTransform xpFill, hpBar, hpFill, bossRoot, bossFill, noticeRoot, endRoot, soulRow;
        Image xpFlashImage, levelIcon;
        TextMeshProUGUI levelText, timerText, nextText, killText, emberText, boostText, hintText, equipText, bossName, bossUnder, noticeText, endText, ultKey, dodgeLabel;
        readonly Image[] vignette = new Image[4];
        readonly SlotView[] slots = new SlotView[Balance.MaxSlots];
        SlotView ult;
        Image dodgeCool, ultReady;
        readonly SmallView[] talentViews = new SmallView[Balance.MaxTalents];
        readonly SmallView[] passiveViews = new SmallView[Balance.MaxPassives];
        readonly SmallView[] soulViews = new SmallView[Balance.MaxSouls];
        readonly Arrow[] arrows = new Arrow[ArrowMax];
        readonly TextMeshProUGUI[] toasts = new TextMeshProUGUI[ToastMax];
        readonly Vector3[] toastPos = new Vector3[ToastMax];
        readonly float[] toastAge = new float[ToastMax];
        int toastCount;

        float xpFlash, soulPulse, noticeLeft;
        int shownLevel = -1, shownKills = -1, shownEmbers = -1, shownSec = -1, shownNextLeft = -2, shownBossLeft = -2, shownEnrage = -1, shownBoost = -1;
        int shownEquip = -3, shownDodgeSlot = -3;
        bool shownWarn, shownAuto, shownBoss;
        string shownEnd;

        public HudView(RectTransform layer, IconBridge iconBridge)
        {
            icons = iconBridge;
            root = VUi.Rect(layer, "Hud");
            VUi.Stretch(root);
            canvas = layer.GetComponentInParent<Canvas>();
            Build();
        }

        Sprite Icon(string key) { return icons != null ? icons.Icon(key) : null; }

        public void PulseSlot(int slot)
        {
            if (slot == RunState.UltimateSlot) { if (ult != null) ult.Pulse = PulseTime; }
            else if (slot >= 0 && slot < slots.Length && slots[slot] != null) slots[slot].Pulse = PulseTime;
        }

        public void PulseTalent(RunState s, TalentDef d) { for (int i = 0; i < s.TalentCount && i < talentViews.Length; i++) if (s.Talents[i].Def == d) talentViews[i].Pulse = PulseTime; }
        public void PulsePassive(RunState s, PassiveDef d) { for (int i = 0; i < s.PassiveCount && i < passiveViews.Length; i++) if (s.Passives[i].Def == d) passiveViews[i].Pulse = PulseTime; }
        public void FlashXp() { xpFlash = 0.4f; }
        public void PulseSouls() { soulPulse = PulseTime; }

        public void Notice(string text)
        {
            noticeText.text = text;
            noticeLeft = 2f;
            noticeRoot.gameObject.SetActive(true);
        }

        public void Toast(Vector3 world, string text)
        {
            if (toastCount >= ToastMax) return;
            toasts[toastCount].text = text;
            toasts[toastCount].gameObject.SetActive(true);
            toastPos[toastCount] = world;
            toastAge[toastCount] = 0f;
            toastCount++;
        }

        public void Destroy()
        {
            if (root != null) SoulUiPool.Release(root.gameObject); // 원작 풀로 돌려줌(아래 조각까지)
        }

        public void SetVisible(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }

        // ------------------------------------------------------------------ 짓기 (판을 열 때 한 번)

        static RectTransform At(RectTransform rt, Vector2 anchor, float x, float y, float w, float h) { return VUi.Edge(rt, anchor, new Vector2(x, y), new Vector2(w, h)); }

        void Build()
        {
            Vector2 TL = new Vector2(0f, 1f), TR = new Vector2(1f, 1f), TC = new Vector2(0.5f, 1f), BL = Vector2.zero, BR = new Vector2(1f, 0f), C = new Vector2(0.5f, 0.5f);

            // 30% 아래 붉은 테 (기획서 12.6) — 맨 뒤
            // 위 · 왼쪽 · 아래 · 오른쪽
            Vector2[] vMin = { new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(1f, 0f) };
            Vector2[] vMax = { new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(1f, 1f) };
            Vector2[] vPivot = { new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0f), new Vector2(1f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                vignette[i] = VUi.Panel(root, new Color(0.9f, 0.1f, 0.1f, 0f), false, "LowHp");
                var rt = vignette[i].rectTransform;
                rt.anchorMin = vMin[i];
                rt.anchorMax = vMax[i];
                rt.pivot = vPivot[i];
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = i == 0 || i == 2 ? new Vector2(0f, 22f) : new Vector2(22f, 0f);
                vignette[i].gameObject.SetActive(false);
            }

            // 위 전체: 경험치 막대
            var xpBack = VUi.Panel(root, new Color(0f, 0f, 0f, 0.6f), false, "Xp");
            var xr = xpBack.rectTransform;
            xr.anchorMin = new Vector2(0f, 1f); xr.anchorMax = new Vector2(1f, 1f); xr.pivot = new Vector2(0.5f, 1f);
            xr.anchoredPosition = Vector2.zero; xr.sizeDelta = new Vector2(0f, 14f);
            var xf = VUi.Panel(xpBack.transform, new Color(0.35f, 0.9f, 1f), false, "Fill");
            xpFill = xf.rectTransform;
            xpFill.anchorMin = Vector2.zero; xpFill.anchorMax = new Vector2(0f, 1f); xpFill.offsetMin = xpFill.offsetMax = Vector2.zero;
            xpFlashImage = VUi.Panel(xpBack.transform, new Color(1f, 1f, 0.8f, 0f), false, "Flash");
            VUi.Stretch(xpFlashImage.rectTransform);

            // 왼쪽 위: 레벨 칩
            var lv = VUi.Framed(root, VUi.PanelBg, VUi.Border, 2f, "Level");
            At(lv, TL, 16f, 24f, 150f, 46f);
            levelIcon = VUi.Icon(lv, Icon("ui:level"));
            VUi.Place(levelIcon.rectTransform, 8f, 5f, 36f, 36f);
            levelText = VUi.Line(lv, "Lv.1", 26f, VUi.Gold, TextAlignmentOptions.MidlineLeft);
            levelText.fontStyle = FontStyles.Bold;
            VUi.Place(levelText.rectTransform, 50f, 0f, 96f, 46f);

            // 왼쪽 위 아래: 영혼 칸
            soulRow = VUi.Rect(root, "Souls");
            At(soulRow, TL, 16f, 80f, 5f * 64f, 60f);
            for (int i = 0; i < soulViews.Length; i++)
            {
                var v = new SmallView();
                var frame = VUi.Framed(soulRow, VUi.Inset, VUi.Border, 2f, "Soul");
                VUi.Place(frame, i * 64f, 0f, 56f, 56f);
                v.Rect = frame;
                v.Fill = frame.GetComponent<Image>();
                v.Icon = VUi.Icon(frame, null);
                VUi.Stretch(v.Icon.rectTransform, 5f);
                v.Level = VUi.Line(frame, "", 15f, Color.white, TextAlignmentOptions.BottomLeft);
                VUi.Place(v.Level.rectTransform, 4f, 34f, 50f, 20f);
                soulViews[i] = v;
            }

            // 가운데 위: 타이머 + 다음 사건
            var timerBack = VUi.Panel(root, new Color(0f, 0f, 0f, 0.35f), true, "TimerBack");
            At(timerBack.rectTransform, TC, 0f, 22f, 180f, 52f);
            timerText = VUi.Line(timerBack.transform, "00:00", 40f, Color.white, TextAlignmentOptions.Center);
            timerText.fontStyle = FontStyles.Bold;
            VUi.Stretch(timerText.rectTransform);
            nextText = VUi.Line(root, "", 20f, VUi.Gold, TextAlignmentOptions.Center);
            At(nextText.rectTransform, TC, 0f, 78f, 520f, 28f);

            // 오른쪽 위: 처치 · 혼불
            killText = Chip(TR, 16f, 24f, "ui:kills", Color.white);
            emberText = Chip(TR, 16f, 76f, "ui:soul", VUi.Ember);
            boostText = VUi.Line(root, "", 18f, VUi.Gold, TextAlignmentOptions.MidlineRight);
            At(boostText.rectTransform, TR, 16f, 128f, 320f, 26f);

            // 보스 막대 (M6)
            bossRoot = VUi.Rect(root, "Boss");
            At(bossRoot, TC, 0f, 112f, 840f, 80f);
            bossName = VUi.Line(bossRoot, "", 24f, Color.white, TextAlignmentOptions.Center);
            bossName.fontStyle = FontStyles.Bold;
            VUi.Place(bossName.rectTransform, 0f, 0f, 840f, 30f);
            var bossFrame = VUi.Framed(bossRoot, new Color(0f, 0f, 0f, 0.7f), new Color(1f, 1f, 1f, 0.55f), 2f, "Frame");
            VUi.Place(bossFrame, 0f, 32f, 840f, 22f);
            var bf = VUi.Panel(bossFrame, VUi.Hp, true, "Fill");
            SoulUi.Round(bf, 3f);
            bossFill = bf.rectTransform;
            bossFill.anchorMin = Vector2.zero; bossFill.anchorMax = Vector2.one; bossFill.offsetMin = new Vector2(3f, 3f); bossFill.offsetMax = new Vector2(-3f, -3f);
            bossUnder = VUi.Line(bossRoot, "", 18f, VUi.Sub, TextAlignmentOptions.Center);
            VUi.Place(bossUnder.rectTransform, 0f, 56f, 840f, 24f);
            bossRoot.gameObject.SetActive(false);

            // 왼쪽 아래: 액티브 칸
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = MakeSlot(BL, 20f + i * (SlotSize + SlotGap), 54f, "Slot");
            }
            // 그 위: 재능 · 패시브
            for (int i = 0; i < talentViews.Length; i++) talentViews[i] = MakeSmall(BL, 20f + i * (SmallSize + 6f), 54f + SlotSize + 34f, new Color(0.16f, 0.12f, 0.24f, 0.92f));
            for (int i = 0; i < passiveViews.Length; i++) passiveViews[i] = MakeSmall(BL, 0f, 54f + SlotSize + 34f, new Color(0.1f, 0.14f, 0.2f, 0.92f));
            equipText = VUi.Line(root, "", 20f, Color.white, TextAlignmentOptions.MidlineLeft);
            At(equipText.rectTransform, BL, 20f, 54f + SlotSize + 34f + SmallSize + 10f, 800f, 28f);

            // 오른쪽 아래: 구르기 · 필살기
            var dodge = VUi.Framed(root, VUi.PaneDark, VUi.Border, 2f, "Dodge");
            At(dodge, BR, 20f + SlotSize + SlotGap, 54f, SlotSize, SlotSize);
            var di = VUi.Icon(dodge, Icon("ui:leap"));
            VUi.Place(di.rectTransform, 12f, 6f, SlotSize - 24f, SlotSize - 24f);
            dodgeLabel = VUi.Line(dodge, "Space", 16f, VUi.Sub, TextAlignmentOptions.Bottom);
            VUi.Place(dodgeLabel.rectTransform, 0f, SlotSize - 24f, SlotSize, 22f);
            dodgeCool = VUi.Panel(dodge, new Color(0f, 0f, 0f, 0.55f), false, "Cool");
            var dcr = dodgeCool.rectTransform;
            dcr.anchorMin = new Vector2(0f, 1f); dcr.anchorMax = Vector2.one; dcr.offsetMin = dcr.offsetMax = Vector2.zero;
            dodgeCool.gameObject.SetActive(false);
            ult = MakeSlot(BR, 20f, 54f, "Ultimate");
            ult.NoPips = true;
            ultReady = VUi.Panel(ult.Rect, new Color(0f, 0f, 0f, 0f), true, "Ready");
            VUi.Stretch(ultReady.rectTransform, -4f);
            ultReady.transform.SetAsFirstSibling();
            ultKey = VUi.Line(root, "Q / RB", 16f, VUi.Sub, TextAlignmentOptions.Center);
            At(ultKey.rectTransform, BR, 20f - 20f, 28f, SlotSize + 40f, 22f);

            hintText = VUi.Line(root, "WASD 이동 · Space 구르기 · Q 필살기 · Esc 일시정지", 17f, new Color(1f, 1f, 1f, 0.45f), TextAlignmentOptions.MidlineRight);
            At(hintText.rectTransform, BR, 20f + 2f * (SlotSize + SlotGap) + 10f, 6f, 640f, 24f);

            // 캐릭터 아래 체력 막대 (화면 좌표로 매 프레임 옮김)
            var hpBack = VUi.Panel(root, new Color(0f, 0f, 0f, 0.7f), true, "PlayerHp");
            SoulUi.Round(hpBack, 3f);
            hpBar = hpBack.rectTransform;
            hpBar.anchorMin = hpBar.anchorMax = Vector2.zero;
            hpBar.pivot = new Vector2(0.5f, 1f);
            hpBar.sizeDelta = new Vector2(76f, 10f);
            var hpf = VUi.Panel(hpBack.transform, new Color(0.45f, 1f, 0.45f), true, "Fill");
            SoulUi.Round(hpf, 3f);
            hpFill = hpf.rectTransform;
            hpFill.anchorMin = Vector2.zero; hpFill.anchorMax = Vector2.one; hpFill.offsetMin = new Vector2(1.5f, 1.5f); hpFill.offsetMax = new Vector2(-1.5f, -1.5f);

            // 화면 밖 화살표
            for (int i = 0; i < ArrowMax; i++)
            {
                var a = new Arrow { Rect = VUi.Rect(root, "Arrow") };
                a.Rect.anchorMin = a.Rect.anchorMax = Vector2.zero;
                a.Rect.pivot = new Vector2(0.5f, 0.5f);
                a.Rect.sizeDelta = new Vector2(90f, 60f);
                a.Head = VUi.Text(a.Rect, "→", 34f, Color.white, TextAlignmentOptions.Center);
                a.Head.fontStyle = FontStyles.Bold;
                VUi.PlaceCentered(a.Head.rectTransform, 45f, 18f, 44f, 40f);
                a.Label = VUi.Line(a.Rect, "", 15f, Color.white, TextAlignmentOptions.Center);
                VUi.Place(a.Label.rectTransform, 0f, 38f, 90f, 22f);
                a.Rect.gameObject.SetActive(false);
                arrows[i] = a;
            }

            // 머리 위 보상 글자 (S10)
            for (int i = 0; i < ToastMax; i++)
            {
                toasts[i] = VUi.Line(root, "", 24f, new Color(1f, 0.88f, 0.54f), TextAlignmentOptions.Center);
                toasts[i].fontStyle = FontStyles.Bold;
                var rt = toasts[i].rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(320f, 34f);
                toasts[i].gameObject.SetActive(false);
            }

            // 가운데 알림 한 줄 (2초)
            var nb = VUi.Panel(root, new Color(0.02f, 0.03f, 0.06f, 0.72f), true, "Notice");
            noticeRoot = nb.rectTransform;
            At(noticeRoot, TC, 0f, 200f, 760f, 56f);
            noticeText = VUi.Line(nb.transform, "", 30f, Color.white, TextAlignmentOptions.Center);
            noticeText.fontStyle = FontStyles.Bold;
            VUi.Stretch(noticeText.rectTransform);
            noticeRoot.gameObject.SetActive(false);

            // 판 끝 글자
            var er = VUi.Rect(root, "End");
            VUi.Stretch(er);
            endRoot = er;
            VUi.Dim(er, 0.35f);
            endText = VUi.Line(er, "", 64f, Color.white, TextAlignmentOptions.Center);
            endText.fontStyle = FontStyles.Bold;
            At(endText.rectTransform, C, 0f, 40f, 1400f, 100f);
            endRoot.gameObject.SetActive(false);
        }

        TextMeshProUGUI Chip(Vector2 anchor, float x, float y, string icon, Color color)
        {
            var chip = VUi.Framed(root, VUi.PanelBg, VUi.Border, 2f, "Chip");
            At(chip, anchor, x, y, 210f, 46f);
            var ic = VUi.Icon(chip, Icon(icon));
            VUi.Place(ic.rectTransform, 8f, 5f, 36f, 36f);
            var t = VUi.Line(chip, "", 24f, color, TextAlignmentOptions.MidlineRight);
            VUi.Place(t.rectTransform, 48f, 0f, 150f, 46f);
            return t;
        }

        SlotView MakeSlot(Vector2 anchor, float x, float y, string name)
        {
            var v = new SlotView();
            v.Rect = VUi.Framed(root, VUi.PaneDark, VUi.Border, 2f, name);
            At(v.Rect, anchor, x, y, SlotSize, SlotSize);
            // 크기 맥동이 가운데에서 되게 pivot 가운데(위치는 그대로)
            Vector2 at = v.Rect.anchoredPosition;
            v.Rect.pivot = new Vector2(0.5f, 0.5f);
            v.Rect.anchoredPosition = at + new Vector2(anchor.x > 0.5f ? -SlotSize * 0.5f : SlotSize * 0.5f, anchor.y > 0.5f ? -SlotSize * 0.5f : SlotSize * 0.5f);
            v.Frame = v.Rect.GetComponent<Image>();
            v.Icon = VUi.Icon(v.Rect, null);
            VUi.Stretch(v.Icon.rectTransform, 6f);
            var cool = VUi.Panel(v.Rect, new Color(0f, 0f, 0f, 0.55f), false, "Cool");
            v.Cool = cool.rectTransform;
            v.Cool.anchorMin = new Vector2(0f, 1f); v.Cool.anchorMax = Vector2.one; v.Cool.offsetMin = v.Cool.offsetMax = Vector2.zero;
            v.Cool.gameObject.SetActive(false);
            v.FuseBand = VUi.Panel(v.Rect, SkillFxView.FusionBand, false, "Fusion");
            VUi.Place(v.FuseBand.rectTransform, 2f, SlotSize - 7f, SlotSize * 0.5f, 5f);
            v.FuseBand.gameObject.SetActive(false);
            v.Spark = VUi.Panel(v.Rect, new Color(1f, 1f, 1f, 0f), true, "Spark");
            VUi.Stretch(v.Spark.rectTransform, -3f);
            v.Spark.transform.SetAsFirstSibling();
            v.Pips = new Image[Balance.MaxSkillLevel];
            for (int k = 0; k < v.Pips.Length; k++)
            {
                var dot = VUi.Panel(v.Rect, VUi.PipOff, true, "Pip");
                SoulUi.Round(dot, 0.5f);
                VUi.Place(dot.rectTransform, 4f + k * 14.5f, SlotSize + 6f, 10f, 10f);
                v.Pips[k] = dot;
            }
            v.Tag = VUi.Line(v.Rect, "", 16f, VUi.Gold, TextAlignmentOptions.Bottom);
            VUi.Place(v.Tag.rectTransform, -20f, -26f, SlotSize + 40f, 24f);
            v.Rect.gameObject.SetActive(false);
            return v;
        }

        SmallView MakeSmall(Vector2 anchor, float x, float y, Color fill)
        {
            var v = new SmallView();
            v.Rect = VUi.Framed(root, fill, VUi.Border, 2f, "Small");
            At(v.Rect, anchor, x, y, SmallSize, SmallSize);
            Vector2 at = v.Rect.anchoredPosition;
            v.Rect.pivot = new Vector2(0.5f, 0.5f);
            v.Rect.anchoredPosition = at + new Vector2(SmallSize * 0.5f, SmallSize * 0.5f);
            v.Fill = v.Rect.GetComponent<Image>();
            v.Icon = VUi.Icon(v.Rect, null);
            VUi.Stretch(v.Icon.rectTransform, 4f);
            v.Level = VUi.Line(v.Rect, "", 16f, Color.white, TextAlignmentOptions.BottomRight);
            v.Level.fontStyle = FontStyles.Bold;
            VUi.Place(v.Level.rectTransform, 0f, 20f, SmallSize - 2f, 22f);
            v.Rect.gameObject.SetActive(false);
            return v;
        }

        // ------------------------------------------------------------------ 매 프레임

        static float Pop(float left) { return left > 0f ? 1f + 0.25f * Mathf.Sin(Mathf.Clamp01(left / PulseTime) * Mathf.PI) : 1f; }

        public void Update(RunState s, MetaState meta, Camera cam, int dodgeCandidate)
        {
            if (s == null) return;
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime;
            xpFlash = Mathf.Max(0f, xpFlash - dt);
            soulPulse = Mathf.Max(0f, soulPulse - dt);

            // 경험치 · 레벨
            VUi.SetRatio(xpFill, s.Xp / Balance.XpToNext(s.Level));
            xpFlashImage.color = new Color(1f, 1f, 0.8f, Mathf.Clamp01(xpFlash * 2f));
            if (shownLevel != s.Level) { shownLevel = s.Level; levelText.text = "Lv." + s.Level; }

            // 타이머 · 다음 사건 (정예·보스 30초 전 금색 깜빡임)
            int sec = (int)s.TimeSeconds;
            if (sec != shownSec) { shownSec = sec; timerText.text = VUi.Clock(sec); }
            bool warn = Upcoming.Warn(s.TimeSeconds) && Mathf.FloorToInt(now * 3f) % 2 == 0;
            if (warn != shownWarn) { shownWarn = warn; timerText.color = warn ? VUi.Gold : Color.white; }
            float at;
            Upcoming.Kind next = Upcoming.Next(s.TimeSeconds, out at);
            int left = next != Upcoming.Kind.None && at - s.TimeSeconds <= 60f ? Mathf.CeilToInt(at - s.TimeSeconds) : -1;
            if (left != shownNextLeft)
            {
                shownNextLeft = left;
                nextText.text = left < 0 ? "" : Upcoming.Name(next) + "까지 " + left + "초";
            }

            // 처치 · 혼불 · 제단
            if (shownKills != s.Kills) { shownKills = s.Kills; killText.text = s.Kills.ToString(); }
            int embers = Rewards.Preview(s, meta);
            if (shownEmbers != embers) { shownEmbers = embers; emberText.text = "+" + embers; }
            int boost = s.XpBoostLeft > 0f ? Mathf.CeilToInt(s.XpBoostLeft) : 0;
            if (boost != shownBoost) { shownBoost = boost; boostText.text = boost > 0 ? "제단 경험치 ×1.5 · " + boost + "초" : ""; }

            UpdateSouls(s);
            UpdateHp(s, cam, now);
            for (int i = 0; i < slots.Length; i++) UpdateSlot(slots[i], i < s.ActiveSlotLimit ? s.Slots[i] : null, now, dt, s.DodgeSkillSlot == i);
            UpdateUltimate(s, now, dt);
            UpdateSmall(s, dt);

            // 구르기
            float dc = Mathf.Clamp01(s.Player.DodgeCooldown / Balance.DodgeCooldown);
            if (dodgeCool.gameObject.activeSelf != dc > 0.004f) dodgeCool.gameObject.SetActive(dc > 0.004f);
            if (dc > 0.004f) dodgeCool.rectTransform.anchorMin = new Vector2(0f, 1f - dc);
            if (shownDodgeSlot != s.DodgeSkillSlot) { shownDodgeSlot = s.DodgeSkillSlot; dodgeLabel.text = s.DodgeSkillSlot >= 0 ? "Space 이동기" : "Space"; }
            int equip = dodgeCandidate >= 0 && s.DodgeSkillSlot != dodgeCandidate ? dodgeCandidate : s.DodgeSkillSlot >= 0 ? -2 : -1;
            if (equip != shownEquip)
            {
                shownEquip = equip;
                equipText.text = equip >= 0 ? "E: 회피 버튼에 [" + s.Slots[equip].Def.Name + "] 장착" : equip == -2 ? "E: 구르기로 되돌리기" : "";
            }
            if (shownAuto != s.Config.AutoUltimate || ultKey.text.Length == 0) { shownAuto = s.Config.AutoUltimate; ultKey.text = s.Config.AutoUltimate ? "Q / RB (자동)" : "Q / RB"; }
            if (hintText.gameObject.activeSelf != KeyHints) hintText.gameObject.SetActive(KeyHints);

            UpdateBoss(s);
            UpdateArrows(s, cam);
            UpdateToasts(cam, dt);
            if (noticeLeft > 0f)
            {
                noticeLeft -= dt;
                if (noticeLeft <= 0f) noticeRoot.gameObject.SetActive(false);
            }
        }

        void UpdateSouls(RunState s)
        {
            float pop = Pop(soulPulse);
            for (int i = 0; i < soulViews.Length; i++)
            {
                SmallView v = soulViews[i];
                bool on = i < s.SoulSlotLimit;
                if (v.Rect.gameObject.activeSelf != on) v.Rect.gameObject.SetActive(on);
                if (!on) continue;
                v.Rect.localScale = Vector3.one * pop;
                OwnedSoul o = i < s.SoulCount ? s.Souls[i] : null;
                object def = o != null ? o.Def : null;
                int lv = o != null ? o.Level : 0;
                if (v.Def == def && v.Lv == lv) continue;
                v.Def = def; v.Lv = lv;
                v.Icon.sprite = o != null ? Icon(o.Def.IconKey) : null;
                v.Icon.enabled = v.Icon.sprite != null;
                v.Fill.color = o != null ? LookBridge.Tint(o.Def.LookKey) : VUi.Border;
                v.Level.text = o != null ? "Lv." + lv : "";
            }
        }

        void UpdateHp(RunState s, Camera cam, float now)
        {
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(s.Player.Pos.X, s.Player.Pos.Y - 0.7f * s.BodyScale, 0f));
                float k = canvas != null && canvas.scaleFactor > 0f ? 1f / canvas.scaleFactor : 1f;
                hpBar.anchoredPosition = new Vector2(sp.x * k, sp.y * k);
            }
            VUi.SetRatio(hpFill, s.Player.Hp / Mathf.Max(1f, s.Player.MaxHp));
            bool low = s.Player.Hp < s.Player.MaxHp * 0.3f && s.Player.Hp > 0f;
            for (int i = 0; i < 4; i++)
            {
                if (vignette[i].gameObject.activeSelf != low) vignette[i].gameObject.SetActive(low);
                if (low) vignette[i].color = new Color(0.9f, 0.1f, 0.1f, 0.25f + 0.15f * Mathf.Sin(now * 6f));
            }
        }

        void UpdateSlot(SlotView v, SkillRuntime rt, float now, float dt, bool dodge)
        {
            bool on = rt != null;
            if (v.Rect.gameObject.activeSelf != on) v.Rect.gameObject.SetActive(on);
            if (!on) return;
            v.Pulse = Mathf.Max(0f, v.Pulse - dt);
            v.Rect.localScale = Vector3.one * Pop(v.Pulse);
            bool empty = rt.IsEmpty;
            SkillDef def = empty ? null : rt.Def;
            int level = empty ? 0 : rt.Level;
            Branch branch = empty ? Branch.None : rt.Branch;
            if (def != v.Def || level != v.Level || branch != v.Branch)
            {
                v.Def = def; v.Level = level; v.Branch = branch;
                v.Icon.sprite = def != null ? Icon(def.IconKey) : null;
                v.Icon.enabled = v.Icon.sprite != null;
                bool fusion = def != null && def.IsFusion;
                v.FuseBand.gameObject.SetActive(fusion);
                if (fusion) v.FuseBand.color = SkillFxView.ColorOf(def.Index);
                v.Frame.color = fusion ? SkillFxView.FusionBand : VUi.Border;
                for (int k = 0; k < v.Pips.Length; k++)
                {
                    int lv = k + 1;
                    Color c = VUi.PipOff;
                    if (def != null && !def.IsUltimate && lv <= level) c = lv >= 3 && branch == Branch.A ? VUi.BranchA : lv >= 3 && branch == Branch.B ? VUi.BranchB : VUi.PipOn;
                    v.Pips[k].color = c;
                    bool pipOn = !v.NoPips && (def == null || !def.IsUltimate);
                    if (v.Pips[k].gameObject.activeSelf != pipOn) v.Pips[k].gameObject.SetActive(pipOn);
                }
            }
            float cool = !empty && rt.Current != null && rt.Current.Cooldown > 0f && rt.CooldownLeft > 0f ? Mathf.Clamp01(rt.CooldownLeft / rt.Current.Cooldown) : 0f;
            if (Mathf.Abs(cool - v.CoolShown) > 0.004f)
            {
                v.CoolShown = cool;
                bool shade = cool > 0.004f;
                if (v.Cool.gameObject.activeSelf != shade) v.Cool.gameObject.SetActive(shade);
                if (shade) v.Cool.anchorMin = new Vector2(0f, 1f - cool);
            }
            bool done = !empty && !rt.Def.IsUltimate && rt.Level >= Balance.MaxSkillLevel;
            v.Spark.color = done ? new Color(1f, 1f, 1f, 0.5f + 0.5f * Mathf.Sin(now * 8f)) : new Color(1f, 1f, 1f, 0f); // 완성: 테두리 반짝
            string tag = dodge ? "회피 장착" : "";
            if (v.Tag.text != tag) v.Tag.text = tag;
        }

        void UpdateUltimate(RunState s, float now, float dt)
        {
            UpdateSlot(ult, s.Ultimate, now, dt, false);
            bool ready = !s.Ultimate.IsEmpty && s.Ultimate.CooldownLeft <= 0f;
            float pulse = ready ? 0.75f + 0.25f * Mathf.Sin(now * 6f) : 1f;
            ult.Icon.color = new Color(pulse, pulse, pulse, s.Ultimate.IsEmpty ? 0f : 1f);
            ultReady.color = ready ? new Color(VUi.Gold.r, VUi.Gold.g, VUi.Gold.b, 0.6f + 0.4f * Mathf.Sin(now * 6f)) : new Color(0f, 0f, 0f, 0f);
            if (ready && ult.Pulse <= 0f) ult.Rect.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(now * 6f));
        }

        void UpdateSmall(RunState s, float dt)
        {
            int t = 0;
            for (int i = 0; i < talentViews.Length; i++)
            {
                SmallView v = talentViews[i];
                OwnedTalent o = i < s.TalentCount ? s.Talents[i] : null;
                Small(v, o != null ? (object)o.Def : null, o != null ? o.Level : 0, o != null ? o.Def.IconKey : null, dt);
                if (o != null) t++;
            }
            float px = 20f + Mathf.Max(1, t) * (SmallSize + 6f) + 22f;
            for (int i = 0; i < passiveViews.Length; i++)
            {
                SmallView v = passiveViews[i];
                OwnedPassive o = i < s.PassiveCount ? s.Passives[i] : null;
                Small(v, o != null ? (object)o.Def : null, o != null ? o.Level : 0, o != null ? o.Def.IconKey : null, dt);
                float x = px + i * (SmallSize + 6f) + SmallSize * 0.5f;
                if (Mathf.Abs(v.Rect.anchoredPosition.x - x) > 0.5f) v.Rect.anchoredPosition = new Vector2(x, v.Rect.anchoredPosition.y);
            }
        }

        void Small(SmallView v, object def, int level, string iconKey, float dt)
        {
            bool on = def != null;
            if (v.Rect.gameObject.activeSelf != on) v.Rect.gameObject.SetActive(on);
            if (!on) { v.Def = null; return; }
            v.Pulse = Mathf.Max(0f, v.Pulse - dt);
            v.Rect.localScale = Vector3.one * Pop(v.Pulse);
            if (v.Def == def && v.Lv == level) return;
            v.Def = def; v.Lv = level;
            v.Icon.sprite = Icon(iconKey);
            v.Icon.enabled = v.Icon.sprite != null;
            v.Level.text = level.ToString();
        }

        void UpdateBoss(RunState s)
        {
            Enemy boss = null;
            if (BossId != 0)
                for (int i = 0; i < s.Enemies.Count; i++) if (s.Enemies[i].Id == BossId) { boss = s.Enemies[i]; break; }
            if (boss == null || boss.Hp <= 0f) BossId = 0;
            bool on = BossId != 0;
            if (on != shownBoss) { shownBoss = on; bossRoot.gameObject.SetActive(on); if (on) bossName.text = Names.Boss(s.Config.ZoneIndex); }
            if (!on) return;
            VUi.SetRatio(bossFill, boss.Hp / Mathf.Max(1f, boss.MaxHp));
            // M6: 제한 3분 남은 시간 · 광폭 단계 (기획서 3.2 "제한 3분, 넘기면 광폭")
            int left = Mathf.Max(0, Mathf.CeilToInt(s.BossSpawnTime + Balance.BossTimeLimit - s.TimeSeconds));
            if (left == shownBossLeft && s.BossEnrage == shownEnrage) return;
            shownBossLeft = left; shownEnrage = s.BossEnrage;
            bossUnder.text = s.BossEnrage >= 2 ? VUi.Colored("광폭 2단 · 제한 시간 넘김", new Color(1f, 0.54f, 0.48f))
                : (s.BossEnrage == 1 ? VUi.Colored("광폭", new Color(1f, 0.69f, 0.48f)) + " · " : "") + "광폭까지 " + VUi.Clock(left);
        }

        /// <summary>화면 가장자리 방향 화살표 (기획서 12.3 S06): 화면 밖의 보스·정예·영혼·불씨·샘·제단, 가까운 것부터 8개까지.</summary>
        void UpdateArrows(RunState s, Camera cam)
        {
            int shown = 0;
            if (cam != null)
            {
                for (int i = 0; i < s.Enemies.Count && shown < ArrowMax; i++)
                {
                    Enemy e = s.Enemies[i];
                    if (e.Id == BossId) { if (Point(cam, shown, e.Pos.X, e.Pos.Y, new Color(1f, 0.35f, 0.35f), "보스")) shown++; }
                    else if (e.IsElite && Point(cam, shown, e.Pos.X, e.Pos.Y, VUi.Gold, "정예")) shown++;
                }
                for (int i = 0; i < s.Pickups.Count && shown < ArrowMax; i++)
                {
                    Pickup p = s.Pickups[i];
                    if (p.Kind == PickupKind.Soul && Point(cam, shown, p.Pos.X, p.Pos.Y, VUi.Soul, "영혼")) shown++;
                    else if (p.Kind == PickupKind.Ember && Point(cam, shown, p.Pos.X, p.Pos.Y, new Color(1f, 0.6f, 0.25f), "불씨")) shown++;
                }
                for (int i = 0; i < s.ObjectCount && shown < ArrowMax; i++)
                {
                    MapObject o = s.Objects[i];
                    if (o.Used) continue;
                    bool fountain = o.Kind == MapObjectKind.Fountain;
                    if (Point(cam, shown, o.Pos.X, o.Pos.Y, fountain ? new Color(0.4f, 0.8f, 1f) : VUi.Gold, fountain ? "샘" : "제단")) shown++;
                }
            }
            for (int i = shown; i < ArrowMax; i++) if (arrows[i].Rect.gameObject.activeSelf) arrows[i].Rect.gameObject.SetActive(false);
        }

        bool Point(Camera cam, int slot, float x, float y, Color c, string label)
        {
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(x, y, 0f));
            if (vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f) return false;
            Vector2 d = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            float k = 0.45f / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
            Vector2 edge = new Vector2(0.5f + d.x * k, 0.5f + d.y * k);
            Arrow a = arrows[slot];
            if (!a.Rect.gameObject.activeSelf) a.Rect.gameObject.SetActive(true);
            Rect area = root.rect;
            a.Rect.anchoredPosition = new Vector2(edge.x * area.width, edge.y * area.height);
            a.Head.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            if (a.Head.color != c) { a.Head.color = c; a.Label.color = c; }
            if (!ReferenceEquals(a.Label.text, label)) a.Label.text = label;
            return true;
        }

        void UpdateToasts(Camera cam, float dt)
        {
            float k = canvas != null && canvas.scaleFactor > 0f ? 1f / canvas.scaleFactor : 1f;
            for (int i = toastCount - 1; i >= 0; i--)
            {
                toastAge[i] += dt;
                if (toastAge[i] > 1.6f || cam == null)
                {
                    int last = --toastCount;
                    toasts[i].text = toasts[last].text; toastPos[i] = toastPos[last]; toastAge[i] = toastAge[last];
                    toasts[last].gameObject.SetActive(false);
                    continue;
                }
                Vector3 sp = cam.WorldToScreenPoint(toastPos[i] + new Vector3(0f, 1.2f + toastAge[i] * 0.6f, 0f));
                toasts[i].rectTransform.anchoredPosition = new Vector2(sp.x * k, sp.y * k);
                toasts[i].alpha = Mathf.Clamp01((1.6f - toastAge[i]) / 0.4f);
            }
        }

        /// <summary>판 끝 글자(그릇이 깨졌다 / 구역 돌파 / 환생 / 시간 초과). null이면 숨김.</summary>
        public void ShowEnd(string text, float fade)
        {
            bool on = text != null;
            if (endRoot.gameObject.activeSelf != on) endRoot.gameObject.SetActive(on);
            if (!on) return;
            if (shownEnd != text) { shownEnd = text; endText.text = text; }
            endText.alpha = Mathf.Clamp01(fade * 2f);
        }
    }
}
