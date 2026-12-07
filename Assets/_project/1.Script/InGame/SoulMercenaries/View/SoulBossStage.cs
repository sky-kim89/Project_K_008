using System.Collections;
using UnityEngine;

namespace SoulMercenaries
{
    // A boss met on screen (the dungeon, the boss portal): the wave's entrance (SoulWaveStage.Entrance) while the
    // floor stands still (SoulCampaign.BossEntrance), then 전투 시작! and the floor goes on.
    public sealed class SoulBossStage : MonoBehaviour
    {
        SoulGameplayController controller;
        SoulHudView hud;
        Transform root;
        bool playing;

        public static SoulBossStage Attach(GameObject host, SoulGameplayController controller, SoulHudView hud, Transform root)
        {
            var stage = host.AddComponent<SoulBossStage>();
            stage.controller = controller;
            stage.hud = hud;
            stage.root = root;
            return stage;
        }

        void Update()
        {
            var campaign = SoulCampaign.Current;
            if (playing || campaign == null || !campaign.BossHeldOn(controller.Session) || SoulLoading.Busy || SoulDoorTransition.Busy) return;
            StartCoroutine(Show(campaign, campaign.BossEntrance));
        }

        IEnumerator Show(SoulCampaign campaign, SoulMonster boss)
        {
            playing = true;
            campaign.KeepBoss();
            SoulTooltip.Hide();
            var session = controller.Session;
            string small = session.Challenge ? $"보스 훈련소 {session.Floor}층" : $"{session.Floor}층 보스";
            yield return SoulWaveStage.Entrance(root, hud != null ? hud.World : null, boss, small, boss.Data.Name, null, "전투 시작!", campaign.ReleaseBoss);
            playing = false;
        }
    }
}
