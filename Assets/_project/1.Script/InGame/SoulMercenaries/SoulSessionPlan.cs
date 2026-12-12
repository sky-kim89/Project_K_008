using System.Collections.Generic;
using UnityEngine;

namespace SoulMercenaries
{
    public enum SoulPartyPlan { Explore, Escape, Stranded, Retreat, Fallback }

    // What the party decides by itself under automatic control (always when nobody watches): it goes on while it
    // can still fight — wounds and all. In trouble with a way to mend itself it falls back (후퇴: to safe ground, camps,
    // rests, heals and goes on); with none it leaves the dungeon (탈출). What counts as trouble is the party's own
    // judgement; when it drinks and camps is the player's (SoulPartyOrders, 파티 설정). Only a party fit to fight walks through a portal, so this also decides whether it goes a floor deeper — never
    // deeper than its target floor, where it hunts or farms instead. It also shares out what it finds: souls to
    // whoever has room (the rest into soul stones), gear to whoever it is an upgrade for.
    public sealed partial class SoulDungeonSession
    {
        // Nobody is watching (the expedition runs in the background): choices meant for the player are skipped
        // and the party decides for itself.
        public bool Unattended;
        public bool AutoControl => AutoExplore || Unattended;
        public SoulPartyPlan Plan { get; private set; }
        public SoulPartyOrders Orders = new SoulPartyOrders();

        // The party's order from the village: down to this floor, then hunt or farm there (Explore: no target).
        public int TargetFloor = MaxFloors;
        public SoulExploreMode TargetMode = SoulExploreMode.Explore;
        public bool AtTarget => TargetMode != SoulExploreMode.Explore && Floor >= TargetFloor;

        // Fit to fight: fewer than three wounds and not exhausted.
        public const int WoundLimit = 3;

        public static bool Wounded(SoulMercenary hero) => hero.Wounds >= WoundLimit;

        // A small party turns back sooner: two alive, at two wounds on anyone (and its crisis comes a little earlier);
        // one alone, at the first wound, at once.
        public int Living { get { int count = 0; foreach (var hero in Mercenaries) if (hero.Alive) count++; return count; } }
        public int RetreatWounds => RetreatWoundsFor(Living, HealPotions, Orders.Strategy);
        public static int RetreatWoundsFor(int living, int healPotions, SoulPartyStrategy strategy = SoulPartyStrategy.Balanced)
            => Mathf.Max(1, (living >= 3 ? WoundLimit : living == 2 ? PairRetreatWounds : 1) - (healPotions <= 0 ? 1 : 0) - (strategy == SoulPartyStrategy.Careful ? 1 : 0));
        bool Careful => Orders.Strategy == SoulPartyStrategy.Careful;
        // 탐색 전략 on the crisis line (CrisisFor) and on the losing line (LosingLimit).
        public const float CarefulCrisis = .08f, BoldCrisis = -.05f, CarefulOdds = .75f, BoldOdds = 1.25f;
        float StrategyCrisis => Careful ? CarefulCrisis : Orders.Strategy == SoulPartyStrategy.Bold ? BoldCrisis : 0;
        float StrategyOdds => Careful ? CarefulOdds : Orders.Strategy == SoulPartyStrategy.Bold ? BoldOdds : 1;
        public const int PairRetreatWounds = 2;
        public const float PairCrisisMargin = .05f, SoloCrisisMargin = .1f, PairLosingOdds = 1f;

        // What the potions left say about the next fight: 0 — one or more a head, 1 — fewer than heads, 2 — none at all.
        // The shorter, the sooner the party gives up a fight (CrisisPerCaution, OddsPerCaution) and, with none, a
        // wound less sends it home (RetreatWounds).
        public int PotionCaution
        {
            get
            {
                int potions = HealPotions, living = Living;
                return potions <= 0 ? 2 : potions < living ? 1 : 0;
            }
        }
        public const float CrisisPerCaution = .04f, OddsPerCaution = .15f;
        public static bool Exhausted(SoulMercenary hero) => SoulFatigue.Tier(hero.Fatigue) >= 3;
        public static bool CanFight(SoulMercenary hero) => hero.Alive && !Wounded(hero) && !Exhausted(hero);

        // More than half the living can fight.
        public bool PartyCanFight()
        {
            int alive = 0, fit = 0;
            foreach (var hero in Mercenaries)
            {
                if (!hero.Alive) continue;
                alive++;
                if (CanFight(hero)) fit++;
            }
            return fit > 0 && fit * 2 > alive; // more than half of the living
        }

        int HealPotions => Count(Belt, SoulSupplies.HealPotion) + Count(Belt, "potion_greater");
        bool KitLeft => Count(Pouch, SoulSupplies.CampKit) > 0;
        bool ReviveAtHand => !Challenge && !Duel && (Count(Belt, SoulSupplies.RevivePotion) > 0 || Count(Pouch, SoulSupplies.ReviveScroll) > 0);

        // Auto exploration, out of combat. True: the plan holds the party this step.
        // A fallen ally or wounds too deep to fight: mend what can be mended (a mending scroll, a camp — it heals a
        // wound —, a potion), somewhere safe: with a monster it knows of close by it falls back first (Exposed,
        // BeginFallback). Worn but fit: it rests, once nothing is near (it deals with what is, that is no trouble yet).
        bool FollowPlan()
        {
            if (Camping > 0 || RecallLeft > 0 || GoingToCamp) return true;
            var leader = Leader;
            if (leader == null) return true;
            if (Plan == SoulPartyPlan.Escape && !Recalled) Plan = SoulPartyPlan.Retreat; // the scroll was broken off
            if (Withdrawing) return true; // TickRetreat walks it away
            if (Plan == SoulPartyPlan.Stranded)
            {
                if (!Arrived(leader)) SetDestination(leader, leader.Position, out Vector2 _, playerOrder: false);
                return true;
            }
            // someone 탈진: a camp somewhere safe, or home
            if (Mercenaries.Exists(hero => hero.Alive && Exhausted(hero))) { Withdraw("탈진한 용병이 있습니다", recoverable: false); return true; }
            // (a comrade down with a 부활 포션 or 두루마리 at hand is not lost: it stands up in a moment — TickRevive)
            bool fit = PartyCanFight(), lost = Mercenaries.Exists(hero => !hero.Alive) && !ReviveAtHand;
            // one comrade wounded too deep to fight (and nothing mends it): the company turns back together,
            // while the way out is still walkable — sooner the fewer they are (RetreatWounds)
            bool hurt = Mercenaries.Exists(hero => hero.Alive && hero.Wounds >= RetreatWounds);
            bool mends = Count(Pouch, SoulSupplies.MendScroll) > 0 || SupplyBlock(SoulSupplies.CampKit) == null || Orders.PotionForWounds && HealPotions > 0;
            // alone and hurt with nothing to mend it: straight home
            if (Living == 1 && hurt && !mends) { BeginRetreat("홀로 부상을 입었습니다"); return true; }
            bool supplies = KitLeft || HealPotions > 0;
            if (fit && !hurt && UseObject(leader)) return true;
            // worn before it gets worse: the 야영 line (by default two wounds on someone or someone 피곤), where a camp
            // kit mends and rests (a wound, 70 fatigue). With no kit left the party goes on until 탈진 sends it home
            if (fit && !hurt && (Wave || !Exposed()))
            {
                bool weary = Mercenaries.Exists(hero => hero.Alive && hero.Fatigue >= Orders.CampFatigue);
                bool scarred = Mercenaries.Exists(hero => hero.Alive && hero.Wounds >= Orders.CampWounds);
                if ((weary || scarred) && SupplyBlock(SoulSupplies.CampKit) == null)
                {
                    Log(weary ? "지친 용병이 있습니다 — 야영으로 쉬어 갑니다" : "상처가 쌓였습니다 — 야영으로 돌봅니다");
                    UseSupply(SoulSupplies.CampKit);
                    return true;
                }
            }
            if (fit && !hurt && (!lost || supplies && !Careful)) return false;
            if (!fit || hurt)
            {
                if (mends && !Wave && Exposed()) { BeginFallback("부상이 깊습니다"); return true; }
                if (Count(Pouch, SoulSupplies.MendScroll) > 0)
                {
                    if (SupplyBlock(SoulSupplies.MendScroll) == null) UseSupply(SoulSupplies.MendScroll);
                    return true; // waiting out the scroll cooldown
                }
                if (SupplyBlock(SoulSupplies.CampKit) == null) { UseSupply(SoulSupplies.CampKit); return true; }
                if (Orders.PotionForWounds && DrinkForWounds()) return true;
            }
            Withdraw(lost ? "동료를 잃고 회복할 방법도 없습니다"
                : !fit ? "부상이 깊어 더 싸울 수 없습니다"
                : PotionCaution >= 2 ? "포션이 떨어졌고 부상이 쌓였습니다"
                : Living == 2 ? "둘뿐인데 부상이 깊습니다" : "부상이 깊은 동료가 있습니다");
            return true;
        }

        // ── objects (길드 특성: 오브젝트 활용) ───────────────────

        // How far the party turns aside for a campsite or a spring it needs (a campsite: further once someone is
        // worn); a detour that takes longer is given up. A campsite on the way is taken from CampfireEarly fatigue on,
        // before a camp kit is needed.
        public const float ObjectDetour = 30f, WornDetour = 60f, DetourTime = 60f, CampfireEarly = 25f;
        SoulInteractable detour;
        float detourTime;
        readonly HashSet<SoulInteractable> skippedObjects = new HashSet<SoulInteractable>();

