namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Sim;
    using Vessel.Core.Skills;

    /// <summary>
    /// 임시 HUD (계획 M2, 기획서 12.3 S06 일부): 위 경험치 막대 + 레벨, 가운데 타이머, 오른쪽 처치 수,
    /// 캐릭터 아래 체력 막대, 왼쪽 아래 스킬 칸(아이콘 + 단계 점 5개 + 재사용 시계), 오른쪽 아래 구르기·필살기.
    /// 회피 장착이 가능하면 안내 한 줄(E). M5에서 HudView로 바뀜.
    /// </summary>
    public sealed class HudMini
    {
        public void Draw(RunState s, IconBridge icons, Camera cam, int dodgeCandidate)
        {
            if (s == null) return;
            float sc = GuiKit.Scale;
            float W = Screen.width;

            // 경험치 막대 (위 전체)
            float need = Balance.XpToNext(s.Level);
            GuiKit.Bar(new Rect(0, 0, W, 14 * sc), s.Xp / need, new Color(0f, 0f, 0f, 0.6f), new Color(0.35f, 0.9f, 1f));
            GUI.Label(new Rect(8 * sc, 16 * sc, 200 * sc, 30 * sc), "Lv." + s.Level, GuiKit.Label);

            int sec = (int)s.TimeSeconds;
            GUI.Label(new Rect(0, 16 * sc, W, 40 * sc), (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00"), GuiKit.Big);
            GUI.Label(new Rect(W - 260 * sc, 16 * sc, 250 * sc, 30 * sc), "처치 " + s.Kills, GuiKit.Label);
            if (s.XpBoostLeft > 0f) GUI.Label(new Rect(W - 260 * sc, 46 * sc, 250 * sc, 30 * sc), "제단 경험치 ×1.5 · " + Mathf.CeilToInt(s.XpBoostLeft) + "초", GuiKit.Small);

            // 왼쪽 위: 영혼 칸 (기획서 12.3 S06)
            float ly = 50 * sc;
            for (int i = 0; i < s.SoulSlotLimit; i++)
            {
                var r = new Rect(8 * sc + i * 64 * sc, ly, 56 * sc, 56 * sc);
                GuiKit.Rect(r, new Color(0f, 0f, 0f, 0.5f));
                if (i >= s.SoulCount) continue;
                OwnedSoul o = s.Souls[i];
                GuiKit.Rect(new Rect(r.x + 4 * sc, r.y + 4 * sc, r.width - 8 * sc, r.height - 8 * sc), LookBridge.Tint(o.Def.LookKey));
                IconBridge.Draw(r, icons != null ? icons.Icon(o.Def.IconKey) : null, Color.white);
                GUI.Label(new Rect(r.x, r.yMax - 22 * sc, r.width, 22 * sc), "Lv." + o.Level, GuiKit.Small);
            }

            // 캐릭터 아래 체력 막대
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(s.Player.Pos.X, s.Player.Pos.Y - 0.7f, 0f));
                float bw = 70 * sc, bh = 8 * sc;
                GuiKit.Bar(new Rect(sp.x - bw * 0.5f, Screen.height - sp.y, bw, bh), s.Player.Hp / Mathf.Max(1f, s.Player.MaxHp), new Color(0f, 0f, 0f, 0.7f), new Color(0.45f, 1f, 0.45f));
            }
            if (s.Player.Hp < s.Player.MaxHp * 0.3f)
            {
                // 30% 아래 화면 가장자리 붉은 테 (기획서 12.3 S06·12.6)
                float a = 0.25f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);
                Color red = new Color(0.9f, 0.1f, 0.1f, a);
                float t = 18 * sc;
                GuiKit.Rect(new Rect(0, 0, W, t), red); GuiKit.Rect(new Rect(0, Screen.height - t, W, t), red);
                GuiKit.Rect(new Rect(0, 0, t, Screen.height), red); GuiKit.Rect(new Rect(W - t, 0, t, Screen.height), red);
            }

            // 스킬 칸
            float size = 72 * sc, gap = 14 * sc;
            float y = Screen.height - size - 44 * sc;

            // 그 위: 재능·패시브 (작은 이름 + 단계 숫자)
            float ty = y - 74 * sc;
            for (int i = 0; i < s.TalentCount; i++)
                GUI.Label(new Rect(16 * sc + i * 150 * sc, ty, 150 * sc, 26 * sc), (s.Talents[i].Def.Kind == TalentKind.Job ? "◇" : "◆") + s.Talents[i].Def.Name + " " + s.Talents[i].Level, GuiKit.Small);
            for (int i = 0; i < s.PassiveCount; i++)
                GUI.Label(new Rect(16 * sc + i * 150 * sc, ty + 26 * sc, 150 * sc, 26 * sc), "○" + s.Passives[i].Def.Name + " " + s.Passives[i].Level, GuiKit.Small);
            for (int i = 0; i < s.ActiveSlotLimit; i++)
            {
                var r = new Rect(16 * sc + i * (size + gap), y, size, size);
                GuiKit.Rect(r, new Color(0f, 0f, 0f, 0.55f));
                SkillRuntime rt = s.Slots[i];
                if (rt.IsEmpty) continue;
                IconBridge.Draw(r, icons != null ? icons.Icon(rt.Def.IconKey) : null, Color.white);
                if (rt.Current != null && rt.Current.Cooldown > 0f && rt.CooldownLeft > 0f)
                {
                    float f = rt.CooldownLeft / rt.Current.Cooldown;
                    GuiKit.Rect(new Rect(r.x, r.y, r.width, r.height * f), new Color(0f, 0f, 0f, 0.5f));
                }
                if (rt.Level >= Balance.MaxSkillLevel)
                    GuiKit.Rect(new Rect(r.x, r.y, r.width, 3 * sc), new Color(1f, 1f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)));
                if (rt.Def.IsFusion)
                    GuiKit.Rect(new Rect(r.x, r.yMax - 4 * sc, r.width, 4 * sc), SkillFxView.FusionBand); // 합성 스킬은 2색 테두리
                CardPanel.DrawDots(new Rect(r.x, r.yMax + 6 * sc, size, 10 * sc), rt.Level, rt.Branch);
                if (s.DodgeSkillSlot == i) GUI.Label(new Rect(r.x, r.y - 26 * sc, size * 2, 24 * sc), "회피 장착", GuiKit.Small);
            }

            // 구르기·필살기
            float rx = W - 2 * (size + gap) - 16 * sc;
            var dr = new Rect(rx, y, size, size);
            GuiKit.Rect(dr, new Color(0f, 0f, 0f, 0.55f));
            GUI.Label(dr, s.DodgeSkillSlot >= 0 ? "Space\n이동기" : "Space\n구르기", GuiKit.Center);
            if (s.Player.DodgeCooldown > 0f) GuiKit.Rect(new Rect(dr.x, dr.y, dr.width, dr.height * s.Player.DodgeCooldown / Balance.DodgeCooldown), new Color(0f, 0f, 0f, 0.5f));
            var ur = new Rect(rx + size + gap, y, size, size);
            GuiKit.Rect(ur, new Color(0f, 0f, 0f, 0.55f));
            if (!s.Ultimate.IsEmpty)
            {
                float pulse = s.Ultimate.CooldownLeft <= 0f ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
                IconBridge.Draw(ur, icons != null ? icons.Icon(s.Ultimate.Def.IconKey) : null, new Color(pulse, pulse, pulse, 1f));
                if (s.Ultimate.CooldownLeft > 0f) GuiKit.Rect(new Rect(ur.x, ur.y, ur.width, ur.height * s.Ultimate.CooldownLeft / s.Ultimate.Current.Cooldown), new Color(0f, 0f, 0f, 0.5f));
            }
            GUI.Label(new Rect(ur.x, ur.yMax + 2 * sc, size, 24 * sc), "Q", GuiKit.Small);

            if (dodgeCandidate >= 0 && s.DodgeSkillSlot != dodgeCandidate)
                GUI.Label(new Rect(16 * sc, y - 34 * sc, 700 * sc, 30 * sc), "E: 회피 버튼에 [" + s.Slots[dodgeCandidate].Def.Name + "] 장착", GuiKit.Label);
            else if (s.DodgeSkillSlot >= 0)
                GUI.Label(new Rect(16 * sc, y - 34 * sc, 700 * sc, 30 * sc), "E: 구르기로 되돌리기", GuiKit.Small);
        }
    }
}
