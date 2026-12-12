namespace Vessel.View
{
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Meta;
    using Vessel.Core.Skills;

    /// <summary>
    /// S04 그릇 선택 (기획서 12.3) — M7b uGUI. 왼쪽 원작 판 안 직업 격자 18칸(6×3): 열린 것 = 원작 직업 아이콘 + 이름,
    /// **잠긴 것 = 어두운 실루엣 + 자물쇠 + 해금 조건 한 줄**, 열렸지만 이 빌드에 없는 것 = 흐리게 "준비 중".
    /// 오른쪽 판: 포커스한 직업 — 아이콘·이름·숙달 막대, **시작 스킬**(아이콘·무슨 스킬인지·Lv.1·두 갈래 A/B 끝 모습), 직업 재능(아이콘 + 설명), 필살기.
    /// 아래 계승 재능 칸 4개(첫 플레이어블은 잠김 표시만). 입력: 방향키·스틱 격자 이동, Enter/A 고름(이미 고른 칸을 한 번 더 = 다음), 다음 / 뒤로.
    /// 잠긴 직업은 고를 수 없음 — 판단은 코어 Flow.PickJob/FlowRules.
    /// </summary>
    public sealed class VesselSelectScreen : MenuScreen
    {
        const int Cols = 6;
        const float Cell = 150f, CellH = 186f, CellGap = 12f, GridX = 70f, GridY = 130f;
        RectTransform preview;
        int shownFocus = -1;

        protected override void OnEnter()
        {
            string[] jobs = Names.AllJobs;
            int idx = 0;
            for (int i = 0; i < jobs.Length; i++) if (jobs[i] == G.Flow.Job) idx = i;
            G.Nav.Reset(idx);
            shownFocus = -1;
        }

        protected override void Build(RectTransform root)
        {
            MetaState m = G.Meta;
            Flow f = G.Flow;
            Backdrop(root, 0.82f);
            var stage = VUi.Stage(root);
            Title(stage, "그릇 선택");

            var gridPane = Pane(stage, GridX - 20f, GridY - 20f, Cols * (Cell + CellGap) - CellGap + 40f, 3 * (CellH + CellGap) - CellGap + 40f, "Jobs");
            string[] jobs = Names.AllJobs;
            for (int i = 0; i < jobs.Length; i++)
            {
                string id = jobs[i];
                JobState state = FlowRules.StateOf(m, id);
                bool picked = id == f.Job;
                Color fill = picked ? VUi.Selected : VUi.Slot;
                var cell = VUi.Framed(gridPane, fill, picked ? VUi.Blue : VUi.Border, 2f, "Job");
                VUi.Place(cell, 20f + (i % Cols) * (Cell + CellGap), 20f + (i / Cols) * (CellH + CellGap), Cell, CellH);
                Sprite sp = Icon("job:" + id);
                TextMeshProUGUI label;
                if (state == JobState.Locked)
                {
                    var icon = VUi.Icon(cell, sp, new Color(0f, 0f, 0f, 0.85f));
                    VUi.Place(icon.rectTransform, 20f, 10f, Cell - 40f, Cell - 40f);
                    var lockIcon = VUi.Icon(cell, Icon("ui:lock"));
                    VUi.PlaceCentered(lockIcon.rectTransform, Cell * 0.5f, 10f + (Cell - 40f) * 0.5f, 46f, 46f);
                    label = VUi.Text(cell, FlowRules.LockText("job:" + id), 14f, VUi.Sub, TextAlignmentOptions.Top);
                    VUi.Place(label.rectTransform, 6f, Cell - 26f, Cell - 12f, CellH - Cell + 20f);
                }
                else
                {
                    var icon = VUi.Icon(cell, sp, state == JobState.Open ? Color.white : new Color(1f, 1f, 1f, 0.35f));
                    VUi.Place(icon.rectTransform, 20f, 10f, Cell - 40f, Cell - 40f);
                    label = VUi.Line(cell, Names.Job(id), 21f, state == JobState.Open ? Color.white : VUi.Sub, TextAlignmentOptions.Center);
                    VUi.Place(label.rectTransform, 4f, Cell - 26f, Cell - 8f, 30f);
                    if (state == JobState.NotInBuild)
                    {
                        var soon = VUi.Line(cell, "준비 중", 15f, VUi.Section, TextAlignmentOptions.Center);
                        VUi.Place(soon.rectTransform, 4f, Cell + 4f, Cell - 8f, 22f);
                    }
                }
                string jobId = id;
                G.Nav.RegisterFramed(cell, null, fill, picked ? VUi.Blue : VUi.Border, () =>
                {
                    if (jobId == G.Flow.Job && FlowRules.StateOf(G.Meta, jobId) == JobState.Open) { G.Click(); G.Flow.ConfirmJob(G.Meta); return; }
                    if (G.Flow.PickJob(G.Meta, jobId)) { G.Click(); MarkDirty(); }
                    else G.Audio.Play("UI_Click_Back");
                });
            }

            // ---- 아래: 계승 재능 칸 4개 (잠김 표시만, 기획서 12.1) ----
            float iy = GridY + 3 * (CellH + CellGap) + 40f;
            Section(stage, "계승 재능", GridX - 10f, iy);
            for (int k = 1; k <= 4; k++)
            {
                bool open = m.IsUnlocked("inherit:" + k);
                var slot = VUi.Framed(stage, VUi.Inset, VUi.Border, 2f, "Inherit");
                VUi.Place(slot, GridX - 10f + (k - 1) * 236f, iy + 34f, 224f, 92f);
                var li = VUi.Icon(slot, Icon("ui:lock"), open ? new Color(1f, 1f, 1f, 0.25f) : Color.white);
                VUi.Place(li.rectTransform, 10f, 22f, 46f, 46f);
                var lt = VUi.Text(slot, open ? "열림 (꽂기는 다음 빌드)" : FlowRules.LockText("inherit:" + k), 15f, VUi.Sub, TextAlignmentOptions.MidlineLeft);
                VUi.Place(lt.rectTransform, 62f, 6f, 156f, 80f);
            }

            // ---- 오른쪽: 미리보기 판 ----
            var pane = Pane(stage, 1080f, 110f, 790f, 760f, "Preview");
            preview = VUi.Rect(pane, "Body");
            VUi.Stretch(preview);
            shownFocus = -1;

            // ---- 버튼 ----
            bool can = FlowRules.JobSelectable(m, f.Job);
            G.Nav.Button(stage, "다음  ·  " + Names.Job(f.Job), 1080f, 900f, 440f, 86f, VUi.Confirm, () => { G.Click(); G.Flow.ConfirmJob(G.Meta); }, can, null, 28f);
            G.Nav.Button(stage, "뒤로", 1540f, 900f, 330f, 86f, VUi.Quiet, () => { G.Click(true); G.Flow.Back(G.Meta); }, true, null, 26f);
            KeyHint(stage, "방향키·스틱 고르기 · Enter·A 정하기(한 번 더 = 다음) · Esc·B 뒤로");
        }

        protected override void OnUpdate()
        {
            // 포커스한 직업이 바뀌면 오른쪽 판만 다시 (격자 칸 = Nav 0~17)
            string[] jobs = Names.AllJobs;
            int focus = G.Nav.Focus;
            string id = focus >= 0 && focus < jobs.Length ? jobs[focus] : G.Flow.Job;
            int key = System.Array.IndexOf(jobs, id);
            if (key == shownFocus || preview == null) return;
            shownFocus = key;
            SoulUi.Clear(preview);
            BuildPreview(preview, id);
        }

        void BuildPreview(RectTransform pane, string id)
        {
            const float x = 28f, w = 790f - 56f;
            float y = 22f;
            JobState st = FlowRules.StateOf(G.Meta, id);
            VUi.Tile(pane, Icon("job:" + id), x, y, 116f, st == JobState.Locked ? VUi.Border : VUi.Gold, 8f).color = st == JobState.Locked ? new Color(0f, 0f, 0f, 0.85f) : Color.white;
            var name = VUi.Line(pane, Names.Job(id), 40f, Color.white, TextAlignmentOptions.MidlineLeft);
            name.fontStyle = FontStyles.Bold;
            VUi.Place(name.rectTransform, x + 136f, y, w - 136f, 50f);
            JobDef job = null;
            for (int i = 0; i < Jobs.All.Length; i++) if (Jobs.All[i].Id == id) job = Jobs.All[i];
            string state = st == JobState.Locked ? VUi.Colored("잠김 · " + FlowRules.LockText("job:" + id), new Color(1f, 0.6f, 0.4f))
                : job == null ? VUi.Colored("이 빌드에는 아직 없음 (첫 플레이어블 3직업)", VUi.Sub) : VUi.Colored("고를 수 있음", VUi.Good);
            var stt = VUi.Line(pane, state, 20f, Color.white, TextAlignmentOptions.MidlineLeft, 13f);
            VUi.Place(stt.rectTransform, x + 136f, y + 52f, w - 136f, 28f);
            int mastery = G.Meta.Mastery(id);
            VUi.Bar(pane, x + 136f, y + 90f, 260f, 12f, VUi.Gold, mastery / (float)Balance.MasteryBossKills);
            var mt = VUi.Line(pane, "숙달 · 보스 " + mastery + "/" + Balance.MasteryBossKills, 17f, VUi.Sub, TextAlignmentOptions.MidlineLeft);
            VUi.Place(mt.rectTransform, x + 410f, y + 82f, 300f, 26f);
            if (job == null) return;
            y += 140f;

            // 시작 스킬: 아이콘 · 무슨 스킬인지 · Lv.1 · 두 갈래 끝 모습
            SkillDef basic = SkillCatalog.Get(job.BasicSkill);
            if (basic != null)
            {
                Section(pane, "시작 스킬", x, y);
                y += 32f;
                VUi.Tile(pane, Icon(basic.IconKey), x, y, 76f, VUi.Gold, 6f);
                var bn = VUi.Line(pane, "<b>" + basic.Name + "</b>  " + VUi.Colored("Lv.1", VUi.Gold), 24f, Color.white);
                VUi.Place(bn.rectTransform, x + 92f, y, w - 92f, 32f);
                float h = VUi.Paragraph(pane, About.Skill(basic), x + 92f, y + 34f, w - 92f, 18f, VUi.Sub);
                y += Mathf.Max(84f, 36f + h) + 6f;
                y += BranchRow(pane, "A", basic.TextFor(3, Core.Skills.Branch.A), basic.TextFor(5, Core.Skills.Branch.A), VUi.BranchA, x, y, w);
                y += BranchRow(pane, "B", basic.TextFor(3, Core.Skills.Branch.B), basic.TextFor(5, Core.Skills.Branch.B), VUi.BranchB, x, y, w) + 10f;
            }
            // 직업 재능
            Section(pane, "직업 재능", x, y);
            y += 32f;
            var all = Talents.All;
            for (int i = 0; i < all.Length; i++)
            {
                TalentDef t = all[i];
                if (t.Kind != TalentKind.Job || t.Job != id) continue;
                VUi.Tile(pane, Icon(t.IconKey), x, y, 44f, VUi.TalentShade, 4f);
                var tn = VUi.Line(pane, "<b>" + t.Name + "</b>  " + VUi.Colored(t.StageText != null && t.StageText.Length > 0 ? t.StageText[0] : "", VUi.Good), 19f, Color.white, TextAlignmentOptions.MidlineLeft, 13f);
                VUi.Place(tn.rectTransform, x + 54f, y - 2f, w - 54f, 26f);
                var ta = VUi.Line(pane, About.Talent(t.Id), 16f, VUi.Sub, TextAlignmentOptions.MidlineLeft, 12f);
                VUi.Place(ta.rectTransform, x + 54f, y + 22f, w - 54f, 22f);
                y += 52f;
            }
            // 필살기
            SkillDef ult = SkillCatalog.Get(job.Ultimate);
            if (ult != null && y < 760f - 90f)
            {
                y += 6f;
                Section(pane, "필살기 · Lv.20 카드", x, y);
                y += 32f;
                VUi.Tile(pane, Icon(ult.IconKey), x, y, 52f, VUi.Gold, 4f);
                var un = VUi.Line(pane, "<b>" + ult.Name + "</b>  " + VUi.Colored(ult.TextFor(1, Core.Skills.Branch.None), VUi.Sub), 19f, Color.white, TextAlignmentOptions.MidlineLeft, 12f);
                VUi.Place(un.rectTransform, x + 62f, y + 12f, w - 62f, 28f);
            }
        }

        static float BranchRow(RectTransform pane, string tag, string at3, string at5, Color c, float x, float y, float w)
        {
            var pill = VUi.Panel(pane, c, true, "Branch");
            VUi.Place(pill.rectTransform, x, y + 2f, 40f, 26f);
            var pt = VUi.Line(pill.transform, tag, 17f, new Color(0.05f, 0.05f, 0.08f), TextAlignmentOptions.Center);
            pt.fontStyle = FontStyles.Bold;
            VUi.Stretch(pt.rectTransform);
            var t = VUi.Line(pane, VUi.Colored(at3, c) + "  →  " + at5, 17f, Color.white, TextAlignmentOptions.MidlineLeft, 11f);
            VUi.Place(t.rectTransform, x + 50f, y, w - 50f, 30f);
            return 32f;
        }
    }
}
