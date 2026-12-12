using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // The dungeon HUD as the tutorials see it (SoulDungeonTour): the HUD on screen, its parts by name
    // (SoulTutorialTargets), and a whole-screen flash (a scroll read, SoulScrollFx).
    public sealed partial class SoulHudView
    {
        public static SoulHudView Current { get; private set; }
        public static event System.Action OnShown, OnHidden;

        public SoulDungeonSession TourSession => Session;
        // An ordinary trip sent from the village (not a wave, the tournament or a stand-alone test run).
        public bool PlainTrip => Controller != null && Controller.FromVillage && Session != null && !Session.Wave && !InTournament
                                 && Controller.Expedition != null && !Controller.Expedition.Challenge;

        void Announce()
        {
            SoulTutorialTargets.Mark("hud.gold", gold.transform.parent as RectTransform);
            SoulTutorialTargets.Mark("hud.preserve", preserve.transform.parent as RectTransform);
            SoulTutorialTargets.Mark("hud.vault", vault.transform.parent as RectTransform);
            SoulTutorialTargets.Mark("hud.speed", speedButton);
            SoulTutorialTargets.Mark("hud.auto", autoButton);
            SoulTutorialTargets.Mark("hud.aim", aimButton);
            SoulTutorialTargets.Mark("hud.party", partyButton);
            SoulTutorialTargets.Mark("hud.soul", soulButton);
            SoulTutorialTargets.Mark("hud.bag", bagButton);
            SoulTutorialTargets.Mark("hud.minimap", minimapPanel);
            if (cards.Count > 0) SoulTutorialTargets.Mark("hud.cards", cards[0].Background.transform.parent as RectTransform);
            Current = this;
            OnShown?.Invoke();
        }

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            OnHidden?.Invoke();
        }

        // ── a spot on the floor (the tour asks the player to tap there) ──

        RectTransform tourSpot;

        // An empty square over a map cell, `cells` tiles wide, moved with the camera: the tutorial overlay cuts its
        // hole there (it reads the target again every frame). Null while there is no map on screen.
        public RectTransform TourSpot(Vector2Int cell, float cells = 2.6f)
        {
            if (hudRoot == null || World == null || World.Camera == null || Session == null) return null;
            if (tourSpot == null)
            {
                tourSpot = SoulUi.Rect("TourSpot", hudRoot);
                tourSpot.anchorMin = tourSpot.anchorMax = tourSpot.pivot = new Vector2(.5f, .5f);
            }
            var camera = World.Camera;
            tourSpot.position = camera.WorldToScreenPoint(SoulWorldView.ToWorld(Session.Map.Center(cell))); // (an overlay canvas: screen pixels)
            float pixels = cells * camera.pixelHeight / (2 * Mathf.Max(.01f, camera.orthographicSize));
            tourSpot.sizeDelta = Vector2.one * pixels / Mathf.Max(.01f, hudRoot.lossyScale.x);
            return tourSpot;
        }

        // ── a flash over the whole screen, fading (a scroll read) ──

        Image screenFlash;
        float screenFlashAt = -9, screenFlashPeak;
        Color screenFlashColor;
        const float ScreenFlashTime = .55f;

        public void ScreenFlash(Color color, float peak = .45f)
        {
            if (hudRoot == null) return;
            if (screenFlash == null)
            {
                screenFlash = SoulUi.Panel("ScreenFlash", hudRoot, Color.clear);
                screenFlash.raycastTarget = false;
                SoulUi.Stretch(screenFlash.rectTransform);
            }
            screenFlash.transform.SetAsLastSibling();
            screenFlashColor = color;
            screenFlashPeak = peak;
            screenFlashAt = Time.time;
        }

        void LateUpdate()
        {
            if (screenFlash == null) return;
            float t = (Time.time - screenFlashAt) / ScreenFlashTime;
            float alpha = t < 0 || t > 1 ? 0 : screenFlashPeak * (1 - t) * (1 - t);
            screenFlash.color = new Color(screenFlashColor.r, screenFlashColor.g, screenFlashColor.b, alpha);
            screenFlash.enabled = alpha > .001f;
        }
    }
}
