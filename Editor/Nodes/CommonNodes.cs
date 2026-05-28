using System;
using UnityEditor;
using UnityEngine;
using WorkFlowTool.Core;

namespace WorkFlowTool.Nodes
{
    [WorkflowNodeMetadata("behavior/sequence", "行为/顺序执行")]
    public sealed class SequenceExecutionNode : IWorkflowNode
    {
        public string NodeId { get; } = Guid.NewGuid().ToString("N");
        public string DisplayName => "顺序执行";

        public WorkflowNodeResult Execute(WorkflowContext context)
        {
            return WorkflowNodeResult.Success("顺序执行节点通过，后续流程输出将按连线顺序执行。");
        }
    }

    [Serializable]
    public sealed class DirectoryNodeConfig
    {
        public string folderAssetPath;
        public string manualPath;
        public string outputKey = "目录路径";
    }

    [WorkflowNodeMetadata("data/directory", "数据/目录")]
    public sealed class DirectoryPathNode : IWorkflowNode, IWorkflowNodeDataReceiver, IWorkflowDataProviderNode
    {
        private WorkflowNodeData nodeData;

        public string NodeId { get; } = Guid.NewGuid().ToString("N");
        public string DisplayName => "目录";

        public void SetNodeData(WorkflowNodeData nodeData)
        {
            this.nodeData = nodeData;
        }

        public WorkflowNodeResult Execute(WorkflowContext context)
        {
            DirectoryNodeConfig config = WorkflowJsonUtility.FromJsonOrDefault<DirectoryNodeConfig>(nodeData?.jsonData);
            string resolvedPath = ResolvePath(config);
            if (string.IsNullOrEmpty(resolvedPath))
            {
                return WorkflowNodeResult.Failure("目录节点未设置有效路径。");
            }

            context.Set(config.outputKey, resolvedPath);
            return WorkflowNodeResult.Success($"目录节点输出: {config.outputKey} = {resolvedPath}");
        }

        public bool TryGetOutputValue(string outputPortName, WorkflowContext context, out object value)
        {
            DirectoryNodeConfig config = WorkflowJsonUtility.FromJsonOrDefault<DirectoryNodeConfig>(nodeData?.jsonData);
            string resolvedPath = ResolvePath(config);
            value = resolvedPath;
            return !string.IsNullOrEmpty(resolvedPath);
        }

        private static string ResolvePath(DirectoryNodeConfig config)
        {
            if (!string.IsNullOrEmpty(config.folderAssetPath) && AssetDatabase.IsValidFolder(config.folderAssetPath))
            {
                return config.folderAssetPath;
            }

            return string.IsNullOrEmpty(config.manualPath) ? string.Empty : config.manualPath.Replace("\\", "/");
        }
    }

    [Serializable]
    public sealed class PrefabAssetNodeConfig
    {
        public string prefabAssetPath;
    }

    [WorkflowNodeMetadata("data/prefab-asset", "数据/Prefab资源")]
    public sealed class PrefabAssetNode : IWorkflowNode, IWorkflowNodeDataReceiver, IWorkflowDataProviderNode
    {
        private WorkflowNodeData nodeData;

        public string NodeId { get; } = Guid.NewGuid().ToString("N");
        public string DisplayName => "Prefab资源";

        public void SetNodeData(WorkflowNodeData nodeData)
        {
            this.nodeData = nodeData;
        }

        public WorkflowNodeResult Execute(WorkflowContext context)
        {
            return TryGetOutputValue("预制体资源", context, out object value) && value is GameObject prefab
                ? WorkflowNodeResult.Success($"Prefab资源节点输出: {AssetDatabase.GetAssetPath(prefab)}")
                : WorkflowNodeResult.Failure("Prefab资源节点未设置有效 Prefab。");
        }

        public bool TryGetOutputValue(string outputPortName, WorkflowContext context, out object value)
        {
            PrefabAssetNodeConfig config = WorkflowJsonUtility.FromJsonOrDefault<PrefabAssetNodeConfig>(nodeData?.jsonData);
            value = string.IsNullOrEmpty(config.prefabAssetPath)
                ? null
                : AssetDatabase.LoadAssetAtPath<GameObject>(config.prefabAssetPath);
            return value != null;
        }
    }
}
