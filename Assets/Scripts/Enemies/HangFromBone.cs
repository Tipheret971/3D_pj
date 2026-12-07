using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 손에 매단 소품(지휘관 등불, 05 12.6): 매 프레임 손 뼈 위치로 옮기되 손 회전은 따르지 않고 늘 수직으로 매달린다.
    /// 수평 방향은 facing(적 본체)의 앞쪽을 따른다. 씬 빌더(AttachHangingProp)가 붙인다.
    /// </summary>
    public class HangFromBone : MonoBehaviour
    {
        public Transform anchor;
        public Transform facing;
        [Tooltip("몸 바깥쪽(손이 있는 옆)으로 이만큼 띄운다(m). 넓은 소매·로브 속으로 파묻히지 않게")] public float outward = 0.12f;

        void LateUpdate() => Apply();

        /// <summary>손 뼈 위치·적 방향에 맞춘다. 미리보기도 쓴다.</summary>
        public void Apply()
        {
            if (anchor == null) return;
            Vector3 pos = anchor.position;
            if (facing != null && outward != 0f)
            {
                float side = Vector3.Dot(anchor.position - facing.position, facing.right);
                pos += facing.right * (side >= 0f ? outward : -outward);
            }
            transform.position = pos;
            Vector3 f = facing != null ? facing.forward : Vector3.forward;
            f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            transform.rotation = Quaternion.LookRotation(f, Vector3.up);
        }
    }
}
