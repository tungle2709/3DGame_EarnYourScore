using UnityEngine;
using UnityEngine.AI;

// Bot NPC Agent #1
// Walks the waypoint path in order, then waits 5 seconds and starts over
[RequireComponent(typeof(NavMeshAgent))]
public class PatrolBot : StateMachine
{
    [Header("Navigation")]
    public NavMeshAgent agent;
    public Transform[] waypoints;

    [Header("Tuning")]
    public float arriveDistance = 1f;
    public float waitSeconds = 5f;

    // Which waypoint the patrol state is currently heading for
    [HideInInspector] public int waypointIndex;

    public PatrolState Patrol { get; private set; }
    public WaitState Waiting { get; private set; }

    void Start()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        Patrol = new PatrolState(this);
        Waiting = new WaitState(this);

        ChangeState(Patrol);
    }

    // Draw the patrol path in the editor so the route is easy to see
    void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            return;
        }

        Gizmos.color = Color.cyan;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
            {
                continue;
            }

            Gizmos.DrawWireSphere(waypoints[i].position, 0.5f);

            Transform next = waypoints[(i + 1) % waypoints.Length];
            if (next != null)
            {
                Gizmos.DrawLine(waypoints[i].position, next.position);
            }
        }
    }
}
