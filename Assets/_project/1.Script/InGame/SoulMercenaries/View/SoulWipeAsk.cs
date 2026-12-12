using UnityEngine;

namespace SoulMercenaries
{
    // The party on screen all down with a 부활의 두루마리 in the pouch (SoulDungeonSession.WipeHeld): the game stands
    // still and asks whether to read it — yes: the comrade down the longest stands up and the floor goes on; no: the
    // wipe goes ahead (SoulTripEndStage). Closed without an answer, it asks again.
    public sealed class SoulWipeAsk : MonoBehaviour
    {
        SoulGameplayController controller;
        bool held;

        public static void Attach(GameObject host, SoulGameplayController controller)
            => host.AddComponent<SoulWipeAsk>().controller = controller;

        void Update()
        {
            var session = controller.Session;
            if (session == null || !session.WipeHeld) { held = false; return; }
            var popups = PopupManager.Instance;
            if (popups == null || SoulLoading.Busy) return;
            if (!held) { held = true; popups.CloseAll(); SoulTooltip.Hide(); return; } // whatever was open goes first
            if (popups.IsOpen(PopupType.Confirm)) return;
            var one = session.NextRevive;
            int left = SoulDungeonSession.Count(session.Pouch, SoulSupplies.ReviveScroll);
            ConfirmPopup.AskChoice($"파티가 전멸했습니다\n부활의 두루마리를 사용하시겠습니까?\n<size=24><color=#{SoulUi.Hex(SoulUi.Accent)}>{one?.Name}</color> · 최대 HP {SoulSupplies.ReviveHealth * 100:0}% · 남은 두루마리 {left}장</size>",
                () => session.AnswerWipe(true), () => session.AnswerWipe(false));
        }
    }
}
