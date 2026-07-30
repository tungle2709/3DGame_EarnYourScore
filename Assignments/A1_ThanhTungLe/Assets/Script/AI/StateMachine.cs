using UnityEngine;

// Drives one active state at a time, each bot inherits from this
public class StateMachine : MonoBehaviour
{
    public BaseState CurrentState { get; private set; }

    // Handy for showing the current state on screen or in the inspector
    public string CurrentStateName
    {
        get { return CurrentState != null ? CurrentState.GetType().Name : "None"; }
    }

    public void ChangeState(BaseState nextState)
    {
        if (nextState == null || nextState == CurrentState)
        {
            return;
        }

        if (CurrentState != null)
        {
            CurrentState.Exit();
        }

        CurrentState = nextState;
        CurrentState.Enter();
    }

    protected virtual void Update()
    {
        if (CurrentState != null)
        {
            CurrentState.Tick();
        }
    }
}
