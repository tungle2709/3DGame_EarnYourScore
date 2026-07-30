using UnityEngine;
using UnityEngine.AI;

// Feeds the NavMeshAgent speed into the Starter Assets animator so the bots
// play their walk cycle instead of sliding across the floor
[RequireComponent(typeof(NavMeshAgent))]
public class BotAnimatorDriver : MonoBehaviour
{
    [Header("References")]
    public NavMeshAgent agent;
    public Animator animator;

    [Header("Smoothing")]
    public float speedDamping = 0.1f;

    private int speedId;
    private int motionSpeedId;
    private int groundedId;

    void Awake()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        speedId = Animator.StringToHash("Speed");
        motionSpeedId = Animator.StringToHash("MotionSpeed");
        groundedId = Animator.StringToHash("Grounded");
    }

    void Update()
    {
        if (animator == null || agent == null)
        {
            return;
        }

        // The locomotion blend tree is driven by Speed, the bots never jump
        animator.SetBool(groundedId, true);
        animator.SetFloat(motionSpeedId, 1f);
        animator.SetFloat(speedId, agent.velocity.magnitude, speedDamping, Time.deltaTime);
    }
}
