using UnityEngine;

public class Enemy_AI_BT : MonoBehaviour
{
    [Header("Combat Settings")]
    public Transform gunHead;
    public float dampingSpeed = 1f;
    public float shootingDistance = 30f;
    public string defenderTag = "Defender";
    public string towerTag = "Tower";

    [Header("Behavior Settings")]
    public float stopDistanceFromDefender = 2f;

    [Header("Retreat Settings")]
    public bool enableRetreat = true;
    [Range(0, 100)]
    public float retreatHealthThreshold = 30f; // Retreat jika HP < 30%
    public float retreatDistance = 15f; // Jarak mundur
    public float retreatSpeed = 5f; // Kecepatan mundur
    public float retreatDuration = 3f; // Durasi retreat (detik)

    private int maxHealth; // Simpan HP maksimal di Start()

    [Header("Optimization")]
    public float targetUpdateInterval = 0.3f;

    private Transform currentTarget;
    private Weapon weapon;
    private NavMover mover;
    private Health healthComponent;
    private BTNode root;
    private float lastTargetUpdate;
    private bool isEngagingDefender = false;
    private bool isRetreating = false;
    private float retreatTimer = 0f;
    private Vector3 retreatDirection;

    void Start()
    {
        weapon = GetComponent<Weapon>();
        mover = GetComponent<NavMover>();
        healthComponent = GetComponent<Health>();

        if (weapon == null)
            Debug.LogError("Weapon component tidak ditemukan pada " + gameObject.name);
        if (mover == null)
            Debug.LogError("NavMover component tidak ditemukan pada " + gameObject.name);
        if (healthComponent == null)
            Debug.LogError("Health component tidak ditemukan pada " + gameObject.name);

        // Simpan HP maksimal saat Start
        if (healthComponent != null)
        {
            maxHealth = healthComponent.healthValue;
            Debug.Log(gameObject.name + " Max HP: " + maxHealth);
        }

        // Build Smart Behavior Tree with Retreat
        root = new SelectorNode(

            //Retreat 
            new SequenceNode(
                new ConditionNode(ShouldRetreat),
                new ActionNode(PerformRetreat)
            ),

            //Serang Defender 
            new SequenceNode(
                new ConditionNode(HasDefenderInRange),
                new ActionNode(EngageDefender)
            ),

            //Lanjut ke tower jika tidak ada defender
            new SequenceNode(
                new ConditionNode(() => !HasDefenderInRange()),
                new ConditionNode(() => mover.reachedToEnd),
                new ConditionNode(HasTowerInRange),
                new ActionNode(AttackTower)
            ),

            //Jalan terus jika belum sampai
            new ActionNode(ContinueMoving)
        );
    }

    void Update()
    {
        // Update target dengan interval
        if (Time.time - lastTargetUpdate > targetUpdateInterval)
        {
            UpdateTargetPriority();
            lastTargetUpdate = Time.time;
        }

        weapon.canShoot = false;
        root?.Tick();

        // Update retreat timer
        if (isRetreating)
        {
            retreatTimer -= Time.deltaTime;
            if (retreatTimer <= 0)
            {
                isRetreating = false;
            }
        }
    }

    // Cek apakah harus retreat
    bool ShouldRetreat()
    {
        if (!enableRetreat || healthComponent == null || maxHealth <= 0) return false;

        // Hitung persentase HP dengan benar
        float currentHP = healthComponent.healthValue;
        float healthPercentage = (currentHP / maxHealth) * 100f;

        // Debug untuk cek nilai
        if (Time.frameCount % 60 == 0) // Log setiap 60 frame
        {
            Debug.Log($"{gameObject.name} - HP: {currentHP}/{maxHealth} ({healthPercentage:F1}%) | Threshold: {retreatHealthThreshold}%");
        }

        // Retreat jika HP rendah DAN ada musuh di dekat
        bool lowHealth = healthPercentage <= retreatHealthThreshold;
        bool enemyNearby = HasDefenderInRange();

        // Debug saat kondisi retreat terpenuhi
        if (lowHealth && enemyNearby && !isRetreating)
        {
            Debug.Log($"🏃 {gameObject.name} RETREAT! HP: {healthPercentage:F1}% (threshold: {retreatHealthThreshold}%)");
        }

        // Jika sedang retreat, lanjutkan sampai timer habis
        if (isRetreating && retreatTimer > 0)
            return true;

        // Mulai retreat jika HP rendah dan ada ancaman
        if (lowHealth && enemyNearby && !isRetreating)
        {
            isRetreating = true;
            retreatTimer = retreatDuration;

            // Hitung arah mundur (berlawanan dari defender terdekat)
            Transform nearestDefender = FindClosestTarget(defenderTag);
            if (nearestDefender != null)
            {
                retreatDirection = (transform.position - nearestDefender.position).normalized;
            }

            return true;
        }

        return false;
    }

    // Action: Retreat dari musuh
    bool PerformRetreat()
    {
        // Stop shooting
        weapon.canShoot = false;

        // Get NavMeshAgent
        var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent == null || !agent.enabled) return false;

        // Hitung posisi retreat (mundur dari defender terdekat)
        Transform nearestDefender = FindClosestTarget(defenderTag);
        if (nearestDefender != null)
        {
            // Update arah retreat setiap frame
            retreatDirection = (transform.position - nearestDefender.position).normalized;
        }

        // Hitung target posisi retreat
        Vector3 retreatTargetPos = transform.position + (retreatDirection * retreatDistance);

