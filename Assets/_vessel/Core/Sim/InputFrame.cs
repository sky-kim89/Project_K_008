using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>한 틱의 입력. Move는 길이 0~1(넘으면 잘림).</summary>
    public struct InputFrame
    {
        public Vec2 Move;
        public bool Dodge;
        public bool Ultimate;

        public InputFrame(Vec2 move, bool dodge = false, bool ultimate = false)
        {
            Move = move;
            Dodge = dodge;
            Ultimate = ultimate;
        }
    }
}
