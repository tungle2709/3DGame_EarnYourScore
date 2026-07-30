using UnityEngine;
using TMPro;

// Shows which FSM state each bot is currently running
public class BotStateHud : MonoBehaviour
{
    [Header("Bots")]
    public PatrolBot patrolBot;
    public WanderBot wanderBot;

    [Header("UI")]
    public TextMeshProUGUI label;

    void Update()
    {
        if (label == null)
        {
            return;
        }

        string text = "SPACE - switch camera\n";

        if (patrolBot != null)
        {
            text += "\nBot 1 Patrol : " + patrolBot.CurrentStateName;
            text += "\n   waypoint " + (patrolBot.waypointIndex + 1) + " / " + patrolBot.waypoints.Length;
        }

        if (wanderBot != null)
        {
            text += "\n\nBot 2 Wander : " + wanderBot.CurrentStateName;
            text += "\n   " + wanderBot.DistanceFromOrigin().ToString("F1") +
                    " / " + wanderBot.maxDistanceFromOrigin.ToString("F0") + " units from origin";
        }

        label.text = text;
    }
}
