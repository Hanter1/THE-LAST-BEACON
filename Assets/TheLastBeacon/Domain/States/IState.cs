namespace TheLastBeacon.Domain.States
{
    /// <summary>
    /// One mode of a <see cref="StateMachine"/>. Enter and Exit bracket the time
    /// spent in the state. Tick is called once per frame while the state is current.
    /// </summary>
    public interface IState
    {
        void Enter();

        void Tick(float deltaTime);

        void Exit();
    }
}
