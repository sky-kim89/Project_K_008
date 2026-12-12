using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SoulMercenaries
{
    // A thin strip under the village's top bar: one tip at a time slides in from the right and out at the left, then the
    // next. The rules a new company meets without being told (컨디션 · 부상 · 피로 · 쓰러짐/부활 …), and the loading
    // screen's tips besides (SoulLoading.Tips). A tip may hold only for some companies (부활: 최상 only).
    public sealed class SoulTipTicker : MonoBehaviour
    {
        const float Speed = 120, Pause = 1.2f, Gap = 18, KeyWidth = 96;

        readonly struct Tip
        {
            public readonly string Key, Text;
            public readonly System.Func<SoulCampaign, bool> When;
            public Tip(string key, string text, System.Func<SoulCampaign, bool> when = null) { Key = key; Text = text; When = when; }
        }

        static readonly Tip[] Own =
        {
            new Tip("컨디션", "던전에 오래 있을수록 떨어지고, 마을에서 쉬면 돌아옵니다. 아침이 되면 모두 회복됩니다."),
            new Tip("컨디션", "40 아래로 떨어진 용병은 싸우다 머뭇거립니다."),
            new Tip("부상", "큰 피해를 입으면 부상이 생깁니다. 부상 하나마다 최대 HP의 10%가 묶입니다."),
            new Tip("부상", "부상이 4개면 HP가 저절로 차지 않고, 5개면 HP가 조금씩 빠져나갑니다."),
            new Tip("부상", "치유 스킬, 야영, 봉합의 두루마리, 성당으로 고칩니다. 마을에 머물러도 조금씩 낫습니다."),
            new Tip("피로", "던전에 있는 동안 쌓이고, 싸울 때는 두 배로 빨리 쌓입니다."),
            new Tip("피로", "쌓일수록 피곤, 지침, 탈진 순으로 능력치가 떨어집니다. 야영하면 풀리고, 마을로 돌아오면 모두 풀립니다."),
            new Tip("피로", "부상을 안고 출정하면 처음부터 지친 채로 시작합니다."),
            new Tip("쓰러짐", "쓰러진 용병은 부상을 입은 채 마을로 실려 옵니다.", c => !c.Permadeath),
            new Tip("부활", "이 난이도에서 쓰러진 용병은 다시 돌아오지 않습니다.", c => c.Permadeath),
            new Tip("부활", "부활의 두루마리를 챙기면 동료가 쓰러졌을 때 3초 뒤 저절로 읽어 되살립니다.", c => c.Permadeath),
            new Tip("보스 훈련소", "보스 훈련소에서는 쓰러져도 용병이 죽지 않습니다. 마음 놓고 보스를 연습해 보세요.", c => c.Permadeath),
            new Tip("두루마리", "두루마리는 직접 눌러 읽고, 물약은 용병이 알아서 마십니다."),
            new Tip("의뢰", "받아 둔 의뢰는 탐험하는 동안 저절로 채워집니다. 끝나면 게시판에서 보상을 받으세요."),
        };

        RectTransform lane;
        TextMeshProUGUI line;
        System.Func<SoulCampaign> campaign;
        readonly List<Tip> deck = new List<Tip>();
        float x, wait;
        bool running;

        public static SoulTipTicker Attach(Transform root, float top, float height, System.Func<SoulCampaign> campaign)
        {
            var strip = SoulUi.Panel("Tips", root, new Color(SoulUi.HeaderBg.r, SoulUi.HeaderBg.g, SoulUi.HeaderBg.b, .82f)).rectTransform;
            SoulUi.Place(strip, new Vector2(0, 1), Vector2.one, new Vector2(0, -top - height), new Vector2(0, -top));
            strip.GetComponent<Image>().raycastTarget = false;

            var key = SoulUi.Text(strip, "TIP", 20, SoulUi.Accent, TextAlignmentOptions.Center);
            key.fontSize = 20;
            key.fontStyle = FontStyles.Bold;
            SoulUi.Place(key.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(12, 0), new Vector2(12 + KeyWidth - 24, 0));

            var lane = SoulUi.Rect("Lane", strip);
            SoulUi.Place(lane, Vector2.zero, Vector2.one, new Vector2(KeyWidth, 0), new Vector2(-12, 0));
            lane.gameObject.AddComponent<RectMask2D>();

            var line = SoulUi.Text(lane, "", 22, SoulUi.SubText, TextAlignmentOptions.MidlineLeft);
            line.fontSize = 22;
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.overflowMode = TextOverflowModes.Overflow;
            line.raycastTarget = false;
            var rect = line.rectTransform;
            rect.anchorMin = new Vector2(0, 0); rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, .5f);
            rect.sizeDelta = new Vector2(10, 0);

            var ticker = strip.gameObject.AddComponent<SoulTipTicker>();
            ticker.lane = lane;
            ticker.line = line;
            ticker.campaign = campaign;
            return ticker;
        }

        void Update()
        {
            float width = lane.rect.width;
            if (width <= 0) return;
            if (!running)
            {
                wait -= Time.unscaledDeltaTime;
                if (wait > 0) return;
                if (!Next()) { wait = 5; return; }
                x = width + Gap;
                running = true;
            }
            x -= Speed * Time.unscaledDeltaTime;
            line.rectTransform.anchoredPosition = new Vector2(x, 0);
            if (x < -line.rectTransform.sizeDelta.x - Gap) { running = false; wait = Pause; }
        }

        // The next tip off a shuffled deck (every tip once before any comes again), those for this company only.
        bool Next()
        {
            var company = campaign?.Invoke();
            if (company == null) return false;
            if (deck.Count == 0)
            {
                foreach (var tip in Own) if (tip.When == null || tip.When(company)) deck.Add(tip);
                foreach (var text in SoulLoading.Tips) deck.Add(new Tip("팁", text));
                for (int i = deck.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (deck[i], deck[j]) = (deck[j], deck[i]); }
            }
            if (deck.Count == 0) return false;
            var shown = deck[deck.Count - 1];
            deck.RemoveAt(deck.Count - 1);
            line.text = shown.Key == "팁" ? shown.Text : $"<color=#{SoulUi.Hex(SoulUi.Accent)}><b>{shown.Key}</b></color>   {shown.Text}";
            line.ForceMeshUpdate();
            line.rectTransform.sizeDelta = new Vector2(line.preferredWidth + 4, 0);
            return true;
        }
    }
}
