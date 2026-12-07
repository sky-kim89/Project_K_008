using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A wave on screen. Its opening: the field stands still (SoulCampaign.WaveHeld) while black bars close in, the
    // camera goes over to the boss at the back of the horde, its name comes down with a roar and a shake, the camera
    // comes back to the defenders and 방어 시작! lets the horde go. Its end (the whole wave over, every party out of
    // it): 격퇴 / 실패 over the field, then the village and the wave's one result (WaveResultPending).
    public sealed class SoulWaveStage : MonoBehaviour
    {
        static readonly Color Amber = SoulWavePanel.Tint;
        const float BarHeight = 120;

        SoulGameplayController controller;
        SoulHudView hud;
        Transform root;
        bool ending;

        SoulCampaign Campaign => SoulCampaign.Current;
        SoulDungeonSession Session => controller.Session;
        // The wave's end is being shown: the HUD keeps its own result box away.
        public bool Ending => ending;

        public static SoulWaveStage Attach(GameObject host, SoulGameplayController controller, SoulHudView hud, Transform root)
        {
            var stage = host.AddComponent<SoulWaveStage>();
            stage.controller = controller;
            stage.hud = hud;
            stage.root = root;
            return stage;
        }

        void Start()
        {
            if (Campaign != null && Campaign.WaveHeld) StartCoroutine(Opening());
        }

        void Update()
        {
            var trip = controller.Expedition;
            if (ending || trip == null || Campaign == null || !trip.Over || Campaign.WaveActive) return;
            ending = true;
            StartCoroutine(End(trip.Wave));
        }

        // ── 개막: the boss ──

        IEnumerator Opening()
        {
            while (SoulLoading.Busy) yield return null; // shown once the cover is off
            var campaign = Campaign;
            var session = Session;
            var boss = session.Monsters.Find(m => m.Data.Guardian && m.Alive);
            int horde = session.Monsters.FindAll(m => m.Alive && !m.Data.Guardian).Count;
            int wave = session.WavePlan.Number;
            yield return Entrance(root, hud != null ? hud.World : null, boss, $"{wave}차 웨이브", boss != null ? boss.Data.Name : $"{wave}층의 군단",
                $"{wave}층 {SoulFloorTheme.For(wave).Name}의 군단  ·  {horde}마리", "방어 시작!", () => campaign?.ReleaseWave());
        }

        // A boss's entrance (a wave's; one met in the dungeon or the boss portal, SoulBossStage): black bars close in,
        // the camera goes over to the boss, its name comes down with a roar and a shake (`small` over it, `note` under
        // it), the camera comes back to the party with `go` — `release` lets the field move at that moment.
        public static IEnumerator Entrance(Transform root, SoulWorldView world, SoulMonster boss, string small, string title, string note, string go, System.Action release)
        {
            var layer = Layer(root, "BossEntrance", true);
            var flash = SoulUi.Panel("Flash", layer, new Color(.6f, .05f, .03f, 0));
            flash.raycastTarget = false;
            SoulUi.Stretch(flash.rectTransform);
            var top = SoulUi.Panel("Bar", layer, Color.black);
            top.raycastTarget = false;
            var bottom = SoulUi.Panel("Bar", layer, Color.black);
            bottom.raycastTarget = false;
            Bars(top, bottom, 0);

            var band = SoulUi.Panel("Band", layer, new Color(.05f, .02f, .02f, .8f));
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -150), new Vector2(0, 150));
            var edgeTop = SoulUi.Panel("Edge", band.transform, SoulUi.Bad);
            SoulUi.Place(edgeTop.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -4), Vector2.zero);
            var edgeBottom = SoulUi.Panel("Edge", band.transform, SoulUi.Bad);
            SoulUi.Place(edgeBottom.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 4));
            var over = Line(layer, small ?? "", 34, Amber, 74, 136);
            var name = Line(layer, title, 96, Color.white, -40, 84);
            var under = Line(layer, note ?? "", 28, SoulUi.SubText, -130, -60);
            band.gameObject.SetActive(false);
            over.gameObject.SetActive(false);
            name.gameObject.SetActive(false);
            under.gameObject.SetActive(false);

            // 1: the bars close in, the camera goes over to the boss
            for (float t = 0; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                float k = Ease(t / .5f);
                Bars(top, bottom, k);
                if (world != null && boss != null) world.FocusOn(boss.Position);
                yield return null;
            }

            // 2: its name, with a roar
            band.gameObject.SetActive(true);
            over.gameObject.SetActive(true);
            name.gameObject.SetActive(true);
            under.gameObject.SetActive(true);
            AudioManager.Instance?.Play(SfxKey.SKILL_BossEnrage);
            if (boss != null) CameraShaker.Impulse(.45f, SoulWorldView.ToWorld(boss.Position));
            for (float t = 0; t < 2.4f; t += Time.unscaledDeltaTime)
            {
                band.rectTransform.localScale = new Vector3(1, Ease(t / .25f), 1);
                name.rectTransform.localScale = Vector3.one * Punch(Mathf.Clamp01(t / .4f));
                over.alpha = Mathf.Clamp01((t - .2f) * 5);
                under.alpha = Mathf.Clamp01((t - .45f) * 5);
                flash.color = new Color(.6f, .05f, .03f, .35f * Mathf.Max(0, 1 - t / .6f));
                if (world != null && boss != null) world.FocusOn(boss.Position);
                yield return null;
            }

            // 3: back to the party; the field goes
            world?.Follow();
            over.gameObject.SetActive(false);
            under.gameObject.SetActive(false);
            name.text = go;
            name.color = new Color(1f, .82f, .36f);
            AudioManager.Instance?.Play(SfxKey.SKILL_WarBanner);
            release?.Invoke();
            for (float t = 0; t < .9f; t += Time.unscaledDeltaTime)
            {
                name.rectTransform.localScale = Vector3.one * Punch(Mathf.Clamp01(t / .35f));
                yield return null;
            }
            for (float t = 0; t < .35f; t += Time.unscaledDeltaTime)
            {
                float k = Ease(t / .35f);
                Bars(top, bottom, 1 - k);
                band.color = new Color(.05f, .02f, .02f, .8f * (1 - k));
                name.alpha = 1 - k;
                edgeTop.color = edgeBottom.color = new Color(SoulUi.Bad.r, SoulUi.Bad.g, SoulUi.Bad.b, 1 - k);
                yield return null;
            }
            Destroy(layer.gameObject);
        }

        // ── 종료: held or not, then the village and the wave's result ──

        IEnumerator End(int wave)
        {
            yield return new WaitForSecondsRealtime(.8f); // the last blow lands first
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            bool held = Campaign.WavesCleared >= wave;
            var tone = held ? new Color(1f, .82f, .36f) : SoulUi.Bad;
            var layer = Layer("WaveEnd", true);
            var shade = layer.GetComponent<Image>();
            var band = SoulUi.Panel("Band", layer, new Color(.03f, .03f, .06f, .85f));
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -120), new Vector2(0, 120));
            var title = Line(layer, held ? $"{wave}차 웨이브 격퇴" : "방어 실패", 84, tone, -60, 70);
            AudioManager.Instance?.Play(held ? SfxKey.SKILL_WarBanner : SfxKey.UI_Click_Back);
            for (float t = 0; t < 1.6f; t += Time.unscaledDeltaTime)
            {
                shade.color = new Color(0, 0, 0, Mathf.Min(.45f, t * 1.2f));
                band.rectTransform.localScale = new Vector3(1, Mathf.Min(1, t * 5), 1);
                title.rectTransform.localScale = Vector3.one * Punch(Mathf.Min(1, t / .35f));
                yield return null;
            }
            Campaign.WaveResultPending = wave;
            controller.ReturnToVillage();
        }

        // ── parts ──

        RectTransform Layer(string name, bool block) => Layer(root, name, block);

        internal static RectTransform Layer(Transform root, string name, bool block)
        {
            var shade = SoulUi.Panel(name, root, new Color(0, 0, 0, 0));
            shade.raycastTarget = block;
            SoulUi.Stretch(shade.rectTransform);
            shade.transform.SetAsLastSibling();
            return shade.rectTransform;
        }

        internal static TextMeshProUGUI Line(Transform layer, string text, float size, Color color, float from, float to)
        {
            var line = SoulUi.Text(layer, text, size, color, TextAlignmentOptions.Center);
            line.fontStyle = FontStyles.Bold;
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.raycastTarget = false;
            SoulUi.FitLine(line, size * .6f);
            SoulUi.Place(line.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-800, from), new Vector2(800, to));
            return line;
        }

        // The black bars grown in from the edges by `k` (0 – 1).
        static void Bars(Image top, Image bottom, float k)
        {
            SoulUi.Place(top.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -BarHeight * k), Vector2.zero);
            SoulUi.Place(bottom.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, BarHeight * k));
        }

        static float Ease(float k) { k = Mathf.Clamp01(k); return 1 - (1 - k) * (1 - k); }

        // Past full size and back: 0 → 1 gives .4 → 1.15 → 1.
        internal static float Punch(float k) => k < .7f ? Mathf.Lerp(.4f, 1.15f, k / .7f) : Mathf.Lerp(1.15f, 1f, (k - .7f) / .3f);
    }
}
