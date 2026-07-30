using UnityEngine;

// Base class that every FSM state inherits from
public abstract class BaseState
{
    protected StateMachine machine;

    public BaseState(StateMachine machine)
    {
        this.machine = machine;
    }

    // Called once when the machine switches into this state
    public virtual void Enter() { }

    // Called every frame while this state is active
    public virtual void Tick() { }

    // Called once when the machine leaves this state
    public virtual void Exit() { }
}