        // Under automatic control, with the guild's 오브젝트 활용: a campsite before a camp kit (someone tiring or
        // wounded: one nearby; someone worn or scarred: further), a spring when someone is hurt or out of breath
        // (both worth a detour); the blessing, the altar, the watchtower and a chest known to be no mimic when within
        // reach. Warp stones and the fortune statue are the player's call. True: on its way to one, or used it.
        bool UseObject(SoulMercenary leader)
        {
            if (!Perks.AutoObjects || !AutoControl || UnderAttack()) return false;
            bool worn = Mercenaries.Exists(hero => hero.Alive && (SoulFatigue.Tier(hero.Fatigue) >= WornFatigue || hero.Wounds >= WornWounds));
            bool tiring = Mercenaries.Exists(hero => hero.Alive && (hero.Fatigue >= CampfireEarly || hero.Wounds > 0));
            bool low = Mercenaries.Exists(hero => hero.Alive && (Health(hero) < RestBelowNow || Breath(hero) < BreathBelow));
            SoulInteractable best = null;
            float bestDistance = float.MaxValue;
            foreach (var thing in Interactables)
            {
                if (!CanUse(thing) || !Knows(thing) || skippedObjects.Contains(thing)) continue;
                float distance = Vector2.Distance(leader.Position, thing.Position);
                bool needed = thing.Kind == SoulObjectKind.Campfire ? worn && distance <= WornDetour || tiring && distance <= ObjectDetour
                    : thing.Kind == SoulObjectKind.Spring && low && distance <= ObjectDetour;
                bool handy = thing.Kind == SoulObjectKind.Blessing || thing.Kind == SoulObjectKind.Altar || thing.Kind == SoulObjectKind.Watchtower
                    || thing.Kind == SoulObjectKind.Suspicious && thing.Insight && !thing.Mimic;
                if (!(needed || handy && AllyNear(thing)) || distance >= bestDistance) continue;
                best = thing;
                bestDistance = distance;
            }
            if (best == null) { detour = null; return false; }
            autoGoal = new Vector2Int(-1, -1); // the way on is picked afresh afterwards
            if (AllyNear(best) && Interact(best, leader)) { detour = null; return true; }
            bool started = best != detour;
            if (started) { detour = best; detourTime = 0; }
            else detourTime += .5f; // AutoExploreStep's beat
            if (detourTime > DetourTime || started && !SetDestination(leader, best.Position, out Vector2 _, playerOrder: false))
            {
                skippedObjects.Add(best); // out of reach: not tried again on this floor
                detour = null;
                return false;
            }
            return true;
        }

        // ── picking fights ─────────────────────────────────────
        // A group heavier than the party takes on (OddsLimit) that has not noticed the party is left alone under
        // automatic control: not hunted, not engaged, and — once seen — explored around (DangerRadius cells kept
        // clear of it). Unwounded the party counts heads (a hall's horde: more than three a living hero). With a
        // wound anywhere it weighs them — an elite as 4, a guardian as 8 — against what it has left (Condition), so
        // a hurt party walks around a pack or a lone elite it would take on fresh.
        public const float DangerRadius = 7f;
        readonly HashSet<SoulMonster> avoided = new HashSet<SoulMonster>();
        int[] dangerStamp;
        int dangerMark;
        float avoidTimer;

        bool Avoided(SoulMonster monster) => avoided.Contains(monster) && !(monster.CurrentTarget is SoulMercenary);
        bool Dangerous(int x, int y) => dangerStamp != null && x >= 0 && y >= 0 && x < Map.Width && y < Map.Height && dangerStamp[y * Map.Width + x] == dangerMark;

        // Worn: a wound anywhere, or anyone tired (피곤 and worse) — the party weighs its fights.
        public bool Hurt => Mercenaries.Exists(hero => hero.Alive && (hero.Wounds > 0 || SoulFatigue.Tier(hero.Fatigue) >= 1));
        // What the party has left for a fight: the mean over the living of health × (1 − 20% a wound). 1 = fresh.
        public float Condition
        {
            get
            {
                float sum = 0; int count = 0;
                // health x (1 - 20% a wound) x (1 - 10% a fatigue tier)
                foreach (var hero in Mercenaries)
                    if (hero.Alive) { sum += Health(hero) * Mathf.Max(0, 1 - .2f * hero.Wounds) * (1 - .1f * SoulFatigue.Tier(hero.Fatigue)); count++; }
                return count > 0 ? sum / count : 0;
            }
        }
        public static float Weight(SoulMonster monster) => monster.Data.Guardian ? 8 : monster.Data.Elite ? 4 : 1;
        float Heft(SoulMonster monster) => Hurt ? Weight(monster) : 1;
        public float OddsLimit => HuntGroupPerHero * Mathf.Max(1, Mercenaries.FindAll(hero => hero.Alive).Count) * (Hurt ? Condition : 1);

        void TickAvoidance(float dt)
        {
            avoidTimer -= dt;
            if (avoidTimer > 0) return;
            avoidTimer = .5f;
            avoided.Clear();
            dangerMark++;
            if (!AutoControl) return;
            // a group's weight (a monster without a group is a group of its own)
            int Key(int index) => Monsters[index].Group != 0 ? Monsters[index].Group : -(index + 1);
            var size = new Dictionary<int, float>();
            var engaged = new HashSet<int>();
            for (int i = 0; i < Monsters.Count; i++)
            {
                var monster = Monsters[i];
                if (!monster.Alive) continue;
                int key = Key(i);
                size[key] = (size.TryGetValue(key, out float n) ? n : 0) + Heft(monster);
                if (monster.CurrentTarget is SoulMercenary) engaged.Add(key);
            }
            float limit = OddsLimit;
            var heavy = new HashSet<int>();
            foreach (var entry in size) if (entry.Value > limit && !engaged.Contains(entry.Key)) heavy.Add(entry.Key);
            if (heavy.Count == 0) return;
            for (int i = 0; i < Monsters.Count; i++) if (Monsters[i].Alive && heavy.Contains(Key(i))) avoided.Add(Monsters[i]);
            if (dangerStamp == null) dangerStamp = new int[Map.Width * Map.Height];
            int r = Mathf.CeilToInt(DangerRadius);
            foreach (var monster in avoided)
            {
                var cell = Map.Cell(monster.Position);
                if (!IsExplored(cell)) continue; // only what the party knows about
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = cell.x + dx, y = cell.y + dy;
                        if (dx * dx + dy * dy > DangerRadius * DangerRadius || x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) continue;
                        dangerStamp[y * Map.Width + x] = dangerMark;
                    }
            }
        }

        // ── retreat ──────────────────────────────────────────────
        // Leaving takes a return scroll — or the way out on foot: the escape portal at the entrance, or a known
        // portal to the next floor (taken home instead of down). The party runs there under move orders, fights
        // or not: it only hits what is already in reach on the way, and wounds can pile up on the road.
        // Nobody is left behind: the ones who must get out (too wounded, out of breath, near death) run first, and the
        // fit ones keep the fight going until they are clear of it, then follow (Hold). Who covers is each one's
        // resolve plus a roll when the retreat is called; the steadiest fit mercenary always does. With nobody fit
        // (or nobody in need) everyone just runs.
        float retreatTimer;
        readonly HashSet<SoulMercenary> covering = new HashSet<SoulMercenary>();
        readonly Dictionary<SoulMercenary, float> coverRoll = new Dictionary<SoulMercenary, float>();
        public const float CoverLeash = 3.5f, ChaseRadius = 7f, QuietRadius = 10f, LetGo = 2f;
        readonly HashSet<SoulMercenary> holdingFight = new HashSet<SoulMercenary>(), chasedBefore = new HashSet<SoulMercenary>();
        bool breather;
        bool Withdrawing => Plan == SoulPartyPlan.Retreat || Plan == SoulPartyPlan.Fallback;
        bool Retreating => (AutoControl || EscapeOrdered) && Withdrawing;

        // The player's call (the HUD's 탈출): the party heads out as in a retreat — automatic control or not — until
        // called back (CancelRetreat).
        public bool EscapeOrdered { get; private set; }

        // The boss portal: no way out while its boss stands — the fight is to the end (a win or a wipe).
        public bool EscapeAllowed => !(Challenge && BossAlive);
        public string NoEscapeReason => "보스와 싸우는 중에는 탈출할 수 없습니다";

        public void OrderEscape()
        {
            if (!EscapeAllowed) return;
            EscapeOrdered = true;
            BeginRetreat("탈출 명령");
        }

        public void CancelRetreat()
        {
            EscapeOrdered = false;
            StopRetreat("탈출을 멈추고 탐험을 이어갑니다");
        }

        void StopRetreat(string message)
        {
            if (!Withdrawing || Recalled) return;
            Plan = SoulPartyPlan.Explore;
            covering.Clear(); pacing.Clear(); retreatSteps.Clear();
            standing = false;
            if (breather) breather = Resting = false;
            foreach (var hero in Mercenaries)
                if (hero.Alive) { ordered.Remove(hero); SetDestination(hero, hero.Position, out Vector2 _, playerOrder: false); }
            Log(message);
        }

        // A retreat called only because the fight was being lost (oddsLost) is taken up again, under automatic
        // control, once the monsters on the party weigh ResumeOdds × the losing line or less, nobody is near its
        // crisis and no wound sends the party home anyway: the fight is winnable now, running only drags it out.
        public const float ResumeOdds = .7f;
        bool oddsRetreat;

        public void BeginRetreat(string why, bool oddsLost = false, bool recoverable = true)
        {
            if (Plan == SoulPartyPlan.Retreat || Plan == SoulPartyPlan.Escape || Recalled || !EscapeAllowed) return;
            if ((Wave || Duel) && !EscapeOrdered) return; // a wave is only ever left at the player's word (a duel never)
            if (breather) breather = Resting = false; // (a 후퇴 given up)
            SetOff(SoulPartyPlan.Retreat, oddsLost, recoverable);
            Log(why + " — 출구로 향합니다");
        }

        void SetOff(SoulPartyPlan plan, bool oddsLost, bool recoverable)
        {
            CancelCampCall(); // going away comes before a camp
            Plan = plan;
            oddsRetreat = oddsLost;
            recoverableRetreat = recoverable;
            standing = false;
            retreatSteps.Clear();
            tollTimer = 0;
            fallbackPicked = false;
            partyRoute.Clear(); partyLeft.Clear();
            holdingFight.Clear(); chasedBefore.Clear();
            coverRoll.Clear();
            foreach (var hero in Mercenaries) coverRoll[hero] = (float)random.NextDouble() * .3f;
        }

