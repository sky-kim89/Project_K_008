using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SoulMercenaries;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SoulBossPixelStyleChecks
{
    const string Request = "Temp/BossPixelStyle.request", Output = "Docs/Art/BossPixelStyle/Practice";
    static string errors;
    [InitializeOnLoadMethod] static void Install() { if (File.Exists(Request)) EditorApplication.playModeStateChanged += Start; }
    public static void Run()
    {
        SoulBossPracticeSceneCreator.Build(1); EditorSceneManager.OpenScene(SoulBossPracticeSceneCreator.ScenePath);
        Directory.CreateDirectory("Temp"); File.WriteAllText(Request, "check");
        EditorApplication.playModeStateChanged -= Start; EditorApplication.playModeStateChanged += Start; EditorApplication.isPlaying = true;
    }
    static void Start(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
        errors = ""; Application.logMessageReceived += Record;
        var practice = UnityEngine.Object.FindFirstObjectByType<SoulBossPractice>(); practice.StartCoroutine(Check(practice));
    }
    static SoulUnitView View(SoulBossPractice practice)
        => UnityEngine.Object.FindObjectsByType<SoulUnitView>(FindObjectsSortMode.None).FirstOrDefault(v => v.Unit == practice.Session.Monsters[0]);
    static bool Styled(Sprite sprite) => sprite != null && AssetDatabase.GetAssetPath(sprite).Contains("/PixelV2/");

    static IEnumerator Check(SoulBossPractice practice)
    {
        yield return null; yield return null;
        var shaker = practice.Camera.GetComponent<CameraShaker>() ?? practice.Camera.gameObject.AddComponent<CameraShaker>(); shaker.enabled = false;
        string trace = ""; int total = 0;
        for (int entry = 0; entry < 16; entry++)
        {
            int floor = entry % 8 + 1; bool portal = entry >= 8;
            string label = (portal ? "Portal" : "Floor") + floor;
            practice.SelectFloor(floor, portal); practice.Invulnerable = true;
            if (portal && (practice.Session.Monsters[0].Data.BossVisual.SharedArtwork != practice.Dungeon.Roster(floor).Boss.BossVisual
                || practice.Session.Monsters[0].Data.BossVisual.ArtFrames.Length != 0)) errors += "Portal copied artwork instead of sharing it " + label + "\n";
            for (int i = 0; i < practice.Patterns.Length; i++)
            {
                practice.SelectPattern(i); practice.Loop = false; practice.SetPaused(true); Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
                yield return null; yield return null;
                var pattern = practice.Patterns[i]; var action = pattern.Action; var boss = practice.Session.Monsters[0];
                float at = action.Airborne ? pattern.WindUp + action.FlybyTime * .5f + .05f
                    : pattern.WindUp + (action.HitAtEnd ? action.ActiveTime + .025f : Mathf.Min(.075f, action.ActiveTime * .5f));
                float elapsed = 0;
                int descending = 0;
                while (elapsed < at - .001f)
                {
                    practice.AdvanceSimulation(.025f); elapsed += .025f; yield return null;
                    if (action is SoulBossDropActionData)
                        foreach (var drop in UnityEngine.Object.FindObjectsByType<SoulBossDropFx>(FindObjectsSortMode.None))
                        {
                            var drone = drop.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.name == "Drone");
                            if (drone == null || !Styled(drone.sprite)) errors += "Unstyled descending miniature " + label + "\n";
                            descending++;
                        }
                }
                if (action is SoulBossDropActionData && descending == 0) errors += "Deployment did not render descending miniatures " + label + "\n";
                yield return null; yield return null;
                var view = View(practice);
                if (view == null || !view.BodyRenderer.enabled || view.BodySprite == null) errors += "Missing body floor " + floor + " " + pattern.Id + "\n";
                else
                {
                    if (Styled(view.BodySprite) != (floor != 6)) errors += "Wrong art style floor " + floor + " " + pattern.Id + "\n";
                    if (view.BodyRenderer.color.a < .9f) errors += "Unexpected transparent boss body.\n";
                    trace += label + "/" + pattern.Id + ": " + AssetDatabase.GetAssetPath(view.BodySprite) + "/" + view.BodySprite.name + "\n";
                }
                SoulBossPracticeChecks.Capture(practice, label + "_" + pattern.Id + ".png", Output); total++;
            }
            practice.SetBattleMode(true); practice.Loop = false; practice.SetPaused(true); Time.timeScale = 1; SoulExpeditionRunner.GameSpeed = 1;
            yield return null; yield return null;
            var owner = practice.Session.Monsters[0]; Vector2 start = owner.Position;
            for (int i = 0; i < 5; i++) practice.Session.Mercenaries[i].Position = owner.Position + new Vector2(-5, (i - 2) * 1.2f);
            bool moved = false;
            for (int tick = 0; tick < 800; tick++)
            {
                practice.AdvanceSimulation(.05f); moved |= Vector2.Distance(start, owner.Position) > .7f;
                if (tick == 400) practice.Session.SetPracticeEnrage(true);
                yield return null;
            }
            if (!owner.Alive || practice.Session.Mercenaries.Any(h => !h.Alive)) errors += "Practice death floor " + floor + "\n";
            if (!moved) errors += "Boss did not move floor " + floor + "\n";
            foreach (var child in UnityEngine.Object.FindObjectsByType<SoulUnitView>(FindObjectsSortMode.None).Where(v => v.Unit is SoulMonster m && m.Summoner == owner))
                if (floor != 6 && child.HasBossVisual && !Styled(child.BodySprite)) errors += "Unstyled summoned miniature floor " + floor + "\n";
            var focus = owner.Position; practice.World.FocusOn(focus); practice.Camera.transform.position = SoulWorldView.ToWorld(focus) + Vector3.back * 10;
            yield return null; yield return null; SoulBossPracticeChecks.Capture(practice, label + "_Battle.png", Output);
            owner.PreventDeath = false; owner.Hp = 0;
            yield return new WaitForSeconds(.25f); yield return null;
            var dead = View(practice);
            if (dead != null && Styled(dead.BodySprite) != (floor != 6)) errors += "Unstyled death pose floor " + floor + "\n";
            SoulBossPracticeChecks.Capture(practice, label + "_Death.png", Output);
        }
        File.WriteAllText(Output + "/RenderTrace.txt", trace);
        File.WriteAllText(Output + "/Validation.txt", (errors.Length == 0 ? "PASSED\n" : "FAILED\n") + total + " normal and portal boss patterns rendered / eight floors each / floor six reference retained / five-person protected fights / movement / enraged fights / descending and landed miniatures / death / matching portal artwork.\n" + errors);
        File.Delete(Request); Application.logMessageReceived -= Record; Debug.Log("BOSS PIXEL STYLE PLAY CHECKS " + (errors.Length == 0 ? "PASSED" : "FAILED"));
        if (Application.isBatchMode) EditorApplication.Exit(errors.Length == 0 ? 0 : 1); else EditorApplication.isPlaying = false;
    }
    static void Record(string message, string stack, LogType kind) { if (kind == LogType.Error || kind == LogType.Exception || kind == LogType.Assert) errors += message + "\n" + stack + "\n"; }
}
