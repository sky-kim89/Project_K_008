namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Content;

    /// <summary>
    /// 카메라 (기획서 12.5): 캐릭터를 0.1초 부드럽게 따라감, 맵 가장자리에서 멈춤, 세로 17칸.
    /// 화면이 16:9보다 넓으면 좌우만 더 보임(12.9).
    /// 흔들림(M5): 트라우마 방식(누적 → 제곱 세기 → 감쇠) — 원작 Battle/CameraShaker.cs 머리말(10~25행)의 발상을 따르되
    /// 원작 것은 원작 설정(BattleSettingsData.ScreenShake)을 읽어서 여기서 따로 둠. 설정 배율(끔/약/보통)은 VesselGame이 넣음.
    /// 흔들림은 따라가기 위치 위에 얹기만 하고 다음 프레임 따라가기 계산에는 안 섞임(드리프트 없음).
    /// </summary>
    public sealed class VesselCamera
    {
        const float SmoothTime = 0.1f;
        const float Amplitude = 0.5f, Decay = 2.8f, Frequency = 24f;
        readonly Camera cam;
        Vector3 velocity, basePos;
        float trauma, seed;

        /// <summary>설정 배율: 끔 0 · 약 0.5 · 보통 1.</summary>
        public float ShakeScale = 1f;

        /// <summary>흔들기. 0.2 = 가벼운 타격, 0.5 = 큰 폭발. 누적 상한 1.</summary>
        public void Shake(float amount)
        {
            if (ShakeScale <= 0f) return;
            trauma = Mathf.Min(1f, trauma + amount * ShakeScale);
        }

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
            trauma = 0f;
            basePos = Clamp(target);
            cam.transform.position = basePos;
        }

        public void Follow(Vector3 target, float deltaTime)
        {
            Vector3 goal = Clamp(target);
            Vector3 pos = Vector3.SmoothDamp(basePos, goal, ref velocity, SmoothTime, Mathf.Infinity, deltaTime);
            pos.z = goal.z;
            basePos = pos;
            Vector3 offset = Vector3.zero;
            if (trauma > 0f)
            {
                seed += Time.unscaledDeltaTime * Frequency;
                float k = trauma * trauma * Amplitude;
                offset = new Vector3((Mathf.PerlinNoise(seed, 0.3f) - 0.5f) * 2f * k, (Mathf.PerlinNoise(0.7f, seed) - 0.5f) * 2f * k, 0f);
                trauma = Mathf.Max(0f, trauma - Decay * Time.unscaledDeltaTime);
            }
            cam.transform.position = pos + offset;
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
