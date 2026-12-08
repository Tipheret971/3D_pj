using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 외형만 한 축으로 계속 돌린다(골렘이 던진 돌이 굴러가는 모습). 시간 감속(Enemy.TimeScale)을 따른다.
    /// 판정은 부모(Projectile)가 하므로 이 컴포넌트는 보이는 것만 바꾼다.
    /// </summary>
    public class SpinVisual : MonoBehaviour
    {
        public float degreesPerSecond = 360f;
        public Vector3 axis = Vector3.right;   // 부모 기준 +X: 진행 방향(+Z)으로 앞으로 구른다

        void Update()
        {
            float angle = degreesPerSecond * Time.deltaTime * Enemy.TimeScale;
            transform.localRotation = Quaternion.AngleAxis(angle, axis) * transform.localRotation;   // 축은 부모 기준
        }
    }
}
