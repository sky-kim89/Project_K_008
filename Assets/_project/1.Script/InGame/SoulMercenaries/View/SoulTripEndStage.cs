using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The watched party's trip over (a village trip, not a wave or the tournament): no box to click through — the
    // village and the party's return summary at once (ReturnResultPending), its level-ups after it. Put out by the
    // dungeon (a new day, its time up) or wiped: that end over the field first, then the screen goes dark.
    public sealed class SoulTripEndStage : MonoBehaviour
    {
        static readonly Color Night = new Color(.62f, .74f, 1f);
        const float HoldTime = 2.4f, DarkTime = .45f;

        SoulGameplayController controller;
        Transform root;
        bool ending;

        // The trip on screen is over and this shows its end: the HUD keeps its own result box away.
        public bool Takes => ending || Over(controller.Expedition);

        static bool Over(SoulExpedition trip) => trip != null && trip.Settled && trip.Wave == 0 && !trip.Tournament;

        public static SoulTripEndStage Attach(GameObject host, SoulGameplayController controller, Transform root)
        {
            var stage = host.AddComponent<SoulTripEndStage>();
            stage.controller = controller;
            stage.root = root;
            return stage;
        }

        void Update()
        {
            var trip = controller.Expedition;
            if (ending || !Over(trip) || SoulLoading.Busy) return;
            ending = true;
            StartCoroutine(End(trip));
        }

        IEnumerator End(SoulExpedition trip)
        {
            PopupManager.Instance?.CloseAll();
            SoulTooltip.Hide();
            var session = trip.Session;
            string floor = trip.Challenge ? $"보스 훈련소 {session.Floor}층" : $"{session.Floor}층";
            if (trip.Challenge && session.Finished && !session.HasNextFloor)
                yield return Band($"보스 훈련소 · {session.Floor}층", session.Floor == session.FinalFloor ? "모든 보스 격파!" : "도전 성공!",
                    "원정대 전체 전투 결과를 확인합니다", SoulUi.Accent, new Color(.04f, .025f, 0), SfxKey.SKILL_WarBanner);
            else if (trip.ThrownOut == SoulExpedition.DayOver)
                yield return Band($"{SoulClock.Day(SoulCampaign.Current?.Clock ?? 0) - 1}일차 22:00", "오늘의 탐험 종료", "마을에서 휴식 후 아침 정산을 확인합니다", Night, new Color(.01f, .02f, .07f), SfxKey.SKILL_HealAura);
            else if (trip.ThrownOut != null)
                yield return Band(floor, trip.ThrownOut, trip.ThrownNote, SoulUi.Accent, Color.black, SfxKey.UI_Click_Back);
            else if (session.Defeated)
                yield return Band(floor, "전멸", "모든 용병이 쓰러졌습니다", SoulUi.Bad, new Color(.08f, 0, 0), SfxKey.UI_Click_Back);
            controller.ShowReturn();
        }

        // Its end over the field: a band with `small` over the title and `note` under it, then the screen into `dark`.
        IEnumerator Band(string small, string title, string note, Color tone, Color dark, SfxKey sound)
        {
            yield return new WaitForSecondsRealtime(.5f); // the last blow lands first
            var layer = SoulWaveStage.Layer(root, "TripEnd", true);
            var shade = layer.GetComponent<Image>();
            var band = SoulUi.Panel("Band", layer, new Color(.03f, .03f, .06f, .85f));
            band.raycastTarget = false;
            SoulUi.Place(band.rectTransform, new Vector2(0, .5f), new Vector2(1, .5f), new Vector2(0, -140), new Vector2(0, 140));
            var top = SoulWaveStage.Line(layer, small, 30, new Color(tone.r, tone.g, tone.b, .8f), 66, 106);
            var head = SoulWaveStage.Line(layer, title, 80, tone, -44, 62);
            var under = SoulWaveStage.Line(layer, note, 30, new Color(.85f, .86f, .92f), -104, -60);
            AudioManager.Instance?.Play(sound);
            for (float t = 0; t < HoldTime; t += Time.unscaledDeltaTime)
            {
                shade.color = new Color(dark.r, dark.g, dark.b, Mathf.Min(.55f, t * 1.2f));
                band.rectTransform.localScale = new Vector3(1, Mathf.Min(1, t * 5), 1);
                head.rectTransform.localScale = Vector3.one * SoulWaveStage.Punch(Mathf.Min(1, t / .35f));
                float fade = Mathf.Clamp01((t - .3f) * 3);
                top.alpha = under.alpha = fade;
                yield return null;
            }
            for (float t = 0; t < DarkTime; t += Time.unscaledDeltaTime)
            {
                shade.color = new Color(dark.r, dark.g, dark.b, Mathf.Lerp(.55f, 1, t / DarkTime));
                yield return null;
            }
        }
    }
}
