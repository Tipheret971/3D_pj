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
        [Tooltip("보스 그로기 동안 재생(선택, 없으면 대기 동작). 클립이 반복 설정이면 그로기 동안 반복한다")] public AnimationClip groggy;
        [Header("돌진(선택): OnChargeStart~OnChargeEnd 동안 charge를 반복하고, 끝나면 recoil(충돌 경직)을 튼다")]
        public AnimationClip charge;
        [Tooltip("charge 클립 재생 속도 배율")] public float chargePlaySpeed = 1.3f;
        public AnimationClip recoil;
        [Header("떠다니는 적(선택, 마법사): hiddenBones를 매 프레임 크기 0으로 줄이고, 모델을 띄워 위아래로 천천히 출렁인다")]
        [Tooltip("애니메이션 뒤에 크기를 0으로 줄일 뼈(자식까지 사라진다). 마법사는 종아리 = 무릎 아래")] public Transform[] hiddenBones = new Transform[0];
        [Tooltip("모델을 띄우는 높이(적 기준 로컬 m)")] public float hoverHeight = 0f;
        [Tooltip("출렁임 진폭(적 기준 로컬 m). 0이면 출렁이지 않는다")] public float hoverAmplitude = 0f;
        [Tooltip("출렁임 한 주기(초)")] public float hoverPeriod = 2.6f;
        Vector3 basePosition;
        float hoverWeight = 1f, hoverPhase;
        [Header("날갯짓(선택, 드래곤 05 12.6): flapping 동안 날개 팔 뼈를 옆으로 곧게 펴고 위아래로 흔든다")]
        [Tooltip("왼쪽 날개 뼈: 위팔, 아래팔, 손 순서")] public Transform[] wingBonesLeft = new Transform[0];
        [Tooltip("오른쪽 날개 뼈: 위팔, 아래팔, 손 순서")] public Transform[] wingBonesRight = new Transform[0];
        [Tooltip("위팔을 몸 앞뒤 축으로 위아래로 흔드는 각도(°)")] public float flapAmplitude = 35f;
        [Tooltip("날갯짓 한 번(초)")] public float flapPeriod = 0.7f;
        [Tooltip("날개 중심을 이만큼(°) 위로 든다")] public float flapBias = 10f;
        [System.NonSerialized] public bool flapping;
        float flapWeight;
        [Tooltip("move 클립이 원래 속도로 재생될 때의 이동 속도(m/s). 실제 속도에 맞춰 재생 속도를 바꾼다")] public float moveClipSpeed = 4.5f;
        [Tooltip("moveBack/Left/Right 클립이 원래 속도로 재생될 때의 이동 속도(m/s). 걷기 동작이라 달리기보다 느리다")] public float moveDirClipSpeed = 2f;
        [Tooltip("이 속도(m/s)보다 빠르면 이동 클립")] public float moveThreshold = 0.3f;
        public float fadeTime = 0.12f;
        [Header("몸 방향 고정: VARCO 동작은 몸 전체가 옆으로 돌아가 있거나(달리기) 크게 도는(공격) 경우가 있어,")]
        [Header("매 프레임 골반(Hips)이 대기 동작과 같은 방향을 보도록 모델을 반대로 돌린다. 씬 빌더가 채운다")]
        public Transform hips;
        [Tooltip("머리 뼈. 엘리트 머리 위 HP 바 높이 기준(05 11장). 씬 빌더가 채운다")] public Transform head;
        [Tooltip("대기 동작 첫 프레임에서 모델 기준 골반 회전")] public Quaternion idleHipsRelative = Quaternion.identity;
        [Tooltip("공격 중에도 골반을 정면에 고정한다. 몸을 옆으로 틀고 쏘는 활 쏘기처럼 클립의 앞쪽을 겨누는 동작은 끈다")]
        public bool attackLocksHips = true;
        [Tooltip("모델 방향 고정 보정(도, 위에서 볼 때 + = 시계방향). 대기 자세가 정면에서 살짝 틀어진 모델에 쓴다")] public float yawOffset;

        /// <summary>공격이 여러 가지인 적의 추가 공격 동작. SelectAttack(1)이 extraAttacks[0]이다(0은 기본 attack).</summary>
        [System.Serializable]
        public class AttackVariant
        {
            public AnimationClip clip;
            public float startTime;
            public float hitTime = 0.5f;
            public float followThrough = 0.6f;
            public bool locksHips = true;
        }
        public AttackVariant[] extraAttacks = new AttackVariant[0];
        int selectedAttack;                  // 다음 OnTelegraph에 쓸 공격(0 = attack, -1 = 공격 동작 없음)
        AnimationClip activeAttack;          // 지금 재생 중인 공격 클립
        bool activeAttackLocksHips = true;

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
            basePosition = transform.localPosition;
            hoverPhase = Random.value * Mathf.PI * 2f;   // 여럿이 같이 출렁이지 않게
            Play(idle, true, 1f, 0f);
        }

        /// <summary>hiddenBones를 크기 0으로 줄인다(애니메이션이 뼈를 움직인 뒤 호출). 미리보기도 쓴다.</summary>
        public void ApplyHiddenBones()
        {
            foreach (var b in hiddenBones)
                if (b != null) b.localScale = Vector3.one * 0.001f;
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

        /// <summary>지금 재생 중인 클립(섞이는 중이면 새로 들어온 쪽). 손에 든 소품 방향을 동작별로 맞출 때 쓴다(장검 기사).</summary>
        public AnimationClip CurrentClip => currentClip;
        /// <summary>대기나 이동 동작 중인가</summary>
        public bool IsIdleOrMoving => currentClip != null && (currentClip == idle || IsMoveClip(currentClip));

        // 애니메이션이 뼈를 움직인 뒤(LateUpdate) 골반 방향을 보고 모델을 돌린다.
        // 경직·사망 동작은 몸이 눕거나 크게 젖혀져 방향이 튀므로 매 프레임 고정하지 않는다.
        // 대신 섞기가 끝난 첫 프레임(아직 서 있는 자세)에서 한 번만 방향을 잡고 끝까지 유지한다.
        // 직전 각도를 그대로 쓰면 이동 동작의 보정 각도(투척병 약 86°)가 남아 옆으로 돌아간다(플레이테스트).
        void LateUpdate()
        {
            ApplyHiddenBones();
            ApplyWingFlap();
            if (hoverHeight != 0f || hoverAmplitude != 0f)
            {
                // 죽으면 천천히 바닥으로 내려온다
                hoverWeight = Mathf.MoveTowards(hoverWeight, dead ? 0f : 1f, 1.5f * Time.deltaTime);
                float bob = Mathf.Sin(Time.time * Mathf.PI * 2f / Mathf.Max(0.1f, hoverPeriod) + hoverPhase) * hoverAmplitude;
                transform.localPosition = basePosition + Vector3.up * ((hoverHeight + bob) * hoverWeight);
            }
            if (hips == null) return;
            if (captureYaw)
            {
                if (!hasPrevious)
                {
                    float hy = BodyYaw(transform, hips, idleHipsRelative, out bool ok);
                    if (ok) yaw = -hy;
                    captureYaw = false;
                }
                transform.localRotation = Quaternion.Euler(0f, yaw + yawOffset, 0f) * baseRotation;
                return;
            }
            bool isAttack = currentClip != null && currentClip == activeAttack;
            bool locks = currentClip == idle || IsMoveClip(currentClip) || (currentClip != null && currentClip == charge) || (isAttack && activeAttackLocksHips);
            if (isAttack && !activeAttackLocksHips) yaw = Mathf.MoveTowardsAngle(yaw, 0f, 720f * Time.deltaTime);   // 클립 그대로(앞쪽을 겨눔)
            else if (locks)
            {
                float y = BodyYaw(transform, hips, idleHipsRelative, out bool valid);
                if (valid) yaw = -y;
            }
            transform.localRotation = Quaternion.Euler(0f, yaw + yawOffset, 0f) * baseRotation;
        }

        /// <summary>날갯짓: 애니메이션 뒤에 날개 뼈를 편 자세로 덮어쓰고 위팔을 위아래로 돌린다(드래곤 비행).</summary>
        void ApplyWingFlap()
        {
            if (wingBonesLeft.Length == 0 && wingBonesRight.Length == 0) return;
            flapWeight = Mathf.MoveTowards(flapWeight, flapping && !dead ? 1f : 0f, 4f * Time.deltaTime);
            if (flapWeight <= 0f) return;
            ApplyWingPose(Time.time, root.forward);
        }

        /// <summary>날갯짓 자세를 시각 time에 맞춰 적용한다. 미리보기는 flapWeight를 1로 두고 직접 부른다.</summary>
        public void ApplyWingPose(float time, Vector3 forward, bool full = false)
        {
            if (full) flapWeight = 1f;
            float a = Mathf.Sin(time * Mathf.PI * 2f / Mathf.Max(0.1f, flapPeriod)) * flapAmplitude + flapBias;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            // 앞뒤 축으로 +각도면 오른쪽(+x)이 위로, 왼쪽(-x)은 아래로 간다
            ApplyWing(wingBonesLeft, Quaternion.AngleAxis(-a, forward) * -right);
            ApplyWing(wingBonesRight, Quaternion.AngleAxis(a, forward) * right);
        }

        /// <summary>위팔·아래팔·손을 차례로 dir 방향으로 곧게 편다(FBX 기본 자세는 아래팔이 접혀 있어 바인드 자세를 쓰지 않는다).</summary>
        void ApplyWing(Transform[] bones, Vector3 dir)
        {
            for (int i = 0; i < bones.Length; i++)
            {
                Transform b = bones[i];
                if (b == null) continue;
                Transform next = i + 1 < bones.Length ? bones[i + 1] : (b.childCount > 0 ? b.GetChild(0) : null);
                if (next == null) continue;
                Vector3 cur = next.position - b.position;
                if (cur.sqrMagnitude < 1e-6f) continue;
                Quaternion target = Quaternion.FromToRotation(cur, dir) * b.rotation;
                b.rotation = Quaternion.Slerp(b.rotation, target, flapWeight);
            }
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

        /// <summary>다음 예고에 쓸 공격 동작을 고른다. 0 = attack, 1부터 extraAttacks, -1 = 공격 동작 없이 대기/이동 동작 그대로.</summary>
        public void SelectAttack(int index) => selectedAttack = index;

        /// <summary>공격 예고가 시작됐다. windup초 뒤(적의 시계 기준)에 타격 프레임이 오도록 공격 클립을 튼다.</summary>
        public void OnTelegraph(float windup)
        {
            int index = selectedAttack;
            selectedAttack = 0;
            if (dead || index < 0) return;
            AnimationClip clip = attack;
            float startTime = attackStartTime, hitTime = attackHitTime, follow = attackFollowThrough;
            bool locksHips = attackLocksHips;
            if (index > 0 && index <= extraAttacks.Length && extraAttacks[index - 1].clip != null)
            {
                var v = extraAttacks[index - 1];
                clip = v.clip; startTime = v.startTime; hitTime = v.hitTime; follow = v.followThrough; locksHips = v.locksHips;
            }
            if (clip == null) return;
            float start = Mathf.Clamp(startTime, 0f, clip.length);
            float hit = Mathf.Clamp(hitTime, start + 0.05f, clip.length);
            float speed = (hit - start) / Mathf.Max(0.05f, windup);
            activeAttack = clip;
            activeAttackLocksHips = locksHips;
            Play(clip, false, speed * Enemy.TimeScale, 0.1f);
            current.SetTime(start);
            // 타격 뒤 동작은 원래 속도로 followThrough초만 보여 준다(긴 클립은 중간에 끊는다)
            lockUntil = Time.time + windup / Mathf.Max(0.05f, Enemy.TimeScale) + Mathf.Min(clip.length - hit, follow);
        }

        /// <summary>타격 순간. 남은 동작을 원래 속도로 재생한다.</summary>
        public void OnStrike()
        {
            if (dead || currentClip != activeAttack || activeAttack == null || !hasCurrent) return;
            current.SetSpeed(Enemy.TimeScale);
        }

        /// <summary>돌진 시작: OnChargeEnd까지 charge 동작을 반복한다.</summary>
        public void OnChargeStart()
        {
            if (dead || charge == null) return;
            Play(charge, true, chargePlaySpeed * Enemy.TimeScale, 0.08f);
            lockUntil = float.MaxValue;
        }

        /// <summary>돌진 끝. withRecoil이면 recoil 동작을 seconds초 동안 보여 주고, 아니면 바로 대기/이동으로 돌아간다.</summary>
        public void OnChargeEnd(bool withRecoil, float seconds)
        {
            if (dead || currentClip != charge) return;
            lockUntil = 0f;
            if (withRecoil) PlayRecoil(seconds);
        }

        /// <summary>어지러움·휘청임(recoil) 동작을 seconds초 동안 보여 준다 (40층 쌍검 기사 회오리 직후 등).</summary>
        public void PlayRecoil(float seconds)
        {
            if (dead || recoil == null) return;
            Play(recoil, false, Enemy.TimeScale, 0.06f);
            captureYaw = true;
            lockUntil = Time.time + Mathf.Min(seconds, recoil.length);
        }

        /// <summary>
        /// 예고 없이 즉시 타격하거나 전환 중 고정 자세로 이어지는 패턴에서 공격 클립의 타격 시점부터 여운을 재생한다.
        /// clipWindow > 0이면 hit~hit+clipWindow 구간을 seconds(적 시계 기준) 동안 늘려 재생한다(40층 페이즈 전환 검무).
        /// </summary>
        public void PlayStrikeFollowThrough(int index, float seconds, float clipWindow = -1f)
        {
            if (dead || index < 0) return;
            AnimationClip clip = attack;
            float hitTime = attackHitTime;
            bool locksHips = attackLocksHips;
            if (index > 0 && index <= extraAttacks.Length && extraAttacks[index - 1].clip != null)
            {
                var v = extraAttacks[index - 1];
                clip = v.clip; hitTime = v.hitTime; locksHips = v.locksHips;
            }
            if (clip == null) return;
            float hit = Mathf.Clamp(hitTime, 0f, Mathf.Max(0f, clip.length - 0.05f));
            float avail = Mathf.Max(0.05f, clip.length - hit);
            float ts = Mathf.Max(0.05f, Enemy.TimeScale);
            float speed;
            float lockSeconds;
            if (clipWindow > 0f)
            {
                float span = Mathf.Min(avail, clipWindow);
                speed = (span / Mathf.Max(0.05f, seconds)) * Enemy.TimeScale;
                lockSeconds = seconds / ts;
            }
            else
            {
                speed = Enemy.TimeScale;
                lockSeconds = Mathf.Min(avail, seconds) / ts;
            }
            activeAttack = clip;
            activeAttackLocksHips = locksHips;
            Play(clip, false, speed, 0.04f);
            current.SetTime(hit);
            lockUntil = Time.time + lockSeconds;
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

        /// <summary>보스 그로기 동작을 seconds초(실제 시간) 동안 튼다. groggy 클립이 없으면 아무것도 안 한다.</summary>
        public void OnGroggy(float seconds)
        {
            if (dead || groggy == null) return;
            Play(groggy, groggy.isLooping, 1f, 0.1f);
            captureYaw = true;
            lockUntil = Time.time + seconds;
        }

        /// <summary>그로기가 일찍 끝났다(페이즈 전환 등). 그로기 동작 중일 때만 풀어 준다.</summary>
        public void OnGroggyEnd()
        {
            if (groggy != null && currentClip == groggy) lockUntil = 0f;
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
            hoverWeight = 1f;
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
