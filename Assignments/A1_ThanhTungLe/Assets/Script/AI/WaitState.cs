using UnityEngine;

// Holds the bot still for 5 seconds, then sends it back out on patrol
public class WaitState : BaseState
{
    private PatrolBot bot;
    private float timer;

    public WaitState(PatrolBot bot) : base(bot)
    {
        this.bot = bot;
    }

    public override void Enter()
    {
        timer = 0f;

        if (bot.agent.isOnNavMesh)
        {
            bot.agent.ResetPath();
            bot.agent.isStopped = true;
        }
    }

    public override void Tick()
    {
        timer += Time.deltaTime;

        if (timer >= bot.waitSeconds)
        {
            // Start the route again from the first waypoint
            bot.waypointIndex = 0;
            machine.ChangeState(bot.Patrol);
        }
    }

    public override void Exit()
    {
        if (bot.agent.isOnNavMesh)
        {
            bot.agent.isStopped = false;
        }
    }
}
