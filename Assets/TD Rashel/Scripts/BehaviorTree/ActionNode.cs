public class ActionNode : BTNode
{
    System.Func<bool> action;

    public ActionNode(System.Func<bool> action)
    {
        this.action = action;
    }

    public override bool Tick()
    {
        return action.Invoke();
    }
}
