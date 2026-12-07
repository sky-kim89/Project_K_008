using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    public sealed partial class SoulHudView
    {
        RectTransform bossPanel, bossHp, bossEffects;
        TextMeshProUGUI bossName, bossHealth;
        SoulMonster shownBoss;
        string bossEffectKey;
        readonly List<(TextMeshProUGUI label, Func<string> text)> bossTimers = new List<(TextMeshProUGUI, Func<string>)>();

        void BuildBossHud(Transform root)
        {
            bossPanel = SoulUi.Framed("BossHud", root, SoulUi.HeaderBg, SoulUi.Bad, 2);
            bossPanel.anchorMin = bossPanel.anchorMax = bossPanel.pivot = new Vector2(.5f, 1);
            bossPanel.anchoredPosition = new Vector2(0, -TopHeight - 12);
            bossPanel.sizeDelta = new Vector2(800, 96);
            bossName = SoulUi.Text(bossPanel, "", 28, SoulUi.Accent, TextAlignmentOptions.Center);
            bossName.fontStyle = FontStyles.Bold;
            SoulUi.FitLine(bossName, 20);
            SoulUi.Place(bossName.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -42), new Vector2(-14, -6));
            bossHp = SoulUi.Bar(bossPanel, SoulUi.Bad, 30);
            SoulUi.Place((RectTransform)bossHp.parent, new Vector2(0, 1), Vector2.one, new Vector2(16, -82), new Vector2(-16, -50));
            bossHealth = SoulUi.Text(bossHp.parent, "", 22, Color.white, TextAlignmentOptions.Center);
            bossHealth.fontSize = 22;
            bossHealth.fontStyle = FontStyles.Bold;
            bossHealth.raycastTarget = false;
            SoulUi.Stretch(bossHealth.rectTransform);
            bossEffects = SoulUi.Rect("Effects", bossPanel);
            SoulUi.Place(bossEffects, Vector2.zero, Vector2.one, new Vector2(18, 10), new Vector2(-18, -94));
            var grid = bossEffects.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(58, 58);
            grid.spacing = new Vector2(6, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 12;
            grid.childAlignment = TextAnchor.UpperCenter;
            bossPanel.gameObject.SetActive(false);
        }

        void RefreshBossHud()
        {
            var boss = shownBoss;
            if (boss == null || !Session.Monsters.Contains(boss) || !Session.ShowsBoss(boss))
                boss = Session.Monsters.Find(Session.ShowsBoss);
            bossPanel.gameObject.SetActive(boss != null);
            if (boss == null) { shownBoss = null; bossEffectKey = null; return; }
            if (shownBoss != boss) { shownBoss = boss; bossEffectKey = null; }
            bossName.text = boss.Data.Name;
            float max = Mathf.Max(1, boss.Stats.Total(StatType.MaxHp));
            float ratio = Mathf.Clamp01(boss.Hp / max);
            SoulUi.SetRatio(bossHp, ratio);
            bossHp.GetComponent<Image>().color = boss.Enraged ? new Color(1f, .22f, .08f) : SoulUi.Bad;
            bossHealth.text = $"{Mathf.Max(0, boss.Hp):N0} / {max:N0}   {ratio * 100:0.0}%";

            var key = new StringBuilder().Append(boss.Enraged).Append(boss.Invulnerable).Append(boss.DownTime > 0).Append(boss.Shield > 0);
            foreach (var status in boss.Statuses) key.Append('|').Append(status.GetHashCode()).Append(':').Append(status.Grade).Append(':').Append(status.Stacks);
            foreach (var buff in boss.TimedBuffs)
                if (buff.Id != SoulCombat.StatusBuffId && buff.Id != SoulFatigue.BuffId)
                    key.Append('|').Append(buff.GetHashCode()).Append(':').Append(buff.Stacks);
            string signature = key.ToString();
            if (signature != bossEffectKey)
            {
                bossEffectKey = signature;
                BuildBossEffects(boss);
            }
            foreach (var timer in bossTimers) timer.label.text = timer.text();
        }

        void BuildBossEffects(SoulMonster boss)
        {
            SoulUi.Clear(bossEffects);
            bossTimers.Clear();
            if (boss.Enraged)
                BossEffect(SoulIconSet.Ui("buff"), SoulUi.Bad, () => "광폭화", () => "광폭화", () =>
                {
                    var lines = new List<SoulLine>();
                    if (boss.Data.EnrageBuff != null)
                        foreach (var bonus in boss.Data.EnrageBuff)
                            lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), $"{SoulStatRules.CombatName(bonus.Stat)} {bonus.Value * 100:+0.#;-0.#;0}%"));
                    return lines;
                });
            if (boss.Invulnerable)
                BossEffect(SoulIconSet.Ui("buff"), SoulUi.Accent, () => "무적", () => "비행 중 무적", () => new[] { new SoulLine(null, "공중에 있는 동안 피해를 받지 않습니다.") });
            if (boss.DownTime > 0)
                BossEffect(SoulIconSet.Status(SoulStatus.Stun), SoulUi.Bad, () => $"{boss.DownTime:0.0}s", () => "다운", () => new[] { new SoulLine(null, "일어날 때까지 행동할 수 없습니다.") });
            if (boss.Shield > 0)
                BossEffect(SoulIconSet.Ui("buff"), SoulUi.Good, () => "보호막", () => $"보호막 {boss.Shield:N0}", () => new[] { new SoulLine(null, "HP보다 먼저 피해를 흡수합니다.") });
            foreach (var status in boss.Statuses)
            {
                var state = status;
                BossEffect(SoulIconSet.Status(state.Kind), SoulUi.Bad, () => $"{state.Remaining:0.0}s",
                    () => $"{SoulCombat.StatusName(state.Kind)} Lv.{state.Grade} · {state.Stacks}중첩 · {state.Remaining:0.0}초",
                    () => SoulDescribe.StatusLines(state), state.Stacks > 1 ? $"×{state.Stacks}" : null);
            }
            foreach (var buff in boss.TimedBuffs)
            {
                if (buff.Id == SoulCombat.StatusBuffId || buff.Id == SoulFatigue.BuffId) continue;
                var effect = buff;
                bool debuff = SoulDescribe.IsDebuff(effect);
                BossEffect(SoulDescribe.BuffIcon(effect, boss), debuff ? SoulUi.Bad : SoulUi.Good,
                    () => SoulDescribe.Lasting(effect) ? "지속" : $"{effect.Remaining:0.0}s",
                    () => SoulDescribe.BuffName(effect, boss) + SoulDescribe.BuffTime(effect), () =>
                    {
                        var lines = new List<SoulLine>();
                        foreach (var bonus in effect.Bonuses)
                            lines.Add(new SoulLine(SoulIconSet.Stat(bonus.Stat), $"{SoulStatRules.CombatName(bonus.Stat)} {SoulDescribe.Signed(bonus.Stat, bonus.Value)}"));
                        return lines;
                    }, effect.Stacks > 1 ? $"×{effect.Stacks}" : null);
            }
            int rows = Mathf.CeilToInt(bossTimers.Count / 12f);
            bossPanel.sizeDelta = new Vector2(800, rows == 0 ? 96 : 104 + rows * 64);
        }

        void BossEffect(Sprite icon, Color color, Func<string> caption, Func<string> title, Func<IEnumerable<SoulLine>> lines, string stacks = null)
        {
            var tile = SoulUi.Tile(bossEffects, icon, 58, color, 5);
            var strip = SoulUi.Panel("Time", tile, new Color(0, 0, 0, .85f));
            strip.raycastTarget = false;
            SoulUi.Place(strip.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(2, 2), new Vector2(-2, 21));
            var timer = SoulUi.Text(strip.transform, "", 16, Color.white, TextAlignmentOptions.Center);
            timer.fontSize = 16;
            timer.textWrappingMode = TextWrappingModes.NoWrap;
            timer.raycastTarget = false;
            SoulUi.Stretch(timer.rectTransform);
            bossTimers.Add((timer, caption));
            if (stacks != null)
            {
                var count = SoulUi.Text(tile, stacks, 18, Color.white, TextAlignmentOptions.TopRight);
                count.fontSize = 18;
                count.fontStyle = FontStyles.Bold;
                count.raycastTarget = false;
                SoulUi.Stretch(count.rectTransform, 3);
            }
            SoulTooltip.Attach(tile, () => icon, title, lines);
        }
    }
}
