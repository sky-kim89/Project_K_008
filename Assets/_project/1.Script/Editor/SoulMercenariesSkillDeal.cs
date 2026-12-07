using System;
using System.Collections.Generic;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 스킬 재분배 (user 2026-12-04): the job-only skills a job's mercenaries start with were handed out when each was made,
// so the later ones (and the 2026-12-04 batch) sat with nobody while a few were on half the roster. Each mercenary keeps
// as many skills as it had; within a job, skills are swapped from the most-held to the least-held until every one is
// about as common as the rest. Left alone: grade 1 (the job's plain fare), 필살기 (Lv.21), a skill nearly all of the job
// has (치유의 빛, 포효: the job's core), one a mercenary's own story names, and the ones checks name (Kept). A swap only
// brings in a skill its weapon and its talents already allow, so no talent or weapon changes.
public static partial class SoulMercenariesContentCreator
{
    const float CoreShare = .75f;
    static readonly (string recruit, string skill)[] Kept =
        { ("leon", "SkillHeavenBlade"), ("baron", "SkillBastion"), ("isolde", "SkillMeteor"), ("elena", "SkillMiracle"), ("ragna", "SkillPackCall"), ("ethan", "SkillShortcut") };

    static bool Dealt(SoulActiveSkillData s) => s != null && !s.Basic && !s.Ultimate && s.JobOnly && s.Grade >= 2 && s.Motion == null;

    static bool CanStart(SoulRecruitData r, SoulActiveSkillData s)
    {
        if (!s.AllowsJob(r.Job)) return false;
        var weapon = r.Weapon != null ? r.Weapon : Array.Find(r.Template.StartingEquipment ?? Array.Empty<SoulEquipmentData>(), e => e != null && e.Slot == SoulEquipSlot.MainHand);
        if (!s.NeedsWeapon(weapon != null ? weapon.WeaponTag : null)) return false;
        if (s.RequiredTalent == null) return true;
        bool Has(SoulTalentGrant[] grants) => grants != null && Array.Exists(grants, g => g.Talent == s.RequiredTalent && g.Tier >= s.TalentTier);
        return Has(r.Template.Talents) || Has(r.Talents);
    }

    static bool Named(SoulRecruitData r, SoulActiveSkillData s)
        => Array.Exists(Kept, k => k.recruit == r.Id && k.skill == s.name)
           || !string.IsNullOrEmpty(s.SkillName) && ((r.Title ?? "") + (r.Concept ?? "") + (r.Synopsis ?? "")).Contains(s.SkillName);

    [MenuItem(ProjectKMenu.SoulDev + "용병 스킬 재분배 적용")]
    public static void ApplySkillDeal()
    {
        var recruits = All<SoulRecruitData>().Where(r => r != null && r.Template != null).OrderBy(r => r.name, StringComparer.Ordinal).ToList();
        var skills = All<SoulActiveSkillData>().Where(Dealt).OrderBy(s => s.name, StringComparer.Ordinal).ToList();
        int swaps = 0;
        var report = new System.Text.StringBuilder();
        foreach (var group in recruits.GroupBy(r => r.Job).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var crew = group.ToList();
            var pool = skills.Where(s => crew.Exists(r => CanStart(r, s))).ToList();
            int Holders(SoulActiveSkillData s) => crew.Count(r => Array.IndexOf(r.Actives, s) >= 0);
            var core = pool.Where(s => Holders(s) >= crew.Count * CoreShare).ToList();
            var free = pool.Except(core).ToList();
            if (free.Count < 2) continue;
            string before = string.Join(" ", free.Select(s => $"{s.SkillName}{Holders(s)}"));
            var blocked = new HashSet<(SoulActiveSkillData, SoulActiveSkillData)>();
            for (int round = 0; round < 400; round++)
            {
                var order = free.OrderBy(Holders).ThenBy(s => s.name, StringComparer.Ordinal).ToList();
                bool swapped = false;
                // the scarcest skill takes a seat from the most common one it can, the widest gap first
                foreach (var under in order)
                {
                    foreach (var over in order.AsEnumerable().Reverse())
                    {
                        if (Holders(over) - Holders(under) <= 1) break;
                        if (blocked.Contains((under, over))) continue;
                        var giver = crew.Where(r => Array.IndexOf(r.Actives, over) >= 0 && Array.IndexOf(r.Actives, under) < 0 && !Named(r, over) && CanStart(r, under))
                            // a top skill goes to the most standing, others to the least, so the best ones stay with the 전설
                            .OrderBy(r => under.Grade >= 3 ? -(int)r.Rarity : (int)r.Rarity).ThenBy(r => r.name, StringComparer.Ordinal).FirstOrDefault();
                        if (giver == null) { blocked.Add((under, over)); continue; }
                        var kit = (SoulActiveSkillData[])giver.Actives.Clone();
                        kit[Array.IndexOf(kit, over)] = under;
                        giver.Actives = kit;
                        EditorUtility.SetDirty(giver);
                        swaps++; swapped = true;
                        break;
                    }
                    if (swapped) break;
                }
                if (!swapped) break;
            }
            report.AppendLine($"{group.Key}: {before}  →  {string.Join(" ", free.Select(s => $"{s.SkillName}{Holders(s)}"))}");
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Skill deal applied: {swaps} swaps.\n{report}");
    }

    [MenuItem(ProjectKMenu.SoulDev + "용병 스킬 재분배 검증")]
    public static void ValidateSkillDeal()
    {
        var recruits = All<SoulRecruitData>().Where(r => r != null && r.Template != null).ToList();
        var skills = All<SoulActiveSkillData>().Where(Dealt).ToList();
        foreach (var group in recruits.GroupBy(r => r.Job))
        {
            var crew = group.ToList();
            foreach (var r in crew)
            {
                Require(r.Actives.Distinct().Count() == r.Actives.Length, $"{r.DisplayName}: a skill twice");
                foreach (var s in r.Actives) if (Dealt(s)) Require(CanStart(r, s), $"{r.DisplayName}: {s.SkillName} without its weapon or talent");
            }
            // a skill nobody of the job starts with (left only when no one could take it): said, not failed
            foreach (var s in skills.Where(s => crew.Exists(r => CanStart(r, s)) && !crew.Exists(r => Array.IndexOf(r.Actives, s) >= 0)))
                Debug.LogWarning($"[SkillDeal] {group.Key}: nobody starts with {s.SkillName}");
        }
        foreach (var (id, file) in Kept)
        {
            var r = recruits.Find(x => x.Id == id);
            Require(r != null && Array.Exists(r.Actives, s => s != null && s.name == file), $"{id} keeps {file}");
        }
        Debug.Log("Skill deal checks passed");
    }
}
