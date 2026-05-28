using UnityEditor.Experimental.GraphView;

namespace WorkFlowTool.Core
{
    public readonly struct WorkflowPortDefinition
    {
        public WorkflowPortDefinition(string name, string type, Direction direction, Port.Capacity capacity)
        {
            Name = name;
            Type = type;
            Direction = direction;
            Capacity = capacity;
        }

        public string Name { get; }
        public string Type { get; }
        public Direction Direction { get; }
        public Port.Capacity Capacity { get; }
    }
}