        // ── 후퇴 ──────────────────────────────────────────────
        // Trouble (what used to send the party straight home: Crisis, FollowPlan) with a way to mend itself: the party does
        // not go home, it falls back to ground with nothing it knows of near (SafeGround), mends there (TendFallback: a
        // scroll, a camp, a potion, a healer, a rest) and goes on. With nothing left to mend it with, home (탈출):
        // what it carries is what limits it. On a wave's field there is no home to go to: the party draws back to the gate,
        // drinks and heals, and comes back into the line. Only the player leaves a wave.
        public const float FallbackWalk = 40f, WaveFallback = 12f, FallbackRest = 45f;
        int fallenAccepted;     // comrades the party has fallen back for and gone on without
        float fallbackTime, fallbackRest;

        // The answer to trouble: 후퇴 if it can mend itself, else 탈출.
        void Withdraw(string why, bool oddsLost = false, bool recoverable = true)
        {
            if (Withdrawing || Recalled) return;
            // 신중: a comrade lost ends the trip — no falling back to go on without it (a wave's field has nowhere else to go)
            bool home = Careful && !Wave && Mercenaries.Exists(hero => !hero.Alive);
            if (!Challenge && !home && CanRecover()) { BeginFallback(why, oddsLost); return; }
            BeginRetreat(why, oddsLost, recoverable && !home);
        }

        public void BeginFallback(string why, bool oddsLost = false)
        {
            if (Withdrawing || Recalled || Duel) return;
            SetOff(SoulPartyPlan.Fallback, oddsLost, false);
            fallbackTime = fallbackRest = 0;
            Log(why + (Wave ? " — 후방으로 물러납니다" : " — 안전한 곳으로 후퇴합니다"));
        }

        // Can it put right what is wrong by itself? Wounds and a fallen comrade want a scroll, a kit, a potion or a healer;
        // 탈진 a kit; low health only a rest.
        bool CanRecover()
        {
            if (Mercenaries.Exists(hero => !hero.Alive) || Mercenaries.Exists(hero => hero.Alive && hero.Wounds >= RetreatWounds))
                return KitLeft || Count(Pouch, SoulSupplies.MendScroll) > 0 || Mending() || Orders.PotionForWounds && HealPotions > 0;
            if (Mercenaries.Exists(hero => hero.Alive && Exhausted(hero))) return KitLeft;
            return Mercenaries.Exists(hero => hero.Alive && hero.Regenerates);
        }

        // A monster it knows of is close: no place to stop.
        bool Exposed()
        {
            foreach (var monster in nearby)
            {
                if (!monster.Alive || !Knows(monster)) continue;
                foreach (var hero in Mercenaries) if (hero.Alive && Vector2.Distance(monster.Position, hero.Position) < QuietRadius) return true;
            }
            return false;
        }

