using UnityEngine;

// Moves the bot from one waypoint to the next
// Once the last waypoint is reached it hands over to the wait state
public class PatrolState : BaseState
{
    private PatrolBot bot;

    public PatrolState(PatrolBot bot) : base(bot)
    {
        this.bot = bot;
    }

    public override void Enter()
    {
        if (bot.agent.isOnNavMesh)
        {
            bot.agent.isStopped = false;
        }

        GoToCurrentWaypoint();
    }

    public override void Tick()
    {
        if (bot.waypoints == null || bot.waypoints.Length == 0)
        {
            return;
        }

        if (!HasArrived())
        {
            return;
        }

        bot.waypointIndex++;

        if (bot.waypointIndex >= bot.waypoints.Length)
        {
            // Reached the end of the path, go wait for a while
            machine.ChangeState(bot.Waiting);
            return;
        }

        GoToCurrentWaypoint();
    }

    private void GoToCurrentWaypoint()
    {
        if (bot.waypoints == null || bot.waypoints.Length == 0)
        {
            return;
        }

        if (bot.waypointIndex >= bot.waypoints.Length)
        {
            bot.waypointIndex = 0;
        }

        Transform target = bot.waypoints[bot.waypointIndex];

        if (target != null && bot.agent.isOnNavMesh)
        {
            bot.agent.SetDestination(target.position);
        }
    }

    private bool HasArrived()
    {
        if (bot.waypointIndex >= bot.waypoints.Length)
        {
            return true;
        }

        Transform target = bot.waypoints[bot.waypointIndex];

        if (target == null)
        {
            return true;
        }

        Vector3 toTarget = target.position - bot.transform.position;
        toTarget.y = 0f;

        return toTarget.magnitude <= bot.arriveDistance;
    }
}
