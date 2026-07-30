using UnityEngine;

// Wander behaviour: keeps picking a new random spot nearby every couple of
// seconds. Watches the distance from the origin and switches to seek when
// the bot has drifted outside the circle
public class WanderState : BaseState
{
    private WanderBot bot;
    private float timer;

    public WanderState(WanderBot bot) : base(bot)
    {
        this.bot = bot;
    }

    public override void Enter()
    {
        if (bot.agent.isOnNavMesh)
        {
            bot.agent.isStopped = false;
        }

        timer = 0f;
        PickNewDirection();
    }

    public override void Tick()
    {
        // Went too far from the origin, hand over to the seek state
        if (bot.DistanceFromOrigin() > bot.maxDistanceFromOrigin)
        {
            machine.ChangeState(bot.Seeking);
            return;
        }

        timer += Time.deltaTime;

        bool reachedStep = !bot.agent.pathPending &&
                           bot.agent.remainingDistance <= bot.agent.stoppingDistance + bot.arriveDistance;

        if (timer >= bot.directionChangeInterval || reachedStep)
        {
            PickNewDirection();
            timer = 0f;
        }
    }

    // Random point in a circle around the bot's current position
    private void PickNewDirection()
    {
        Vector2 offset = Random.insideUnitCircle * bot.wanderStepRadius;
        Vector3 wanted = bot.transform.position + new Vector3(offset.x, 0f, offset.y);

        Vector3 point;

        if (bot.TrySampleNavMeshPoint(wanted, out point) && bot.agent.isOnNavMesh)
        {
            bot.agent.SetDestination(point);
        }
    }
}