        // The nearest explored ground with nothing it knows of within QuietRadius (breadth first over the tiles it has
        // seen); none: the entrance. On a wave's field: its own place at the gate.
        int[] safeStamp, safeSeen;
        int safeMark;
        readonly Queue<Vector2Int> safeQueue = new Queue<Vector2Int>();
        static readonly Vector2Int[] SafeSteps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        Vector2 SafeGround(Vector2 from)
        {
            if (Wave) return Map.Center(Arrival);
            int width = Map.Width, height = Map.Height, r = Mathf.CeilToInt(QuietRadius);
            if (safeStamp == null) { safeStamp = new int[width * height]; safeSeen = new int[width * height]; }
            safeMark++;
            foreach (var monster in Monsters)
            {
                if (!monster.Alive || !Knows(monster)) continue;
                var cell = Map.Cell(monster.Position);
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = cell.x + dx, y = cell.y + dy;
                        if (dx * dx + dy * dy <= QuietRadius * QuietRadius && x >= 0 && y >= 0 && x < width && y < height) safeStamp[y * width + x] = safeMark;
                    }
            }
            safeQueue.Clear();
            var start = Map.Cell(from);
            safeQueue.Enqueue(start);
            safeSeen[start.y * width + start.x] = safeMark;
            while (safeQueue.Count > 0)
            {
                var cell = safeQueue.Dequeue();
                if (safeStamp[cell.y * width + cell.x] != safeMark) return Map.Center(cell);
                foreach (var step in SafeSteps)
                {
                    var next = cell + step;
                    if (!Map.Open(next) || !IsExplored(next) || safeSeen[next.y * width + next.x] == safeMark) continue;
                    safeSeen[next.y * width + next.x] = safeMark;
                    safeQueue.Enqueue(next);
                }
            }
            return Map.Center(PartyStart);
        }

        // The 후퇴's ground, picked once and kept. Picked afresh every beat it jumped about with the monsters on the
        // party's heels, and the party turned back and forth on the way. A new pick only once the party is there, or
        // when something that is not after it (it would follow wherever) comes near the spot.
        Vector2 fallbackSpot;
        bool fallbackPicked;
        Vector2 FallbackGround(Vector2 from)
        {
            if (Wave) return Map.Center(Arrival);
            bool kept = fallbackPicked && Vector2.Distance(from, fallbackSpot) > EscapeRadius;
            if (kept)
                foreach (var monster in Monsters)
                    if (monster.Alive && Knows(monster) && !(monster.CurrentTarget is SoulMercenary prey && Mercenaries.Contains(prey))
                        && Vector2.Distance(monster.Position, fallbackSpot) < QuietRadius) { kept = false; break; }
            if (!kept) { fallbackSpot = SafeGround(from); fallbackPicked = true; }
            return fallbackSpot;
        }

        bool WalkOn()
        {
            if (breather) breather = Resting = false;
            return false;
        }

        void FinishFallback(string message)
        {
            fallenAccepted = Mercenaries.FindAll(hero => !hero.Alive).Count;
            StopRetreat(message);
        }

        // A beat of the 후퇴 (TickRetreat). True: done for this beat; false: it walks on, or rests (the breather). Ground
        // quite clear may not be there to find: nothing on the party at the end of the walk will do.
        bool TendFallback(bool quiet, Vector2 goal)
        {
            if (Wave)
            {
                fallbackTime += .5f;
                if (fallbackTime >= WaveFallback || Mercenaries.TrueForAll(hero => !hero.Alive || Health(hero) >= ResumeHealth)) { FinishFallback("다시 전선으로 나섭니다"); return true; }
                if (!quiet) return WalkOn();
            }
            else if (!quiet)
            {
                fallbackTime += .5f;
                bool there = !Mercenaries.Exists(hero => hero.Alive && Vector2.Distance(hero.Position, goal) > EscapeRadius);
                if (UnderAttack())
                {
                    if (fallbackTime < FallbackWalk) return WalkOn();
                    BeginRetreat("안전한 곳을 찾지 못했습니다", recoverable: false);
                    return true;
                }
                if (!there && fallbackTime < FallbackWalk) return WalkOn();
            }
            fallbackRest += .5f;
            bool hurt = Mercenaries.Exists(hero => hero.Alive && hero.Wounds >= RetreatWounds);
            if (hurt && Count(Pouch, SoulSupplies.MendScroll) > 0)
            {
                if (SupplyBlock(SoulSupplies.MendScroll) == null) UseSupply(SoulSupplies.MendScroll);
                return true;
            }
            bool worn = Mercenaries.Exists(hero => hero.Alive && (hero.Fatigue >= Orders.CampFatigue || hero.Wounds >= Orders.CampWounds));
            if ((worn || hurt) && SupplyBlock(SoulSupplies.CampKit) == null) { UseSupply(SoulSupplies.CampKit); return true; }
            if (hurt && Orders.PotionForWounds && DrinkForWounds()) return true;
            if (hurt && !Mending()) { BeginRetreat("부상을 돌볼 방법이 없습니다", recoverable: false); return true; }
            if (TendHealth(ResumeHealth)) return true;
            if (GoodToGoOn() && Recovered()) { FinishFallback("회복했습니다 — 다시 나아갑니다"); return true; }
            if (fallbackRest >= FallbackRest)
            {
                if (GoodToGoOn()) FinishFallback("회복했습니다 — 다시 나아갑니다");
                else BeginRetreat("쉬어도 회복되지 않습니다", recoverable: false);
                return true;
            }
            if (!breather)
            {
                breather = Resting = true;
                breatherTime = 0;
                Log("안전한 곳입니다 — 숨을 고르고 상처를 돌봅니다");
            }
            return false;
        }

        bool CanCover(SoulMercenary hero)
            => CanFight(hero) && hero.DownTime <= 0 && Health(hero) > CrisisFor(hero) + .15f && Breath(hero) > BreathBelow;

        void TickRetreat(float dt)
        {
            TickShortcut(dt);
            if (!(AutoControl || EscapeOrdered) || !Withdrawing || Recalled || RecallLeft > 0 || GoingToCamp)
            {
                covering.Clear();
                pacing.Clear();
                if (breather) breather = Resting = false;
                return;
            }
            retreatTimer -= dt;
            if (retreatTimer > 0) return;
            retreatTimer = .5f;
            var leader = Leader;
            if (leader == null) return;
            if (Plan == SoulPartyPlan.Fallback && Camping > 0) return;
            // mended on the way (a heal, a breather, a potion): fit to go on again — the retreat is called off
            if (recoverableRetreat && AutoControl && !EscapeOrdered && !UnderAttack() && GoodToGoOn())
            {
                StopRetreat("회복했습니다 — 다시 탐험을 이어갑니다");
                return;
            }
            if (oddsRetreat && AutoControl && !EscapeOrdered)
            {
                float weight = EngagedWeight();
                bool steady = !Mercenaries.Exists(hero => hero.Alive && (Health(hero) <= CrisisFor(hero) + .1f || hero.Wounds >= RetreatWounds));
                if (steady && weight > 0 && weight <= LosingLimit * ResumeOdds) { StopRetreat("적이 줄었습니다 — 돌아서서 싸웁니다"); return; }
            }
            if (Plan == SoulPartyPlan.Retreat && !Wave && SupplyBlock(SoulSupplies.ReturnScroll) == null)
            {
                Plan = SoulPartyPlan.Escape;
                Log("귀환의 두루마리를 읽습니다");
                UseSupply(SoulSupplies.ReturnScroll);
                return;
            }
            // the nearest way out: the entrance's escape portal or a portal to the next floor the party knows
            SoulInteractable portal = null;
            if (Plan == SoulPartyPlan.Retreat)
                foreach (var thing in Interactables)
                    if (thing.Kind == SoulObjectKind.Escape && (portal == null || GoalWay(leader, thing.Position) < GoalWay(leader, portal.Position))) portal = thing;
            Vector2 goal = Plan == SoulPartyPlan.Fallback ? FallbackGround(leader.Position) : portal != null ? portal.Position : Map.Center(Wave ? Arrival : PartyStart); // (a wave's field: back to its own place at the gate)
            bool toExit = false;
            float best = GoalWay(leader, goal);
            // a portal down is a way out only on the way to the target floor: going home never goes deeper than that
            if (Plan == SoulPartyPlan.Retreat && ExitOpen && Floor < TargetFloor)
                foreach (var cell in exits)
                {
                    if (!IsExitKnown(cell) || !SafeExit(cell)) continue;
                    float distance = GoalWay(leader, Map.Center(cell));
                    if (distance < best) { best = distance; goal = Map.Center(cell); toExit = true; }
                }
            if (Plan == SoulPartyPlan.Retreat && TryShortcut(leader, goal)) return;
            // Thrown somewhere (Warped) with someone near death or no safe way back: the party stays where it is and
            // lets the dungeon's time run out (it is thrown out then) — fighting only what comes to it.
            bool hide = Plan == SoulPartyPlan.Retreat && Warped && AutoControl && !EscapeOrdered
                && (Mercenaries.Exists(hero => hero.Alive && Health(hero) <= CrisisHealth) || !SafeWayHome(leader, goal));
            if (hide)
            {
                if (!Hiding) { Hiding = true; Log("돌아갈 안전한 길이 없습니다 — 그 자리에서 버티며 던전 시간이 끝나기를 기다립니다"); }
                covering.Clear(); pacing.Clear();
                foreach (var hero in Mercenaries)
                    if (hero.Alive && HasMoveOrder(hero)) { ordered.Remove(hero); SetDestination(hero, hero.Position, out Vector2 _, playerOrder: false); }
                return;
            }
            if (Hiding) { Hiding = false; Log("길이 트였습니다 — 다시 출구로 향합니다"); }
            if (!toExit && portal != null && EscapeBlock(portal) == null)
            {
                var first = Mercenaries.Find(hero => hero.Alive && Vector2.Distance(hero.Position, portal.Position) <= 1.5f);
                if (first != null) { Use(portal, first); return; } // at the entrance, everyone together: out
            }
            bool replan = (tollTimer -= .5f) <= 0 || retreatGoal != goal;
            if (replan) { tollTimer = RetreatReplan; retreatGoal = goal; RetreatToll(); PlanPartyRoute(leader, goal); }
            // Stalled on the last stretch: whoever has not come closer (along the way) for StallRepath seconds aims at a
            // free spot beside the way out instead (its first aim may be a spot its body cannot reach); and when someone
            // stands at the portal, nothing is on the party and the rest have been stuck within GatherReach for
            // StallEscape seconds, they go out together from where they are.
            TrackStall(goal);
            // A wave has no portal: everyone back at the gate (or held up there by the horde) is through it, and home.
            if (Wave && Plan == SoulPartyPlan.Retreat && (stallTime >= StallEscape || !Mercenaries.Exists(hero => hero.Alive && Vector2.Distance(hero.Position, goal) > EscapeRadius)))
            {
                LeaveDungeon($"웨이브에서 탈출했습니다 — 전원 부상 +{SoulCampaign.FleeWounds}");
                return;
            }
            if (!toExit && portal != null && !UnderAttack() && stallTime >= StallEscape
                && Mercenaries.Exists(hero => hero.Alive && Vector2.Distance(hero.Position, portal.Position) <= 1.5f))
            {
                gatherGrace = true;
                var first = Mercenaries.Find(hero => hero.Alive && Vector2.Distance(hero.Position, portal.Position) <= 1.5f);
                bool out_ = EscapeBlock(portal) == null;
                if (out_) { Log("길이 막혀 모이지 못했습니다 — 가까이 있는 동료와 함께 탈출합니다"); Use(portal, first); }
                gatherGrace = false;
                if (out_) return;
            }
            // Out of breath with nothing near (no monster within QuietRadius of anyone): everyone stops together and
            // catches their breath (resting regeneration) until all have BreathUntil × .75 back — a half-speed
            // crawl home only runs into the next fight.
            bool quiet = true;
            if (Plan == SoulPartyPlan.Fallback) quiet = !Exposed();
            else
                foreach (var monster in nearby)
                    foreach (var hero in Mercenaries) quiet &= !(monster.Alive && hero.Alive && Vector2.Distance(monster.Position, hero.Position) < QuietRadius);
            if (Plan == SoulPartyPlan.Fallback && TendFallback(quiet, goal)) return;
            if (breather) breatherTime += .5f;
            if (breather && (!quiet && Plan != SoulPartyPlan.Fallback || EscapeOrdered || breatherTime >= BreatherMax || Recovered()))
            {
                breather = Resting = false;
                breatherAgain = clock + BreatherCooldown; // what did not come back in BreatherMax will not by waiting on
            }
            else if (!breather && clock >= breatherAgain && quiet && !EscapeOrdered && NeedsBreather())
            {
                breather = Resting = true;
                breatherTime = 0;
                Log(Mending() && Mercenaries.Exists(hero => hero.Alive && hero.Wounds > 0) ? "안전한 곳입니다 — 숨을 고르고 상처를 돌봅니다" : "안전한 곳입니다 — 숨을 고릅니다");
            }
            if (breather)
            {
                pacing.Clear(); // nobody walks, so nobody waits for anyone
                foreach (var hero in Mercenaries)
                    if (hero.Alive && HasMoveOrder(hero)) { ordered.Remove(hero); SetDestination(hero, hero.Position, out Vector2 _, playerOrder: false); }
                // the healer goes over to whoever still has a wound to mend (its heal reaches only so far)
                foreach (var healer in Mercenaries)
                {
                    var heal = healer.Alive ? WoundHeal(healer) : null;
                    if (heal == null) continue;
                    float reach = SoulSkillUsePolicy.Range(healer, heal) - .5f;
                    SoulMercenary patient = null;
                    foreach (var hero in Mercenaries)
                        if (hero.Alive && hero.Wounds > 0 && (patient == null || Vector2.Distance(healer.Position, hero.Position) < Vector2.Distance(healer.Position, patient.Position))) patient = hero;
                    if (patient != null && Vector2.Distance(healer.Position, patient.Position) > reach)
                        SetDestination(healer, patient.Position + (healer.Position - patient.Position).normalized * 1.2f, out Vector2 _, playerOrder: false);
                }
                return;
            }
            // Caught on the way: something after the party is on one of it (within CaughtReach) and the fight is not
            // a losing one — walking on only takes the blows in the back, so everyone turns and fights it together
            // until nothing is on anyone, then the walk goes on.
            var caught = EscapeOrdered ? null : Caught(); // the player's 탈출 is not argued with: everyone walks on
            if (caught != null && EngagedWeight() <= LosingLimit)
            {
                if (!standing) { standing = true; Log(caught.Name + ": 추격에 따라잡혔습니다 — 모두 돌아서서 싸웁니다"); }
                Stand(caught);
                return;
            }
            if (standing) { standing = false; Log("추격을 떨쳐냈습니다 — 다시 출구로 향합니다"); }
            // who runs, who covers
            covering.Clear();
            SoulMercenary steadiest = null;
            foreach (var hero in Mercenaries) if (hero.Alive && CanCover(hero) && (steadiest == null || hero.Resolve > steadiest.Resolve)) steadiest = hero;
            var runners = new List<SoulMercenary>();
            foreach (var hero in Mercenaries)
            {
                if (!hero.Alive) continue;
                coverRoll.TryGetValue(hero, out float roll);
                if (hero == steadiest || CanCover(hero) && hero.Resolve + roll >= .5f) covering.Add(hero);
                else runners.Add(hero);
            }
            if (runners.Count == 0 || EscapeOrdered) { runners.AddRange(covering); covering.Clear(); }
            // The ones in need get out of the fight; the others hold it until nothing is on a runner's heels any more
            // (no monster within ChaseRadius in sight of one), then everyone heads out together — and turn to hold
            // it again whenever something catches up with a runner on the way.
            var chased = new Dictionary<SoulMercenary, SoulMonster>();
            if (covering.Count > 0)
                foreach (var hero in runners)
                {
                    float near = ChaseRadius + (chasedBefore.Contains(hero) ? LetGo : 0);
                    foreach (var monster in nearby)
                    {
                        // only one that is after the party: a monster that has not noticed it (or stands off) is no chase
                        if (!monster.Alive || !(monster.CurrentTarget is SoulMercenary prey && Mercenaries.Contains(prey))) continue;
                        float d = Vector2.Distance(monster.Position, hero.Position);
                        if (d < near && Map.Sight(monster.Position, hero.Position)) { near = d; chased[hero] = monster; }
                    }
                }
            chasedBefore.Clear();
            foreach (var hero in chased.Keys) chasedBefore.Add(hero);
            // A coverer with something on it (within its leash, a little more to let go) fights on where it stands until it
            // is clear: walking off a fight it is in only brought the fight after it, and it turned back to it every beat.
            holdingFight.RemoveWhere(hero => !covering.Contains(hero));
            foreach (var hero in covering)
            {
                float leash = (hero.Role == SoulRole.Ranged || hero.Role == SoulRole.Support ? CoverLeash * 1.7f : CoverLeash) + (holdingFight.Contains(hero) ? LetGo : 0);
                if (nearby.Exists(monster => monster.Alive && monster.CurrentTarget is SoulMercenary prey && Mercenaries.Contains(prey)
                        && Vector2.Distance(monster.Position, hero.Position) <= leash)) holdingFight.Add(hero);
                else holdingFight.Remove(hero);
            }
            bool Holding(SoulMercenary hero) => covering.Contains(hero) && (chased.Count > 0 || holdingFight.Contains(hero));
            // together: everyone on the way out walks at the slowest one's pace (a tired or breathless one included),
            // and whoever gets GroupGap tiles ahead of the last waits for it
            pacing.Clear();
            paceSpeed = float.MaxValue; rearDistance = 0;
            foreach (var hero in Mercenaries)
            {
                if (!hero.Alive || Holding(hero) || forced.Contains(hero)) continue;
                pacing.Add(hero);
                paceSpeed = Mathf.Min(paceSpeed, WalkSpeed(hero));
                rearDistance = Mathf.Max(rearDistance, WayLeft(hero));
            }
            foreach (var hero in Mercenaries)
            {
                if (!hero.Alive) continue;
                if (Holding(hero))
                {
                    if (chased.Count > 0) Hold(hero, chased);
                    else if (HasMoveOrder(hero)) { ordered.Remove(hero); SetDestination(hero, hero.Position, out Vector2 _, playerOrder: false); }
                    continue;
                }
                if (Vector2.Distance(hero.Position, goal) <= EscapeRadius * .5f) continue;
                var step = RetreatStep(hero, goal, replan);
                if (stalled.TryGetValue(hero, out float still) && still >= StallRepath) step = Beside(goal, Mercenaries.IndexOf(hero), hero.Stats.Radius);
                bool heading = HasMoveOrder(hero) && Vector2.Distance(DestinationPoint(hero), step) < 1.5f;
                if (heading) continue;
                if (toExit && step == goal) SetDestination(hero, Map.Cell(goal), out Vector2Int _); // standing on the portal ends the floor
                else SetDestination(hero, step, out Vector2 _);
            }
        }

        // ── the way home ─────────────────────────────────────────
        // A retreating party picks its way around what it knows is out there: a tile route over the map where every
        // tile near a known monster (seen, not already on the party) costs more — HordeToll within DangerRadius of a
        // group it would not take on (Avoided), MonsterToll within TollRadius of any other — and unexplored tiles
        // UnknownToll. The party walks one such route (PlanPartyRoute), each mercenary RetreatStride tiles at a time; it is
        // planned again every RetreatReplan seconds (monsters move) and whenever the goal changes.
        public const float HordeToll = 8f, MonsterToll = 3f, UnknownToll = 2f, TollRadius = 4f, RetreatReplan = 2f;
        public const int RetreatStride = 10;
        float[] toll;
        float tollTimer;
        Vector2 retreatGoal = new Vector2(-1, -1);
        readonly Dictionary<SoulMercenary, Vector2> retreatSteps = new Dictionary<SoulMercenary, Vector2>();
        readonly List<Vector2Int> retreatRoute = new List<Vector2Int>();

        void RetreatToll()
        {
            int width = Map.Width, height = Map.Height;
            if (toll == null) toll = new float[width * height];
            for (int i = 0; i < toll.Length; i++) toll[i] = Explored[i] ? 0 : UnknownToll;
            foreach (var monster in Monsters)
            {
                if (!monster.Alive || monster.CurrentTarget is SoulMercenary target && Mercenaries.Contains(target)) continue;
                var cell = Map.Cell(monster.Position);
                if (!IsExplored(cell)) continue; // only what the party knows about
                bool horde = Avoided(monster);
                float radius = horde ? DangerRadius : TollRadius, add = horde ? HordeToll : MonsterToll;
                int r = Mathf.CeilToInt(radius);
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = cell.x + dx, y = cell.y + dy;
                        if (dx * dx + dy * dy > radius * radius || x < 0 || y < 0 || x >= width || y >= height) continue;
                        int index = y * width + x;
                        toll[index] = Mathf.Max(toll[index], add + (Explored[index] ? 0 : UnknownToll));
                    }
            }
        }

        // The way home is one for the whole party: planned from the leader, and each one joins it at the nearest point of
        // it in sight. Each planning its own from where it stood split the party round a loop on a winding road (some
        // one way, some the other — each half waiting for the other, 동료 기다림), and a step or a monster moving
        // tipped one between the two ways and back (왔다 갔다). partyLeft: the way from each tile of it to the goal.
        readonly List<Vector2Int> partyRoute = new List<Vector2Int>();
        readonly List<float> partyLeft = new List<float>();

        void PlanPartyRoute(SoulMercenary leader, Vector2 goal)
        {
            partyRoute.Clear(); partyLeft.Clear();
            var start = Map.Cell(leader.Position);
            if (!Map.TileRoute(start, Map.Cell(goal), toll, retreatRoute)) return;
            partyRoute.Add(start);
            partyRoute.AddRange(retreatRoute);
            float left = Vector2.Distance(Map.Center(partyRoute[partyRoute.Count - 1]), goal);
            for (int i = partyRoute.Count - 1; i >= 0; i--)
            {
                partyLeft.Add(left);
                if (i > 0) left += (partyRoute[i] - partyRoute[i - 1]).sqrMagnitude > 1 ? 1.41421356f : 1f;
            }
            partyLeft.Reverse();
        }

        // Where on the party's way this one joins it (-1: none in sight — it finds its own way, as before).
        int JoinAt(SoulMercenary hero)
        {
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < partyRoute.Count; i++)
            {
                float d = (Map.Center(partyRoute[i]) - hero.Position).sqrMagnitude;
                if (d < near) { near = d; best = i; }
            }
            if (best < 0 || Map.Sight(hero.Position, Map.Center(partyRoute[best]))) return best;
            // the nearest is behind a wall (a winding road's other leg): the nearest in sight
            best = -1; near = float.MaxValue;
            for (int i = 0; i < partyRoute.Count; i++)
            {
                float d = (Map.Center(partyRoute[i]) - hero.Position).sqrMagnitude;
                if (d < near && Map.Sight(hero.Position, Map.Center(partyRoute[i]))) { near = d; best = i; }
            }
            return best;
        }

        // The next stretch of this mercenary's way home: RetreatStride tiles along the party's way, or the goal itself.
        Vector2 RetreatStep(SoulMercenary hero, Vector2 goal, bool replan)
        {
            if (!replan && retreatSteps.TryGetValue(hero, out var kept) && Vector2.Distance(hero.Position, kept) > 2f) return kept;
            if (toll == null) RetreatToll();
            var step = goal;
            int at = JoinAt(hero);
            if (at >= 0) { if (at + RetreatStride < partyRoute.Count - 1) step = Map.Center(partyRoute[at + RetreatStride]); }
            else if (Map.TileRoute(Map.Cell(hero.Position), Map.Cell(goal), toll, retreatRoute) && retreatRoute.Count > RetreatStride + 1)
                step = Map.Center(retreatRoute[RetreatStride]);
            retreatSteps[hero] = step;
            return step;
        }

        readonly HashSet<SoulMercenary> pacing = new HashSet<SoulMercenary>();
        float paceSpeed = float.MaxValue, rearDistance;
        public const float GroupGap = 3f;

        // ── a retreat that stops short ──
        public const float StallRepath = 3f, StallEscape = 8f, GatherReach = 10f;
        readonly Dictionary<SoulMercenary, float> stalled = new Dictionary<SoulMercenary, float>();
        readonly Dictionary<SoulMercenary, float> closest = new Dictionary<SoulMercenary, float>();
        float stallTime;
        bool gatherGrace;

        // Called every retreat step (0.5 s): how long each one still on its way has come no closer to the goal, and
        // how long the whole party (those not yet there, all within GatherReach) has been that way.
        void TrackStall(Vector2 goal)
        {
            if (goal != stallGoal) { stallGoal = goal; closest.Clear(); stalled.Clear(); } // a new goal: nobody has fallen short of it yet
            bool anyMoving = false, anyWaiting = false, allNear = true;
            foreach (var hero in Mercenaries)
            {
                if (!hero.Alive) continue;
                int at = JoinAt(hero);
                float distance = wayLeft[hero] = at >= 0 ? partyLeft[at] + Vector2.Distance(hero.Position, Map.Center(partyRoute[at])) : Way(hero.Position, goal);
                if (distance > GatherReach) allNear = false;
                if (distance <= EscapeRadius) { stalled.Remove(hero); closest.Remove(hero); continue; }
                anyWaiting = true;
                if (!closest.TryGetValue(hero, out float best) || distance < best - .3f) { closest[hero] = distance; stalled[hero] = 0; anyMoving = true; }
                else stalled[hero] = (stalled.TryGetValue(hero, out float still) ? still : 0) + .5f;
            }
            stallTime = anyWaiting && allNear && !anyMoving ? stallTime + .5f : 0;
        }

        // How far there is still to walk: along the way home (the route RetreatStep follows), not as the crow flies. On a
        // winding road the crow's distance grows on the right way: whoever followed the route looked stalled and was sent
        // straight at the goal instead (and back again — 왔다 갔다), and whoever was furthest back by the road could be
        // nearest as the crow flies and stand waiting for the ones it was holding up (동료 기다림, everyone at once).
        Vector2 stallGoal = new Vector2(-1, -1);
        readonly Dictionary<SoulMercenary, float> wayLeft = new Dictionary<SoulMercenary, float>();
        readonly List<Vector2Int> wayRoute = new List<Vector2Int>();

        float Way(Vector2 from, Vector2 goal)
        {
            if (toll == null) RetreatToll();
            if (!Map.TileRoute(Map.Cell(from), Map.Cell(goal), toll, wayRoute) || wayRoute.Count == 0) return Vector2.Distance(from, goal);
            float length = Vector2.Distance(from, Map.Center(wayRoute[0]));
            for (int i = 1; i < wayRoute.Count; i++) length += (wayRoute[i] - wayRoute[i - 1]).sqrMagnitude > 1 ? 1.41421356f : 1f;
            return length + Vector2.Distance(Map.Center(wayRoute[wayRoute.Count - 1]), goal);
        }

        float WayLeft(SoulMercenary hero) => wayLeft.TryGetValue(hero, out float way) ? way : 0;

        // A way out for the leader, by the way there: the one it is already heading for counts GroupGap tiles shorter, so
        // two about as far do not take turns as it walks.
        float GoalWay(SoulMercenary leader, Vector2 goal) => Way(leader.Position, goal) - ((goal - retreatGoal).sqrMagnitude < .01f ? GroupGap : 0);

        // Walking speed now: fatigue is in MoveSpeed; out of stamina it is the half-speed walk.
        float WalkSpeed(SoulMercenary hero)
            => SoulCombat.MoveSpeed(hero) * (tired.Contains(hero) ? .5f + Mathf.Clamp(hero.Stats.Total(StatType.TirelessWalk), 0, .5f) : 1f);

        // The share of its own speed a retreating mercenary walks at: the slowest one's pace; 0 while it waits for the last.
        float Pace(SoulMercenary hero)
        {
            if (marching.Contains(hero)) return MarchPace(hero); // the player's party order: together
            if (!Retreating || !pacing.Contains(hero)) return 1f;
            if (WayLeft(hero) < rearDistance - GroupGap) return 0f;
            return Mathf.Clamp01(paceSpeed / Mathf.Max(.1f, WalkSpeed(hero)));
        }

        // ── the ways out, judged ──
        public bool Hiding { get; private set; }
        readonly List<Vector2Int> judgedRoute = new List<Vector2Int>();

        // The next floor's portal is a way out only while someone has it in sight (within its vision, in a line) and
        // the whole way there is known and clear: explored tiles, no monster the party knows of near them.
        bool SafeExit(Vector2Int cell)
        {
            var goal = Map.Center(cell);
            float vision = VisionRadius * Theme.Vision;
            bool sighted = false;
            foreach (var hero in Mercenaries)
                sighted |= hero.Alive && Vector2.Distance(hero.Position, goal) <= vision && LineOfSight(Map.Cell(hero.Position), cell);
            var leader = Leader;
            if (!sighted || leader == null) return false;
            RetreatToll();
            if (!Map.TileRoute(Map.Cell(leader.Position), cell, toll, judgedRoute)) return false;
            foreach (var step in judgedRoute) if (toll[step.y * Map.Width + step.x] > 0) return false;
            return true;
        }

        // A way home a thrown party can walk: its route passes no crowd it would not take on (HordeToll).
        bool SafeWayHome(SoulMercenary leader, Vector2 goal)
        {
            if (toll == null) RetreatToll();
            if (!Map.TileRoute(Map.Cell(leader.Position), Map.Cell(goal), toll, judgedRoute)) return false;
            foreach (var step in judgedRoute) if (toll[step.y * Map.Width + step.x] >= HordeToll) return false;
            return true;
        }

        // ── a breather on the way out ──
        // Clear of pursuers (no monster within QuietRadius): the party stops and recovers when someone is out of
        // breath, below RestBelow HP, or wounded while someone can mend wounds (a heal that closes them, the MP
        // for it) — until breath (BreathUntil × .75) and health (RestUntil) are back and no wound is left to mend,
        // BreatherMax seconds at most.
        public const float BreatherMax = 45f, BreatherCooldown = 40f, ResumeHealth = .7f;
        float breatherTime, breatherAgain;
        bool recoverableRetreat;

        // Fit to explore again: what would not have sent the party home (FollowPlan) — able to fight, nobody at its
        // wound limit, a fallen comrade only with supplies left — and everyone at ResumeHealth or more, not 탈진.
        bool GoodToGoOn()
        {
            if (!PartyCanFight() || Mercenaries.Exists(hero => hero.Alive && hero.Wounds >= RetreatWounds)) return false;
            bool supplies = KitLeft || HealPotions > 0;
            if (Mercenaries.Exists(hero => !hero.Alive) && !supplies) return false;
            return Mercenaries.TrueForAll(hero => !hero.Alive
                || Health(hero) >= ResumeHealth && Health(hero) > CrisisFor(hero) + .15f && !Exhausted(hero));
        }

        // A heal of this one's that closes wounds and that it has the MP for (null: none).
        static SoulActiveSkillData WoundHeal(SoulMercenary hero)
        {
            foreach (var skill in hero.ActiveSkills())
            {
                if (skill == null || skill.Trigger != SoulTrigger.AllyHurt || !skill.HealsWounds) continue;
                SoulSkillUsePolicy.Costs(hero, skill, out _, out float mana);
                if (hero.Mp >= mana) return skill;
            }
            return null;
        }

        bool Mending() => Mercenaries.Exists(hero => hero.Alive && WoundHeal(hero) != null);

        // ── HP between fights ──
        // Nothing gives HP back for free: waiting mends only with a healer at hand or a body whose own 재생 brings it to
        // RestUntil within RegenWait seconds. Low with neither, healing potions on the belt are the way on — drunk as the
        // party's orders say (Orders.PotionHealth, UseBelt), never sooner — and with none left it goes home at once
        // (TendHealth).
        public const float RegenWait = 20f;

        // A heal for HP of this one's that it has the MP for (정화 and 신성한 방패 are no heals; null: none).
        static SoulActiveSkillData HpHeal(SoulMercenary hero)
        {
            foreach (var skill in hero.ActiveSkills())
            {
                if (skill == null || skill.Trigger != SoulTrigger.AllyHurt || skill.Cleanse) continue;
                if (skill.Barrier != null && skill.Barrier.Evaluate(hero.Stats.Combat) > 0) continue;
                SoulSkillUsePolicy.Costs(hero, skill, out _, out float mana);
                if (hero.Mp >= mana) return skill;
            }
            return null;
        }

        // A healer who would heal this one now: the MP for a heal right now (an empty one is no reason to wait, MP coming
        // back or not) and the heal worth casting on it (WeakestAlly's test: under half, or missing what it gives).
        bool HealerFor(SoulMercenary patient)
        {
            foreach (var healer in Mercenaries)
            {
                if (!healer.Alive) continue;
                var heal = HpHeal(healer);
                if (heal == null) continue;
                float mend = heal.Heal != null ? heal.Heal.Evaluate(healer.Stats.Combat) * SoulSkillUsePolicy.SupportPower(healer, heal) : 0;
                if (Health(patient) < .5f || mend > 0 && patient.Stats.Total(StatType.MaxHp) - patient.Hp >= mend * HealWorth) return true;
            }
            return false;
        }

        bool WaitMends(SoulMercenary hero)
            => hero.Regenerates && (HealerFor(hero) || Mathf.Max(0, RestUntil - Health(hero)) * hero.Stats.Total(StatType.MaxHp) <= hero.Stats.Total(StatType.HpRegen) * RegenWait);

        // Someone below `line` whom waiting would not mend, and no healing potion left for the orders to drink: home.
        // True: the retreat was called (the step is spent). A wave or a duel is never left for it.
        bool TendHealth(float line)
        {
            if (Wave || Duel || HealPotions > 0) return false;
            if (!Mercenaries.Exists(hero => hero.Alive && Health(hero) < line && !WaitMends(hero))) return false;
            BeginRetreat("체력을 회복할 방법이 없습니다");
            return true;
        }

        bool NeedsBreather()
        {
            bool mend = Mending();
            return Mercenaries.Exists(hero => hero.Alive && (Breath(hero) < BreathBelow || WaitMends(hero) && Health(hero) < RestBelow || mend && hero.Wounds > 0));
        }

        bool Recovered()
        {
            bool mend = Mending();
            return Mercenaries.TrueForAll(hero => !hero.Alive
                || Breath(hero) >= BreathUntil * .75f && (Health(hero) >= ResumeHealth + .05f || !WaitMends(hero)) && !(mend && hero.Wounds > 0));
        }

        // ── caught on the way ──
        public const float CaughtReach = 2.5f, StandLeash = 4f;
        bool standing;
        public bool Standing => standing;

        // The monsters after the party, by weight (as in Crisis), and the line past which a fight is being lost.
        float EngagedWeight()
        {
            float weight = 0;
            foreach (var monster in nearby)
                if (monster.Alive && monster.CurrentTarget is SoulMercenary target && Mercenaries.Contains(target)) weight += Weight(monster);
            return weight;
        }
        float LosingLimit => OddsLimit * (Living <= 2 ? PairLosingOdds : LosingOdds) * (1 - OddsPerCaution * PotionCaution) * StrategyOdds;

        // The one a pursuer has caught up with: a monster after the party within CaughtReach of it, in sight.
        SoulMercenary Caught()
        {
            SoulMercenary caught = null;
            float best = CaughtReach;
            foreach (var monster in nearby)
            {
                if (!monster.Alive || !(monster.CurrentTarget is SoulMercenary prey && Mercenaries.Contains(prey))) continue;
                foreach (var hero in Mercenaries)
                {
                    if (!hero.Alive) continue;
                    float d = Vector2.Distance(monster.Position, hero.Position);
                    if (d <= best && Map.Sight(monster.Position, hero.Position)) { best = d; caught = hero; }
                }
            }
            return caught;
        }

        // Everyone turns: those near the fight (StandLeash, further for those who shoot) drop their walk and fight
        // whoever comes; the rest come back to the one caught.
        void Stand(SoulMercenary caught)
        {
            covering.Clear(); pacing.Clear();
            foreach (var hero in Mercenaries)
            {
                if (!hero.Alive) continue;
                float leash = hero.Role == SoulRole.Ranged || hero.Role == SoulRole.Support ? StandLeash * 1.7f : StandLeash;
                if (hero == caught || Vector2.Distance(hero.Position, caught.Position) <= leash)
                {
                    if (HasMoveOrder(hero)) { ordered.Remove(hero); SetDestination(hero, hero.Position, out Vector2 _, playerOrder: false); }
                    continue;
                }
                if (!HasMoveOrder(hero) || Vector2.Distance(DestinationPoint(hero), caught.Position) > 1.5f) SetDestination(hero, caught.Position, out Vector2 _);
            }
        }

        // Holding the fight for a runner: close to the fight (a chaser or the runner within the leash) no order at
        // all, so it fights whoever comes (Act skips the leader tether while retreating); further off it moves in
        // between the nearest chased runner and its chaser.
        void Hold(SoulMercenary hero, Dictionary<SoulMercenary, SoulMonster> chased)
        {
            SoulMercenary runner = null;
            foreach (var entry in chased)
                if (runner == null || Vector2.Distance(hero.Position, entry.Key.Position) < Vector2.Distance(hero.Position, runner.Position)) runner = entry.Key;
            var chaser = chased[runner];
            float leash = hero.Role == SoulRole.Ranged || hero.Role == SoulRole.Support ? CoverLeash * 1.7f : CoverLeash; // shooting from behind
            bool inFight = Vector2.Distance(hero.Position, runner.Position) <= leash;
            foreach (var entry in chased) inFight |= Vector2.Distance(hero.Position, entry.Value.Position) <= leash;
            if (inFight)
            {
                if (HasMoveOrder(hero)) { ordered.Remove(hero); SetDestination(hero, hero.Position, out Vector2 _, playerOrder: false); }
                return;
            }
            var toward = chaser.Position - runner.Position;
            var spot = runner.Position + (toward.sqrMagnitude > 1e-4f ? toward.normalized : Vector2.zero) * 1.5f;
            var aim = HasMoveOrder(hero) ? DestinationPoint(hero) : hero.Position;
            if (Vector2.Distance(aim, spot) > 1f) SetDestination(hero, spot, out Vector2 _);
        }

        // A healing potion for the most wounded (potions mend wounds).
        bool DrinkForWounds()
        {
            SoulMercenary worst = null;
            foreach (var hero in Mercenaries) if (hero.Alive && hero.Wounds > 0 && (worst == null || hero.Wounds > worst.Wounds)) worst = hero;
            if (worst == null) return false;
            string id = Count(Belt, "potion_greater") > 0 ? "potion_greater" : Count(Belt, SoulSupplies.HealPotion) > 0 ? SoulSupplies.HealPotion : null;
            if (id == null) return false;
            Belt[id]--;
            SoulSupplies.Drink(id, worst, Perks.PotionPower, Perks.AntidoteWard);
            Log($"{worst.Name}: {SoulSupplies.Get(id).Name} — 부상 치료 (남은 {Belt[id]}개)");
            return true;
        }

        // A fight about to cost a life: someone at CrisisHealth or less (a potion was already tried at 30%), someone
        // on the ground at DownCrisisHealth or less, or someone already fallen — the party gets out and goes home
        // (the living, with what they carry). Only under automatic control; with manual control the player decides.
        public const float CrisisHealth = .25f;
        public const float DownCrisisHealth = CrisisHealth + .1f;
        // Each mercenary calls it a little differently: up to 6 points earlier with little resolve, later with much.
        // On top: CrisisMargin, and CrisisPerWound for every wound it carries (a wounded body gives out sooner).
        public const float CrisisSpread = .12f, CrisisMargin = .05f, CrisisPerWound = .03f;
        float CrisisFor(SoulMercenary hero) => CrisisHealth + CrisisMargin + StrategyCrisis + CrisisPerWound * hero.Wounds + CrisisPerFatigue * SoulFatigue.Tier(hero.Fatigue)
            + (.5f - hero.Resolve) * CrisisSpread + (Living == 1 ? SoloCrisisMargin : Living == 2 ? PairCrisisMargin : 0) + CrisisPerCaution * PotionCaution;
        public const float CrisisPerFatigue = .03f; // a tired body gives out sooner too

        // Why the party must get out of this fight, or null. A comrade fallen or about to; or, with wounds, the
        // monsters on it weigh more than LosingOdds × what it takes on (OddsLimit) — a fight it is losing.
        public const float LosingOdds = 1.2f;
        public const int WornFatigue = 1, WornWounds = 2; // 피곤 (fatigue tier 1): camp at once (with a kit)
        public const int RestFatigue = 2;                  // 지침: without a kit, sleep where it stands

        bool crisisOdds; // the last Crisis() was the losing-fight one

        string Crisis()
        {
            crisisOdds = false;
            if (!partyFighting || Mercenaries.TrueForAll(hero => !hero.Alive)) return null;
            if (!ReviveAtHand && Mercenaries.FindAll(hero => !hero.Alive).Count > fallenAccepted) return "위기 — 동료가 쓰러졌습니다"; // (a revive at hand: it stands up in a moment)
            if (Mercenaries.Exists(hero => hero.Alive && (Health(hero) <= CrisisFor(hero) || hero.DownTime > 0 && Health(hero) <= CrisisFor(hero) + .1f)))
                return "위기 — 더 싸우면 죽습니다";
            // a small party does not fight on with its wounds
            if (Living == 1 && Mercenaries.Exists(hero => hero.Alive && hero.Wounds >= 1)) return "홀로 부상을 입었습니다 — 물러납니다";
            if (Living == 2 && Mercenaries.Exists(hero => hero.Alive && hero.Wounds >= RetreatWounds))
                return PotionCaution >= 2 ? "둘뿐인데 포션도 없이 다쳤습니다 — 물러납니다" : "둘뿐인데 부상이 깊습니다 — 물러납니다";
            if (!Hurt && !Careful || EngagedWeight() <= LosingLimit) return null; // (신중: a losing fight is left unhurt too)
            crisisOdds = true;
            return PotionCaution >= 2 ? "포션도 없이 불리한 싸움입니다" : "부상을 안고 불리한 싸움입니다";
        }

        // The party's mood: the mean resolve of the living. A steadier party rests a little later (RestBelow).
        float PartyResolve
        {
            get
            {
                float sum = 0; int count = 0;
                foreach (var hero in Mercenaries) if (hero.Alive) { sum += hero.Resolve; count++; }
                return count > 0 ? sum / count : .5f;
            }
        }
        float RestBelowNow => RestBelow + (.5f - PartyResolve) * .2f;

        // Out of the dungeon with what the party carries (time is up, or it chose to leave).
        public void LeaveDungeon(string message)
        {
            if (Defeated || Recalled) return;
            RecallLeft = 0;
            Recalled = true;
            FeastOnLeftovers();
            foreach (var drop in Stash) if (drop.Preserved) Vault.Add(drop.Soul);
            Stash.Clear();
            Log(message);
        }

        // Soul stones packed in the pouch become the party's stones (each keeps one unabsorbed soul).
        public void StowStones()
        {
            int stones = Count(Pouch, SoulSupplies.SoulStone);
            Pouch.Remove(SoulSupplies.SoulStone);
            PreservationItems += stones;
        }

        // ── spoils: shared out by the party itself ───────────────

        // How much a mercenary needs a soul: the soul's stats it grows in (value x its race and job tendency for that
        // stat — a stat outside its tendencies counts nothing), +2 for each pattern, skill or passive it does not have
        // yet, less what goes against its place (a melee attack from the back -4, -8 without a weapon: a mage's staff;
        // a magic attack at the front -2; rushing or flanking from the back, keeping away at the front -6). A second
        // copy of a soul it already has brings nothing new. A pattern its race or weapon cannot use: -inf.
        // At SoulNeed or above it is worth a slot; a soul that is worth one to nobody is let go.
        public const float SoulNeed = 4f; // at least this: a new pattern (+2) or passive (+3) alone is not enough, the stats have to suit it too
        public const float SuitedAbility = 4f; // a skill that suits the mercenary is reason enough for the soul
        public const float NewPassive = 3f; // a passive that suits it helps, but alone it does not make the soul worth a slot
        public const float SideBenefit = 1f; // gold, loot, souls, the map: nice to have, no help in a fight
        public const float StatShareWorth = 3f, NotItsSoul = 20f;

        // A skill suits: a spell someone with a leaning to magic, a close-in blow someone at the front, one of its job, one
        // whose pattern it has (or the soul brings), and a blow whose power comes from a stat it grows (a strength trap
        // is little use to a summoner); buffs, fields, ranged and reactive skills suit anyone otherwise.
        static bool Suits(SoulMercenary hero, SoulData soul, SoulActiveSkillData skill, bool back, bool magical, System.Func<StatType, float> growth)
        {
            if (SoulSkillUsePolicy.Blocked(hero, skill) != null) return false;
            if (skill.RequiredTalent != null && hero.TalentTier(skill.RequiredTalent) < skill.TalentTier) return false; // 활쏘기 without 궁술
            if (SoulSkillUsePolicy.Magical(skill) && !magical) return false;
            bool blow = skill.Damage != null && (skill.Damage.Flat > 0 || (skill.Damage.Terms != null && skill.Damage.Terms.Length > 0));
            bool close = !skill.AtTarget && !skill.Line && skill.Field == SoulFieldKind.None && SoulSkillUsePolicy.Range(hero, skill) <= 3f;
            if (back && blow && close) return false;
            if (blow && !Grows(skill.Damage, growth) && growth(KindPower(skill.DamageKind)) <= 0) return false;
            return true;
        }

        // The upper stat that powers a kind of blow (근력 a slash or an impact, 민첩 a thrust, 마력 the rest).
        static StatType KindPower(SoulDamageKind kind)
            => kind == SoulDamageKind.Slash || kind == SoulDamageKind.Impact ? StatType.Strength
             : kind == SoulDamageKind.Pierce ? StatType.Agility : StatType.Magic;

        // Its power comes from a stat the mercenary grows (or from nothing in particular).
        static bool Grows(SoulValue value, System.Func<StatType, float> growth)
        {
            if (value?.Terms == null) return true;
            bool scaled = false;
            foreach (var term in value.Terms)
            {
                if (!HeroStatPipeline.IsUpper(term.Stat)) continue;
                scaled = true;
                if (growth(term.Stat) > 0) return true;
            }
            return !scaled;
        }

        // What a new passive is worth to it: one that helps it fight NewPassive, one that only brings gold, loot, souls or
        // a better map SideBenefit, one it has no use for (mana to one who casts nothing, a stat it does not grow) nothing.
        static float PassiveWorth(SoulPassiveSkillData passive, bool magical, System.Func<StatType, float> growth)
        {
            bool fights = SoulDescribe.Has(passive.Damage) || SoulDescribe.Has(passive.Heal) || passive.Stamina > 0;
            bool side = passive.MapTraits != SoulMapTrait.None;
            foreach (var bonus in passive.AlwaysBonuses)
            {
                if (bonus.Value <= 0 || bonus.Stat == StatType.StaffBound || bonus.Stat == StatType.CursedHp) continue;
                if (SideStat(bonus.Stat)) side = true;
                else if (ManaStat(bonus.Stat)) fights |= magical;
                else if (HeroStatPipeline.IsUpper(bonus.Stat)) fights |= growth(bonus.Stat) > 0;
                else fights = true;
            }
            return fights ? NewPassive : side ? SideBenefit : 0;
        }

        static bool SideStat(StatType stat)
            => stat == StatType.GoldFind || stat == StatType.LootFind || stat == StatType.SoulFind || stat == StatType.BookDiscount;

        static bool ManaStat(StatType stat)
            => stat == StatType.MaxMp || stat == StatType.MpRegen || stat == StatType.ManaRegenRate || stat == StatType.KillMana || stat == StatType.SpellPower
            || stat == StatType.ManaShield || stat == StatType.FireFocus || stat == StatType.BattleCaster || stat == StatType.Magic;

        public static float SoulFit(SoulMercenary hero, SoulData soul)
        {
            float Growth(StatType stat)
            {
                float weight = 0;
                foreach (var g in hero.Race.GrowthWeights) if (g.Stat == stat) weight += g.Value;
                foreach (var g in hero.GrowthWeights) if (g.Stat == stat) weight += g.Value;
                return weight;
            }
            bool back = hero.Role == SoulRole.Ranged || hero.Role == SoulRole.Support;
            bool armed = hero.Equipment.Exists(item => item.BasicAttack != null);
            bool again = hero.Souls.Contains(soul);
            float fit = 0;
            // the stats, as a share (a higher grade's bigger numbers do not make a stray match count more): the
            // tendency-weighted part of the soul's stats, StatShareWorth for a soul that is all its tendencies
            float total = 0, weighted = 0, top = 0;
            foreach (var bonus in soul.CharacteristicStats) { total += Mathf.Abs(bonus.Value); weighted += bonus.Value * Growth(bonus.Stat); top = Mathf.Max(top, bonus.Value); }
            if (total > 0) fit += weighted / total * StatShareWorth;
            // …and a soul is its stats first: its main one (the largest) must be one this mercenary's job grows (its
            // race's leanings count in the share above, not here — an elf summoner is still a summoner), or no
            // passive, skill or pattern it brings makes it this one's soul
            bool JobGrows(StatType stat) => System.Array.Exists(hero.GrowthWeights, g => g.Stat == stat && g.Value > 0);
            if (total > 0 && !System.Array.Exists(soul.CharacteristicStats, b => b.Value >= top - .001f && JobGrows(b.Stat))) fit -= NotItsSoul;
            if (!again)
            {
                // a new skill that suits it is worth the soul on its own, whatever the stats (SuitedAbility is
                // SoulNeed); a passive adds less, and only if it is of use to it; a skill that does not suit counts against it
                foreach (var skill in soul.ActiveSkills)
                {
                    if (skill == null || hero.AllActiveSkills().Contains(skill)) continue;
                    fit += Suits(hero, soul, skill, back, Growth(StatType.Magic) > 0, Growth) ? SuitedAbility : -1;
                }
                foreach (var passive in soul.Passives)
                    if (passive != null && !hero.Passives().Contains(passive)) fit += PassiveWorth(passive, Growth(StatType.Magic) > 0, Growth);
            }
            if (hero.CoreBlocked(soul)) return float.NegativeInfinity;
            foreach (var pattern in SoulMotions(hero, soul))
            {
                if (!again && !hero.AllPatterns().Contains(pattern)) fit += 2;
                if (pattern.Category == SoulPatternCategory.Movement)
                {
                    if (back && (pattern.MoveStyle == SoulMoveStyle.Rush || pattern.MoveStyle == SoulMoveStyle.Flank)) fit -= 6;
                    if (!back && pattern.MoveStyle == SoulMoveStyle.KeepDistance) fit -= 6;
                }
                if (pattern.Category != SoulPatternCategory.Attack) continue;
                if (back && pattern.DamageSchool == SoulDamageSchool.Physical && pattern.Range <= 2f) fit -= armed ? 4 : 8;
                if (!back && pattern.DamageSchool == SoulDamageSchool.Magic) fit -= 2;
            }
            return fit;
        }

        // The actions a soul's skills would add to how this mercenary fights (a skill it has no talent for adds none).
        static List<SoulPatternData> SoulMotions(SoulMercenary hero, SoulData soul)
        {
            var motions = new List<SoulPatternData>();
            foreach (var skill in soul.ActiveSkills)
                if (skill != null && skill.Motion != null && (skill.RequiredTalent == null || hero.TalentTier(skill.RequiredTalent) >= skill.TalentTier) && !motions.Contains(skill.Motion))
                    motions.Add(skill.Motion);
            foreach (var passive in soul.Passives)
                if (passive != null && passive.Motions != null)
                    foreach (var motion in passive.Motions) if (motion != null && !motions.Contains(motion)) motions.Add(motion);
            return motions;
        }

        int lootSeen;

        void ShareSpoils()
        {
            // souls: the one who needs it most (SoulFit above SoulNeed; fewer souls, then the higher level on a tie)
            // takes it if it has room. Soul stones are kept for the target floor (its souls are what the party came
            // for): there the best souls go into them — a better one takes the stone of the worst kept so far. What
            // is neither taken nor kept is let go (one someone wants stays in the bag, floor after floor, until the party leaves the dungeon). Without a
            // target (free exploring) a stone keeps a soul someone wants but has no room for, as it comes.
            bool targeted = TargetMode != SoulExploreMode.Explore, stoneFloor = targeted && Floor >= TargetFloor;
            foreach (var drop in Stash.ToArray())
            {
                if (drop.Preserved) continue;
                SoulMercenary taker = null;
                float best = SoulNeed;
                bool wanted = false;
                foreach (var hero in Mercenaries)
                {
                    if (!hero.Alive || hero.CoreBlocked(drop.Soul)) continue;
                    float fit = SoulFit(hero, drop.Soul);
                    if (fit < SoulNeed) continue;
                    wanted = true;
                    if (!hero.HasFreeSoulSlot) continue;
                    if (taker == null || fit > best + .01f || Mathf.Abs(fit - best) <= .01f
                        && (hero.Souls.Count < taker.Souls.Count || hero.Souls.Count == taker.Souls.Count && hero.Level > taker.Level)) { taker = hero; best = fit; }
                }
                if (taker != null && Absorb(taker, drop)) continue;
                if (stoneFloor && KeepBest(drop)) continue;
                if (!wanted && Feast(drop)) continue; // 영혼 포식: a 영혼술사 eats what nobody wants
                if (!wanted)
                {
                    Stash.Remove(drop);
                    Log($"{drop.Soul.OriginMonster}의 영혼 — 맞는 용병이 없어 흘려보냈습니다");
                    continue;
                }
                if (!targeted && Preserve(drop)) Log($"영혼석에 {drop.Soul.OriginMonster}의 영혼을 담았습니다 (남은 영혼석 {PreservationItems})");
            }
        }

        // How good a soul is to bring home: its grade first, then how well it suits the best of the party.
        float SoulValue(SoulDrop drop)
        {
            float fit = -50;
            foreach (var hero in Mercenaries) if (hero.Alive) fit = Mathf.Max(fit, SoulFit(hero, drop.Soul));
            return drop.Soul.Grade * 100 + Mathf.Clamp(fit, -50, 50);
        }

        // Into a soul stone: a free one, or the stone of the worst soul kept on this floor if this one is better
        // (that one goes back into the bag).
        bool KeepBest(SoulDrop drop)
        {
            if (PreservationItems > 0)
            {
                if (!Preserve(drop)) return false;
                Log($"영혼석에 {drop.Soul.OriginMonster}의 영혼을 담았습니다 (남은 영혼석 {PreservationItems})");
                return true;
            }
            SoulDrop worst = null;
            float worstValue = float.MaxValue, value = SoulValue(drop);
            foreach (var kept in Stash)
            {
                if (!kept.Preserved) continue;
                float v = SoulValue(kept);
                if (v < worstValue) { worstValue = v; worst = kept; }
            }
            if (worst == null || worstValue >= value) return false;
            worst.Preserved = false;
            PreservationItems++;
            if (!Preserve(drop)) { worst.Preserved = true; PreservationItems--; return false; }
            Log($"더 좋은 {drop.Soul.OriginMonster}의 영혼을 영혼석에 담았습니다 ({worst.Soul.OriginMonster}의 영혼 대신)");
            return true;
        }

        // Gear: every new find goes on whoever needs it (SoulCampaign.UpgradeGain) — automatic control or not; the
        // rest is carried home to the storehouse.
        void ShareGear()
        {
            while (lootSeen < Inventory.Count)
            {
                var item = Inventory[lootSeen];
                var taker = SoulCampaign.BestTaker(Mercenaries.FindAll(hero => hero.Alive), item, out var replace);
                if (taker == null) { lootSeen++; continue; }
                Inventory.RemoveAt(lootSeen);
                var lost = SoulCampaign.Wear(taker, item, replace, rules);
                Inventory.AddRange(lost); // what it replaced goes in the bag (someone else may want it; else it goes home)
                Log($"{taker.Name}: {item.Name} 장착" + (lost.Count > 0 ? $" ({string.Join(", ", lost.ConvertAll(e => e.Name))} 가방으로)" : ""));
            }
        }
    }
}
