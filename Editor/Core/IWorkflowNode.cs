namespace WorkFlowTool.Core
{
    public interface IWorkflowNode
    {
        string NodeId { get; }
        string DisplayName { get; }
        WorkflowNodeResult Execute(WorkflowContext context);
    }
}
