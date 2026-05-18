using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;

public class EnemyController : MonoBehaviour
{
    private Transform myTransform;
    private NavMeshAgent agent;
    private Animator myAnimator;
    private Vector3 spawnPoint;

    public float defaultSpeed = 5f;
    private bool isHit = false;
    private bool isActive = false;
    private bool isReturningToSpawn = false;
    private Transform playerTransform;
    private const float RANDOM_MOVEMENT_TIME = 10f;
    private float currentTime;
    [SerializeField] private float changeTime = 2f;
    private const float RANDOM_MOVEMENT_RADIUS = 5f;
    [SerializeField] private float speedIncrease = 0.2f;

    private FootstepHandler footstepHandler;
    public AudioClip[] footstepClips;
    public AudioSource stepAudioSource;
    float footstepTimer = 0f;
    [SerializeField] private float footstepInterval = 0.5f;

    void Start()
    {
        myTransform = GetComponent<Transform>();
        currentTime = changeTime;

        agent = GetComponent<NavMeshAgent>();
        agent.speed = defaultSpeed;
        spawnPoint = myTransform.position;
        playerTransform = GameObject.FindGameObjectWithTag("Player").transform;

        myAnimator = GetComponentInChildren<Animator>();
        stepAudioSource = GetComponent<AudioSource>();
        if (stepAudioSource == null) stepAudioSource = gameObject.AddComponent<AudioSource>();

        footstepHandler = gameObject.AddComponent<FootstepHandler>();
        footstepHandler.isPlayer = false; // Enemies have audio priority
        footstepHandler.Initialize(stepAudioSource, footstepClips);
    }

    void Update()
    {
        // Active enemies follow the player; inactive enemies return to spawn
        if (isActive)
        {
            FollowPlayer();
        }
        else if (!isActive && isReturningToSpawn)
        {
            isReturningToSpawn = false;
            StartCoroutine(GoBakToSpawnPoint());
        }

        // Drive Blend Tree animation parameter
        if (agent.velocity.magnitude > 0.1f)
        {
            myAnimator.SetFloat("SpeedE", agent.velocity.magnitude);

            // Footstep interval decreases as speed increases
            footstepInterval = Mathf.Lerp(0.8f, 0.35f, agent.velocity.magnitude / defaultSpeed);
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                footstepHandler.PlayFootstep();
                footstepTimer = footstepInterval;
            }
        }
        else
        {
            myAnimator.SetFloat("SpeedE", 0);
        }
    }

    /// <summary>
    /// Coroutine that makes the enemy wander randomly for 10 seconds before returning to spawn.
    /// This prevents enemies from immediately stopping when the player exits their trigger zone.
    /// </summary>
    private IEnumerator GoBakToSpawnPoint()
    {
        // Move randomly for 10 seconds before returning to spawn point
        for (float t = 0; t < RANDOM_MOVEMENT_TIME; t += Time.deltaTime)
        {
            RandomMovement();
            yield return null;
        }

        // Navigate back to spawn point
        agent.SetDestination(spawnPoint);
        while (agent.pathPending || agent.remainingDistance > agent.stoppingDistance)
        {
            yield return null;
        }
        agent.ResetPath();
        agent.velocity = Vector3.zero;
    }


    /// <summary>
    /// Picks a random destination within a radius and updates the NavMesh target every changeTime seconds.
    /// </summary>
    private void RandomMovement()
    {
        if (currentTime >= changeTime)
        {
            Vector3 randomDestination = myTransform.position + new Vector3(
                Random.Range(-RANDOM_MOVEMENT_RADIUS, RANDOM_MOVEMENT_RADIUS),
                0f,
                Random.Range(-RANDOM_MOVEMENT_RADIUS, RANDOM_MOVEMENT_RADIUS)
            );

            agent.SetDestination(randomDestination);
            currentTime = 0f;
        }
        else
        {
            currentTime += Time.deltaTime;
        }
    }

    /// <summary>
    /// Activates or deactivates enemy pursuit. When deactivated, triggers return-to-spawn behavior.
    /// </summary>
    public void Moving(bool a)
    {
        isActive = a;
        if (!isActive)
        {
            isReturningToSpawn = true;
        }
    }

    private void FollowPlayer()
    {
        if (playerTransform != null)
        {
            agent.SetDestination(playerTransform.position);
            //Debug.Log("Following player at position: " + playerTransform.position);
            //Debug.Log("Current agent position: " + agent.transform.position);
        }
        else
        {
            Debug.LogWarning("[EnemyController] Player transform not found!");
        }
    }

    /// <summary>
    /// Called by TorchRaycasting when the enemy is hit by the correct color torch.
    /// Freezes the enemy in place by setting NavMesh speed to 0.
    /// </summary>
    public void OnHitByTorch()
    {
        if (!isHit && agent != null)
        {
            isHit = true;
            agent.speed = 0f;
        }
    }

    /// <summary>
    /// Called when the enemy is no longer hit by the torch. Restores normal movement speed.
    /// </summary>
    public void OnNotHitByTorch()
    {
        if (isHit && agent != null)
        {
            isHit = false;
            agent.speed = defaultSpeed;
        }
    }

    public float IncreaseEnemySpeed()
    {
        defaultSpeed += speedIncrease;
        return defaultSpeed;
    }

    public void SetActive(bool a)
    {
        isActive = a;
    }
}
