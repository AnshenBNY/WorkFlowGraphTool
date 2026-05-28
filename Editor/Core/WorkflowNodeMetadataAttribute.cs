using System;

namespace WorkFlowTool.Core
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class WorkflowNodeMetadataAttribute : Attribute
    {
        public WorkflowNodeMetadataAttribute(string typeId, string menuPath)
        {
            TypeId = typeId;
            MenuPath = menuPath;
        }

        public string TypeId { get; }
        public string MenuPath { get; }
    }
}
