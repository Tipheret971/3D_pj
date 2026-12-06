using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace TowerClimb
{
    /// <summary>
    /// 적 3D 모델의 애니메이션 재생기(M6). AnimatorController 없이 Playables로 클립 두 개를 섞어 바꾼다.
    /// Enemy가 이벤트(예고 시작, 공격, 경직, 사망)를 알려 주고, 평소에는 이동 속도로 대기/이동 클립을 고른다.
    /// 공격 클립은 예고 시간이 끝나는 순간에 타격 프레임(attackHitTime)이 오도록 재생 속도를 맞춘다.
    /// 판정 타이밍은 코드가 정하고, 애니메이션은 거기에 맞춘다 (04 0.1, 05 12.6).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class EnemyAnimator : MonoBehaviour
    {
        public AnimationClip idle;
        public AnimationClip move;
        [Tooltip("뒤로 물러날 때(없으면 move)")] public AnimationClip moveBack;
        [Tooltip("왼쪽으로 게걸음(없으면 move)")] public AnimationClip moveLeft;
        [Tooltip("오른쪽으로 게걸음(없으면 move)")] public AnimationClip moveRight;
        public AnimationClip attack;
        [Tooltip("attack 클립에서 재생을 시작하는 시점(초). 긴 클립의 일부 구간만 쓸 때")] public float attackStartTime = 0f;
        [Tooltip("attack 클립 안에서 타격이 들어가는 시점(초, 원래 속도 기준)")] public float attackHitTime = 0.5f;
        [Tooltip("타격 뒤 공격 동작을 이어서 보여 주는 시간(초). 그 뒤에는 대기/이동 동작으로 돌아간다")] public float attackFollowThrough = 0.6f;
        public AnimationClip hitLight;
        public AnimationClip hitStrong;
        public AnimationClip death;
        [Tooltip("move 클립이 원래 속도로 재생될 때의 이동 속도(m/s). 실제 속도에 맞춰 재생 속도를 바꾼다")] public float moveClipSpeed = 4.5f;
        [Tooltip("moveBack/Left/Right 클립이 원래 속도로 재생될 때의 이동 속도(m/s). 걷기 동작이라 달리기보다 느리다")] public float moveDirClipSpeed = 2f;
        [Tooltip("이 속도(m/s)보다 빠르면 이동 클립")] public float moveThreshold = 0.3f;
        public float fadeTime = 0.12f;
        [Header("몸 방향 고정: VARCO 동작은 몸 전체가 옆으로 돌아가 있거나(달리기) 크게 도는(공격) 경우가 있어,")]
        [Header("매 프레임 골반(Hips)이 대기 동작과 같은 방향을 보도록 모델을 반대로 돌린다. 씬 빌더가 채운다")]
        public Transform hips;
        [Tooltip("대기 동작 첫 프레임에서 모델 기준 골반 회전")] public Quaternion idleHipsRelative = Quaternion.identity;
        [Tooltip("공격 중에도 골반을 정면에 고정한다. 몸을 옆으로 틀고 쏘는 활 쏘기처럼 클립의 앞쪽을 겨누는 동작은 끈다")]
        public bool attackLocksHips = true;

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable current, previous;
        AnimationClip currentClip;
        bool hasCurrent, hasPrevious;
        float fadeElapsed, fadeDuration;
        bool currentLoops;
        float lockUntil;      // 이 시간까지는 대기/이동으로 돌아가지 않는다(공격·피격 동작 재생 중)
        bool dead;
        Vector3 lastPos;
        float speedSmoothed;
        Vector3 localVelSmoothed;   // 적 기준(앞 = +z) 이동 방향
        Transform root;
        Quaternion baseRotation;
        float yaw;
        bool captureYaw;      // 경직·사망 동작이 섞여 들어오면 그 동작의 첫 자세로 방향을 한 번 잡는다

        void Awake()
        {
            root = transform.parent != null ? transform.parent : transform;
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            graph = PlayableGraph.Create(name + "_Anim");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            var output = AnimationPlayableOutput.Create(graph, "Anim", animator);
            output.SetSourcePlayable(mixer);
            graph.Play();
            lastPos = root.position;
            baseRotation = transform.localRotation;
            Play(idle, true, 1f, 0f);
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt > 0f)
            {
                Vector3 d = root.position - lastPos;
                d.y = 0f;
                float a = 1f - Mathf.Exp(-12f * dt);
                speedSmoothed = Mathf.Lerp(speedSmoothed, d.magnitude / dt, a);
                localVelSmoothed = Vector3.Lerp(localVelSmoothed, root.InverseTransformDirection(d / dt), a);
            }
            lastPos = root.position;

            // 섞기
            if (hasPrevious)
            {
                fadeElapsed += dt;
                float w = fadeDuration <= 0f ? 1f : Mathf.Clamp01(fadeElapsed / fadeDuration);
                mixer.SetInputWeight(0, w);
                mixer.SetInputWeight(1, 1f - w);
                if (w >= 1f) DropPrevious();
            }

            if (dead || Time.time < lockUntil) return;

            bool moving = speedSmoothed > moveThreshold && move != null;
            AnimationClip want = moving ? MoveClip() : idle;
            if (want != currentClip || !currentLoops) Play(want, true, 1f, fadeTime);
            float clipSpeed = currentClip == move ? moveClipSpeed : moveDirClipSpeed;
            if (moving && clipSpeed > 0f)
                current.SetSpeed(Mathf.Clamp(speedSmoothed / clipSpeed, 0.5f, 2f) * Enemy.TimeScale);
            else if (hasCurrent)
                current.SetSpeed(Enemy.TimeScale);
        }

        // 이동 방향(적 기준)에 맞는 이동 동작. 앞 성분이 크면 move, 뒤면 moveBack, 옆이면 moveLeft/Right
        AnimationClip MoveClip()
        {
            Vector3 v = localVelSmoothed;
            AnimationClip c;
            if (Mathf.Abs(v.x) > Mathf.Abs(v.z)) c = v.x < 0f ? moveLeft : moveRight;
            else c = v.z < 0f ? moveBack : move;
            if (c == null) c = move;
            // 같은 축에서 방향이 바뀌는 순간 깜빡이지 않도록, 지금 이동 동작이면 우세 축이 확실할 때만 바꾼다
            if (IsMoveClip(currentClip) && currentClip != c && Mathf.Abs(Mathf.Abs(v.x) - Mathf.Abs(v.z)) < 0.3f) return currentClip;
            return c;
        }

        bool IsMoveClip(AnimationClip c) => c != null && (c == move || c == moveBack || c == moveLeft || c == moveRight);

        // 애니메이션이 뼈를 움직인 뒤(LateUpdate) 골반 방향을 보고 모델을 돌린다.
        // 경직·사망 동작은 몸이 눕거나 크게 젖혀져 방향이 튀므로 매 프레임 고정하지 않는다.
        // 대신 섞기가 끝난 첫 프레임(아직 서 있는 자세)에서 한 번만 방향을 잡고 끝까지 유지한다.
        // 직전 각도를 그대로 쓰면 이동 동작의 보정 각도(투척병 약 86°)가 남아 옆으로 돌아간다(플레이테스트).
        void LateUpdate()
        {
            if (hips == null) return;
            if (captureYaw)
            {
                if (!hasPrevious)
                {
                    float hy = BodyYaw(transform, hips, idleHipsRelative, out bool ok);
                    if (ok) yaw = -hy;
                    captureYaw = false;
                }
                transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * baseRotation;
                return;
            }
            bool locks = currentClip == idle || IsMoveClip(currentClip) || (currentClip == attack && attackLocksHips);
            if (currentClip == attack && !attackLocksHips) yaw = Mathf.MoveTowardsAngle(yaw, 0f, 720f * Time.deltaTime);   // 클립 그대로(앞쪽을 겨눔)
            else if (locks)
            {
                float y = BodyYaw(transform, hips, idleHipsRelative, out bool valid);
                if (valid) yaw = -y;
            }
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * baseRotation;
        }

        /// <summary>
        /// 골반이 대기 동작보다 수평으로 몇 도 돌아가 있는지(모델 기준이라 모델을 돌려도 값이 같다).
        /// 골반이 거의 수직으로 누우면 valid = false.
        /// </summary>
        public static float BodyYaw(Transform model, Transform hips, Quaternion idleHipsRelative, out bool valid)
        {
            Quaternion rel = Quaternion.Inverse(model.rotation) * hips.rotation;
            Vector3 f = rel * Quaternion.Inverse(idleHipsRelative) * Vector3.forward;
            f.y = 0f;
            valid = f.sqrMagnitude > 0.25f;
            return valid ? Vector3.SignedAngle(Vector3.forward, f, Vector3.up) : 0f;
        }

        /// <summary>공격 예고가 시작됐다. windup초 뒤(적의 시계 기준)에 타격 프레임이 오도록 공격 클립을 튼다.</summary>
        public void OnTelegraph(float windup)
        {
            if (dead || attack == null) return;
            float start = Mathf.Clamp(attackStartTime, 0f, attack.length);
            float hit = Mathf.Clamp(attackHitTime, start + 0.05f, attack.length);
            float speed = (hit - start) / Mathf.Max(0.05f, windup);
            Play(attack, false, speed * Enemy.TimeScale, 0.1f);
            current.SetTime(start);
            // 타격 뒤 동작은 원래 속도로 attackFollowThrough초만 보여 준다(긴 클립은 중간에 끊는다)
            lockUntil = Time.time + windup / Mathf.Max(0.05f, Enemy.TimeScale) + Mathf.Min(attack.length - hit, attackFollowThrough);
        }

        /// <summary>타격 순간. 남은 동작을 원래 속도로 재생한다.</summary>
        public void OnStrike()
        {
            if (dead || currentClip != attack || !hasCurrent) return;
            current.SetSpeed(Enemy.TimeScale);
        }

        /// <summary>예고가 끊겼다(경직 등).</summary>
        public void OnInterrupted() => lockUntil = 0f;

        public void OnStagger(bool strong, float seconds)
        {
            if (dead) return;
            AnimationClip clip = strong && hitStrong != null ? hitStrong : hitLight;
            if (clip == null) return;
            Play(clip, false, 1f, 0.04f);
            captureYaw = true;
            lockUntil = Time.time + Mathf.Max(seconds, Mathf.Min(clip.length, seconds + 0.25f));
        }

        /// <summary>사망 동작을 튼다. 재생 길이(초)를 돌려준다.</summary>
        public float OnDeath()
        {
            dead = true;
            if (death == null) return 0f;
            Play(death, false, 1f, 0.06f);
            captureYaw = true;
            return death.length;
        }

        public void OnRespawn()
        {
            dead = false;
            lockUntil = 0f;
            Play(idle, true, 1f, 0f);
        }

        void Play(AnimationClip clip, bool loop, float speed, float fade)
        {
            if (clip == null) return;
            captureYaw = false;
            if (hasPrevious) DropPrevious();

            if (hasCurrent)
            {
                graph.Disconnect(mixer, 0);
                previous = current;
                hasPrevious = fade > 0f;
                if (hasPrevious) graph.Connect(previous, 0, mixer, 1);
                else previous.Destroy();
            }

            current = AnimationClipPlayable.Create(graph, clip);
            current.SetApplyFootIK(false);
            current.SetSpeed(speed);
            current.SetTime(0);
            if (!loop) current.SetDuration(clip.length);
            graph.Connect(current, 0, mixer, 0);
            hasCurrent = true;
            currentClip = clip;
            currentLoops = loop;
            fadeElapsed = 0f;
            fadeDuration = fade;
            mixer.SetInputWeight(0, hasPrevious ? 0f : 1f);
            mixer.SetInputWeight(1, hasPrevious ? 1f : 0f);
        }

        void DropPrevious()
        {
            graph.Disconnect(mixer, 1);
            previous.Destroy();
            hasPrevious = false;
            mixer.SetInputWeight(0, 1f);
            mixer.SetInputWeight(1, 0f);
        }
    }
}
