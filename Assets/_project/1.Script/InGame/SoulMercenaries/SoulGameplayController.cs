using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoulMercenaries
{
    public sealed class SoulGameplayController : MonoBehaviour
    {
        public SoulDungeonData Dungeon;
        public SoulStatRules StatRules;
        public SoulMercenaryData[] Party;
        public int Seed = 12345;
        [Tooltip("A new seed (so a new procedural map) on every play.")]
        public bool RandomSeed = true;
        public SoulDungeonSession Session { get; private set; }
        // The expedition on screen (sent from the village): its session lives in the campaign and runs in
        // SoulExpeditionRunner whether this scene is open or not. Null: a stand-alone test run.
        public SoulExpedition Expedition { get; private set; }
        public bool ManualSimulation { get; private set; }

        public void SetPracticeSession(SoulDungeonSession session)
        {
            Session = session;
            Expedition = null;
            ManualSimulation = true;
            selectedHero = 0;
        }

        // Shared by the world (click-to-move) and the HUD (cards, detail panel).
        int selectedHero;
        public int SelectedHero
        {
            get => Session == null ? 0 : Mathf.Clamp(selectedHero, 0, Mathf.Max(0, Session.Mercenaries.Count - 1));
            set => selectedHero = value;
        }
        // HUD toggle: move orders go to the whole party (formation), or to the selected mercenary alone (BattleSettingsData).
        public bool MoveParty
        {
            get => BattleSettingsData.MoveParty;
            set => BattleSettingsData.Change(settings => settings.SetMoveParty(value));
        }

        public SoulMercenary SelectedMercenary => Session != null && Session.Mercenaries.Count > 0 ? Session.Mercenaries[SelectedHero] : null;

        // A cleared floor waiting to hand its party to the next one across the scene reload (stand-alone runs).
        static SoulDungeonSession carried;
        bool reloading;

        void Awake()
        {
            if (ManualSimulation) return;
            SoulExpeditionRunner.Ensure();
            var campaign = SoulCampaign.Current;
            if (campaign != null && campaign.Watching != null)
            {
                Expedition = campaign.Watching;
                Session = Expedition.Session;
                // what happened unseen is not replayed — on the whole floor: another party's feed, or a trip of earlier
                // today that ended here (one of these mercenaries may have fallen in it), would play on the views now
                foreach (var party in Session.FloorParties) party.CombatEvents.Clear();
                carried = null;
                return;
            }
            int seed = RandomSeed ? System.Environment.TickCount & int.MaxValue : Seed;
            Session = carried != null ? carried.NextFloor(seed) : new SoulDungeonSession(Dungeon, StatRules, Party, seed);
            carried = null;
        }

        public void NextFloor()
        {
            if (Session == null || !Session.HasNextFloor) return;
            if (Expedition != null) SoulCampaign.Current.NextFloor(Expedition);
            else carried = Session;
            Reload();
        }

        void Update()
        {
            if (ManualSimulation) return;
            if (Expedition == null && Session != null)
            {
                // a session of its own (no village): the game speed in steps the session takes (at most .05 s each)
                for (float left = Time.deltaTime * SoulExpeditionRunner.GameSpeed; left > 1e-4f && !Session.Finished && !Session.Defeated && !Session.Recalled; left -= .05f)
                    Session.Tick(Mathf.Min(left, .05f));
            }
            else if (Expedition.Session != Session) Reload(); // the party went a floor down by itself
        }

        public bool FromVillage => Expedition != null;

        // Another party down there: its floor on screen.
        public void Watch(SoulExpedition trip)
        {
            var campaign = SoulCampaign.Current;
            if (campaign == null || trip == null || trip == Expedition || trip.Settled) return;
            Reload(() => campaign.Watching = trip);
        }

        // Enhancement scrolls, watching an expedition: read straight from the village store.
        public int StoreScrolls(string id) => Expedition != null && SoulSupplies.PlayerScroll(id) ? SoulCampaign.Current?.Supply(id) ?? 0 : 0;

        // Why it cannot be read now (null: it can).
        public string ScrollBlock(string id)
        {
            if (StoreScrolls(id) <= 0) return "보유 없음";
            Session.Pouch[id] = SoulDungeonSession.Count(Session.Pouch, id) + 1;
            string block = Session.SupplyBlock(id);
            Take(id);
            return block;
        }

        public bool ReadScroll(string id)
        {
            if (ScrollBlock(id) != null) return false;
            Session.Pouch[id] = SoulDungeonSession.Count(Session.Pouch, id) + 1;
            if (!Session.UseSupply(id, SelectedMercenary)) { Take(id); return false; }
            if (SoulDungeonSession.Count(Session.Pouch, id) <= 0) Session.Pouch.Remove(id); // UseSupply read the one put in
            SoulCampaign.Current.AddSupply(id, -1);
            return true;
        }

        void Take(string id)
        {
            if (!Session.Pouch.TryGetValue(id, out int count)) return;
            if (count <= 1) Session.Pouch.Remove(id);
            else Session.Pouch[id] = count - 1;
        }

        // Back to the village (under the loading cover). `escape`: a party that stopped after a floor comes up with it
        // now — and its return summary opens there at once, as for any trip that ended on screen (ShowReturn).
        // Otherwise it stays down (exploring, or waiting to be thrown out) and the village only stops watching it.
        public void ReturnToVillage(bool escape = false)
        {
            var campaign = SoulCampaign.Current;
            if (campaign == null || reloading || SoulLoading.Busy) return;
            if (escape && Expedition != null)
            {
                campaign.Escape(Expedition);
                if (Expedition.Settled) campaign.ReturnResultPending = Expedition.Number;
            }
            reloading = true; // (nothing reloads this scene under the cover)
            carried = null;
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            SoulLoading.Go(campaign.Data.VillageScene, () => campaign.Watching = null);
        }

        // The trip on screen is over (SoulTripEndStage): the village, and the party's return summary there at once.
        public void ShowReturn()
        {
            var campaign = SoulCampaign.Current;
            if (campaign != null && Expedition != null && Expedition.Settled) campaign.ReturnResultPending = Expedition.Number;
            ReturnToVillage();
        }

        public void Restart()
        {
            carried = null;
            Reload();
        }

        // The whole scene again (another party, the next floor): the map's tilemaps, every unit and the HUD are rebuilt,
        // a long hitch — so under the loading cover, which comes off once frames run smooth again.
        void Reload(System.Action prepare = null)
        {
            if (reloading || SoulLoading.Busy) return;
            reloading = true;
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            SoulLoading.Go(SceneManager.GetActiveScene().name, prepare);
        }
    }
}
