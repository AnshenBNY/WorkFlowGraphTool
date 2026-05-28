namespace WorkFlowTool.Core
{
    public static class WorkflowNodeInputKeys
    {
        public static string For(string nodeGuid, string inputPortName)
        {
            return $"NodeInput.{nodeGuid}.{inputPortName}";
        }
    }
}
