using UnityEngine;
using UnityEngine.AI;

// Bot NPC Agent #2
// Wanders around freely, but seeks back to a random point inside the
// circle whenever it strays too far from where it started
[RequireComponent(typeof(NavMeshAgent))]
public class WanderBot : StateMachine
{
    [Header("Navigation")]
    public NavMeshAgent agent;

    [Header("Wander")]
    public float wanderStepRadius = 8f;
    public float directionChangeInterval = 2f;

    [Header("Bounds")]
    public float maxDistanceFromOrigin = 20f;
    public float arriveDistance = 1.5f;

    [Header("Debug")]
    // Marker that shows the random point the seek state is heading for
    public GameObject seekTargetMarker;

    // Where the bot spawned, the centre of the circle it has to stay inside
    public Vector3 Origin { get; private set; }

    public WanderState Wandering { get; private set; }
    public SeekState Seeking { get; private set; }

    void Start()
    {
        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        Origin = transform.position;

        Wandering = new WanderState(this);
        Seeking = new SeekState(this);

        HideSeekTarget();

        ChangeState(Wandering);
    }

    // Only shown while the bot is in the seek state
    public void ShowSeekTarget(Vector3 position)
    {
        if (seekTargetMarker == null)
        {
            return;
        }

        seekTargetMarker.transform.position = position;
        seekTargetMarker.SetActive(true);
    }

    public void HideSeekTarget()
    {
        if (seekTargetMarker != null)
        {
            seekTargetMarker.SetActive(false);
        }
    }

    // Flat distance from the centre, height is ignored
    public float DistanceFromOrigin()
    {
        Vector3 offset = transform.position - Origin;
        offset.y = 0f;
        return offset.magnitude;
    }

    // Finds a reachable NavMesh point near the requested position
    public bool TrySampleNavMeshPoint(Vector3 wanted, out Vector3 result)
    {
        NavMeshHit hit;

        if (NavMesh.SamplePosition(wanted, out hit, 5f, NavMesh.AllAreas))
        {
            result = hit.position;
            return true;
        }

        result = transform.position;
        return false;
    }

    // Show the boundary circle in the editor
    void OnDrawGizmosSelected()
    {
        Vector3 centre = Application.isPlaying ? Origin : transform.position;

        Gizmos.color = Color.yellow;

        int segments = 48;
        Vector3 previous = centre + new Vector3(maxDistanceFromOrigin, 0f, 0f);

        for (int i = 1; i <= segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 next = centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * maxDistanceFromOrigin;
            Gizmos.DrawLine(previous, next);
            previous = next;
        }
    }
}
