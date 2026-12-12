using System.Collections.Generic;
using SoulMercenaries;
using UnityEditor;
using UnityEngine;

// 경력 재능 (2026-12-10, user): a hire from guild Lv.10 on may come with one of these — never found any other way — and
// raises it by level-ups like any talent. Each works for its whole party (itself included; SoulCareer), the best of a
// kind in a party counting once. Lv.5 brings the mastery, a rule rather than more numbers (PassiveMastery<Id>).
public static partial class SoulMercenariesContentCreator
{
    [MenuItem(ProjectKMenu.SoulDev + "경력 재능 적용")]
    public static void ApplyCareerTalents()
    {
        SoulStatBonus B(StatType stat, float value) => Bonus(stat, value);
        SoulTalentData Career(string file, string id, string name, string description, string icon, StatType aura, params float[] steps)
        {
            var tiers = new SoulTalentTier[steps.Length];
            for (int i = 0; i < steps.Length; i++) tiers[i] = Tier(B(aura, steps[i]));
            var talent = Talent(file, id, name, SoulTalentKind.Career, description, CareerIcon(id, icon), null, tiers);
            EditorUtility.SetDirty(talent);
            return talent;
        }

        // what each tier adds (Lv.1 → Lv.5 sums: 20% · 15% · 20% · 3 · 10% · 8% · 10% · 15%)
        var mentor = Career("TalentCareerMentor", SoulCareer.Mentor, "교관", "후배를 가르쳐 온 경력. 파티(자신 포함)의 경험치와 숙련이 늘어납니다.",
            "skill:rally_signal", StatType.PartyExp, .08f, .03f, .03f, .03f, .03f);
        var veteran = Career("TalentCareerVeteran", SoulCareer.Veteran, "백전노장", "수많은 전장을 버텨 온 경력. 파티(자신 포함)의 부상이 덜 쌓입니다.",
            "passive:job_unfallen", StatType.PartyWound, .06f, .02f, .02f, .02f, .03f);
        var marcher = Career("TalentCareerMarcher", SoulCareer.Marcher, "행군 대장", "긴 원정을 이끌어 온 경력. 파티(자신 포함)가 덜 지칩니다.",
            "passive:tireless", StatType.PartyFatigue, .05f, .04f, .04f, .04f, .03f);
        var medic = Career("TalentCareerMedic", SoulCareer.Medic, "군의관", "전장에서 동료를 돌봐 온 경력. 파티(자신 포함)의 HP 재생이 오릅니다.",
            "passive:job_wound_care", StatType.PartyRegen, 1f, .5f, .5f, .5f, .5f);
        var tactician = Career("TalentCareerTactician", SoulCareer.Tactician, "전술가", "전투를 설계해 온 경력. 파티(자신 포함)의 스킬 재사용 대기가 줄어듭니다.",
            "passive:job_chain_surge", StatType.PartyCooldown, .03f, .02f, .02f, .01f, .02f);
        var vanguard = Career("TalentCareerVanguard", SoulCareer.Vanguard, "선봉장", "언제나 앞장서 온 경력. 파티(자신 포함)가 주는 피해가 오릅니다.",
            "skill:war_cry", StatType.PartyDamage, .02f, .015f, .015f, .015f, .015f);
        var lookout = Career("TalentCareerLookout", SoulCareer.Scout, "정찰병", "적의 움직임을 먼저 읽어 온 경력. 파티(자신 포함)가 적 공격에 반응할 확률이 오릅니다.",
            "passive:common_hunter_sense", StatType.PartyReact, .03f, .02f, .02f, .01f, .02f);
        var treasure = Career("TalentCareerTreasure", SoulCareer.Hunter, "보물 사냥꾼", "던전을 뒤져 온 경력. 파티(자신 포함)의 장비 드롭이 늘어납니다.",
            "talent:goldrush", StatType.PartyLoot, .05f, .025f, .025f, .025f, .025f);

        Mastery(mentor, "명교관", $"이 용병보다 레벨이 낮은 파티원은 경험치를 {SoulCareer.MentorExp * 100:0}% 더 받습니다.");
        Mastery(veteran, "사선을 넘은 자", "원정마다 한 번, 쓰러질 파티원(자신 포함)이 HP 1로 버팁니다.");
        Mastery(marcher, "강행군", "파티(자신 포함)에 걸리는 피로 디버프가 절반만 걸립니다.");
        Mastery(medic, "야전 의술", $"전투마다 한 번, HP {SoulCareer.MedicBelow * 100:0}% 아래로 떨어진 파티원(자신 포함)의 HP를 {SoulCareer.MedicHeal * 100:0}% 회복합니다.");
        Mastery(tactician, "연속 작전", $"파티원(자신 포함)이 스킬을 쓰면 {SoulCareer.QuickRecastChance * 100:0}% 확률로 재사용 대기 없이 바로 다시 쓸 수 있습니다.");
        Mastery(vanguard, "복수의 함성", $"파티원이 쓰러지면 남은 파티원(자신 포함)이 주는 피해가 그 전투 동안 {SoulCareer.AvengeDamage * 100:0}% 오릅니다.");
        Mastery(lookout, "선견", "파티(자신 포함)가 전투의 첫 공격에는 항상 반응합니다.");
        Mastery(treasure, "보물의 감", $"드롭 장비가 {SoulCareer.RareFindChance * 100:0}% 확률로 한 등급 높게 나옵니다.");

        var careers = new[] { mentor, veteran, marcher, medic, tactician, vanguard, lookout, treasure };
        foreach (var dungeon in All<SoulDungeonData>())
        {
            if (dungeon.TalentPool == null || dungeon.TalentPool.Length == 0) continue; // (the arenas keep none)
            var pool = new List<SoulTalentData>(dungeon.TalentPool);
            pool.RemoveAll(t => t == null);
            foreach (var talent in careers) if (!pool.Contains(talent)) pool.Add(talent);
            dungeon.TalentPool = pool.ToArray();
            EditorUtility.SetDirty(dungeon);
        }
        foreach (var village in All<SoulVillageData>())
        {
            village.AllTalents = All<SoulTalentData>();
            village.AllPassives = All<SoulPassiveSkillData>();
            EditorUtility.SetDirty(village);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Career talents applied: 8 talents, 8 masteries.");
    }

    // Its own picture, talent_career_<id>.png (Docs/Icon_Career_2026-12-12_KO.md): until it is drawn, a copy of a picture
    // close to it, imported the same way (a sprite), so the drawing only has to overwrite the file.
    static Sprite CareerIcon(string id, string stand)
    {
        string key = "talent:career_" + id;
        string path = $"Assets/_project/3.Textures/Icons/SoulMercenaries/{key.Replace(':', '_')}.png";
        string from = $"Assets/_project/3.Textures/Icons/SoulMercenaries/{stand.Replace(':', '_')}.png";
        if (!System.IO.File.Exists(path) && System.IO.File.Exists(from))
        {
            System.IO.File.Copy(from, path);
            AssetDatabase.ImportAsset(path);
        }
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        var model = AssetImporter.GetAtPath(from) as TextureImporter;
        if (importer != null && model != null && importer.textureType != TextureImporterType.Sprite)
        {
            var settings = new TextureImporterSettings();
            model.ReadTextureSettings(settings);
            importer.SetTextureSettings(settings);
            importer.SetPlatformTextureSettings(model.GetDefaultPlatformTextureSettings());
            importer.SaveAndReimport();
        }
        return IconSprite(key) ?? IconSprite(stand);
    }

    // Batch: the career talents, their checks, then quit (for a copy of the project).
    public static void ApplyCareerTalentsBatch()
    {
        try
        {
            ApplyCareerTalents();
            var village = AssetDatabase.LoadAssetAtPath<SoulVillageData>(DataPath + "/Village.asset");
            ValidateCareerTalents(village, village.StatRules);
            Debug.Log("Career talent checks passed");
            EditorApplication.Exit(0);
        }
        catch (System.Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    // 경력 재능 doing what they say: only from guild Lv.10, in the price, the same each time; the party's best; the masteries.
    static void ValidateCareerTalents(SoulVillageData village, SoulStatRules rules)
    {
        var careers = System.Array.FindAll(village.AllTalents, t => t != null && t.Kind == SoulTalentKind.Career);
        Require(careers.Length == 8, $"eight career talents are known ({careers.Length})");
        foreach (var talent in careers)
            Require(talent.MaxTier == 5 && System.Array.Exists(talent.Tiers[4].Effects, e => e != null && e.name.StartsWith("PassiveMastery")), $"{talent.name}: five levels, a mastery at Lv.5");
        foreach (var talent in careers)
            Require(talent.Icon != null && talent.Icon.name.StartsWith("talent_career_" + talent.Id), $"{talent.name}: a picture of its own ({(talent.Icon != null ? talent.Icon.name : "none")})");
        SoulTalentData Career(string id) => System.Array.Find(careers, t => t.Id == id);

        // hires: none below guild Lv.10; from it some, priced, and the preview is the hire
        var campaign = new SoulCampaign(village, 91);
        var open = new List<SoulRecruitData>(System.Array.FindAll(village.Recruits, r => r != null && r.Template != null && r.Rarity == SoulStyleRarity.Normal));
        Require(open.TrueForAll(r => campaign.OfferFor(r).Career == null), "no career hire below guild Lv.10");
        var plainPrice = new Dictionary<SoulRecruitData, int>();
        foreach (var recruit in open) plainPrice[recruit] = campaign.OfferFor(recruit).Price;
        campaign.GuildLevelBest = SoulCareer.GuildLevelFrom;
        SoulHireOffer career = null;
        int careered = 0;
        foreach (var recruit in open)
        {
            var offer = campaign.OfferFor(recruit);
            if (offer.Career == null) { Require(offer.Price == plainPrice[recruit], $"{recruit.Id}: a plain hire's price stays"); continue; }
            careered++;
            Require(offer.CareerTier >= 1 && offer.CareerTier <= 3 && offer.Extras >= 0 && offer.Extras <= 3, $"{recruit.Id}: career Lv.1–3, 0–3 passives");
            Require(offer.Price == plainPrice[recruit] + SoulCareer.Price(offer.CareerTier, offer.Extras), $"{recruit.Id}: the career is in the price");
            if (career == null || offer.Extras > career.Extras) career = offer;
        }
        Require(careered > 0 && careered < open.Count, $"some hires come with a career ({careered} of {open.Count})");
        var plain = new SoulHireOffer { Template = career.Template, Name = career.Name, Recruit = career.Recruit, GearGrade = career.GearGrade, Level = career.Level, Seed = career.Seed, Campaign = campaign };
        var without = plain.Make(rules, "career_plain");
        var hired = career.Make(rules, "career_a");
        var again = career.Make(rules, "career_b");
        Require(hired.OwnTalentTier(career.Career) >= career.CareerTier, "the hire has its career talent");
        Require(hired.LearnedPassives.Count >= career.Extras, "the hire knows passives on top of its picks");
        Require(hired.LearnedPassives.Count == again.LearnedPassives.Count && hired.LearnedPassives.TrueForAll(again.LearnedPassives.Contains), "the same passives every time");
        Require(!without.CanLearnTalent(career.Career) && (hired.OwnTalentTier(career.Career) >= 5 || hired.CanRaiseTalent(career.Career)), "a career is never found, but raised by level-ups");

        // the party: the best of each counts, for everyone in it; gone at home
        SoulMercenary Fresh(string id) => new SoulHireOffer { Template = career.Template, Name = id, Recruit = career.Recruit, GearGrade = 2 }.Make(rules, id);
        var a = Fresh("career_mentor"); var b = Fresh("career_mate");
        a.GrantTalent(Career(SoulCareer.Mentor), 5); a.GrantTalent(Career(SoulCareer.Veteran), 2); a.Rebuild(rules);
        b.GrantTalent(Career(SoulCareer.Veteran), 1); b.Rebuild(rules);
        float wound = b.Stats.Total(StatType.WoundResist);
        var party = new List<SoulMercenary> { a, b };
        SoulCareer.Apply(party, rules);
        Require(b.CareerParty != null && Mathf.Approximately(b.CareerParty.Exp, .2f) && b.CareerParty.Mentor == a, "교관 Lv.5 works for the whole party");
        Require(Mathf.Approximately(b.Stats.Total(StatType.WoundResist), wound + .08f), $"백전노장: the party's best counts once ({b.Stats.Total(StatType.WoundResist) - wound:0.###})");
        a.RestoreProgress(10, 0, 0, 0, 0);
        Require(Mathf.Approximately(SoulCareer.ExpScale(b), 1.2f + SoulCareer.MentorExp) && Mathf.Approximately(SoulCareer.ExpScale(a), 1.2f), "명교관: more for those below the mentor's level");
        SoulCareer.Clear(b); b.Rebuild(rules);
        Require(b.CareerParty == null && Mathf.Approximately(b.Stats.Total(StatType.WoundResist), wound), "nothing at home");

        // the masteries
        a = Fresh("career_master"); b = Fresh("career_mate2");
        foreach (var talent in careers) a.GrantTalent(talent, 5);
        a.Rebuild(rules);
        party = new List<SoulMercenary> { a, b };
        SoulCareer.Apply(party, rules);
        float max = b.Stats.Total(StatType.MaxHp);
        b.Hp = 0; SoulCombat.Defy(b);
        Require(b.Hp == 1, "사선을 넘은 자 holds a falling comrade at 1 HP");
        b.Hp = 0; SoulCombat.Defy(b);
        Require(b.Hp == 0, "… once a trip");
        b.Hp = max * .2f; SoulCombat.Defy(b);
        Require(b.Hp > max * .4f, "야전 의술 mends a comrade under 30%");
        float now = b.Hp = max * .2f; SoulCombat.Defy(b);
        Require(b.Hp == now, "… once a fight");
        b.CareerParty.NewFight(); SoulCombat.Defy(b);
        Require(b.Hp > now, "… again in the next fight");
        Require(SoulTemper.Reacts(b, null, new System.Random(1)), "선견: the first attack of a fight is met");
        Require(Mathf.Approximately(SoulCareer.DamageScale(b), 1.08f), "선봉장 Lv.5: +8%");
        SoulCareer.Watch(party, true, true, 2, 1);
        Require(Mathf.Approximately(SoulCareer.DamageScale(b), 1.08f + SoulCareer.AvengeDamage), "복수의 함성 once a comrade falls");
        SoulCareer.Watch(party, false, true, 1, 1);
        Require(Mathf.Approximately(SoulCareer.DamageScale(b), 1.08f), "… for that fight");
        Require(Mathf.Approximately(SoulCareer.FatigueEase(b), .5f) && SoulCareer.RareFind(party), "강행군 · 보물의 감");
        SoulCareer.Clear(a); SoulCareer.Clear(b);
    }
}
