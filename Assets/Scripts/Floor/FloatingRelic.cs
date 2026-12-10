using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 5구역(41~50층 심연의 성소) 오벨리스크 상단의 반투명 성물을 위아래로 부드럽게 오르내리며 천천히 회전시킨다.
    /// </summary>
    public class FloatingRelic : MonoBehaviour
    {
        public float bobAmplitude = 0.14f;
        public float bobPeriod = 3.2f;
        public float rotateSpeedY = 28f;

        Vector3 baseLocalPos;
        float phase;

        void Start()
        {
            baseLocalPos = transform.localPosition;
            phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            float bob = Mathf.Sin(Time.time * (Mathf.PI * 2f / Mathf.Max(0.2f, bobPeriod)) + phase) * bobAmplitude;
            transform.localPosition = baseLocalPos + Vector3.up * bob;
            transform.Rotate(0f, rotateSpeedY * Time.deltaTime, 0f, Space.Self);
        }
    }
}
