using UnityEngine;
using UnityEngine.AI;
using RobotArena;
using RobotArena.Environment;
using RobotArena.DebugTools;

namespace RobotArena.Enemy
{
    [RequireComponent(typeof(NavMeshAgent), typeof(RobotPerception), typeof(HealthSystem))]
    public class BastionAI : MonoBehaviour, IDebugInfo
    {
        [Header("Referensi")]
        public Transform firePoint;
        public GameObject projectilePrefab;

        [Header("Parameter DDA (Diisi oleh DDAManager)")]
        [Range(0, 1)] public float difficulty = 0.5f;
        public float attackCooldownMultiplier = 1.0f;
        public float coverWeight = 1.4f;
        public float attackWeight = 0.7f;

        [Header("Parameter Tetap (Base)")]
        public float baseAttackCooldown = 0.5f;
        public float damage = 10f;
        public float retreatHPThreshold = 0.3f;
        public float safeDistance = 4f;
        public float memoryDuration = 4f;
        public float decisionInterval = 0.25f;

        [Header("Burst Fire Settings")]
        public int burstCount = 3;
        public float burstInterval = 0.12f;
        public float burstRecovery = 1.2f;

        private enum State { Idle, Alert, Combat, Retreat, Dead }
        private State currentState = State.Idle;

        private NavMeshAgent agent;
        private RobotPerception perception;
        private HealthSystem health;
        private CoverPointManager coverManager;
        private AudioSource audioSource; // <-- tambahan untuk efek suara gun

        private Transform playerTarget;
        private Vector3 lastKnownPlayerPos;
        private float lastSeenTime = -999f;
        private float nextDecisionTime = 0f;
        private float nextAttackTime = 0f;
        private bool hasCoverTarget = false;

        // Burst fire
        private int burstLeft = 0;
        private float nextBurstShotTime = 0f;
        private float baseMaxHP;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            perception = GetComponent<RobotPerception>();
            health = GetComponent<HealthSystem>();
            coverManager = FindAnyObjectByType<CoverPointManager>();
            audioSource = GetComponent<AudioSource>(); // <-- ambil AudioSource

            baseMaxHP = health.MaxHP;
        }

        private void Start()
        {
            if (DDAManager.Instance != null)
                ApplyDDA(DDAManager.Instance.currentDifficulty);
            else
                ApplyDDA(0.5f);
        }

        private void OnEnable()
        {
            if (health == null) return;
            health.OnDeath += HandleDeath;
        }

        private void OnDisable()
        {
            if (health == null) return;
            health.OnDeath -= HandleDeath;
        }

        public void ApplyDDA(float newDifficulty)
        {
            difficulty = newDifficulty;
            attackCooldownMultiplier = Mathf.Lerp(1.8f, 0.7f, difficulty);
            attackWeight = Mathf.Lerp(0.7f, 1.4f, difficulty);
            coverWeight = Mathf.Lerp(1.4f, 0.8f, difficulty);

            if (perception != null)
                perception.ApplyDifficulty(Mathf.Lerp(1.0f, 1.8f, difficulty), 1f);

            // HP SCALING: 0.8x (Easy) sampai 1.5x (Hard)
            float hpMultiplier = Mathf.Lerp(1.0f, 2.5f, difficulty);
            health.SetMaxHP(Mathf.RoundToInt(baseMaxHP * hpMultiplier));

            // BURST COUNT: 2 peluru saat mudah, 5 peluru saat sulit
            burstCount = Mathf.RoundToInt(Mathf.Lerp(2f, 5f, difficulty));
        }

        private void Update()
        {
            if (currentState == State.Dead) return;

            if (perception.CanSeePlayer)
            {
                playerTarget = perception.PlayerTransform;
                lastKnownPlayerPos = playerTarget.position;
                lastSeenTime = Time.time;
            }
            else if (playerTarget != null && Time.time - lastSeenTime > memoryDuration)
            {
                playerTarget = null;
            }

            switch (currentState)
            {
                case State.Idle:
                    if (perception.CanSeePlayer) ChangeState(State.Alert);
                    break;
                case State.Alert:
                    if (Time.time > nextDecisionTime) ChangeState(State.Combat);
                    break;
                case State.Combat:
                    UpdateCombat();
                    break;
                case State.Retreat:
                    UpdateRetreat();
                    break;
            }

            if (currentState != State.Retreat && currentState != State.Dead && health.HPPercent <= retreatHPThreshold)
            {
                ChangeState(State.Retreat);
            }

            HandleBurstFire();
        }

