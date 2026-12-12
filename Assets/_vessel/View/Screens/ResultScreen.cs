namespace Vessel.View
{
    using System.Collections.Generic;
    using System.Globalization;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Meta;
    using Vessel.Core.Skills;

    /// <summary>
    /// S13 결과 (기획서 12.3) — M7b uGUI(원작 판 둘). 머리 "그릇이 깨졌다"(사망) / [트로피] "구역 돌파"(승리) / "환생"(포기).
    /// 왼쪽 판: [아이콘] 생존 시간·레벨·처치, 가장 많이 피해를 준 스킬 3개(아이콘 칸 + 막대), 담은 영혼(아이콘), 한 합성, 새로 열림.
    /// 오른쪽 판: 혼불 계산식이 한 줄씩 나타남(처치 + 생존 + 보스 → ×구역 → ×승리 → ×혼불 냄새, 코어 RewardSummary 값 그대로) → 합계가 올라감,
    /// 윤회 막대, 직업 숙달. 버튼 성소로(기본) / 같은 그릇으로 바로 다시. 저장은 이 화면이 뜨는 순간(VesselGame.FinishRun).
    /// </summary>
    public sealed class ResultScreen : MenuScreen
    {
        const float LineGap = 0.35f;
        float age;
        int revealed, shownEmbers = -1;
        readonly List<string> lines = new List<string>();
        readonly List<string> unlocks = new List<string>();
        readonly List<TextMeshProUGUI> lineTexts = new List<TextMeshProUGUI>();
        RectTransform totalRoot;
        TextMeshProUGUI totalText;

        protected override void OnEnter()
        {
            age = 0f;
            revealed = 0;
            shownEmbers = -1;
            lines.Clear();
            unlocks.Clear();
            RewardSummary sum = G.Flow.LastSummary;
            RunResult r = G.Flow.LastResult;
            G.Nav.Reset(0);
            if (sum == null || r == null) return;
            lines.Add("처치 " + r.Kills + " ÷ 20  →  " + VUi.Colored("+" + F(sum.FromKills), VUi.Ember));
            lines.Add("생존 " + F(r.Minutes) + "분 × 5  →  " + VUi.Colored("+" + F(sum.FromMinutes), VUi.Ember));
            if (sum.FromBoss > 0f) lines.Add("보스  →  " + VUi.Colored("+" + F(sum.FromBoss), VUi.Ember));
            if (sum.ZoneMul != 1f) lines.Add("× 구역 " + r.Zone + "  (×" + F(sum.ZoneMul) + ")");
            if (sum.WinMul != 1f) lines.Add("× 승리  (×" + F(sum.WinMul) + ")");
            if (sum.EmberMul != 1f) lines.Add("× 혼불 냄새  (×" + F(sum.EmberMul) + ")");
            for (int i = 0; i < sum.NewUnlocks.Count; i++) unlocks.Add(UnlockText.Describe(sum.NewUnlocks[i]));
        }

        /// <summary>Esc·B = 성소로.</summary>
        public void Leave(VesselGame g)
        {
            g.Click(true);
            g.Flow.ToSanctum(g.Meta);
        }

        protected override void Build(RectTransform root)
        {
            lineTexts.Clear();
            totalRoot = null;
            Backdrop(root, 0.85f);
            var stage = VUi.Stage(root);
            RewardSummary sum = G.Flow.LastSummary;
            RunResult r = G.Flow.LastResult;
            if (sum == null || r == null)
            {
                G.Nav.Button(stage, "성소로", 960f - 200f, 500f, 400f, 80f, VUi.Confirm, () => Leave(G));
                return;
            }
            string head = r.EndReason == Core.Sim.RunEndReason.GaveUp ? "환생" : r.Victory ? "구역 돌파" : r.EndReason == Core.Sim.RunEndReason.TimeUp ? "시간 초과 — 보스를 못 잡음" : "그릇이 깨졌다";
            var ht = VUi.Line(stage, head, 64f, r.Victory ? VUi.Gold : new Color(0.75f, 0.85f, 1f), TextAlignmentOptions.Center);
            ht.fontStyle = FontStyles.Bold;
            VUi.Place(ht.rectTransform, 260f, 24f, 1400f, 84f);
            if (r.Victory)
            {
                var tr = VUi.Icon(stage, Icon("ui:trophy"));
                VUi.Place(tr.rectTransform, 960f - 330f, 30f, 72f, 72f);
            }
            var sub = VUi.Line(stage, Names.Job(r.JobId) + "  ·  " + r.Zone + "구역 " + Names.Zone(r.Zone), 24f, VUi.Sub, TextAlignmentOptions.Center);
            VUi.Place(sub.rectTransform, 560f, 108f, 800f, 32f);

            // ---- 왼쪽: 수치 ----
            var left = Pane(stage, 60f, 160f, 880f, 700f, "Stats");
            float x = 28f, y = 22f, w = 880f - 56f;
            Stat(left, "ui:cooldown", "생존", VUi.Clock(r.SurvivalSeconds), x, y);
            Stat(left, "ui:level", "레벨", r.Level.ToString(), x + 280f, y);
            Stat(left, "ui:kills", "처치", r.Kills.ToString(), x + 560f, y);
            y += 70f;
            Section(left, "가장 많이 피해를 준 스킬", x, y);
            y += 34f;
            float top = r.Skills.Count > 0 ? Mathf.Max(1f, r.Skills[0].Damage) : 1f;
            for (int i = 0; i < r.Skills.Count && i < 3; i++)
            {
                SkillResult sk = r.Skills[i];
                SkillDef d = SkillCatalog.Get(sk.Id);
                VUi.Tile(left, d != null ? Icon(d.IconKey) : null, x, y, 56f, VUi.Border, 4f);
                var n = VUi.Line(left, "<b>" + sk.Name + "</b>  " + VUi.Colored("Lv." + sk.Level + (sk.Level >= 3 ? (sk.Branch == Branch.B ? " B" : " A") : ""), VUi.Gold), 20f, Color.white);
                VUi.Place(n.rectTransform, x + 70f, y, w - 260f, 28f);
                VUi.Bar(left, x + 70f, y + 32f, w - 260f, 14f, d != null ? SkillFxView.ColorOf(d.Index) : Color.white, sk.Damage / top);
                var dv = VUi.Line(left, BuildSummary.Damage(sk.Damage), 20f, VUi.Sub, TextAlignmentOptions.MidlineRight);
                VUi.Place(dv.rectTransform, w - 170f, y + 14f, 170f, 30f);
                y += 68f;
            }
            y += 6f;
            Section(left, "담은 영혼", x, y);
            y += 32f;
            var seen = new List<string>();
            for (int i = 0; i < r.Souls.Count; i++) if (!seen.Contains(r.Souls[i])) seen.Add(r.Souls[i]);
            if (seen.Count == 0) { var none = VUi.Line(left, "없음", 19f, VUi.Sub); VUi.Place(none.rectTransform, x, y, 200f, 28f); y += 34f; }
            else
            {
                for (int i = 0; i < seen.Count && i < 10; i++)
                {
                    SoulDef sd = Souls.Get(seen[i]);
                    VUi.Tile(left, sd != null ? Icon(sd.IconKey) : null, x + i * 58f, y, 50f, VUi.Soul, 4f);
                }
                y += 60f;
            }
            Section(left, "합성", x, y);
            var fu = VUi.Line(left, r.Fusions.Count == 0 ? "없음" : FusionNames(r.Fusions), 19f, r.Fusions.Count == 0 ? VUi.Sub : new Color(1f, 0.7f, 0.4f), TextAlignmentOptions.MidlineLeft, 12f);
            VUi.Place(fu.rectTransform, x + 80f, y, w - 80f, 28f);
            y += 40f;
            if (unlocks.Count > 0)
            {
                var ut = VUi.Line(left, "새로 열림", 22f, VUi.Gold);
                ut.fontStyle = FontStyles.Bold;
                VUi.Place(ut.rectTransform, x, y, 300f, 30f);
                y += 34f;
                for (int i = 0; i < unlocks.Count && y < 700f - 30f; i++)
                {
                    var ul = VUi.Line(left, unlocks[i], 19f, Color.white, TextAlignmentOptions.MidlineLeft, 12f);
                    VUi.Place(ul.rectTransform, x + 14f, y, w - 14f, 28f);
                    y += 28f;
                }
            }

            // ---- 오른쪽: 혼불 합산 연출 ----
            var right = Pane(stage, 980f, 160f, 880f, 700f, "Embers");
            float rx = 28f, ry = 22f, rw = 880f - 56f;
            var ei = VUi.Icon(right, Icon("ui:soul"));
            VUi.Place(ei.rectTransform, rx, ry - 4f, 44f, 44f);
            var et = VUi.Line(right, "혼불", 26f, VUi.Ember);
            et.fontStyle = FontStyles.Bold;
            VUi.Place(et.rectTransform, rx + 52f, ry, 300f, 36f);
            ry += 52f;
            for (int i = 0; i < lines.Count; i++)
            {
                var lt = VUi.Line(right, lines[i], 24f, Color.white, TextAlignmentOptions.MidlineLeft);
                VUi.Place(lt.rectTransform, rx + 14f, ry, rw - 14f, 34f);
                lt.gameObject.SetActive(i < revealed);
                lineTexts.Add(lt);
                ry += 38f;
            }
            totalRoot = VUi.Rect(right, "Total");
            VUi.Place(totalRoot, rx, ry + 4f, rw, 70f);
            VUi.Rule(totalRoot, 0f, 0f, rw, 2f, new Color(1f, 1f, 1f, 0.35f));
            totalText = VUi.Line(totalRoot, "", 36f, Color.white, TextAlignmentOptions.MidlineLeft);
            totalText.fontStyle = FontStyles.Bold;
            VUi.Place(totalText.rectTransform, 0f, 10f, rw, 56f);
            totalRoot.gameObject.SetActive(revealed > lines.Count);

            ry = 440f;
            int need = Reincarnation.XpForNext(sum.StageAfter);
            var rb = VUi.Line(right, "윤회 " + sum.StageBefore + " → " + sum.StageAfter + "단계" + (sum.StageAfter > sum.StageBefore ? "  " + VUi.Colored("단계 오름", VUi.Soul) : ""), 22f, Color.white);
            VUi.Place(rb.rectTransform, rx, ry, rw, 30f);
            VUi.Bar(right, rx, ry + 38f, rw, 16f, VUi.Soul, G.Meta.RebirthStage >= Balance.RebirthMaxStage ? 1f : G.Meta.RebirthXp / (float)need);
            ry += 76f;
            var job = VUi.Icon(right, Icon("job:" + r.JobId));
            VUi.Place(job.rectTransform, rx, ry - 6f, 44f, 44f);
            var mt = VUi.Line(right, "직업 숙달 · " + Names.Job(r.JobId) + " 보스 " + sum.MasteryAfter + "/" + Balance.MasteryBossKills + (r.BossKilled ? "  " + VUi.Colored("+1", VUi.Gold) : ""), 22f, Color.white);
            VUi.Place(mt.rectTransform, rx + 54f, ry, rw - 54f, 32f);

            // ---- 버튼 ----
            bool retry = FlowRules.CanRetry(G.Meta, G.Flow.Job, G.Flow.Zone);
            G.Nav.Button(stage, "성소로", 960f - 440f, 900f, 420f, 86f, VUi.Confirm, () => Leave(G), true, null, 30f);
            G.Nav.Button(stage, "같은 그릇으로 바로 다시", 960f + 20f, 900f, 420f, 86f, VUi.Blue, () => { G.Click(); G.Flow.RetrySame(G.Meta); }, retry, Icon("job:" + r.JobId), 26f);
        }

        void Stat(RectTransform parent, string icon, string label, string value, float x, float y)
        {
            var box = VUi.Panel(parent, VUi.Slot, true, "Stat");
            VUi.Place(box.rectTransform, x, y, 264f, 58f);
            var ic = VUi.Icon(box.transform, Icon(icon));
            VUi.Place(ic.rectTransform, 8f, 7f, 44f, 44f);
            var l = VUi.Line(box.transform, label, 18f, VUi.Sub);
            VUi.Place(l.rectTransform, 58f, 0f, 80f, 58f);
            var v = VUi.Line(box.transform, value, 26f, Color.white, TextAlignmentOptions.MidlineRight);
            v.fontStyle = FontStyles.Bold;
            VUi.Place(v.rectTransform, 130f, 0f, 122f, 58f);
        }

        /// <summary>계산식이 한 줄씩(0.35초) + 합계가 0에서 올라감. 줄마다 소리.</summary>
        protected override void OnUpdate()
        {
            RewardSummary sum = G.Flow.LastSummary;
            if (sum == null) return;
            age += Time.unscaledDeltaTime;
            int want = Mathf.Min(lines.Count + 1, Mathf.FloorToInt(age / LineGap));
            while (revealed < want)
            {
                revealed++;
                G.Audio.Play(revealed > lines.Count ? "levelup" : "ember");
                if (revealed - 1 < lineTexts.Count) lineTexts[revealed - 1].gameObject.SetActive(true);
                if (revealed > lines.Count && totalRoot != null) totalRoot.gameObject.SetActive(true);
            }
            if (revealed > lines.Count && totalText != null)
            {
                float t = Mathf.Clamp01((age - lines.Count * LineGap - LineGap) / 0.8f + 0.2f);
                int shown = Mathf.RoundToInt(sum.Embers * t);
                if (shown != shownEmbers)
                {
                    shownEmbers = shown;
                    totalText.text = VUi.Colored("= +" + shown, VUi.Ember) + "   " + VUi.Colored("(보유 " + G.Meta.Embers + ")", VUi.Sub);
                }
            }
        }

        static string FusionNames(List<string> ids)
        {
            var names = new string[ids.Count];
            for (int i = 0; i < ids.Count; i++) { FusionDef f = Fusions.Get(ids[i]); names[i] = f != null ? f.Name : ids[i]; }
            return string.Join(", ", names);
        }

        static string F(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
    }
}
