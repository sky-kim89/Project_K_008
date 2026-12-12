namespace Vessel.View
{
    using System.Collections.Generic;
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Meta;
    using Vessel.Core.Skills;

    /// <summary>
    /// S15 도감 (기획서 12.3, 첫 플레이어블 △ = 스킬·합성 탭) + 성소 "기록" 버튼이 여는 기록 탭 — M7b uGUI(원작 탭 버튼: 고른 탭 파랑).
    /// 스킬: 직업별 목록(원작 아이콘) → 고른 스킬의 아이콘·무슨 스킬인지 + Lv.1~5와 두 갈래를 단계 칸으로, **안 써 본 단계는 흐리게**(MetaState.SeenSkillStages).
    /// 합성: 발견한 조합 = 재료 A 아이콘 + 재료 B 아이콘 → 결과 / 미발견 = ??? + 재료 한쪽 힌트. 기록: 구역별 최고 생존, 누적 수치.
    /// </summary>
    public sealed class CodexScreen : MenuScreen
    {
        static readonly string[] Groups = { "swordsman", "archer", "fire_mage", "" };
        const int ListStart = 4;           // Nav 0~2 탭, 3 뒤로, 4~ 스킬 목록
        readonly List<SkillDef> listed = new List<SkillDef>();
        int focusedSkill, shownDetail = -1;
        RectTransform detail;

        protected override void OnEnter()
        {
            G.Nav.Reset((int)G.Flow.Codex);
            shownDetail = -1;
        }

        protected override void Build(RectTransform root)
        {
            MetaState m = G.Meta;
            Flow f = G.Flow;
            Backdrop(root, 0.85f);
            var stage = VUi.Stage(root);
            Title(stage, "도감", false);

            string[] tabs = { "스킬", "합성", "기록" };
            string[] tabIcons = { "ui:skill", "ui:soul", "ui:trophy" };
            float tx = 960f - 700f;
            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i;
                bool on = (int)f.Codex == i;
                G.Nav.Button(stage, tabs[i], tx + i * 350f, 100f, 330f, 64f, on ? VUi.Blue : VUi.Quiet, () => { G.Click(); G.Flow.Codex = (CodexTab)tab; G.Nav.Focus = tab; MarkDirty(); }, true, Icon(tabIcons[i]), 24f);
            }
            G.Nav.Button(stage, "뒤로", tx + 3f * 350f, 100f, 350f, 64f, VUi.Quiet, () => { G.Click(true); G.Flow.Back(G.Meta); }, true, null, 24f);

            var area = Pane(stage, 60f, 186f, 1800f, 860f, "Area");
            detail = null;
            listed.Clear();
            switch (f.Codex)
            {
                case CodexTab.Skills: BuildSkills(area); break;
                case CodexTab.Fusions: BuildFusions(area); break;
                default: BuildRecords(area); break;
            }
        }

        void BuildSkills(RectTransform area)
        {
            MetaState m = G.Meta;
            float x = 24f, y = 18f;
            var all = SkillCatalog.All;
            for (int gi = 0; gi < Groups.Length; gi++)
            {
                var gh = VUi.Line(area, Groups[gi] == "" ? "공통" : Names.Job(Groups[gi]), 19f, VUi.Gold);
                VUi.Place(gh.rectTransform, x, y, 300f, 26f);
                y += 28f;
                for (int i = 0; i < all.Length; i++)
                {
                    SkillDef d = all[i];
                    if (d.IsUltimate || d.IsFusion || d.Job != Groups[gi]) continue;
                    int index = listed.Count;
                    listed.Add(d);
                    bool on = index == focusedSkill;
                    Color fill = on ? VUi.Selected : VUi.Slot;
                    var row = VUi.Framed(area, fill, VUi.Border, 2f, "Skill");
                    VUi.Place(row, x, y, 520f, 46f);
                    var ic = VUi.Icon(row, Icon(d.IconKey));
                    VUi.Place(ic.rectTransform, 6f, 4f, 38f, 38f);
                    int seen = SeenCount(m, d);
                    var n = VUi.Line(row, d.Name + "  " + VUi.Colored(seen + "/8", seen == 8 ? VUi.Gold : VUi.Section), 20f, Color.white, TextAlignmentOptions.MidlineLeft);
                    VUi.Place(n.rectTransform, 54f, 0f, 450f, 46f);
                    G.Nav.RegisterFramed(row, null, fill, VUi.Border, () => { G.Click(); focusedSkill = index; MarkDirty(); });
                    y += 50f;
                }
                y += 8f;
            }
            detail = VUi.Rect(area, "Detail");
            VUi.Place(detail, 580f, 0f, 1800f - 580f, 860f);
            shownDetail = -1;
        }

        protected override void OnUpdate()
        {
            if (detail == null || listed.Count == 0) return;
            int focus = G.Nav.Focus - ListStart;
            if (focus >= 0 && focus < listed.Count) focusedSkill = focus;
            int key = Mathf.Clamp(focusedSkill, 0, listed.Count - 1);
            if (key == shownDetail) return;
            shownDetail = key;
            SoulUi.Clear(detail);
            BuildDetail(detail, listed[key]);
        }

        void BuildDetail(RectTransform pane, SkillDef d)
        {
            float x = 20f, y = 22f, w = 1800f - 580f - 50f;
            VUi.Tile(pane, Icon(d.IconKey), x, y, 92f, VUi.Gold, 6f);
            var n = VUi.Line(pane, d.Name, 34f, Color.white, TextAlignmentOptions.MidlineLeft);
            n.fontStyle = FontStyles.Bold;
            VUi.Place(n.rectTransform, x + 110f, y, w - 110f, 44f);
            var sub = VUi.Line(pane, (d.Job == "" ? "공통" : Names.Job(d.Job)) + (d.IsMovement ? " · 이동형" : "") + "  ·  밝은 칸 = 판에서 써 본 단계", 18f, VUi.Sub, TextAlignmentOptions.MidlineLeft);
            VUi.Place(sub.rectTransform, x + 110f, y + 48f, w - 110f, 28f);
            y += 108f;
            y += VUi.Paragraph(pane, About.Skill(d), x, y, w, 21f, new Color(0.92f, 0.93f, 0.96f)) + 18f;

            // Lv.1 → Lv.2 → (A 3 4 5 / B 3 4 5)
            float cw = (w - 16f) / 5f, ch = 170f;
            float py = y + 40f;
            Stage(pane, d, 1, Branch.None, x, py + ch * 0.5f + 10f, cw - 12f, ch);
            Stage(pane, d, 2, Branch.None, x + cw, py + ch * 0.5f + 10f, cw - 12f, ch);
            for (int lv = 3; lv <= 5; lv++)
            {
                Stage(pane, d, lv, Branch.A, x + cw * (lv - 1), py, cw - 12f, ch);
                Stage(pane, d, lv, Branch.B, x + cw * (lv - 1), py + ch + 20f, cw - 12f, ch);
            }
            var a = VUi.Line(pane, "A 갈래", 19f, VUi.BranchA);
            VUi.Place(a.rectTransform, x + cw * 2f, py - 30f, 200f, 26f);
            var b = VUi.Line(pane, "B 갈래", 19f, VUi.BranchB);
            VUi.Place(b.rectTransform, x + cw * 2f, py + 2f * ch + 26f, 200f, 26f);
            var uses = About.FusionUses(d.Id);
            if (uses.Count > 0)
            {
                var fu = VUi.Line(pane, "합성 재료: " + uses[0], 19f, new Color(1f, 0.7f, 0.4f), TextAlignmentOptions.MidlineLeft, 13f);
                VUi.Place(fu.rectTransform, x, py + 2f * ch + 60f, w, 28f);
            }
        }

        void Stage(RectTransform pane, SkillDef d, int lv, Branch b, float x, float y, float w, float h)
        {
            bool seen = G.Meta.SeenSkillStages.Contains(RunResult.StageKey(d.Id, lv, b));
            Color edge = b == Branch.A ? VUi.BranchA : b == Branch.B ? VUi.BranchB : VUi.PipOn;
            var box = VUi.Framed(pane, seen ? VUi.Selected : VUi.Inset, seen ? edge : new Color(edge.r, edge.g, edge.b, 0.25f), 2f, "Stage");
            VUi.Place(box, x, y, w, h);
            var t = VUi.Line(box, "Lv." + lv + (lv >= 3 ? (b == Branch.B ? " B" : " A") : ""), 19f, seen ? Color.white : VUi.Section);
            t.fontStyle = FontStyles.Bold;
            VUi.Place(t.rectTransform, 10f, 6f, w - 20f, 26f);
            var body = VUi.Text(box, "", 16f, seen ? new Color(0.9f, 0.92f, 0.96f) : new Color(0.45f, 0.47f, 0.52f), TextAlignmentOptions.TopLeft);
            body.text = VUi.Wrap(body, d.TextFor(lv, b), w - 24f);
            VUi.Place(body.rectTransform, 10f, 36f, w - 20f, h - 40f);
        }

        static int SeenCount(MetaState m, SkillDef d)
        {
            int n = 0;
            if (m.SeenSkillStages.Contains(RunResult.StageKey(d.Id, 1, Branch.None))) n++;
            if (m.SeenSkillStages.Contains(RunResult.StageKey(d.Id, 2, Branch.None))) n++;
            for (int lv = 3; lv <= 5; lv++)
            {
                if (m.SeenSkillStages.Contains(RunResult.StageKey(d.Id, lv, Branch.A))) n++;
                if (m.SeenSkillStages.Contains(RunResult.StageKey(d.Id, lv, Branch.B))) n++;
            }
            return n;
        }

        void BuildFusions(RectTransform area)
        {
            MetaState m = G.Meta;
            float x = 28f, y = 24f, w = 1800f - 56f;
            var all = Fusions.All;
            for (int i = 0; i < all.Length; i++)
            {
                FusionDef f = all[i];
                bool found = m.SeenFusions.Contains(f.Id);
                SkillDef a = SkillCatalog.Get(f.SkillA);
                var row = VUi.Framed(area, found ? new Color(0.2f, 0.14f, 0.1f, 1f) : VUi.Inset, found ? new Color(1f, 0.55f, 0.25f) : VUi.Border, 2f, "Fusion");
                VUi.Place(row, x, y, w, 180f);
                VUi.Tile(row, a != null ? Icon(a.IconKey) : null, 20f, 46f, 88f, VUi.Border, 6f);
                Mark(row, "+", 140f, 90f);
                VUi.Tile(row, found ? MaterialIcon(f) : null, 172f, 46f, 88f, VUi.Border, 6f);
                if (!found) { var q = VUi.Line(row, "?", 40f, VUi.Section, TextAlignmentOptions.Center); VUi.Place(q.rectTransform, 172f, 46f, 88f, 88f); }
                Mark(row, "→", 296f, 90f);
                VUi.Tile(row, found && a != null ? Icon(a.IconKey) : null, 330f, 36f, 108f, found ? VUi.Gold : VUi.Border, 6f);
                string matB = BuildSummary.MaterialName(f);
                if (found)
                {
                    var t = VUi.Line(row, VUi.Colored(f.Name, new Color(1f, 0.7f, 0.4f)) + "   " + VUi.Colored(About.FusionKindName(f.Kind), VUi.Sub), 28f, Color.white);
                    t.fontStyle = FontStyles.Bold;
                    VUi.Place(t.rectTransform, 470f, 20f, w - 490f, 38f);
                    var mat = VUi.Line(row, (a != null ? a.Name + " Lv.5" : f.SkillA) + "  +  " + matB, 20f, VUi.Sub);
                    VUi.Place(mat.rectTransform, 470f, 62f, w - 490f, 28f);
                    VUi.Paragraph(row, f.Text, 470f, 98f, w - 490f, 20f, Color.white);
                }
                else
                {
                    var t = VUi.Line(row, "???", 28f, VUi.Section);
                    VUi.Place(t.rectTransform, 470f, 30f, w - 490f, 38f);
                    var hint = VUi.Line(row, "힌트: " + (a != null ? a.Name : f.SkillA) + "을(를) 완성하면 …", 20f, VUi.Sub);
                    VUi.Place(hint.rectTransform, 470f, 80f, w - 490f, 30f);
                }
                y += 196f;
            }
        }

        static void Mark(RectTransform parent, string text, float cx, float cy)
        {
            var t = VUi.Text(parent, text, 34f, VUi.Gold, TextAlignmentOptions.Center);
            VUi.PlaceCentered(t.rectTransform, cx, cy, 40f, 50f);
        }

        Sprite MaterialIcon(FusionDef f)
        {
            switch (f.Kind)
            {
                case FusionKind.Awaken: { var p = Passives.Get(f.MaterialB); return p != null ? Icon(p.IconKey) : null; }
                case FusionKind.Merge: { var s = SkillCatalog.Get(f.MaterialB); return s != null ? Icon(s.IconKey) : null; }
                default: { var so = Souls.Get(f.MaterialB); return so != null ? Icon(so.IconKey) : null; }
            }
        }

        void BuildRecords(RectTransform area)
        {
            MetaState m = G.Meta;
            float x = 40f, y = 30f;
            var head = VUi.Line(area, "구역별 최고 기록", 24f, VUi.Gold);
            head.fontStyle = FontStyles.Bold;
            VUi.Place(head.rectTransform, x, y, 800f, 32f);
            y += 48f;
            for (int z = 1; z <= Names.ZoneCount; z++)
            {
                float best;
                bool has = m.BestSurvival.TryGetValue(z, out best);
                var row = VUi.Panel(area, z % 2 == 0 ? VUi.Slot : VUi.Header, true, "Zone");
                VUi.Place(row.rectTransform, x, y, 800f, 52f);
                var n = VUi.Line(row.transform, z + "구역 " + Names.Zone(z), 21f, has ? Color.white : VUi.Section);
                VUi.Place(n.rectTransform, 16f, 0f, 400f, 52f);
                var v = VUi.Line(row.transform, has ? VUi.Clock(best) + (m.ZonesCleared.Contains(z) ? "  " + VUi.Colored("돌파", VUi.Gold) : "") : "기록 없음", 21f, has ? Color.white : VUi.Section, TextAlignmentOptions.MidlineRight);
                VUi.Place(v.rectTransform, 400f, 0f, 340f, 52f);
                if (m.ZonesCleared.Contains(z)) { var tr = VUi.Icon(row.transform, Icon("ui:trophy")); VUi.Place(tr.rectTransform, 750f, 6f, 40f, 40f); }
                y += 58f;
            }
            float x2 = 940f, y2 = 30f;
            var h2 = VUi.Line(area, "누적", 24f, VUi.Gold);
            h2.fontStyle = FontStyles.Bold;
            VUi.Place(h2.rectTransform, x2, y2, 800f, 32f);
            y2 += 48f;
            string[,] rows =
            {
                { "ui:soul_stone", "환생", m.Reincarnations.ToString() }, { "ui:level", "윤회 단계", m.RebirthStage.ToString() },
                { "ui:map", "판", m.Counter("runs").ToString() }, { "ui:trophy", "승리", m.Counter("wins").ToString() }, { "ui:kills", "죽음", m.Counter("deaths").ToString() },
                { "ui:kills", "처치", m.Counter("kills").ToString() }, { "ui:kills", "정예 처치", m.Counter("elite_kills").ToString() }, { "skill:phantom_dance", "분신 처치", m.Counter("clone_kills").ToString() },
                { "ui:kills", "한 판 최다 처치", m.Counter("max_kills_run").ToString() }, { "ui:level", "한 판 최고 레벨", m.Counter("max_level_run").ToString() },
                { "ui:soul", "한 판 최다 합성", m.Counter("max_fusions_run").ToString() }, { "ui:soul", "모은 혼불 합계", m.TotalEmbersEarned.ToString() },
                { "ui:soul_stone", "담아 본 영혼", m.SeenSouls.Count + "종" }, { "ui:skill", "본 스킬 단계", m.SeenSkillStages.Count.ToString() },
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                var ic = VUi.Icon(area, Icon(rows[i, 0]));
                VUi.Place(ic.rectTransform, x2, y2 + 4f, 36f, 36f);
                var l = VUi.Line(area, rows[i, 1], 21f, VUi.Sub);
                VUi.Place(l.rectTransform, x2 + 48f, y2, 400f, 44f);
                var v = VUi.Line(area, rows[i, 2], 22f, Color.white, TextAlignmentOptions.MidlineRight);
                VUi.Place(v.rectTransform, x2 + 450f, y2, 340f, 44f);
                y2 += 50f;
            }
        }
    }
}
