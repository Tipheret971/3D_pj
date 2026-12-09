using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 점프로만 피하는 장판의 표시 (05 12.9, 사용자 결정 2026-12-09):
    /// 장판과 같은 크기의 반투명한 면이 연달아 위로 솟아오르며 점점 희미해진다.
    /// 2단 점프로만 피하면 보라, 점프 한 번으로 피하면 빨강.
    /// 처음에는 테두리 고리였으나, 골렘 내려찍기(반지름 30 m)는 테두리가 아레나 끝이라 보이지 않아 면으로 바꿨다.
    /// </summary>
    public class JumpPlanes : MonoBehaviour
    {
        float radius, interval, riseTime, riseHeight, nextSpawn;
        Color color;
        Material material;

        /// <summary>parent(장판 루트, 크기 1) 아래에 붙인다. doubleJump면 보라, 아니면 빨강</summary>
        public static JumpPlanes Attach(Transform parent, float radius, bool doubleJump, Material mat)
        {
            var go = new GameObject("JumpPlanes");
            go.transform.SetParent(parent, false);
            var j = go.AddComponent<JumpPlanes>();
            j.radius = radius;
            j.color = AttackPalette.JumpPlane(doubleJump);
            j.material = mat;
            j.interval = 0.35f;
            j.riseTime = 1.0f;
            j.riseHeight = doubleJump ? 3.0f : 1.6f;   // 2단 점프 높이·한 번 점프 높이쯤까지 솟는다(임의)
            return j;
        }

        void Update()
        {
            nextSpawn -= Time.deltaTime;
            if (nextSpawn > 0f) return;
            nextSpawn = interval;
            Renderer r = AoeZone.MakeDisc(transform, "Plane", 0f, radius * 2f, material, color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.gameObject.AddComponent<Rise>().Init(r, color, riseTime, riseHeight);
        }

        class Rise : MonoBehaviour
        {
            Renderer r;
            Color color;
            float time, height, elapsed;
            MaterialPropertyBlock block;

            public void Init(Renderer renderer, Color c, float riseTime, float riseHeight)
            {
                r = renderer; color = c; time = riseTime; height = riseHeight;
                block = new MaterialPropertyBlock();
                Apply(0f);
            }

            void Update()
            {
                elapsed += Time.deltaTime;
                float t = elapsed / time;
                if (t >= 1f) { Destroy(gameObject); return; }
                Apply(t);
            }

            void Apply(float t)
            {
                transform.localPosition = Vector3.up * (0.05f + height * t);
                Color c = color;
                c.a *= 1f - t;   // 올라갈수록 희미하게
                block.SetColor("_BaseColor", c);
                block.SetColor("_Color", c);
                r.SetPropertyBlock(block);
            }
        }
    }
}
