namespace WorkFlowTool.Core
{
    public readonly struct WorkflowNodeResult
    {
        public static WorkflowNodeResult Success(string message = null)
        {
            return new WorkflowNodeResult(true, message);
        }

        public static WorkflowNodeResult Failure(string message)
        {
            return new WorkflowNodeResult(false, message);
        }

        private WorkflowNodeResult(bool succeeded, string message)
        {
            Succeeded = succeeded;
            Message = message;
        }

        public bool Succeeded { get; }
        public string Message { get; }
    }
}
