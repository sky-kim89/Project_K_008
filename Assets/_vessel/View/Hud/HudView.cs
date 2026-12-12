namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Meta;
    using Vessel.Core.Sim;
    using Vessel.Core.Skills;

    /// <summary>
    /// 게임 중 HUD (기획서 12.3 S06, M2 HudMini를 대체):
    /// 위 전체 경험치 막대(레벨업 때 번쩍) + 왼쪽 끝 레벨 · 가운데 타이머(정예·보스 30초 전 깜빡임 + 다음 사건) ·
    /// 오른쪽 위 처치 수·이번 판 혼불 · 왼쪽 위 영혼 칸 · 캐릭터 아래 체력 막대 · 30% 아래 붉은 테 ·
    /// 왼쪽 아래 액티브 칸(아이콘 + 단계 점 5개 A 파랑/B 주황 + 재사용 시계 + 완성 반짝 + 합성 2색 테두리) ·
    /// 그 위 그릇 재능·패시브 작은 아이콘 + 단계 숫자 · 오른쪽 아래 구르기·필살기(준비되면 맥동) ·
    /// 가운데 위 보스 체력 막대(보스가 있을 때만) · 화면 가장자리 방향 화살표(OffscreenArrows).
    /// 카드로 얻거나 강화한 칸은 0.5초 커졌다 돌아옴(Pulse). 로직 없음 — 코어 값을 그리기만.
    /// </summary>
    public sealed class HudView
    {
        const float PulseTime = 0.5f;
        readonly float[] slotPulse = new float[Balance.MaxSlots + 1];
        readonly float[] talentPulse = new float[Balance.MaxTalents];
        readonly float[] passivePulse = new float[Balance.MaxPassives];
        float xpFlash, soulPulse;
        public int BossId;               // BossSpawned 사건이 넣음(M6). 0 = 없음
        public bool KeyHints = true;
        readonly OffscreenArrows arrows = new OffscreenArrows();

        public void PulseSlot(int slot) { if (slot >= 0 && slot < slotPulse.Length) slotPulse[slot] = PulseTime; }
        public void PulseTalent(RunState s, TalentDef d) { for (int i = 0; i < s.TalentCount; i++) if (s.Talents[i].Def == d) talentPulse[i] = PulseTime; }
        public void PulsePassive(RunState s, PassiveDef d) { for (int i = 0; i < s.PassiveCount; i++) if (s.Passives[i].Def == d) passivePulse[i] = PulseTime; }
        public void FlashXp() { xpFlash = 0.4f; }
        public void PulseSouls() { soulPulse = PulseTime; }

        static float Pop(float left) { return left > 0f ? 1f + 0.25f * Mathf.Sin(Mathf.Clamp01(left / PulseTime) * Mathf.PI) : 1f; }

        static Rect Grow(Rect r, float k)
        {
            float w = r.width * k, h = r.height * k;
            return new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.5f, w, h);
        }

        public void Draw(RunState s, MetaState meta, IconBridge icons, Camera cam, int dodgeCandidate)
        {
            if (s == null) return;
            if (Event.current.type == EventType.Repaint)
            {
                float dt = Time.unscaledDeltaTime;
                for (int i = 0; i < slotPulse.Length; i++) slotPulse[i] = Mathf.Max(0f, slotPulse[i] - dt);
                for (int i = 0; i < talentPulse.Length; i++) talentPulse[i] = Mathf.Max(0f, talentPulse[i] - dt);
                for (int i = 0; i < passivePulse.Length; i++) passivePulse[i] = Mathf.Max(0f, passivePulse[i] - dt);
                xpFlash = Mathf.Max(0f, xpFlash - dt);
                soulPulse = Mathf.Max(0f, soulPulse - dt);
            }
            float sc = GuiKit.Scale;
            float W = Screen.width, H = Screen.height;

            arrows.Draw(s, cam, BossId);

            // ---- 위: 경험치 막대 + 레벨 ----
            float need = Balance.XpToNext(s.Level);
            GuiKit.Bar(new Rect(0, 0, W, 14 * sc), s.Xp / need, new Color(0f, 0f, 0f, 0.6f), new Color(0.35f, 0.9f, 1f));
            if (xpFlash > 0f) GuiKit.Rect(new Rect(0, 0, W, 14 * sc), new Color(1f, 1f, 0.8f, xpFlash * 2f));
            GuiKit.Shadowed(new Rect(8 * sc, 16 * sc, 200 * sc, 30 * sc), "Lv." + s.Level, GuiKit.Label);

            // ---- 가운데 위: 타이머 + 다음 사건 ----
            int sec = (int)s.TimeSeconds;
            string timer = (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
            bool warn = Upcoming.Warn(s.TimeSeconds);
            Color oldC = GuiKit.Big.normal.textColor;
            if (warn && Mathf.FloorToInt(Time.unscaledTime * 3f) % 2 == 0) GuiKit.Big.normal.textColor = GuiKit.Gold;
            GuiKit.Shadowed(new Rect(0, 16 * sc, W, 40 * sc), timer, GuiKit.Big);
            GuiKit.Big.normal.textColor = oldC;
            float at;
            Upcoming.Kind next = Upcoming.Next(s.TimeSeconds, out at);
            if (next != Upcoming.Kind.None && at - s.TimeSeconds <= 60f)
            {
                int left = Mathf.CeilToInt(at - s.TimeSeconds);
                GUI.Label(new Rect(W * 0.5f - 150 * sc, 54 * sc, 300 * sc, 26 * sc), "<color=#ffd966>▲</color> " + Upcoming.Name(next) + " " + left + "초", CenterSmall());
            }

            // ---- 오른쪽 위: 처치 수 · 이번 판 혼불 ----
            GuiKit.Shadowed(new Rect(W - 260 * sc, 16 * sc, 250 * sc, 30 * sc), "처치 " + s.Kills, GuiKit.Label);
            GuiKit.Shadowed(new Rect(W - 260 * sc, 46 * sc, 250 * sc, 30 * sc), "<color=#8cd9ff>혼불 +" + Rewards.Preview(s, meta) + "</color>", GuiKit.Label);
            if (s.XpBoostLeft > 0f) GUI.Label(new Rect(W - 260 * sc, 76 * sc, 250 * sc, 30 * sc), "제단 경험치 ×1.5 · " + Mathf.CeilToInt(s.XpBoostLeft) + "초", GuiKit.Small);

            // ---- 왼쪽 위: 영혼 칸 ----
            float ly = 50 * sc;
            for (int i = 0; i < s.SoulSlotLimit; i++)
            {
                var r = new Rect(8 * sc + i * 64 * sc, ly, 56 * sc, 56 * sc);
                if (soulPulse > 0f) r = Grow(r, Pop(soulPulse));
                GuiKit.Rect(r, new Color(0f, 0f, 0f, 0.5f));
                if (i >= s.SoulCount) continue;
                OwnedSoul o = s.Souls[i];
                GuiKit.Frame(r, LookBridge.Tint(o.Def.LookKey), 3f * sc);
                IconBridge.Draw(r, icons != null ? icons.Icon(o.Def.IconKey) : null, Color.white);
                GuiKit.Shadowed(new Rect(r.x + 2 * sc, r.yMax - 22 * sc, r.width, 22 * sc), "Lv." + o.Level, GuiKit.Tiny);
            }

            // ---- 캐릭터 아래 체력 막대 ----
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(s.Player.Pos.X, s.Player.Pos.Y - 0.7f * s.BodyScale, 0f));
                float bw = 70 * sc, bh = 8 * sc;
                GuiKit.Bar(new Rect(sp.x - bw * 0.5f, H - sp.y, bw, bh), s.Player.Hp / Mathf.Max(1f, s.Player.MaxHp), new Color(0f, 0f, 0f, 0.7f), new Color(0.45f, 1f, 0.45f));
            }
            if (s.Player.Hp < s.Player.MaxHp * 0.3f && s.Player.Hp > 0f)
            {
                // 30% 아래 화면 가장자리 붉은 테가 맥동 (기획서 12.3 S06·12.6)
                float a = 0.25f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);
                Color red = new Color(0.9f, 0.1f, 0.1f, a);
                float t = 18 * sc;
                GuiKit.Rect(new Rect(0, 0, W, t), red); GuiKit.Rect(new Rect(0, H - t, W, t), red);
                GuiKit.Rect(new Rect(0, 0, t, H), red); GuiKit.Rect(new Rect(W - t, 0, t, H), red);
            }

            // ---- 왼쪽 아래: 액티브 칸 ----
            float size = 72 * sc, gap = 14 * sc;
            float y = H - size - 44 * sc;
            for (int i = 0; i < s.ActiveSlotLimit; i++)
            {
                var r = Grow(new Rect(16 * sc + i * (size + gap), y, size, size), Pop(slotPulse[i]));
                GuiKit.Rect(r, new Color(0f, 0f, 0f, 0.55f));
                SkillRuntime rt = s.Slots[i];
                if (rt.IsEmpty) continue;
                IconBridge.Draw(r, icons != null ? icons.Icon(rt.Def.IconKey) : null, Color.white);
                if (rt.Current != null && rt.Current.Cooldown > 0f && rt.CooldownLeft > 0f)
                {
                    float f = Mathf.Clamp01(rt.CooldownLeft / rt.Current.Cooldown);
                    GuiKit.Rect(new Rect(r.x, r.y, r.width, r.height * f), new Color(0f, 0f, 0f, 0.5f));
                }
                if (rt.Level >= Balance.MaxSkillLevel)
                    GuiKit.Frame(r, new Color(1f, 1f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)), 3f * sc); // 완성: 테두리 반짝
                if (rt.Def.IsFusion)
                {
                    GuiKit.Frame(r, SkillFxView.FusionBand, 3f * sc); // 합성: 2색 테두리
                    GuiKit.Rect(new Rect(r.x, r.yMax - 4 * sc, r.width * 0.5f, 4 * sc), SkillFxView.ColorOf(rt.Def.Index));
                }
                CardPanel.DrawDots(new Rect(r.x, r.yMax + 6 * sc, size, 10 * sc), rt.Level, rt.Branch);
                if (s.DodgeSkillSlot == i) GUI.Label(new Rect(r.x, r.y - 26 * sc, size * 2, 24 * sc), "회피 장착", GuiKit.Small);
            }

            // ---- 그 위: 그릇·직업 재능, 패시브 (작은 아이콘 + 단계 숫자) ----
            float iy = y - 58 * sc, isz = 40 * sc;
            for (int i = 0; i < s.TalentCount; i++)
            {
                var r = Grow(new Rect(16 * sc + i * (isz + 8 * sc), iy, isz, isz), Pop(talentPulse[i]));
                OwnedTalent t = s.Talents[i];
                GuiKit.Rect(r, t.Def.Kind == TalentKind.Job ? new Color(0.1f, 0.25f, 0.3f, 0.8f) : new Color(0.05f, 0.3f, 0.3f, 0.8f));
                IconBridge.Draw(r, icons != null ? icons.Icon(t.Def.IconKey) : null, Color.white);
                GuiKit.Shadowed(new Rect(r.xMax - 14 * sc, r.yMax - 20 * sc, 20 * sc, 20 * sc), t.Level.ToString(), GuiKit.Small);
            }
            float px = 16 * sc + Mathf.Max(1, s.TalentCount) * (isz + 8 * sc) + 20 * sc;
            for (int i = 0; i < s.PassiveCount; i++)
            {
                var r = Grow(new Rect(px + i * (isz + 8 * sc), iy, isz, isz), Pop(passivePulse[i]));
                OwnedPassive p = s.Passives[i];
                GuiKit.Rect(r, new Color(0.2f, 0.22f, 0.3f, 0.8f));
                IconBridge.Draw(r, icons != null ? icons.Icon(p.Def.IconKey) : null, Color.white);
                GuiKit.Shadowed(new Rect(r.xMax - 14 * sc, r.yMax - 20 * sc, 20 * sc, 20 * sc), p.Level.ToString(), GuiKit.Small);
            }

            // ---- 오른쪽 아래: 구르기·필살기 ----
            float rx = W - 2 * (size + gap) - 16 * sc;
            var dr = new Rect(rx, y, size, size);
            GuiKit.Rect(dr, new Color(0f, 0f, 0f, 0.55f));
            GUI.Label(dr, s.DodgeSkillSlot >= 0 ? "Space\n이동기" : "Space\n구르기", GuiKit.Center);
            if (s.Player.DodgeCooldown > 0f) GuiKit.Rect(new Rect(dr.x, dr.y, dr.width, dr.height * Mathf.Clamp01(s.Player.DodgeCooldown / Balance.DodgeCooldown)), new Color(0f, 0f, 0f, 0.5f));
            var ur = Grow(new Rect(rx + size + gap, y, size, size), Pop(slotPulse[RunState.UltimateSlot]));
            GuiKit.Rect(ur, new Color(0f, 0f, 0f, 0.55f));
            if (!s.Ultimate.IsEmpty)
            {
                bool ready = s.Ultimate.CooldownLeft <= 0f;
                float pulse = ready ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
                if (ready) ur = Grow(ur, 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f));
                IconBridge.Draw(ur, icons != null ? icons.Icon(s.Ultimate.Def.IconKey) : null, new Color(pulse, pulse, pulse, 1f));
                if (!ready && s.Ultimate.Current != null && s.Ultimate.Current.Cooldown > 0f)
                    GuiKit.Rect(new Rect(ur.x, ur.y, ur.width, ur.height * Mathf.Clamp01(s.Ultimate.CooldownLeft / s.Ultimate.Current.Cooldown)), new Color(0f, 0f, 0f, 0.5f));
                if (ready) GuiKit.Frame(ur, GuiKit.Gold, 2f * sc);
            }
            GUI.Label(new Rect(ur.x, ur.yMax + 2 * sc, size * 2, 24 * sc), "Q / RB" + (s.Config.AutoUltimate ? " (자동)" : ""), GuiKit.Small);

            if (dodgeCandidate >= 0 && s.DodgeSkillSlot != dodgeCandidate)
                GUI.Label(new Rect(16 * sc, y - 92 * sc, 700 * sc, 30 * sc), "E: 회피 버튼에 [" + s.Slots[dodgeCandidate].Def.Name + "] 장착", GuiKit.Label);
            else if (s.DodgeSkillSlot >= 0)
                GUI.Label(new Rect(16 * sc, y - 92 * sc, 700 * sc, 30 * sc), "E: 구르기로 되돌리기", GuiKit.Small);

            if (KeyHints) GUI.Label(new Rect(W - 560 * sc, H - 30 * sc, 550 * sc, 26 * sc), "WASD 이동 · Space 구르기 · Q 필살기 · Esc 일시정지", RightSmall());

            DrawBossBar(s, sc, W);
        }

        void DrawBossBar(RunState s, float sc, float W)
        {
            if (BossId == 0) return;
            Enemy boss = null;
            for (int i = 0; i < s.Enemies.Count; i++) if (s.Enemies[i].Id == BossId) { boss = s.Enemies[i]; break; }
            if (boss == null || boss.Hp <= 0f) { BossId = 0; return; }
            var r = new Rect(W * 0.5f - 400 * sc, 92 * sc, 800 * sc, 18 * sc);
            GuiKit.Bar(r, boss.Hp / Mathf.Max(1f, boss.MaxHp), new Color(0f, 0f, 0f, 0.7f), new Color(0.85f, 0.2f, 0.25f));
            GuiKit.Frame(r, new Color(1f, 1f, 1f, 0.6f), 2f * sc);
            GuiKit.Shadowed(new Rect(r.x, r.y - 30 * sc, r.width, 28 * sc), Names.Boss(s.Config.ZoneIndex), CenterSmall());
            // M6: 제한 3분 남은 시간 · 광폭 단계 (기획서 3.2 "제한 3분, 넘기면 광폭")
            float left = s.BossSpawnTime + Balance.BossTimeLimit - s.TimeSeconds;
            string under = s.BossEnrage >= 2 ? "<color=#ff8a7a>광폭 2단 · 제한 시간 넘김</color>"
                : (s.BossEnrage == 1 ? "<color=#ffb07a>광폭</color> · " : "") + "광폭까지 " + Mathf.Max(0, Mathf.CeilToInt(left)) / 60 + ":" + (Mathf.Max(0, Mathf.CeilToInt(left)) % 60).ToString("00");
            GuiKit.Shadowed(new Rect(r.x, r.yMax + 2 * sc, r.width, 26 * sc), under, CenterSmall());
        }

        static GUIStyle centerSmall, rightSmall;
        static int styleHeight;

        static void CheckStyles()
        {
            if (styleHeight == Screen.height && centerSmall != null) return;
            styleHeight = Screen.height;
            centerSmall = new GUIStyle(GuiKit.Small) { alignment = TextAnchor.MiddleCenter };
            rightSmall = new GUIStyle(GuiKit.Small) { alignment = TextAnchor.MiddleRight };
        }

        static GUIStyle CenterSmall() { CheckStyles(); return centerSmall; }
        static GUIStyle RightSmall() { CheckStyles(); return rightSmall; }
    }

    /// <summary>
    /// 화면 가장자리 방향 화살표 (기획서 12.3 S06): 화면 밖의 정예·보스·영혼·불씨·오브젝트. 미니맵 대신.
    /// 색: 정예 금색 · 보스 붉은빛 · 영혼 연보라 · 불씨 주황 · 샘 하늘 · 제단 금색. 가장 가까운 것부터 8개까지.
    /// </summary>
    public sealed class OffscreenArrows
    {
        const int Max = 8;

        public void Draw(RunState s, Camera cam, int bossId)
        {
            if (cam == null || Event.current.type != EventType.Repaint) return;
            int shown = 0;
            for (int i = 0; i < s.Enemies.Count && shown < Max; i++)
            {
                Enemy e = s.Enemies[i];
                if (e.Id == bossId) { if (Arrow(cam, e.Pos.X, e.Pos.Y, new Color(1f, 0.35f, 0.35f), "보스")) shown++; }
                else if (e.IsElite && Arrow(cam, e.Pos.X, e.Pos.Y, GuiKit.Gold, "정예")) shown++;
            }
            for (int i = 0; i < s.Pickups.Count && shown < Max; i++)
            {
                Pickup p = s.Pickups[i];
                if (p.Kind == PickupKind.Soul && Arrow(cam, p.Pos.X, p.Pos.Y, new Color(0.8f, 0.65f, 1f), "영혼")) shown++;
                else if (p.Kind == PickupKind.Ember && Arrow(cam, p.Pos.X, p.Pos.Y, new Color(1f, 0.6f, 0.25f), "불씨")) shown++;
            }
            for (int i = 0; i < s.ObjectCount && shown < Max; i++)
            {
                MapObject o = s.Objects[i];
                if (o.Used) continue;
                bool fountain = o.Kind == MapObjectKind.Fountain;
                if (Arrow(cam, o.Pos.X, o.Pos.Y, fountain ? new Color(0.4f, 0.8f, 1f) : GuiKit.Gold, fountain ? "샘" : "제단")) shown++;
            }
        }

        /// <summary>화면 밖이면 가장자리에 화살표 + 이름. 그렸으면 true.</summary>
        static bool Arrow(Camera cam, float x, float y, Color c, string label)
        {
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(x, y, 0f));
            if (vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f) return false;
            Vector2 d = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            float k = 0.46f / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y));
            Vector2 edge = new Vector2(0.5f + d.x * k, 0.5f + d.y * k);
            float sc = GuiKit.Scale;
            float sx = edge.x * Screen.width, sy = (1f - edge.y) * Screen.height;
            float size = 22f * sc;
            Matrix4x4 old = GUI.matrix;
            float ang = Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(ang, new Vector2(sx, sy));
            GuiKit.Rect(new Rect(sx - size * 0.5f, sy - size * 0.18f, size, size * 0.36f), c);
            GuiKit.Rect(new Rect(sx + size * 0.2f, sy - size * 0.35f, size * 0.35f, size * 0.7f), c);
            GUI.matrix = old;
            GUI.Label(new Rect(sx - 40 * sc, sy + 12 * sc, 80 * sc, 22 * sc), "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + label + "</color>", GuiKit.Tiny);
            return true;
        }
    }
}
