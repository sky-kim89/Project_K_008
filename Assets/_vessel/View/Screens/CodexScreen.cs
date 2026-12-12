namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Meta;
    using Vessel.Core.Skills;

    /// <summary>
    /// S15 도감 (기획서 12.3, 첫 플레이어블 △ = 스킬·합성 탭) + 성소 "기록" 버튼이 여는 기록 탭.
    /// 스킬: 직업별 목록 → 고른 스킬의 Lv.1~5와 두 갈래를 한 줄 그림(단계 칸)으로, **안 써 본 단계는 흐리게**(MetaState.SeenSkillStages).
    /// 합성: 발견한 조합 = 재료 2개 → 결과 / 미발견 = ??? + 재료 한쪽 힌트. 기록: 구역별 최고 생존, 누적 수치.
    /// </summary>
    public sealed class CodexScreen
    {
        static readonly string[] Groups = { "swordsman", "archer", "fire_mage", "" };
        int focusedSkill;

        public void Enter(VesselGame g) { g.Nav.Reset(0); }

        public void Draw(VesselGame g)
        {
            float sc = GuiKit.Scale;
            MetaState m = g.Meta;
            Flow f = g.Flow;
            GuiKit.Shadowed(new Rect(0, 24 * sc, Screen.width, 50 * sc), "도감", GuiKit.Big);

            // 탭 3개 + 뒤로 (Nav 0~3)
            float tx = Screen.width * 0.5f - 660 * sc;
            string[] tabs = { "스킬", "합성", "기록" };
            for (int i = 0; i < tabs.Length; i++)
            {
                var r = new Rect(tx + i * 330 * sc, 84 * sc, 310 * sc, 56 * sc);
                if (g.Nav.Item(r, ((int)f.Codex == i ? "● " : "") + tabs[i], true, (int)f.Codex == i)) { g.Click(); f.Codex = (CodexTab)i; g.Nav.Focus = i; }
            }
            if (g.Nav.Item(new Rect(tx + 990 * sc, 84 * sc, 330 * sc, 56 * sc), "뒤로")) { g.Click(true); f.Back(m); return; }

            var area = new Rect(Screen.width * 0.5f - 880 * sc, 160 * sc, 1760 * sc, 880 * sc);
            GuiKit.Rect(area, GuiKit.Panel);
            switch (f.Codex)
            {
                case CodexTab.Skills: DrawSkills(g, area); break;
                case CodexTab.Fusions: DrawFusions(g, area); break;
                default: DrawRecords(g, area); break;
            }
        }

        void DrawSkills(VesselGame g, Rect area)
        {
            float sc = GuiKit.Scale;
            MetaState m = g.Meta;
            float x = area.x + 20 * sc, y = area.y + 16 * sc;
            var all = SkillCatalog.All;
            int listed = 0;
            SkillDef focus = null;
            for (int gi = 0; gi < Groups.Length; gi++)
            {
                GUI.Label(new Rect(x, y, 500 * sc, 28 * sc), "<color=#ffd966>" + (Groups[gi] == "" ? "공통" : Names.Job(Groups[gi])) + "</color>", GuiKit.Small);
                y += 28 * sc;
                for (int i = 0; i < all.Length; i++)
                {
                    SkillDef d = all[i];
                    if (d.IsUltimate || d.IsFusion || d.Job != Groups[gi]) continue;
                    var r = new Rect(x, y, 520 * sc, 40 * sc);
                    bool focused;
                    if (g.Nav.Slot(r, out focused)) { g.Click(); focusedSkill = listed; }
                    if (focused) focusedSkill = listed;
                    if (listed == focusedSkill) focus = d;
                    GuiKit.Rect(r, listed == focusedSkill ? new Color(0.28f, 0.22f, 0.42f, 0.9f) : new Color(1f, 1f, 1f, 0.03f));
                    if (focused) GuiKit.Frame(r, GuiKit.Gold, 2f * sc);
                    IconBridge.Draw(new Rect(r.x + 4 * sc, r.y + 4 * sc, 32 * sc, 32 * sc), g.Icons != null ? g.Icons.Icon(d.IconKey) : null, Color.white);
                    int seen = SeenCount(m, d);
                    GUI.Label(new Rect(r.x + 44 * sc, r.y + 6 * sc, r.width - 50 * sc, 30 * sc), d.Name + "  <color=#888888>" + seen + "/8</color>", GuiKit.Small);
                    y += 44 * sc;
                    listed++;
                }
                y += 6 * sc;
            }
            if (focus == null) return;

            // 고른 스킬: Lv.1 → Lv.2 → (A 3 4 5 / B 3 4 5) 한 줄 그림
            float px = area.x + 600 * sc, py = area.y + 20 * sc, pw = area.width - 620 * sc;
            IconBridge.Draw(new Rect(px, py, 80 * sc, 80 * sc), g.Icons != null ? g.Icons.Icon(focus.IconKey) : null, Color.white);
            GUI.Label(new Rect(px + 96 * sc, py + 6 * sc, pw, 40 * sc), "<b>" + focus.Name + "</b>", GuiKit.Label);
            GUI.Label(new Rect(px + 96 * sc, py + 44 * sc, pw, 30 * sc), "<color=#888888>밝은 칸 = 판에서 써 본 단계</color>", GuiKit.Small);
            py += 110 * sc;
            float cw = (pw - 40 * sc) / 5f, ch = 150 * sc;
            Stage(g, focus, 1, Branch.None, new Rect(px, py + ch * 0.5f, cw - 10 * sc, ch));
            Stage(g, focus, 2, Branch.None, new Rect(px + cw, py + ch * 0.5f, cw - 10 * sc, ch));
            for (int lv = 3; lv <= 5; lv++)
            {
                Stage(g, focus, lv, Branch.A, new Rect(px + cw * (lv - 1), py - 10 * sc, cw - 10 * sc, ch));
                Stage(g, focus, lv, Branch.B, new Rect(px + cw * (lv - 1), py + ch + 10 * sc, cw - 10 * sc, ch));
            }
            GUI.Label(new Rect(px + cw * 2, py - 40 * sc, cw * 3, 28 * sc), "<color=#5a9cff>A 갈래</color>", GuiKit.Small);
            GUI.Label(new Rect(px + cw * 2, py + 2 * ch + 24 * sc, cw * 3, 28 * sc), "<color=#ff9a33>B 갈래</color>", GuiKit.Small);
        }

        void Stage(VesselGame g, SkillDef d, int lv, Branch b, Rect r)
        {
            float sc = GuiKit.Scale;
            bool seen = g.Meta.SeenSkillStages.Contains(RunResult.StageKey(d.Id, lv, b));
            Color edge = b == Branch.A ? new Color(0.35f, 0.6f, 1f) : b == Branch.B ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.9f, 0.5f);
            GuiKit.Rect(r, seen ? new Color(0.2f, 0.18f, 0.28f, 0.95f) : new Color(0.08f, 0.08f, 0.1f, 0.8f));
            GuiKit.Frame(r, seen ? edge : new Color(edge.r, edge.g, edge.b, 0.25f), 2f * sc);
            string text = d.TextFor(lv, b);
            GUI.Label(new Rect(r.x + 8 * sc, r.y + 6 * sc, r.width - 16 * sc, 26 * sc), (seen ? "" : "<color=#666666>") + "Lv." + lv + (lv >= 3 ? (b == Branch.B ? " B" : " A") : "") + (seen ? "" : "</color>"), GuiKit.Small);
            GUI.Label(new Rect(r.x + 8 * sc, r.y + 32 * sc, r.width - 16 * sc, r.height - 36 * sc), seen ? text : "<color=#555555>" + text + "</color>", GuiKit.Tiny);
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

        void DrawFusions(VesselGame g, Rect area)
        {
            float sc = GuiKit.Scale;
            MetaState m = g.Meta;
            float x = area.x + 30 * sc, y = area.y + 24 * sc, w = area.width - 60 * sc;
            var all = Fusions.All;
            for (int i = 0; i < all.Length; i++)
            {
                FusionDef f = all[i];
                bool found = m.SeenFusions.Contains(f.Id);
                SkillDef a = SkillCatalog.Get(f.SkillA);
                var r = new Rect(x, y, w, 150 * sc);
                GuiKit.Rect(r, found ? new Color(0.2f, 0.16f, 0.14f, 0.95f) : new Color(0.08f, 0.08f, 0.1f, 0.85f));
                IconBridge.Draw(new Rect(r.x + 16 * sc, r.y + 30 * sc, 80 * sc, 80 * sc), a != null && g.Icons != null ? g.Icons.Icon(a.IconKey) : null, Color.white);
                GUI.Label(new Rect(r.x + 110 * sc, r.y + 50 * sc, 40 * sc, 40 * sc), "+", GuiKit.Big);
                string matB = BuildSummary.MaterialName(f);
                if (found)
                {
                    GUI.Label(new Rect(r.x + 160 * sc, r.y + 20 * sc, w - 180 * sc, 34 * sc), (a != null ? a.Name + " Lv.5" : f.SkillA) + "  +  " + matB + "   →   <b><color=#ffb366>" + f.Name + "</color></b>", GuiKit.Label);
                    GUI.Label(new Rect(r.x + 160 * sc, r.y + 62 * sc, w - 180 * sc, 80 * sc), f.Text, GuiKit.Small);
                }
                else
                {
                    GUI.Label(new Rect(r.x + 160 * sc, r.y + 20 * sc, w - 180 * sc, 34 * sc), "<color=#888888>???</color>", GuiKit.Label);
                    GUI.Label(new Rect(r.x + 160 * sc, r.y + 62 * sc, w - 180 * sc, 60 * sc), "<color=#888888>힌트: " + (a != null ? a.Name : f.SkillA) + "을(를) 완성하면 …</color>", GuiKit.Small);
                }
                y += 166 * sc;
            }
        }

        void DrawRecords(VesselGame g, Rect area)
        {
            float sc = GuiKit.Scale;
            MetaState m = g.Meta;
            float x = area.x + 30 * sc, y = area.y + 24 * sc;
            GUI.Label(new Rect(x, y, 800 * sc, 30 * sc), "<color=#ffd966>구역별 최고 기록</color>", GuiKit.Label);
            y += 40 * sc;
            for (int z = 1; z <= Names.ZoneCount; z++)
            {
                float best;
                bool has = m.BestSurvival.TryGetValue(z, out best);
                string line = z + "구역 " + Names.Zone(z) + " — " + (has ? Clock(best) + (m.ZonesCleared.Contains(z) ? "  돌파" : "") : "<color=#666666>기록 없음</color>");
                GUI.Label(new Rect(x, y, 800 * sc, 30 * sc), line, GuiKit.Small);
                y += 30 * sc;
            }
            float x2 = area.x + area.width * 0.5f, y2 = area.y + 24 * sc;
            GUI.Label(new Rect(x2, y2, 800 * sc, 30 * sc), "<color=#ffd966>누적</color>", GuiKit.Label);
            y2 += 40 * sc;
            string[,] rows =
            {
                { "환생", m.Reincarnations.ToString() }, { "윤회 단계", m.RebirthStage.ToString() },
                { "판", m.Counter("runs").ToString() }, { "승리", m.Counter("wins").ToString() }, { "죽음", m.Counter("deaths").ToString() },
                { "처치", m.Counter("kills").ToString() }, { "정예 처치", m.Counter("elite_kills").ToString() }, { "분신 처치", m.Counter("clone_kills").ToString() },
                { "한 판 최다 처치", m.Counter("max_kills_run").ToString() }, { "한 판 최고 레벨", m.Counter("max_level_run").ToString() },
                { "한 판 최다 합성", m.Counter("max_fusions_run").ToString() }, { "모은 혼불 합계", m.TotalEmbersEarned.ToString() },
                { "담아 본 영혼", m.SeenSouls.Count + "종" }, { "본 스킬 단계", m.SeenSkillStages.Count.ToString() },
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                GUI.Label(new Rect(x2, y2, 400 * sc, 30 * sc), rows[i, 0], GuiKit.Small);
                GUI.Label(new Rect(x2 + 400 * sc, y2, 300 * sc, 30 * sc), rows[i, 1], GuiKit.Small);
                y2 += 30 * sc;
            }
        }

        static string Clock(float t)
        {
            int sec = (int)t;
            return (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
        }
    }
}
