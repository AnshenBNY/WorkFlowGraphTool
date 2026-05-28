namespace WorkFlowTool.Core
{
    public interface IWorkflowDataProviderNode
    {
        bool TryGetOutputValue(string outputPortName, WorkflowContext context, out object value);
    }
}
