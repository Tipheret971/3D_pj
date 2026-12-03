using UnityEngine;

namespace TowerClimb
{
    /// <summary>카메라 자식 오브젝트에 붙여 타격 때 화면을 흔든다. 시점 회전(pivot)과 겹치지 않도록 localRotation만 건드린다.</summary>
    public class CameraShake : MonoBehaviour
    {
        float amplitude;
        float duration = 0.18f;
        float startTime = -999f;

        public void Shake(float degrees, float time = 0.18f)
        {
            if (degrees <= 0f) return;
            float t = (Time.time - startTime) / duration;
            float remaining = t >= 1f ? 0f : amplitude * (1f - t) * (1f - t);
            if (degrees < remaining) return;
            amplitude = degrees;
            duration = time;
            startTime = Time.time;
        }

        void LateUpdate()
        {
            float t = (Time.time - startTime) / duration;
            if (t >= 1f)
            {
                transform.localRotation = Quaternion.identity;
                return;
            }

            float a = amplitude * (1f - t) * (1f - t);
            float n = Time.time * 45f;
            float pitch = (Mathf.PerlinNoise(n, 0.1f) - 0.5f) * 2f * a;
            float yaw = (Mathf.PerlinNoise(0.1f, n) - 0.5f) * 2f * a;
            float roll = (Mathf.PerlinNoise(n, n) - 0.5f) * 2f * a;
            transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
        }
    }
}
