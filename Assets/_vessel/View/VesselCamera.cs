namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Content;

    /// <summary>
    /// 카메라 (기획서 12.5): 캐릭터를 0.1초 부드럽게 따라감, 맵 가장자리에서 멈춤, 세로 17칸.
    /// 화면이 16:9보다 넓으면 좌우만 더 보임(12.9).
    /// </summary>
    public sealed class VesselCamera
    {
        const float SmoothTime = 0.1f;
        readonly Camera cam;
        Vector3 velocity;

        public VesselCamera(Camera camera)
        {
            cam = camera;
            cam.orthographic = true;
            cam.orthographicSize = Balance.ViewHalfHeight;
        }

        public Camera Camera { get { return cam; } }

        public void Snap(Vector3 target)
        {
            velocity = Vector3.zero;
            cam.transform.position = Clamp(target);
        }

        public void Follow(Vector3 target, float deltaTime)
        {
            Vector3 goal = Clamp(target);
            Vector3 pos = Vector3.SmoothDamp(cam.transform.position, goal, ref velocity, SmoothTime, Mathf.Infinity, deltaTime);
            pos.z = goal.z;
            cam.transform.position = pos;
        }

        Vector3 Clamp(Vector3 target)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float size = Balance.MapSize;
            float x = halfW * 2f >= size ? size * 0.5f : Mathf.Clamp(target.x, halfW, size - halfW);
            float y = halfH * 2f >= size ? size * 0.5f : Mathf.Clamp(target.y, halfH, size - halfH);
            return new Vector3(x, y, -10f);
        }
    }
}
