namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Sim;
    using Vessel.Core.Util;

    /// <summary>
    /// 옛 입력(Input Manager) → InputFrame. 원작과 같은 방식(확인: SoulWorldView.cs HandleInput의
    /// Input.GetAxisRaw("Horizontal"/"Vertical"), ProjectSettings activeInputHandler: 2).
    /// 기본 축이 WASD·방향키·패드 왼쪽 스틱을 다 받음. 구르기 Space / 패드 A(joystick button 0), 필살기 Q / 패드 RB(기획서는 RT — 아래 주석).
    /// 버튼은 프레임 사이에 눌린 것을 다음 틱까지 붙잡아 둠(틱이 안 도는 프레임에 눌러도 안 사라지게).
    /// </summary>
    public sealed class VesselInput
    {
        bool dodgeHeld, ultimateHeld;

        /// <summary>매 프레임 부름.</summary>
        public void Poll()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0)) dodgeHeld = true;
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton5)) ultimateHeld = true; // RT는 축이라 Input Manager에 없음(ProjectSettings 못 고침) → 패드 RB로 대신
        }

        /// <summary>틱 하나에 쓸 입력. 버튼은 한 번 쓰면 비움.</summary>
        public InputFrame Consume()
        {
            var move = new Vec2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (move.LengthSq > 1f) move = move.Normalized;
            if (move.LengthSq < 0.04f) move = Vec2.Zero; // 스틱 데드존
            var frame = new InputFrame(move, dodgeHeld, ultimateHeld);
            dodgeHeld = false;
            ultimateHeld = false;
            return frame;
        }
    }
}