        private void ChangeState(State newState)
        {
            if (currentState == newState) return;
            currentState = newState;

            if (newState == State.Alert) nextDecisionTime = Time.time + 0.5f;
            if (newState == State.Combat) nextDecisionTime = Time.time;
            if (newState == State.Retreat) FindCover();
        }

        private void UpdateCombat()
        {
            if (playerTarget == null) { ChangeState(State.Idle); return; }

            if (Time.time > nextDecisionTime)
            {
                nextDecisionTime = Time.time + decisionInterval;

                float distToPlayer = Vector3.Distance(transform.position, playerTarget.position);
                bool shouldTakeCover = health.HPPercent <= retreatHPThreshold * 1.2f && coverManager != null;

                if (shouldTakeCover)
                {
                    FindAndMoveToCover();
                }
                else
                {
                    if (distToPlayer > safeDistance)
                    {
                        agent.SetDestination(playerTarget.position);
                    }
                    else
                    {
                        agent.SetDestination(transform.position);
                    }
                    FaceTarget(playerTarget.position);
                    StartBurstIfReady();
                }
            }
        }

        private void StartBurstIfReady()
        {
            if (Time.time < nextAttackTime) return;
            if (projectilePrefab == null || firePoint == null) return;
            if (burstLeft > 0) return;

            burstLeft = burstCount;
            nextBurstShotTime = Time.time;
            nextAttackTime = Time.time + burstRecovery * attackCooldownMultiplier;
        }

        private void HandleBurstFire()
        {
            if (burstLeft <= 0) return;
            if (Time.time < nextBurstShotTime) return;
            if (projectilePrefab == null || firePoint == null) return;
            if (currentState == State.Dead) return;

            // Putar efek suara gun (sama seperti RobotFSM)
            if (audioSource != null && audioSource.clip != null) audioSource.Play();

            Vector3 dir = (playerTarget.position - firePoint.position).normalized;
            GameObject proj = Instantiate(projectilePrefab, firePoint.position, Quaternion.LookRotation(dir));
            var projScript = proj.GetComponent<Projectile>();
            if (projScript != null)
                projScript.Initialize(Mathf.RoundToInt(damage), health.Team);

            burstLeft--;
            nextBurstShotTime = Time.time + burstInterval;
        }

        private void FindCover()
        {
            if (coverManager == null) return;
            Vector3 threat = playerTarget != null ? playerTarget.position : lastKnownPlayerPos;
            var cover = coverManager.FindNearestAvailableCover(transform.position, threat, transform);
            if (cover != null)
            {
                agent.SetDestination(cover.transform.position);
                hasCoverTarget = true;
            }
        }

        private void FindAndMoveToCover()
        {
            if (coverManager == null) return;
            Vector3 threat = playerTarget != null ? playerTarget.position : lastKnownPlayerPos;
            var cover = coverManager.FindNearestAvailableCover(transform.position, threat, transform);
            if (cover != null)
                agent.SetDestination(cover.transform.position);
        }

        private void UpdateRetreat()
        {
            if (hasCoverTarget)
            {
                if (Vector3.Distance(transform.position, agent.destination) < 1f) { }
            }
            else
            {
                FindCover();
            }
        }

        private void FaceTarget(Vector3 target)
        {
            Vector3 dir = (target - transform.position).normalized;
            dir.y = 0;
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 10f);
        }

        private void HandleDeath()
        {
            ChangeState(State.Dead);
            agent.isStopped = true;
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            enabled = false;
            Destroy(gameObject, 2f);
        }

        public string GetDebugText()
        {
            string stateStr = currentState.ToString();
            if (currentState == State.Combat)
            {
                if (hasCoverTarget) stateStr = "Combat (Cover)";
                else stateStr = "Combat (Attack)";
            }

            return $"[BASTION] {stateStr}\n" +
                   $"HP: {health.CurrentHP}/{health.MaxHP} | Diff: {difficulty:F2}\n" +
                   $"AtkW: {attackWeight:F2} | CovW: {coverWeight:F2}";
        }
    }
}