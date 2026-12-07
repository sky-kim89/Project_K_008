using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // Skills played in a real session, to look at their impacts and effects: 용병 스킬 cast by a mercenary on dummies,
    // 몬스터 스킬 (a monster's active skills and its named patterns) cast by the monster that has it on mercenaries.
    // Every run forces the cast (SoulDungeonSession.PracticeCast / PracticePattern) through the paths the AI uses, so
    // the warning, gauge, motion, bolt and impact are the game's own; 강제 시전 fires it again at any time. Boss action
    // patterns play in the boss practice. The panel and its pieces are the boss practice's (SoulBossPractice).
    [DefaultExecutionOrder(-200)]
    public sealed class SoulSkillPreview : MonoBehaviour
    {
        public SoulStatRules Rules;
        public SoulMercenaryData[] Candidates;
        [Tooltip("Skills a mercenary can come by (용병 스킬).")]
        public SoulActiveSkillData[] Skills;
        [Tooltip("Monsters whose active skills and named patterns make the 몬스터 스킬 list.")]
        public SoulMonsterData[] Monsters;
        [Tooltip("Boss action skills: left to the boss practice.")]
        public SoulActiveSkillData[] Excluded;
        public SoulEquipmentData[] Weapons;
        public SoulMonsterData Dummy;
        public GameObject CharacterPrefab;
        public Sprite Ground, Arrow, MagicBolt;
        public Camera Camera;
        public SoulGameplayController Controller;
        public int Seed = 411;
        public bool Loop = true;

        // One thing to look at: a skill, or a monster's named pattern; for a monster's, the monsters that have it.
        public sealed class Entry
        {
            public SoulActiveSkillData Skill;
            public SoulTelegraphData Pattern;
            public SoulMercenaryData Hero; // 자동 전투: the mercenary that fights
            public readonly List<SoulMonsterData> Owners = new List<SoulMonsterData>();
            public string Name => Hero != null ? (string.IsNullOrEmpty(Hero.DisplayName) ? Hero.name : Hero.DisplayName)
                : Skill != null ? Skill.SkillName : Pattern.SkillName;
        }

        public Entry Current { get; private set; }
        public SoulActiveSkillData Skill => Current?.Skill;
        public SoulCombatant Caster { get; private set; }
        public bool MonsterMode { get; private set; }
        // 자동 전투: a mercenary as hired fights on its own AI — nothing forced, nobody held but by 대상 반격 — and
        // the skills it uses are counted. A cleared round brings the same foes back; the count goes on.
        public bool AutoMode { get; private set; }
        public SoulDungeonSession Session => Controller.Session;
        public SoulWorldView World { get; private set; }
        public Canvas Controls { get; private set; }
        public int Uses { get; private set; }
        public bool Paused { get; private set; }
        public float Speed { get; private set; } = 1;
        public IReadOnlyList<Entry> MercenaryEntries => mercenaryEntries;
        public IReadOnlyList<Entry> MonsterEntries => monsterEntries;

        const float PanelWidth = 470, RepeatGap = 1.6f, FieldWait = 4f;
        // From afar the skill is forced once the target has come into its range (or after this long at most);
        // a forced cast that never showed is given up after FailWait.
        const float FarWait = 3f, FailWait = 3f, RescueDelay = .8f;
        const float Near = 2.4f, Far = 7f;
        // After a reset the new world is shown standing still for a moment: building it hitches a frame or two, and
        // the opening of the skill would be lost in that.
        const float LeadIn = .7f;
        float leadIn;

        static readonly string[] MercenaryFilters = { "전체", "물리", "마법", "지원", "영혼", "신규" };
        // 신규: the latest batch of skills (2026-12-04 필살기 + 직업 스킬 보충), to look them over together.
        // Replace the list when the next batch comes in.
        static readonly HashSet<string> NewSkills = new HashSet<string>
        {
            "SkillUltSwordCleave", "SkillUltIronFortress", "SkillUltSirius", "SkillUltArchangel", "SkillUltSkyfallFist", "SkillUltArcaneTide",
            "SkillUltHuntBegins", "SkillUltBreakthrough", "SkillUltSunfall", "SkillUltAbsoluteZero", "SkillUltShadowDance", "SkillUltCrusade",
            "SkillUltRuinCurse", "SkillUltGreatSpirit", "SkillUltDeathLord", "SkillUltElementDance", "SkillUltTrueDragonBreath", "SkillUltSoulProcession",
            "SkillGuardReflect", "SkillFrostArrow", "SkillBrawlThrow", "SkillArcaneBlink", "SkillPowderTrap", "SkillBloodTip", "SkillFlameCloak",
            "SkillIceBarrier", "SkillSilentBlade", "SkillPhantomDance", "SkillLightChain", "SkillPainChain", "SkillPlagueCloud", "SkillGustBurst",
            "SkillBoneSpikes", "SkillSpbManaWard", "SkillDrgScaleArmor", "SkillDrgTailSweep", "SkillSbnSoulTransfusion", "SkillSbnWanderingWraith",
        };
        static readonly string[] MonsterFilters = { "전체", "물리", "마법", "지원", "패턴" };

        List<Entry> mercenaryEntries, monsterEntries, heroEntries;
        SoulMonsterData[] opponents;
        int targets = 1, casterPick, filter, opponent, round;
        bool dummiesFight = true, farStart, companions, keepTally;
        readonly Dictionary<SoulActiveSkillData, int> tally = new Dictionary<SoulActiveSkillData, int>();
        readonly HashSet<SoulActiveSkillData> warned = new HashSet<SoulActiveSkillData>();
        readonly List<string> recent = new List<string>();
        GameObject forceButton, casterButton, companionButton;
        TMP_Text usage, companionLabel;
        string search = "", note;
        SoulDungeonData arena;
        float priorSpeed, priorTimeScale, simulated, quiet, forcedAt = -1, rescueAt = -1;
        bool focusPending, pendingStrike;
        string[] filters;
        RectTransform listContent;
        TMP_Dropdown dropdown;
        TMP_Text info, status, pauseLabel, speedLabel, loopLabel, targetLabel, fightLabel, distanceLabel, mercenaryTab, monsterTab, autoTab;

        void Awake()
        {
            priorSpeed = SoulExpeditionRunner.GameSpeed; priorTimeScale = Time.timeScale;
            Time.timeScale = 1;
            Build();
            BuildControls();
            SetMode(false);
        }

        // The two lists: every mercenary skill once; every monster skill and named pattern once, with its monsters.
        public void Build()
        {
            var excluded = new HashSet<SoulActiveSkillData>(Excluded ?? Array.Empty<SoulActiveSkillData>());
            mercenaryEntries = (Skills ?? Array.Empty<SoulActiveSkillData>()).Where(s => s != null && !s.Basic && !excluded.Contains(s)).Distinct()
                .Select(s => new Entry { Skill = s }).ToList();
            var found = new Dictionary<UnityEngine.Object, Entry>();
            monsterEntries = new List<Entry>();
            void Add(UnityEngine.Object key, SoulMonsterData owner, Func<Entry> make)
            {
                if (!found.TryGetValue(key, out var entry)) { found[key] = entry = make(); monsterEntries.Add(entry); }
                if (!entry.Owners.Contains(owner)) entry.Owners.Add(owner);
            }
            foreach (var monster in (Monsters ?? Array.Empty<SoulMonsterData>()).Where(m => m != null).OrderBy(m => m.Name))
            {
                foreach (var skill in monster.ActiveSkills ?? Array.Empty<SoulActiveSkillData>())
                    if (skill != null && !skill.Basic && !excluded.Contains(skill)) Add(skill, monster, () => new Entry { Skill = skill });
                foreach (var pattern in (monster.Telegraphs ?? Array.Empty<SoulTelegraphData>()).Concat(monster.EnrageTelegraphs ?? Array.Empty<SoulTelegraphData>()))
                    if (pattern != null && pattern.Action == null) Add(pattern, monster, () => new Entry { Pattern = pattern });
            }
            if (mercenaryEntries.Count == 0) throw new InvalidOperationException("No mercenary skill to preview.");
            heroEntries = (Candidates ?? Array.Empty<SoulMercenaryData>()).Where(c => c != null).Distinct()
                .OrderBy(c => c.Job).ThenBy(c => c.name).Select(c => new Entry { Hero = c }).ToList();
            opponents = (Monsters ?? Array.Empty<SoulMonsterData>()).Where(m => m != null && !m.Guardian).OrderBy(m => m.Name).ToArray();
        }

        // ── what an entry is ──
        static string JobOf(SoulActiveSkillData skill) => !string.IsNullOrEmpty(skill.RequiredJob) ? skill.RequiredJob : skill.OriginJob;
        // the job and the jobs it is shared with (성기사 uses some 성직자·수호자 skills): under each one's filter
        static IEnumerable<string> JobsOf(SoulActiveSkillData skill)
            => new[] { JobOf(skill) }.Concat(skill.SharedJobs ?? Array.Empty<string>()).Where(j => !string.IsNullOrEmpty(j));
        static bool Magic(SoulActiveSkillData skill) => skill.DamageSchool == SoulDamageSchool.Magic || SoulSkillUsePolicy.Magical(skill);
        // An action skill (발차기, 응급 처치) does what its action does: a support action helps, any other strikes.
        static bool Helps(SoulActiveSkillData skill)
            => skill.Motion != null ? skill.Motion.Category == SoulPatternCategory.Support : !SoulDungeonSession.Harmful(skill);
        static string Kind(Entry entry)
            => entry.Pattern != null ? entry.Pattern.DamageSchool == SoulDamageSchool.Magic ? "마법" : "물리"
                : Helps(entry.Skill) ? "지원" : Magic(entry.Skill) ? "마법" : "물리";
        static bool ForOthers(Entry entry)
            => entry.Skill != null && (Helps(entry.Skill) || entry.Skill.Trigger == SoulTrigger.AllyHurt || entry.Skill.Trigger == SoulTrigger.AllySupport || entry.Skill.Trigger == SoulTrigger.AllyFallen);
        string Tag(Entry entry)
        {
            if (entry.Hero != null) return entry.Hero.Job;
            string kind = entry.Pattern != null ? "패턴" : Kind(entry);
            if (!MonsterMode) { string job = string.Join("·", JobsOf(entry.Skill)); return string.IsNullOrEmpty(job) ? kind : kind + " · " + job; }
            return kind + " · " + entry.Owners[0].Name + (entry.Owners.Count > 1 ? $" 외 {entry.Owners.Count - 1}" : "");
        }

        bool Shown(Entry entry)
        {
            if (AutoMode)
                return string.IsNullOrWhiteSpace(search) || entry.Name.IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0
                       || (entry.Hero.Job ?? "").IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
            if (!string.IsNullOrWhiteSpace(search))
            {
                string word = search.Trim();
                bool named = entry.Name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0
                             || MonsterMode && entry.Owners.Exists(o => o.Name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!named) return false;
            }
            switch (filter)
            {
                case 0: return true;
                case 1: case 2: case 3: return Kind(entry) == filters[filter];
                case 4: return MonsterMode ? entry.Pattern != null : (entry.Skill.SoulId ?? "").StartsWith("soul_");
                case 5: return !MonsterMode && NewSkills.Contains(entry.Skill.name);
                default: return !MonsterMode && JobsOf(entry.Skill).Contains(filters[filter]);
            }
        }

        // ── the mercenary caster ──
        // How well a template suits the skill: the skill already its own and usable (nothing changed on it), its job,
        // a mage for a spell, a weapon the skill takes.
        int Fit(SoulMercenaryData template, SoulActiveSkillData skill)
        {
            int score = 0;
            var natural = SoulDungeonSession.RecruitOne(template, Rules);
            if (natural.AllActiveSkills().Contains(skill) && natural.SkillBlock(skill) == null) score += 10;
            string job = JobOf(skill);
            if (!string.IsNullOrEmpty(job) && template.Job == job) score += 4;
            if (Magic(skill) == SoulMercenaryData.IsMageJob(template.Job)) score += 2;
            if (template.StartingEquipment.Any(e => e != null && e.Slot == SoulEquipSlot.MainHand && skill.NeedsWeapon(e.WeaponTag))) score += 2;
            if (template.ActiveSkills != null && Array.IndexOf(template.ActiveSkills, skill) >= 0) score += 1;
            return score;
        }

        // The template made ready for the skill: the job, the talent tier and a weapon it asks for, the skill learned
        // and the other named skills locked, so the one being looked at is what it uses.
        SoulMercenary Prepare(SoulMercenaryData template, SoulActiveSkillData skill)
        {
            var hero = SoulDungeonSession.RecruitOne(template, Rules);
            if (skill.JobOnly) hero.Job = skill.RequiredJob;
            if (skill.RequiredTalent != null) hero.GrantTalent(skill.RequiredTalent, Mathf.Max(1, skill.TalentTier));
            var hand = hero.Equipped(SoulEquipSlot.MainHand);
            if (!skill.NeedsWeapon(hand?.WeaponTag))
            {
                var weapon = Weapons.FirstOrDefault(w => w != null && skill.NeedsWeapon(w.WeaponTag));
                if (weapon != null) { hero.Equipment.RemoveAll(item => item.Slot == SoulEquipSlot.MainHand); hero.Equipment.Add(new SoulItem(weapon, 2)); }
            }
            hero.LearnSkill(skill);
            foreach (var other in hero.AllActiveSkills()) if (other != skill && Competes(hero, other) && !hero.IsLocked(other)) hero.ToggleLock(other);
            hero.Rebuild(Rules);
            return hero;
        }

        // Another named skill that would go off in its place. Its weapon's own blow and a mage's casting action stay:
        // without them it would have nothing to fight or cast with.
        static bool Competes(SoulMercenary hero, SoulActiveSkillData other)
        {
            if (other.Basic) return false;
            if (other.Motion == null) return true;
            if (other.Motion.CastsSkills) return false;
            return !hero.Equipment.Exists(item => item.BasicAttack == other.Motion);
        }

        SoulMercenary PickCaster(SoulActiveSkillData skill, out SoulMercenaryData chosen)
        {
            var order = Candidates.Where(c => c != null).Distinct().Select(t => (template: t, fit: Fit(t, skill)))
                .OrderByDescending(p => p.fit).ThenBy(p => p.template.name).Select(p => p.template).ToList();
            if (order.Count == 0) throw new InvalidOperationException("No mercenary template to cast with.");
            for (int i = 0; i < order.Count; i++)
            {
                var template = order[(casterPick + i) % order.Count];
                var hero = Prepare(template, skill);
                if (hero.SkillBlock(skill) != null) continue;
                chosen = template;
                return hero;
            }
            chosen = order[casterPick % order.Count];
            var blocked = Prepare(chosen, skill);
            note = "사용 불가: " + blocked.SkillBlock(skill);
            return blocked;
        }

        // ── the run ──
        public void SetMode(bool monsters)
        {
            MonsterMode = monsters; AutoMode = false;
            filter = 0;
            filters = monsters ? MonsterFilters
                : MercenaryFilters.Concat(mercenaryEntries.SelectMany(e => JobsOf(e.Skill)).Distinct().OrderBy(j => j)).ToArray();
            if (dropdown != null)
            {
                dropdown.ClearOptions();
                dropdown.AddOptions(filters.ToList());
                dropdown.SetValueWithoutNotify(0);
                dropdown.RefreshShownValue();
            }
            var list = monsters ? monsterEntries : mercenaryEntries;
            if (list.Count == 0) { Current = null; FillList(); note = "몬스터 스킬 없음"; return; }
            Select(list[0]);
        }

        // 자동 전투: the list is the mercenaries, the dropdown the foe (허수아비 does not fall).
        public void SetAuto()
        {
            AutoMode = true; MonsterMode = false;
            if (dropdown != null)
            {
                dropdown.ClearOptions();
                dropdown.AddOptions(new[] { "허수아비" }.Concat(opponents.Select(m => m.Name)).ToList());
                dropdown.SetValueWithoutNotify(opponent);
                dropdown.RefreshShownValue();
            }
            if (heroEntries.Count == 0) { Current = null; FillList(); note = "용병 없음"; return; }
            Select(heroEntries[0]);
        }

        SoulMonsterData Foe => opponent > 0 && opponent <= opponents.Length ? opponents[opponent - 1] : Dummy;

        public void Select(Entry entry)
        {
            Current = entry;
            casterPick = 0; note = null;
            FillList();
            ResetRun();
        }

        public void ResetRun()
        {
            if (Current == null) return;
            if (World != null) { World.gameObject.SetActive(false); Destroy(World.gameObject); }
            if (arena != null) Destroy(arena);
            if (!keepTally) { tally.Clear(); recent.Clear(); round = 0; }
            keepTally = false; warned.Clear(); round++;
            Uses = 0; pendingStrike = false; simulated = 0; quiet = 0; leadIn = LeadIn; forcedAt = rescueAt = -1;
            arena = ScriptableObject.CreateInstance<SoulDungeonData>();
            arena.MapRows = string.Join("\n", Enumerable.Range(0, 30).Select(y => y == 0 || y == 29 ? new string('#', 46) : "#" + new string('.', 44) + "#"));
            arena.PartyStart = new Vector2Int(15, 15); arena.Exit = new Vector2Int(44, 1);
            Vector2Int[] cells = { new Vector2Int(26, 15), new Vector2Int(27, 13), new Vector2Int(27, 17) };
            var heroes = new List<SoulMercenary>();
            SoulMercenary caster = null;
            if (AutoMode)
            {
                // as hired: its own skills, its own weapon; companions of other jobs fight beside it
                caster = SoulDungeonSession.RecruitOne(Current.Hero, Rules);
                heroes.Add(caster);
                if (companions)
                    foreach (var mate in Candidates.Where(c => c != null && c != Current.Hero && c.Job != Current.Hero.Job)
                                 .GroupBy(c => SoulMercenaryData.IsMageJob(c.Job)).OrderBy(g => g.Key == SoulMercenaryData.IsMageJob(Current.Hero.Job))
                                 .Select(g => g.OrderBy(c => c.name).First()).Take(2))
                        heroes.Add(SoulDungeonSession.RecruitOne(mate, Rules));
                arena.Monsters = Enumerable.Range(0, targets).Select(i => new SoulMonsterSpawn { Monster = Foe, Cell = cells[i] }).ToArray();
            }
            else if (!MonsterMode)
            {
                caster = PickCaster(Current.Skill, out var template);
                heroes.Add(caster);
                // two companions for a skill that is for others (a blessing, a heal, a rescue). An attack skill's caster
                // fights alone: companions held still would hold it back too (it waits for its front line to go in)
                if (ForOthers(Current))
                    foreach (var mate in Candidates.Where(c => c != null && c != template && !SoulMercenaryData.IsMageJob(c.Job)).Distinct().Take(2))
                        heroes.Add(SoulDungeonSession.RecruitOne(mate, Rules)); // as hired: they only stand by (Hold)
                arena.Monsters = Enumerable.Range(0, targets).Select(i => new SoulMonsterSpawn { Monster = Dummy, Cell = cells[i] }).ToArray();
            }
            else
            {
                // the monster that has it; mercenaries to take it; two of its kind beside it when it is for others
                var owner = Current.Owners[casterPick % Current.Owners.Count];
                var spawns = new List<SoulMonsterSpawn> { new SoulMonsterSpawn { Monster = owner, Cell = cells[0] } };
                if (ForOthers(Current)) { spawns.Add(new SoulMonsterSpawn { Monster = Dummy, Cell = cells[1] }); spawns.Add(new SoulMonsterSpawn { Monster = Dummy, Cell = cells[2] }); }
                arena.Monsters = spawns.ToArray();
                foreach (var template in Candidates.Where(c => c != null).Distinct().OrderBy(c => SoulMercenaryData.IsMageJob(c.Job)).Take(targets))
                    heroes.Add(SoulDungeonSession.RecruitOne(template, Rules));
            }
            var session = new SoulDungeonSession(arena, Rules, heroes, Seed++, 1);
            session.AutoExplore = false; session.Unattended = true;
            Controller.SetPracticeSession(session);

            Vector2 spot = session.Monsters[0].Position;
            float gap = farStart ? Far : Near;
            if (!MonsterMode)
            {
                Caster = caster;
                caster.Position = spot + new Vector2(-gap, 0);
                for (int i = 1; i < session.Mercenaries.Count; i++)
                    session.Mercenaries[i].Position = caster.Position + new Vector2(-1.2f, i == 1 ? -1.3f : 1.3f);
            }
            else
            {
                Caster = session.Monsters[0];
                for (int i = 0; i < session.Mercenaries.Count; i++)
                    session.Mercenaries[i].Position = spot + new Vector2(-gap - (i == 0 ? 0 : .6f), i == 0 ? 0 : i == 1 ? -1.3f : 1.3f);
            }
            // 자동 전투 keeps real health (low-health and execute skills need it): the mercenaries do not fall, the
            // foes do — all but 허수아비
            foreach (var hero in session.Mercenaries)
            {
                hero.PreventDeath = true;
                if (!AutoMode) hero.Stats.Combat.Add(StatType.MaxHp, 100000, "practice");
                hero.Hp = hero.Stats.Total(StatType.MaxHp);
            }
            foreach (var monster in session.Monsters)
            {
                if (AutoMode && opponent > 0) continue;
                monster.Stats.Combat.Add(StatType.MaxHp, 100000, "practice");
                monster.Hp = monster.Stats.Total(StatType.MaxHp);
            }

            for (int i = 0; i < session.Seen.Length; i++)
            {
                if (!session.Seen[i]) session.SeenLog.Add(i);
                if (!session.Explored[i]) session.ExploreLog.Add(i);
                session.Seen[i] = session.Explored[i] = true;
            }
            Controller.SelectedHero = 0;
            var world = new GameObject("Preview World").AddComponent<SoulWorldView>();
            world.Controller = Controller; world.Camera = Camera; world.CharacterPrefab = CharacterPrefab;
            world.AppearanceFloor = 1;
            world.Ground = Ground; world.Arrow = Arrow; world.MagicBolt = MagicBolt;
            World = world; focusPending = true;
            SetPaused(Paused);
        }

        // Who stands by: a mercenary caster's companions, a monster caster's kin (their blows would hide the caster's);
        // the targets hit back or not. Nobody notices anybody from afar (sight is about 3.5): the side being struck
        // is set on the caster as if struck by it, so it comes and the caster meets it — a monster caster is set on
        // the first mercenary and comes itself.
        void Hold()
        {
            var first = Session.Mercenaries.Find(h => h.Alive);
            if (AutoMode)
            {
                foreach (var monster in Session.Monsters)
                {
                    if (!dummiesFight) monster.Cooldown = Mathf.Max(monster.Cooldown, .3f);
                    if (!monster.Alive || monster.CurrentTarget != null) continue;
                    var near = Session.Mercenaries.Where(h => h.Alive).OrderBy(h => Vector2.Distance(h.Position, monster.Position)).FirstOrDefault();
                    if (near != null) Session.PracticeProvoke(monster, near);
                }
                return;
            }
            foreach (var hero in Session.Mercenaries)
                if (MonsterMode ? !dummiesFight : hero != Caster) hero.Cooldown = Mathf.Max(hero.Cooldown, .3f);
            foreach (var monster in Session.Monsters)
            {
                if (MonsterMode ? monster != Caster : !dummiesFight) monster.Cooldown = Mathf.Max(monster.Cooldown, .3f);
                if (!monster.Alive || monster.CurrentTarget != null) continue;
                if (!MonsterMode && Caster.Alive) Session.PracticeProvoke(monster, Caster);
                else if (MonsterMode && monster == Caster && first != null) Session.PracticeProvoke(monster, first);
            }
        }

        bool Mine(SoulCombatEvent evt)
            => evt.Actor == Caster && (Current.Skill != null ? evt.Started == Current.Skill : evt.Kind == SoulEventKind.Telegraph && evt.Label == Current.Pattern.SkillName);

        // A use: its warning (or its spell circle), or the skill going off unwarned.
        void Watch(int from)
        {
            var events = Session.CombatEvents;
            for (int i = Mathf.Min(from, events.Count); i < events.Count; i++)
            {
                var evt = events[i];
                if (AutoMode)
                {
                    // the mercenary's own skills: one use per warning, or per skill going off unwarned
                    var used = evt.Started;
                    if (evt.Actor != Caster || used == null || used.Basic) continue;
                    if (evt.Kind == SoulEventKind.Telegraph) warned.Add(used);
                    else if (evt.Kind != SoulEventKind.Skill || warned.Remove(used)) continue;
                    Uses++;
                    tally[used] = tally.TryGetValue(used, out int n) ? n + 1 : 1;
                    recent.Insert(0, used.SkillName);
                    if (recent.Count > 4) recent.RemoveAt(recent.Count - 1);
                    continue;
                }
                if (!Mine(evt)) continue;
                if (evt.Kind == SoulEventKind.Telegraph) { Uses++; pendingStrike = true; }
                else if (evt.Kind == SoulEventKind.Skill) { if (pendingStrike) pendingStrike = false; else Uses++; }
            }
        }

        public void AdvanceSimulation(float seconds)
        {
            for (float left = seconds; left > .00001f;)
            {
                float step = Mathf.Min(.05f, left); left -= step;
                Hold();
                int before = Session.CombatEvents.Count;
                Session.Tick(step);
                Watch(before);
                simulated += step;
            }
        }

        // its warning still standing, its bolt still flying, the caster still up in the air (용기사's leaps land later)
        bool Casting => Session.Telegraphs.Exists(t => t.Caster == Caster && !t.Struck)
                        || Session.SkillProjectiles.Any(p => p.Owner == Caster && !p.Finished)
                        || Caster.AirTime > 0;

        void Update()
        {
            if (Current == null) { DrawControls(); return; }
            if (Input.GetKeyDown(KeyCode.P)) TogglePause();
            if (Input.GetKeyDown(KeyCode.R)) ResetRun();
            if (!Paused && leadIn > 0) leadIn -= Mathf.Min(Time.unscaledDeltaTime, 1f / 30); // a hitch does not eat the pause
            else if (!Paused)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30) * Speed; // a slow frame plays slower, not in a jump
                if (AutoMode)
                {
                    AdvanceSimulation(dt);
                    // every foe down: once the last fall has played, the same foes again; the count goes on
                    quiet = Session.Monsters.Exists(m => m.Alive) ? 0 : quiet + dt;
                    if (Loop && quiet >= RepeatGap) { keepTally = true; ResetRun(); }
                    DrawControls();
                    return;
                }
                // the skill goes off at the start of every run: at once, or from afar once the target has come in range
                if (forcedAt < 0 && Uses == 0 && (!farStart || InRange || simulated >= FarWait)) Force();
                if (rescueAt >= 0 && simulated >= rescueAt) { rescueAt = -1; Cast(); }
                AdvanceSimulation(dt);
                if (Loop)
                {
                    // once it has gone off and settled, from the start again
                    quiet = Uses > 0 && !Casting ? quiet + dt : 0;
                    bool settled = quiet >= RepeatGap && (Session.FieldCount == 0 || quiet >= FieldWait); // a field gets a while to show
                    bool failed = Uses == 0 && forcedAt >= 0 && rescueAt < 0 && simulated - forcedAt >= FailWait && Caster.AirTime <= 0;
                    if (settled || failed) ResetRun();
                }
            }
            DrawControls();
        }

        // the nearest one it is cast on: a dummy for a mercenary, a mercenary for a monster
        SoulCombatant Target()
        {
            IEnumerable<SoulCombatant> side = MonsterMode ? Session.Mercenaries.Cast<SoulCombatant>() : Session.Monsters.Cast<SoulCombatant>();
            return side.Where(u => u.Alive).OrderBy(u => Vector2.Distance(u.Position, Caster.Position)).FirstOrDefault();
        }

        bool InRange
        {
            get
            {
                var target = Target();
                if (target == null) return false;
                float reach = Current.Skill != null ? SoulSkillUsePolicy.Range(Caster, Current.Skill) : Current.Pattern.TriggerRange;
                return Vector2.Distance(Caster.Position, target.Position) <= reach + target.Stats.Radius;
            }
        }

        // 강제 시전: now, whatever its trigger, cooldown, cost or range (SoulDungeonSession.PracticeCast / PracticePattern).
        // A rescue lets someone fall first and raises them once the fall has played.
        public void Force()
        {
            if (Caster == null || Session == null || Current == null || AutoMode) return;
            leadIn = 0;
            forcedAt = simulated;
            if (Current.Skill != null && Current.Skill.Trigger == SoulTrigger.AllyFallen && Current.Skill.Motion == null && Caster is SoulMercenary hero)
            {
                if (!Session.PracticeFell(hero)) { note = "쓰러질 아군 없음"; return; }
                rescueAt = simulated + RescueDelay;
                return;
            }
            Cast();
        }

        void Cast()
        {
            int before = Session.CombatEvents.Count;
            string failed = Current.Pattern != null
                ? Session.PracticePattern((SoulMonster)Caster, Current.Pattern, Target())
                : Session.PracticeCast(Caster, Current.Skill, Target());
            Watch(before);
            note = failed == null ? null : "강제 시전 실패: " + failed;
        }

        void LateUpdate()
        {
            if (World == null || Controls == null || Caster == null) return;
            float panel = PanelWidth * Controls.scaleFactor;
            World.ScreenArea = new Rect(panel, 0, Mathf.Max(1, Screen.width - panel), Screen.height);
            World.ReturnToLeader = AutoMode; // a fight on its own moves about: the view follows the mercenary
            if (!focusPending) return;
            focusPending = false;
            var other = Target();
            var centre = (Caster.Position + (other != null ? other.Position : Caster.Position)) / 2 + new Vector2(0, -.6f);
            World.FocusOn(centre);
            World.SetZoom(farStart ? 6.5f : 5f);
            Camera.transform.position = SoulWorldView.ToWorld(centre) + Vector3.back * 10;
        }

        void OnDestroy()
        {
            Time.timeScale = priorTimeScale;
            SoulExpeditionRunner.GameSpeed = priorSpeed;
            if (World != null) Destroy(World.gameObject);
            if (Controls != null) Destroy(Controls.gameObject);
            if (arena != null) Destroy(arena);
        }

        public void TogglePause() => SetPaused(!Paused);
        public void SetPaused(bool value)
        {
            Paused = value;
            Time.timeScale = value ? 0 : 1;
            SoulExpeditionRunner.GameSpeed = value ? 0 : Speed;
        }
        public void CycleSpeed()
        {
            float[] speeds = { .25f, .5f, 1, 2 };
            int index = Array.FindIndex(speeds, v => Mathf.Approximately(v, Speed));
            Speed = speeds[(index + 1) % speeds.Length];
            if (!Paused) SoulExpeditionRunner.GameSpeed = Speed;
        }

        // ── the panel ──
        static readonly Color Chosen = new Color(.62f, .42f, .16f), Idle = new Color(.13f, .18f, .26f);

        void BuildControls()
        {
            Controls = SoulUi.OverlayCanvas("Skill Preview Controls", 100);
            var panel = SoulUi.Panel("Preview Panel", Controls.transform, new Color(.045f, .055f, .08f, .98f)).rectTransform;
            SoulUi.Place(panel, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(PanelWidth, 0));
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 18, 16); layout.spacing = 4; layout.childControlHeight = true;
            layout.childForceExpandHeight = false; layout.childControlWidth = true; layout.childForceExpandWidth = true;
            SoulBossPractice.Label(panel, "스킬 미리보기", 28, 36);

            var tabs = SoulBossPractice.Row(panel);
            mercenaryTab = SoulBossPractice.Button(tabs, "용병 스킬", () => { if (MonsterMode || AutoMode) SetMode(false); });
            monsterTab = SoulBossPractice.Button(tabs, "몬스터 스킬", () => { if (!MonsterMode) SetMode(true); });
            autoTab = SoulBossPractice.Button(tabs, "자동 전투", () => { if (!AutoMode) SetAuto(); });

            var find = SoulBossPractice.Row(panel);
            dropdown = SoulUi.Dropdown(find, MercenaryFilters, 0, value =>
            {
                if (AutoMode) { opponent = value; ResetRun(); }
                else { filter = value; FillList(); }
            }, 16);
            SoulBossPractice.Height((RectTransform)dropdown.transform, 36);
            dropdown.GetComponent<LayoutElement>().flexibleWidth = 1;
            var field = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            field.transform.SetParent(find, false);
            field.GetComponent<Image>().color = SoulUi.TabInactive;
            var input = field.GetComponent<TMP_InputField>();
            input.textComponent.fontSize = 18; input.textComponent.color = Color.white;
            if (input.placeholder is TMP_Text hint) { hint.text = "검색"; hint.fontSize = 18; hint.color = SoulUi.SubText; }
            input.onValueChanged.AddListener(value => { search = value; FillList(); });
            SoulBossPractice.Height((RectTransform)field.transform, 36);
            field.AddComponent<LayoutElement>().flexibleWidth = 1;

            listContent = SoulUi.Scroll(panel, out var scroll);
            listContent.GetComponent<VerticalLayoutGroup>().spacing = 3;
            var fill = scroll.gameObject.AddComponent<LayoutElement>();
            fill.flexibleHeight = 1; fill.minHeight = 160;

            info = SoulBossPractice.Label(panel, "", 18, 78);
            info.textWrappingMode = TextWrappingModes.Normal;
            usage = SoulBossPractice.Label(panel, "", 17, 132);
            usage.textWrappingMode = TextWrappingModes.Normal;
            var force = SoulBossPractice.Row(panel);
            forceButton = SoulBossPractice.Button(force, "강제 시전", Force, new Color(.62f, .32f, .16f)).GetComponentInParent<Button>().gameObject;
            companionLabel = SoulBossPractice.Button(force, "동료 없음", () => { companions = !companions; ResetRun(); });
            companionButton = companionLabel.GetComponentInParent<Button>().gameObject;
            var play = SoulBossPractice.Row(panel);
            SoulBossPractice.Button(play, "처음부터", ResetRun);
            pauseLabel = SoulBossPractice.Button(play, "일시정지", TogglePause);
            var pace = SoulBossPractice.Row(panel);
            speedLabel = SoulBossPractice.Button(pace, "1배속", CycleSpeed);
            loopLabel = SoulBossPractice.Button(pace, "반복 ON", () => Loop = !Loop);
            var foes = SoulBossPractice.Row(panel);
            targetLabel = SoulBossPractice.Button(foes, "대상 1", () => { targets = targets == 1 ? 3 : 1; ResetRun(); });
            fightLabel = SoulBossPractice.Button(foes, "대상 반격 ON", () => { dummiesFight = !dummiesFight; ResetRun(); });
            var start = SoulBossPractice.Row(panel);
            distanceLabel = SoulBossPractice.Button(start, "가까이서 시작", () => { farStart = !farStart; ResetRun(); });
            casterButton = SoulBossPractice.Button(start, "시전자 변경", () => { casterPick++; note = null; ResetRun(); }).GetComponentInParent<Button>().gameObject;
            status = SoulBossPractice.Label(panel, "", 17, 70);
            status.textWrappingMode = TextWrappingModes.Normal;
        }

        void FillList()
        {
            if (listContent == null) return;
            for (int i = listContent.childCount - 1; i >= 0; i--) Destroy(listContent.GetChild(i).gameObject);
            foreach (var entry in AutoMode ? heroEntries : MonsterMode ? monsterEntries : mercenaryEntries)
            {
                if (!Shown(entry)) continue;
                var pick = entry;
                var row = SoulBossPractice.Row(listContent);
                var label = SoulBossPractice.Button(row, $"{entry.Name}  <size=15><color=#{SoulUi.Hex(SoulUi.SubText)}>{Tag(entry)}</color></size>",
                    () => Select(pick), entry == Current ? Chosen : (Color?)null);
                label.alignment = TextAlignmentOptions.Left;
            }
        }

        static string TriggerName(SoulTrigger trigger)
        {
            switch (trigger)
            {
                case SoulTrigger.Cast: return "주문";
                case SoulTrigger.InRange: return "사거리 안";
                case SoulTrigger.LowHealth: return "체력 낮을 때";
                case SoulTrigger.OnHit: return "맞았을 때";
                case SoulTrigger.OnAttack: return "공격할 때";
                case SoulTrigger.OnAttackLanded: return "공격 적중 시";
                case SoulTrigger.OnKill: return "처치 시";
                case SoulTrigger.AllyHurt: return "아군 부상";
                case SoulTrigger.AllySupport: return "아군 지원";
                case SoulTrigger.AllyFallen: return "아군 쓰러짐";
                case SoulTrigger.BattleStart: return "전투 시작";
                case SoulTrigger.Encounter: return "조우";
                default: return "항상";
            }
        }

        static void Tint(TMP_Text label, bool on)
        {
            var image = label.GetComponentInParent<Button>()?.GetComponent<Image>();
            if (image != null) image.color = on ? Chosen : Idle;
        }

        void DrawControls()
        {
            Tint(mercenaryTab, !MonsterMode && !AutoMode); Tint(monsterTab, MonsterMode); Tint(autoTab, AutoMode);
            forceButton.SetActive(!AutoMode); casterButton.SetActive(!AutoMode);
            companionButton.SetActive(AutoMode); usage.gameObject.SetActive(AutoMode);
            companionLabel.text = companions ? "동료 2명" : "동료 없음";
            pauseLabel.text = Paused ? "재생" : "일시정지";
            speedLabel.text = $"{Speed:0.##}배속";
            loopLabel.text = "반복 " + (Loop ? "ON" : "OFF");
            targetLabel.text = "대상 " + targets;
            fightLabel.text = "대상 반격 " + (dummiesFight ? "ON" : "OFF");
            distanceLabel.text = farStart ? "멀리서 시작" : "가까이서 시작";
            if (Current == null || Caster == null) { info.text = usage.text = ""; status.text = string.IsNullOrEmpty(note) ? "" : SoulUi.Colored(note, SoulUi.Bad); return; }
            if (AutoMode)
            {
                var fighter = (SoulMercenary)Caster;
                info.text = $"{fighter.Name}  Lv.{fighter.Level}\n{fighter.Job}{(fighter.Equipped(SoulEquipSlot.MainHand) is SoulItem held ? " · " + held.BaseName : "")}\n"
                            + $"체력 {fighter.Hp:0}/{fighter.Stats.Total(StatType.MaxHp):0}";
                string sub = SoulUi.Hex(SoulUi.SubText);
                usage.text = string.Join("\n", fighter.AllActiveSkills().Where(s => s != null && !s.Basic && !fighter.IsLocked(s)).Distinct()
                    .Select(s => tally.TryGetValue(s, out int n) ? $"{s.SkillName}  {n}회" : $"<color=#{sub}>{s.SkillName}  0회</color>"));
                status.text = $"라운드 {round} · {simulated:0.0}초 · 스킬 {tally.Values.Sum()}회"
                              + (recent.Count > 0 ? $"\n<color=#{sub}>{string.Join(" ← ", recent)}</color>" : "");
                return;
            }
            if (Current.Pattern != null)
            {
                var pattern = Current.Pattern;
                info.text = $"{pattern.SkillName}\n{Tag(Current)}\n준비 {pattern.WindUp:0.##}초 · 범위 {pattern.Size:0.#} · 사거리 {pattern.TriggerRange:0.#}";
            }
            else
            {
                var skill = Current.Skill;
                info.text = $"{skill.SkillName}  Lv.{skill.Grade}\n{Tag(Current)} · {TriggerName(skill.Trigger)}\n"
                            + $"시전 {SoulSkillUsePolicy.ActionTime(skill):0.##}초 · 재사용 {skill.Cooldown:0.#}초 · 사거리 {skill.Range:0.#}";
            }
            string who = Caster is SoulMercenary hero
                ? $"{hero.Name} · {hero.Job}{(hero.Equipped(SoulEquipSlot.MainHand) is SoulItem weapon ? " · " + weapon.BaseName : "")}"
                : ((SoulMonster)Caster).Data.Name + (Current.Owners.Count > 1 ? $" ({casterPick % Current.Owners.Count + 1}/{Current.Owners.Count})" : "");
            status.text = $"{who}\n{simulated:0.0}초 · 사용 {Uses}회" + (string.IsNullOrEmpty(note) ? "" : "\n" + SoulUi.Colored(note, SoulUi.Bad));
        }
    }
}
