using UnityEngine;

// Seek behaviour: picks one random point inside the circle around the origin
// and heads straight for it. Once it arrives the bot goes back to wandering
public class SeekState : BaseState
{
    private WanderBot bot;
    private Vector3 targetPoint;

    public SeekState(WanderBot bot) : base(bot)
    {
        this.bot = bot;
    }

    public override void Enter()
    {
        if (bot.agent.isOnNavMesh)
        {
            bot.agent.isStopped = false;
        }

        PickPointInsideCircle();

        bot.ShowSeekTarget(targetPoint);
    }

    public override void Exit()
    {
        bot.HideSeekTarget();
    }

    public override void Tick()
    {
        Vector3 toTarget = targetPoint - bot.transform.position;
        toTarget.y = 0f;

        bool closeEnough = toTarget.magnitude <= bot.arriveDistance;

        // The agent can stop short if the point is not perfectly reachable,
        // so treat a finished path as an arrival too
        bool pathFinished = bot.agent.isOnNavMesh &&
                            !bot.agent.pathPending &&
                            bot.agent.remainingDistance <= bot.agent.stoppingDistance + bot.arriveDistance;

        if (closeEnough || pathFinished)
        {
            // Back inside the bounds, resume wandering
            machine.ChangeState(bot.Wandering);
        }
    }

    // Random point within the circle the bot is supposed to stay inside.
    // Kept a little inside the edge so it does not immediately stray again
    private void PickPointInsideCircle()
    {
        Vector2 offset = Random.insideUnitCircle * (bot.maxDistanceFromOrigin * 0.6f);
        Vector3 wanted = bot.Origin + new Vector3(offset.x, 0f, offset.y);

        Vector3 point;

        if (bot.TrySampleNavMeshPoint(wanted, out point))
        {
            targetPoint = point;
        }
        else
        {
            targetPoint = bot.Origin;
        }

        if (bot.agent.isOnNavMesh)
        {
            bot.agent.SetDestination(targetPoint);
        }
    }
}
