namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>플레이어 임시 그림: 하늘색 원 + 바라보는 쪽 점. 맞으면 흰 번쩍, 무적 중 깜빡임.</summary>
    public sealed class PlayerView
    {
        static readonly Color Body = new Color(0.55f, 0.8f, 1f);
        readonly SpriteRenderer body, eye;

        public PlayerView(Transform parent)
        {
            body = ViewKit.MakeRenderer(parent, "Player", ViewKit.Circle, ViewKit.OrderPlayer, Body);
            eye = ViewKit.MakeRenderer(body.transform, "Facing", ViewKit.Circle, ViewKit.OrderPlayer + 1, new Color(0.1f, 0.15f, 0.3f));
            eye.transform.localScale = Vector3.one * 0.3f;
        }

        public Transform Transform { get { return body.transform; } }

        public void Render(RunState s, float alpha)
        {
            Player p = s.Player;
            Vec2 pos = Vec2.Lerp(p.PrevPos, p.Pos, alpha);
            body.transform.position = ViewKit.ToWorld(pos);
            body.transform.localScale = Vector3.one * (p.Radius * 2f);
            eye.transform.localPosition = ViewKit.ToWorld(p.Facing * 0.3f);

            Color tint = LookBridge.Body(s.LookKey, s.SoulCount); // 영혼을 담을수록 색이 바뀜(M3, 부품 교체는 M5)
            Color c = p.HitFlash > 0f ? Color.white : tint;
            if (p.DodgeTime > 0f) c.a = 0.5f;
            else if (p.IFrames > 0f) c.a = (Mathf.FloorToInt(Time.time * 20f) % 2 == 0) ? 0.35f : 1f;
            if (p.Hp <= 0f) c = new Color(0.3f, 0.3f, 0.35f, 0.6f);
            body.color = c;
        }

        public void Destroy() { if (body != null) Object.Destroy(body.gameObject); }
    }
}
