namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 플레이어 그림 (M5): PixelHeroes 캐릭터(CharacterBridge, 직업 겉모습). 연결에 실패하면 M1의 하늘색 원 + 바라보는 쪽 점.
    /// 맞으면 흰 번쩍 0.1초, 무적 중 깜빡임(기획서 12.6), 영혼을 담을수록 몸 색이 섞이고(LookBridge) 키가 커짐(BodyScale).
    /// 캐릭터가 있으면 원은 발밑 판정 표시(옅게)로 남겨 몸이 커진 게 보이게.
    /// </summary>
    public sealed class PlayerView
    {
        static readonly Color Body = new Color(0.55f, 0.8f, 1f);
        readonly SpriteRenderer body, eye;
        readonly CharacterBridge character;

        public PlayerView(Transform parent, VesselAssets catalog = null, string job = null)
        {
            body = ViewKit.MakeRenderer(parent, "Player", ViewKit.Circle, ViewKit.OrderPlayer, Body);
            eye = ViewKit.MakeRenderer(body.transform, "Facing", ViewKit.Circle, ViewKit.OrderPlayer + 1, new Color(0.1f, 0.15f, 0.3f));
            eye.transform.localScale = Vector3.one * 0.3f;
            if (job != null) character = CharacterBridge.TryCreate(parent, catalog, job, "PlayerCharacter", ViewKit.OrderPlayer + 2);
            if (character != null) eye.enabled = false;
        }

        public Transform Transform { get { return body.transform; } }

        public void Render(RunState s, float alpha)
        {
            Player p = s.Player;
            Vec2 pos = Vec2.Lerp(p.PrevPos, p.Pos, alpha);
            body.transform.position = ViewKit.ToWorld(pos);
            body.transform.localScale = Vector3.one * (p.Radius * 2f);
            eye.transform.localPosition = ViewKit.ToWorld(p.Facing * 0.3f);

            Color tint = LookBridge.Body(s.LookKey, s.SoulCount); // 영혼을 담을수록 색이 바뀜(M3)
            Color c = p.HitFlash > 0f ? Color.white : tint;
            if (p.DodgeTime > 0f) c.a = 0.5f;
            else if (p.IFrames > 0f) c.a = (Mathf.FloorToInt(Time.time * 20f) % 2 == 0) ? 0.35f : 1f;
            if (p.Hp <= 0f) c = new Color(0.3f, 0.3f, 0.35f, 0.6f);

            if (character == null) { body.color = c; return; }
            body.color = new Color(tint.r, tint.g, tint.b, 0.22f);
            Color baseLook = new Color(0.86f, 0.86f, 0.9f); // 평소엔 살짝 어둡게 → 맞으면 흰색(원래 밝기)으로 번쩍
            Color look = s.SoulCount > 0 ? Color.Lerp(baseLook, tint, 0.35f) : baseLook;
            if (p.HitFlash > 0f) look = Color.white;
            look.a = c.a;
            if (p.Hp <= 0f) look = new Color(0.4f, 0.4f, 0.45f, 0.6f);
            bool moving = (p.Pos - p.PrevPos).LengthSq > 1e-6f;
            // M7a 구르기: 구르는 0.25초 동안 몸이 구르는 쪽으로 한 바퀴(그동안 무적 — 반투명), 하늘 "구르는 동안 무적"이 눈에 보이게
            float roll = p.DodgeTime > 0f ? -360f * (1f - p.DodgeTime / Vessel.Core.Content.Balance.DodgeDuration) * Mathf.Sign(p.DodgeDir.X == 0f ? 1f : p.DodgeDir.X) : 0f;
            character.Render(body.transform.position, p.Facing.X, moving, s.BodyScale, look, roll);
        }

        public void Destroy()
        {
            if (body != null) Object.Destroy(body.gameObject);
            if (character != null) character.Destroy();
        }
    }
}
