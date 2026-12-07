using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A party in the dungeon as a card, the same in the village and at the portal: where it is and how it goes (time
    // left, kills, gold), its members' faces with their health and wounds under them, 관전 and 탈출. Built once,
    // Refresh every frame. seats > 0: the portal's form, a cell of its grid with a seat for each member.
    public sealed class SoulTripCard
    {
        public const float Height = 164;
        const float FaceSize = 80, SeatFace = 110;
        static readonly Color EmptyPip = new Color(.2f, .21f, .28f), HurtPip = new Color(1f, .62f, .3f);

        sealed class Member
        {
            public SoulMercenary Hero;
            public RectTransform Hp;
            public Image[] Wounds;
            public CanvasGroup Fade;
            public RectTransform Face;
            public float Size;
            public bool Drawn;
        }

        readonly SoulExpedition trip;
        readonly TextMeshProUGUI status, detail;
        readonly bool compact;
        readonly Button escape;
        readonly List<Member> members = new List<Member>();
        int shownPortraits = -1;

        public RectTransform Card { get; }

        public SoulTripCard(Transform parent, SoulExpedition trip, Action<SoulExpedition> watch, Color frame, float thickness = 2, int seats = 0)
        {
            this.trip = trip;
            compact = seats > 0;
            var card = Card = SoulUi.Framed("Trip", parent, SoulKit.CardBg, frame, thickness);
            if (compact)
            {
                var head = SoulUi.Text(card, $"<b>{trip.Name}</b>", 16, Color.white, TextAlignmentOptions.TopLeft);
                head.fontSize = 32;
                SoulUi.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -50), new Vector2(120, -8));
                status = SoulUi.Text(card, "", 16, Color.white, TextAlignmentOptions.MidlineLeft);
                status.fontSize = 24;
                SoulUi.FitLine(status, 18);
                SoulUi.Place(status.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(112, -50), new Vector2(-290, -10));
                detail = SoulUi.Text(card, "", 16, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
                detail.fontSize = 22;
                SoulUi.FitLine(detail, 18);
                SoulUi.Place(detail.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(14, -88), new Vector2(-10, -54));
                var row = SoulUi.Rect("Seats", card);
                SoulUi.Place(row, Vector2.zero, Vector2.one, new Vector2(10, 8), new Vector2(-10, -96));
                SoulKit.Fit(row.gameObject, 90, SeatFace + 26 + SoulUi.NameHeight, 6, seats);
                foreach (var hero in trip.Party) members.Add(Face(row, hero, SeatFace, true));
                var see = SoulUi.Button(card, "관전", SoulUi.TabActive, () => watch(trip), 18, SoulIconSet.Ui("follow"));
                SoulUi.Place((RectTransform)see.transform, Vector2.one, Vector2.one, new Vector2(-122, -56), new Vector2(-10, -8));
                escape = SoulUi.Button(card, "탈출", SoulUi.Bad, () => SoulCampaign.Current.ToggleEscape(trip), 18, SoulIconSet.Ui("exit"));
                SoulUi.Place((RectTransform)escape.transform, Vector2.one, Vector2.one, new Vector2(-282, -56), new Vector2(-130, -8));
                OneLine(escape);
                return;
            }
            SoulUi.Layout(card.gameObject, -1, Height);
            var name = SoulUi.Text(card, $"<b>{trip.Name}</b>", 22, Color.white, TextAlignmentOptions.TopLeft);
            SoulUi.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -48), new Vector2(294, -8));
            status = SoulUi.Text(card, "", 16, Color.white, TextAlignmentOptions.TopLeft);
            status.textWrappingMode = TextWrappingModes.NoWrap;
            SoulUi.Place(status.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -88), new Vector2(294, -48));
            detail = SoulUi.Text(card, "", 15, SoulUi.SubText, TextAlignmentOptions.TopLeft);
            SoulUi.Place(detail.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -156), new Vector2(294, -88));

            var faces = SoulUi.Row(card, Height - 12, 6);
            SoulUi.Place(faces, Vector2.zero, Vector2.one, new Vector2(304, 6), new Vector2(-342, -6));
            foreach (var hero in trip.Party) members.Add(Face(faces, hero, FaceSize, false));

            var watchButton = SoulUi.Button(card, "관전", SoulUi.TabActive, () => watch(trip), 18, SoulIconSet.Ui("follow"));
            SoulUi.Place((RectTransform)watchButton.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-156, -40), new Vector2(-16, 40));
            escape = SoulUi.Button(card, "탈출", SoulUi.Bad, () => SoulCampaign.Current.ToggleEscape(trip), 18, SoulIconSet.Ui("exit"));
            SoulUi.Place((RectTransform)escape.transform, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-330, -40), new Vector2(-172, 40));
            OneLine(escape);
        }

        // 탈출 취소 stays on one line: a little smaller rather than broken in two.
        static void OneLine(Button button) => SoulUi.FitLine(button.GetComponentInChildren<TMPro.TMP_Text>(), 14);

        static Member Face(Transform faces, SoulMercenary hero, float size, bool named)
        {
            var column = SoulUi.Rect("Member", faces);
            SoulUi.Layout(column.gameObject, size, Height - 12);
            var fade = column.gameObject.AddComponent<CanvasGroup>();
            var sprite = SoulPortraits.For(hero);
            var face = PlaceFace(column, sprite, size);
            var bar = SoulUi.Rect("Hp", column);
            SoulUi.Place(bar, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-size / 2, -size - 12), new Vector2(size / 2, -size - 3));
            SoulUi.Vertical(bar.gameObject, 0);
            var hp = SoulUi.Bar(bar, SoulUi.HpColor, 9);
            var pips = SoulUi.Rect("Wounds", column);
            SoulUi.Place(pips, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-size / 2, -size - 24), new Vector2(size / 2, -size - 15));
            var layout = SoulUi.Horizontal(pips.gameObject, 2);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandHeight = false;
            var wounds = new Image[SoulMercenary.MaxWounds];
            for (int i = 0; i < wounds.Length; i++)
            {
                wounds[i] = SoulUi.Panel("Wound", pips, EmptyPip, true);
                wounds[i].raycastTarget = false;
                SoulUi.Layout(wounds[i].gameObject, 9, 9);
            }
            if (named)
            {
                var name = SoulUi.Name(column, hero.Name, Color.white);
                SoulUi.Place(name.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(-4, -size - 26 - SoulUi.NameHeight), new Vector2(4, -size - 26));
            }
            return new Member { Hero = hero, Hp = hp, Wounds = wounds, Fade = fade, Face = face, Size = size, Drawn = sprite != null };
        }

        static RectTransform PlaceFace(Transform column, Sprite sprite, float size)
        {
            var face = SoulUi.Portrait(column, sprite, size, SoulIconSet.Ui("race"));
            SoulUi.Place(face, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-size / 2, -size), new Vector2(size / 2, 0));
            return face;
        }

        // The card is built once: a face still being drawn then shows the placeholder until it is done.
        void RefreshFaces()
        {
            if (shownPortraits == SoulPortraits.Version) return;
            shownPortraits = SoulPortraits.Version;
            foreach (var member in members)
            {
                if (member.Drawn) continue;
                var sprite = SoulPortraits.For(member.Hero);
                if (sprite == null) continue;
                var old = member.Face;
                member.Face = PlaceFace(old.parent, sprite, member.Size);
                member.Face.SetSiblingIndex(old.GetSiblingIndex());
                UnityEngine.Object.Destroy(old.gameObject);
                member.Drawn = true;
            }
        }

        public void Refresh(SoulCampaign campaign)
        {
            RefreshFaces();
            var session = trip.Session;
            int minutes = Mathf.FloorToInt(SoulClock.DungeonHoursLeft(campaign.Clock, trip.ReturnAt) * 60), kills = 0;
            foreach (var hero in trip.Party) kills += session.Tally.For(hero).Kills;
            bool trouble = session.Plan == SoulPartyPlan.Retreat || session.Plan == SoulPartyPlan.Fallback || session.Plan == SoulPartyPlan.Escape || session.Plan == SoulPartyPlan.Stranded;
            status.text = SoulUi.Colored(trip.Status, trouble ? SoulUi.Bad : session.InCombat ? SoulUi.Accent : SoulUi.Good);
            string joint = compact ? " · " : "\n";
            detail.text = trip.Wave > 0 ? $"처치 {kills}{joint}금화 +{session.Gold}" : $"남은 {minutes / 60}시간 {minutes % 60:00}분{joint}처치 {kills} · 금화 +{session.Gold}";
            foreach (var member in members)
            {
                var hero = member.Hero;
                bool alive = hero.Alive && session.Mercenaries.Contains(hero);
                member.Fade.alpha = alive ? 1f : .35f;
                if (alive) SoulUi.SetHp(member.Hp, hero); else SoulUi.SetRatio(member.Hp, 0);
                for (int i = 0; i < member.Wounds.Length; i++)
                    member.Wounds[i].color = i < hero.Wounds ? (hero.Wounds >= SoulDungeonSession.WoundLimit ? SoulUi.Bad : HurtPip) : EmptyPip;
            }
            if (escape == null) return;
            SoulUi.SetLabel(escape, session.EscapeOrdered ? "탈출 취소" : "탈출");
            escape.GetComponent<Image>().color = session.EscapeOrdered ? SoulUi.TabInactive : SoulUi.Bad;
            escape.interactable = session.EscapeAllowed || session.EscapeOrdered;
        }
    }
}
