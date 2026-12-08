using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 45층 라이프코어 외형 움직임 (04 0.1, 05 12.6, 사용자 결정 2026-12-09). 씬 빌더(AttachLifeCoreModel)가 Model에 붙인다.
    /// - pivot: 꼭짓점이 위·아래를 향하게 세운 결정과 붉은 정육면체를 담는다. 세로축으로 천천히 돌고 위아래로 흔들린다.
    /// - redCube: 결정과 겹친 붉은 반투명 정육면체 하나. stepInterval(1초)마다 세 축(정육면체 자신의 x·y·z) 중 하나를 무작위로 골라
    ///   stepDuration(0.8초) 동안 stepAngle(90°, 방향도 무작위)만큼 돌린다. 밝기는 천천히 밝아졌다 어두워진다.
    /// 붉은 정육면체 색은 MaterialPropertyBlock이라 Enemy의 피격·예고 색칠(재질 값)보다 앞선다.
    /// </summary>
    public class LifeCoreVisual : MonoBehaviour
    {
        public Transform pivot;
        public Transform redCube;

        [Header("결정 회전·흔들림")]
        [Tooltip("세로축 회전 속도(°/초)")] public float spinSpeed = 12f;
        [Tooltip("위아래 흔들림 폭(로컬, 보스 크기 배율이 곱해진다)")] public float bobHeight = 0.08f;
        [Tooltip("위아래 흔들림 주기(초)")] public float bobPeriod = 3.2f;

        [Header("붉은 정육면체")]
        [Tooltip("축을 새로 고르는 간격(초)")] public float stepInterval = 1f;
        [Tooltip("한 번 도는 시간(초)")] public float stepDuration = 0.8f;
        [Tooltip("한 번에 도는 각도(°)")] public float stepAngle = 90f;
        [Tooltip("밝기 맥동 주기(초)")] public float pulsePeriod = 2.4f;
        [Range(0f, 1f)] public float minAlpha = 0.05f;
        [Range(0f, 1f)] public float maxAlpha = 0.25f;
        public Color color = new Color(1f, 0.12f, 0.1f);

        Vector3 pivotBase;
        bool hasBase;
        float stepTimer, stepElapsed = -1f;
        Quaternion stepFrom, stepTo;
        Renderer cubeRenderer;
        MaterialPropertyBlock block;
        float time;

        static readonly Vector3[] Axes = { Vector3.right, Vector3.up, Vector3.forward };

        void Awake() => Init();

        void Init()
        {
            if (pivot != null && !hasBase) { pivotBase = pivot.localPosition; hasBase = true; }
            if (redCube != null && cubeRenderer == null) cubeRenderer = redCube.GetComponent<Renderer>();
            if (block == null) block = new MaterialPropertyBlock();
        }

        void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>dt만큼 진행한다. 미리보기는 ResetMotion 뒤 작은 dt로 여러 번 불러 시각을 맞춘다.</summary>
        public void Tick(float dt)
        {
            Init();
            time += dt;

            if (pivot != null)
            {
                pivot.localPosition = pivotBase + Vector3.up * (bobHeight * Mathf.Sin(time / bobPeriod * Mathf.PI * 2f));
                pivot.localRotation = Quaternion.AngleAxis(spinSpeed * dt, Vector3.up) * pivot.localRotation;
            }
            if (redCube == null) return;

            // 1초마다 축 하나를 골라 0.8초 동안 돌린다
            stepTimer += dt;
            if (stepTimer >= stepInterval)
            {
                stepTimer -= stepInterval;
                if (stepElapsed >= 0f) redCube.localRotation = stepTo;   // 앞 회전이 덜 끝났으면 마무리
                stepFrom = redCube.localRotation;
                float sign = Random.value < 0.5f ? -1f : 1f;
                stepTo = stepFrom * Quaternion.AngleAxis(stepAngle * sign, Axes[Random.Range(0, Axes.Length)]);
                stepElapsed = 0f;
            }
            if (stepElapsed >= 0f)
            {
                stepElapsed += dt;
                float u = Mathf.Clamp01(stepElapsed / stepDuration);
                redCube.localRotation = Quaternion.Slerp(stepFrom, stepTo, Mathf.SmoothStep(0f, 1f, u));
                if (u >= 1f) stepElapsed = -1f;
            }

            if (cubeRenderer != null)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(time / pulsePeriod * Mathf.PI * 2f);
                Color c = color;
                c.a = Mathf.Lerp(minAlpha, maxAlpha, pulse);
                cubeRenderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", c);
                block.SetColor("_Color", c);
                cubeRenderer.SetPropertyBlock(block);
            }
        }

        /// <summary>처음 자세로 되돌린다(미리보기용).</summary>
        public void ResetMotion()
        {
            Init();
            time = 0f;
            stepTimer = 0f;
            stepElapsed = -1f;
            if (pivot != null) { pivot.localPosition = pivotBase; pivot.localRotation = Quaternion.identity; }
            if (redCube != null) redCube.localRotation = Quaternion.identity;
        }
    }
}