        // Cari posisi valid di NavMesh
        UnityEngine.AI.NavMeshHit hit;
        if (UnityEngine.AI.NavMesh.SamplePosition(retreatTargetPos, out hit, retreatDistance, UnityEngine.AI.NavMesh.AllAreas))
        {
            // GUNAKAN NAVMESHAGENT untuk mundur (lebih smooth)
            agent.isStopped = false; // Resume agent
            agent.SetDestination(hit.position);

            // Set speed lebih cepat saat retreat
            agent.speed = retreatSpeed;
        }

        // Rotasi menghadap arah mundur (tetap lihat musuh sambil mundur)
        if (nearestDefender != null && gunHead != null)
        {
            Vector3 lookPos = nearestDefender.position - gunHead.position;
            lookPos.y = 0;

            if (lookPos != Vector3.zero)
            {
                gunHead.rotation = Quaternion.Slerp(
                    gunHead.rotation,
                    Quaternion.LookRotation(lookPos),
                    Time.deltaTime * dampingSpeed
                );
            }
        }

        // Debug visual
        Debug.DrawLine(transform.position, retreatTargetPos, Color.red, 0.1f);

        return true;
    }

    // Cari target berdasarkan prioritas
    void UpdateTargetPriority()
    {
        // Skip update target saat retreat
        if (isRetreating) return;

        // Prioritas 1: Cari defender terdekat
        Transform closestDefender = FindClosestTarget(defenderTag);

        if (closestDefender != null)
        {
            float distToDefender = Vector3.Distance(transform.position, closestDefender.position);

            if (distToDefender <= shootingDistance)
            {
                currentTarget = closestDefender;
                isEngagingDefender = true;
                return;
            }
        }

        // Prioritas 2: Cari tower jika sudah sampai ujung
        if (mover.reachedToEnd)
        {
            currentTarget = FindClosestTarget(towerTag);
            isEngagingDefender = false;
            return;
        }

        // Tidak ada target
        currentTarget = null;
        isEngagingDefender = false;
    }

    // Cek apakah ada defender dalam jangkauan
    bool HasDefenderInRange()
    {
        GameObject[] defenders = GameObject.FindGameObjectsWithTag(defenderTag);

        foreach (var defender in defenders)
        {
            float dist = Vector3.Distance(transform.position, defender.transform.position);
            if (dist <= shootingDistance)
            {
                return true;
            }
        }

        return false;
    }

    // Cek apakah ada tower dalam jangkauan
    bool HasTowerInRange()
    {
        if (currentTarget == null) return false;
        float dist = Vector3.Distance(transform.position, currentTarget.position);
        return dist <= shootingDistance;
    }

    // Action: Engage defender (berhenti dan serang)
    bool EngageDefender()
    {
        if (currentTarget == null) return false;

        // STOP MOVEMENT - Berhenti bergerak
        StopMovement();

        // Jaga jarak dari defender
        float distToTarget = Vector3.Distance(transform.position, currentTarget.position);

        if (distToTarget < stopDistanceFromDefender)
        {
            // Mundur sedikit jika terlalu dekat
            Vector3 retreatDir = (transform.position - currentTarget.position).normalized;
            transform.position += retreatDir * Time.deltaTime * 2f;
        }

        // Attack defender
        return Attack();
    }

    // Action: Attack tower
    bool AttackTower()
    {
        if (currentTarget == null) return false;

        // STOP MOVEMENT - Berhenti di depan tower
        StopMovement();

        return Attack();
    }

    // Action: Lanjut bergerak
    bool ContinueMoving()
    {
        // RESUME MOVEMENT - Lanjut jalan
        ResumeMovement();

        isEngagingDefender = false;
        return true;
    }

    // Stop movement - Untuk NavMeshAgent
    void StopMovement()
    {
        if (mover == null) return;

        var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null && agent.enabled)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    // Resume movement - Untuk NavMeshAgent
    void ResumeMovement()
    {
        if (mover == null) return;

        var agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null && agent.enabled)
        {
            // Reset speed ke normal saat lanjut jalan
            agent.speed = agent.speed; // Atau set ke speed default Anda
            agent.isStopped = false;
        }
    }

    // Attack logic
    bool Attack()
    {
        if (currentTarget == null || gunHead == null || weapon == null)
            return false;

        weapon.canShoot = true;

        // Rotasi ke target
        Vector3 lookPos = currentTarget.position - gunHead.position;
        lookPos.y = 0;

        if (lookPos != Vector3.zero)
        {
            gunHead.rotation = Quaternion.Slerp(
                gunHead.rotation,
                Quaternion.LookRotation(lookPos),
                Time.deltaTime * dampingSpeed
            );
        }

        return true;
    }

    // Find closest target dengan tag tertentu
    Transform FindClosestTarget(string tag)
    {
        GameObject[] targets = GameObject.FindGameObjectsWithTag(tag);
        if (targets.Length == 0) return null;

        float minSqrDistance = Mathf.Infinity;
        GameObject closest = null;

        foreach (var target in targets)
        {
            float sqrDist = (target.transform.position - transform.position).sqrMagnitude;
            if (sqrDist < minSqrDistance)
            {
                closest = target;
                minSqrDistance = sqrDist;
            }
        }

        return closest?.transform;
    }

    // Debug visualization
    void OnDrawGizmosSelected()
    {
        // Jangkauan shooting
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, shootingDistance);

        // Stop distance dari defender
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, stopDistanceFromDefender);

        // Retreat distance
        if (enableRetreat)
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.3f); // Orange transparan
            Gizmos.DrawWireSphere(transform.position, retreatDistance);
        }

        // Line ke target
        if (currentTarget != null)
        {
            Gizmos.color = isRetreating ? Color.blue : (isEngagingDefender ? Color.green : Color.cyan);
            Gizmos.DrawLine(transform.position, currentTarget.position);
        }

        // Arah retreat
        if (isRetreating && retreatDirection != Vector3.zero)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawRay(transform.position, retreatDirection * 5f);
        }
    }
}