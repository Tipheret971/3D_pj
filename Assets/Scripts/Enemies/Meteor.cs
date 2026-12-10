using System.Collections.Generic;
using UnityEngine;

namespace TowerClimb
{
    /// <summary>
    /// 25층 마법사 보스의 메테오 (04 8.3, 7.12). 바닥에 원이 표시되고 안쪽 원이 차오르는 동안 하늘에서 구체가 떨어진다.
    /// 차오르면 터진다. 원 안, 바닥에서 hitHeight 아래의 플레이어가 맞는다. 패링·대시 무적으로 피할 수 없다(범위 밖으로 나가야 한다).
    /// </summary>
    public class Meteor : MonoBehaviour
    {
        static readonly List<Meteor> Active = new List<Meteor>();

        float radius, delay, elapsed, hitHeight, knockback;
        bool dodgeable;   // true면 대시 무적으로 피한다 (35층 드래곤 화염구)
        bool darkFlame;   // true면 50층 보라 흑염, false면 25층·35층 화염/불똥
        int damage;
        bool exploded;
        Transform fill, rock;
        Renderer fillRenderer;
        const float DropHeight = 16.5f;

        public static void DestroyAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
                if (Active[i] != null) Destroy(Active[i].gameObject);
            Active.Clear();
        }

        public static Meteor Spawn(Vector3 groundPoint, float radius, float delay, int damage, float hitHeight, float knockback,
                                   Material zoneMat, Material rockMat, bool dodgeable = false, GameObject rockVisual = null, bool darkFlame = false, bool flameOrb = false)
        {
            var root = new GameObject("Meteor");
            root.transform.position = groundPoint;
            var m = root.AddComponent<Meteor>();
            m.radius = radius;
            m.delay = Mathf.Max(0.05f, delay);
            m.damage = damage;
            m.hitHeight = hitHeight;
            m.knockback = knockback;
            m.dodgeable = dodgeable;
            m.darkFlame = darkFlame;

            // 장판 색은 AttackPalette(대시로 피하면 빨강, 못 피하면 보라). 떨어지는 바위로 터질 때를 알 수 있어 안쪽 차오르는 원은 없다
            // (사용자 결정 2026-12-09, 05 12.9). 안쪽 원판은 터지는 순간의 번쩍임에만 쓴다
            AoeZone.MakeDisc(root.transform, "Ring", 0.02f, radius * 2f, zoneMat, AttackPalette.Zone(!dodgeable));
            m.fillRenderer = AoeZone.MakeDisc(root.transform, "Burst", 0.03f, radius * 2f, zoneMat, AttackPalette.Burst(!dodgeable));
            m.fillRenderer.enabled = false;
            m.fill = m.fillRenderer.transform;

            float size = Mathf.Clamp(radius * 0.5f, 0.6f, 4f);
            GameObject rock;
            if (flameOrb)
            {
                rock = new GameObject("FlameOrb");
                rock.transform.SetParent(root.transform, false);
                rock.transform.localPosition = Vector3.up * DropHeight;
                m.rock = rock.transform;
                EnemyVfx.AttachFlameOrb(rock.transform, size);
            }
            else
            {
                if (rockVisual != null)
                {
                    // 3D 외형(가장 긴 변 1 m 프리팹)을 무작위 방향으로 붙이고 떨어지는 동안 천천히 굴린다 (05 12.6)
                    rock = new GameObject("Rock");
                    rock.transform.SetParent(root.transform, false);
                    var visual = Instantiate(rockVisual, rock.transform);
                    visual.transform.localRotation = Random.rotation;
                    var spin = visual.AddComponent<SpinVisual>();
                    spin.degreesPerSecond = 90f;
                    spin.axis = Random.onUnitSphere;
                }
                else
                {
                    rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    rock.name = "Rock";
                    Destroy(rock.GetComponent<Collider>());
                    rock.transform.SetParent(root.transform, false);
                    if (rockMat != null) rock.GetComponent<Renderer>().sharedMaterial = rockMat;
                }
                rock.transform.localScale = Vector3.one * size;
                rock.transform.localPosition = Vector3.up * DropHeight;
                m.rock = rock.transform;
                EnemyVfx.AttachMeteorTrail(rock.transform, darkFlame, size);
            }

            Active.Add(m);
            return m;
        }

        void OnDestroy() => Active.Remove(this);

        void Update()
        {
            if (exploded) return;
            elapsed += Time.deltaTime * Enemy.TimeScale;   // 시간 감속 중에는 느리게 떨어진다
            float t = Mathf.Clamp01(elapsed / delay);
            rock.localPosition = Vector3.up * Mathf.Lerp(DropHeight, 0f, t * t);   // 점점 빨리 떨어진다
            if (elapsed >= delay) Explode();
        }

        void Explode()
        {
            exploded = true;
            if (rock != null)
                foreach (var ps in rock.GetComponentsInChildren<ParticleSystem>())
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            fillRenderer.enabled = true;   // 같은 색을 밝게 번쩍인다
            EnemyVfx.SpawnMeteorImpact(transform.position, radius, darkFlame);
            if (!dodgeable) AudioManager.Play("sfx_boss_meteor_fall", 0.95f, 0.04f);
            else AudioManager.PlayExplosion(0.95f);
            Destroy(gameObject, 0.15f);

            var player = FindAnyObjectByType<PlayerHealth>();
            if (player == null) return;
            Vector3 to = player.transform.position - transform.position;
            if (to.y > hitHeight || to.y < -0.5f) return;
            to.y = 0f;
            if (to.magnitude > radius) return;

            player.TakeDamage(new DamageInfo
            {
                amount = damage,
                kind = HitKind.Normal,
                sourcePosition = transform.position,
                knockbackDistance = knockback,
                unparryable = true,
                undodgeable = !dodgeable,
                heavy = true,
            });
        }
    }
}
