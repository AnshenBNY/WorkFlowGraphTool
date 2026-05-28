using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorkFlowTool.Core
{
    [CreateAssetMenu(menuName = "WorkFlowTool/Workflow Graph", fileName = "WorkflowGraph")]
    public sealed class WorkflowGraphAsset : ScriptableObject
    {
        public string entryNodeGuid;
        public List<WorkflowNodeData> nodes = new List<WorkflowNodeData>();
        public List<WorkflowEdgeData> edges = new List<WorkflowEdgeData>();
    }

    [Serializable]
    public sealed class WorkflowNodeData
    {
        public string guid;
        public string nodeType;
        public Vector2 position;
        [TextArea]
        public string jsonData;
    }

    [Serializable]
    public sealed class WorkflowEdgeData
    {
        public string fromNodeGuid;
        public string toNodeGuid;
        public string outputPort;
        public string inputPort;
    }
}
