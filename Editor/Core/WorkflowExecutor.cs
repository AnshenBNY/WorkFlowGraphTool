using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace WorkFlowTool.Core
{
    public sealed class WorkflowExecutor
    {
        public bool StopOnFailure { get; set; } = true;
        public bool EnableStepTiming { get; set; } = true;

        public WorkflowNodeResult ExecuteLinear(IEnumerable<IWorkflowNode> nodes, WorkflowContext context)
        {
            if (nodes == null)
            {
                return WorkflowNodeResult.Failure("Workflow node list is null.");
            }

            foreach (IWorkflowNode node in nodes)
            {
                if (node == null)
                {
                    continue;
                }

                WorkflowNodeResult result = ExecuteNode(node, context);

                if (!result.Succeeded)
                {
                    context.Log($"节点失败: {node.DisplayName} - {result.Message}");
                    if (StopOnFailure)
                    {
                        return result;
                    }
                }
                else if (!string.IsNullOrEmpty(result.Message))
                {
                    context.Log(result.Message);
                }
            }

            return WorkflowNodeResult.Success("工作流执行完成。");
        }

        public WorkflowNodeResult ExecuteGraph(WorkflowGraphAsset graphAsset, WorkflowContext context)
        {
            if (graphAsset == null)
            {
                return WorkflowNodeResult.Failure("Workflow graph asset is null.");
            }

            WorkflowNodeResult buildResult = BuildLinearNodeDataFromGraph(graphAsset, out List<WorkflowNodeData> nodeDataList);
            if (!buildResult.Succeeded)
            {
                return buildResult;
            }

            Dictionary<string, WorkflowNodeData> nodeMap = graphAsset.nodes
                .Where(node => !string.IsNullOrEmpty(node.guid))
                .ToDictionary(node => node.guid, node => node);

            foreach (WorkflowNodeData nodeData in nodeDataList)
            {
                ApplyDataInputs(nodeData, graphAsset, nodeMap, context);
                IWorkflowNode node = CreateNode(nodeData);
                WorkflowNodeResult result = ExecuteNode(node, context);
                if (!result.Succeeded && StopOnFailure)
                {
                    return result;
                }
            }

            return WorkflowNodeResult.Success("工作流执行完成。");
        }

        private static WorkflowNodeResult BuildLinearNodeDataFromGraph(
            WorkflowGraphAsset graphAsset,
            out List<WorkflowNodeData> nodes)
        {
            nodes = new List<WorkflowNodeData>();
            if (graphAsset.nodes == null || graphAsset.nodes.Count == 0)
            {
                return WorkflowNodeResult.Failure("工作流图中没有节点。");
            }

            Dictionary<string, WorkflowNodeData> nodeMap = graphAsset.nodes
                .Where(node => !string.IsNullOrEmpty(node.guid))
                .ToDictionary(node => node.guid, node => node);

            string currentGuid = !string.IsNullOrEmpty(graphAsset.entryNodeGuid)
                ? graphAsset.entryNodeGuid
                : graphAsset.nodes[0].guid;

            if (string.IsNullOrEmpty(currentGuid) || !nodeMap.ContainsKey(currentGuid))
            {
                return WorkflowNodeResult.Failure("工作流入口节点无效。");
            }

            HashSet<string> visited = new HashSet<string>();
            while (!string.IsNullOrEmpty(currentGuid))
            {
                if (!visited.Add(currentGuid))
                {
                    return WorkflowNodeResult.Failure("工作流中存在循环，当前阶段只支持线性流程。");
                }

                WorkflowNodeData nodeData = nodeMap[currentGuid];
                if (string.IsNullOrEmpty(nodeData.nodeType))
                {
                    return WorkflowNodeResult.Failure($"节点 {currentGuid} 缺少节点类型。");
                }

                nodes.Add(nodeData);

                List<WorkflowEdgeData> nextEdges = graphAsset.edges
                    .Where(edge => edge.fromNodeGuid == currentGuid && IsFlowOutput(edge.outputPort))
                    .OrderBy(edge => GetNodeSortPosition(nodeMap, edge.toNodeGuid).x)
                    .ThenBy(edge => GetNodeSortPosition(nodeMap, edge.toNodeGuid).y)
                    .ToList();

                if (nextEdges.Count == 0)
                {
                    break;
                }

                if (nextEdges.Count > 1 && nodeData.nodeType != "behavior/sequence")
                {
                    return WorkflowNodeResult.Failure("只有顺序执行节点允许连接多个流程输出。");
                }

                if (nextEdges.Count > 1)
                {
                    foreach (WorkflowEdgeData edge in nextEdges)
                    {
                        WorkflowNodeResult branchResult = AppendLinearBranch(
                            edge.toNodeGuid,
                            graphAsset,
                            nodeMap,
                            visited,
                            nodes);
                        if (!branchResult.Succeeded)
                        {
                            return branchResult;
                        }
                    }

                    break;
                }

                currentGuid = nextEdges[0].toNodeGuid;
                if (!nodeMap.ContainsKey(currentGuid))
                {
                    return WorkflowNodeResult.Failure("工作流连线指向了不存在的节点。");
                }
            }

            return WorkflowNodeResult.Success();
        }

        private static WorkflowNodeResult AppendLinearBranch(
            string startGuid,
            WorkflowGraphAsset graphAsset,
            Dictionary<string, WorkflowNodeData> nodeMap,
            HashSet<string> visited,
            List<WorkflowNodeData> nodes)
        {
            string currentGuid = startGuid;
            while (!string.IsNullOrEmpty(currentGuid))
            {
                if (!nodeMap.ContainsKey(currentGuid))
                {
                    return WorkflowNodeResult.Failure("工作流连线指向了不存在的节点。");
                }

                if (!visited.Add(currentGuid))
                {
                    return WorkflowNodeResult.Failure("工作流中存在循环，当前阶段不支持循环流程。");
                }

                WorkflowNodeData nodeData = nodeMap[currentGuid];
                nodes.Add(nodeData);

                List<WorkflowEdgeData> nextEdges = graphAsset.edges
                    .Where(edge => edge.fromNodeGuid == currentGuid && IsFlowOutput(edge.outputPort))
                    .OrderBy(edge => GetNodeSortPosition(nodeMap, edge.toNodeGuid).x)
                    .ThenBy(edge => GetNodeSortPosition(nodeMap, edge.toNodeGuid).y)
                    .ToList();

                if (nextEdges.Count == 0)
                {
                    return WorkflowNodeResult.Success();
                }

                if (nextEdges.Count > 1 && nodeData.nodeType != "behavior/sequence")
                {
                    return WorkflowNodeResult.Failure("只有顺序执行节点允许连接多个流程输出。");
                }

                if (nextEdges.Count > 1)
                {
                    foreach (WorkflowEdgeData edge in nextEdges)
                    {
                        WorkflowNodeResult branchResult = AppendLinearBranch(
                            edge.toNodeGuid,
                            graphAsset,
                            nodeMap,
                            visited,
                            nodes);
                        if (!branchResult.Succeeded)
                        {
                            return branchResult;
                        }
                    }

                    return WorkflowNodeResult.Success();
                }

                currentGuid = nextEdges[0].toNodeGuid;
            }

            return WorkflowNodeResult.Success();
        }

        private static bool IsFlowOutput(string outputPort)
        {
            return string.IsNullOrEmpty(outputPort) ||
                   outputPort == "Out" ||
                   outputPort == "Flow Out" ||
                   outputPort == "流程输出" ||
                   outputPort.StartsWith("流程输出 ") ||
                   outputPort.StartsWith("Flow Out ");
        }

        private WorkflowNodeResult ExecuteNode(IWorkflowNode node, WorkflowContext context)
        {
            WorkflowNodeResult result;
            Stopwatch stopwatch = EnableStepTiming ? Stopwatch.StartNew() : null;

            try
            {
                context.Log($"开始节点: {node.DisplayName}");
                result = node.Execute(context);
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogException(ex);
                result = WorkflowNodeResult.Failure(ex.Message);
            }
            finally
            {
                if (stopwatch != null)
                {
                    stopwatch.Stop();
                    context.Log($"节点耗时: {node.DisplayName} - {stopwatch.ElapsedMilliseconds} ms");
                }
            }

            if (!result.Succeeded)
            {
                context.Log($"节点失败: {node.DisplayName} - {result.Message}");
            }
            else if (!string.IsNullOrEmpty(result.Message))
            {
                context.Log(result.Message);
            }

            return result;
        }

        private static IWorkflowNode CreateNode(WorkflowNodeData nodeData)
        {
            IWorkflowNode node = WorkflowNodeRegistry.Create(nodeData.nodeType);
            if (node is IWorkflowNodeDataReceiver dataReceiver)
            {
                dataReceiver.SetNodeData(nodeData);
            }

            return node;
        }

        private static void ApplyDataInputs(
            WorkflowNodeData targetNode,
            WorkflowGraphAsset graphAsset,
            Dictionary<string, WorkflowNodeData> nodeMap,
            WorkflowContext context)
        {
            foreach (WorkflowEdgeData edge in graphAsset.edges.Where(edge =>
                         edge.toNodeGuid == targetNode.guid && !IsFlowOutput(edge.outputPort)))
            {
                if (!nodeMap.TryGetValue(edge.fromNodeGuid, out WorkflowNodeData sourceNodeData))
                {
                    continue;
                }

                IWorkflowNode sourceNode = CreateNode(sourceNodeData);
                IWorkflowDataProviderNode dataProvider = sourceNode as IWorkflowDataProviderNode;
                if (dataProvider == null)
                {
                    continue;
                }

                if (dataProvider.TryGetOutputValue(edge.outputPort, context, out object value))
                {
                    context.Set(WorkflowNodeInputKeys.For(targetNode.guid, edge.inputPort), value);
                }
            }
        }

        private static UnityEngine.Vector2 GetNodeSortPosition(
            Dictionary<string, WorkflowNodeData> nodeMap,
            string nodeGuid)
        {
            return nodeMap.TryGetValue(nodeGuid, out WorkflowNodeData nodeData)
                ? nodeData.position
                : UnityEngine.Vector2.zero;
        }
    }
}
