using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;
using WorkFlowTool.Core;

namespace WorkFlowTool.Graph
{
    public sealed class WorkflowGraphView : GraphView
    {
        private WorkflowGraphAsset graphAsset;

        public WorkflowGraphView()
        {
            style.flexGrow = 1;

            SetupZoom(ContentZoomer.DefaultMinScale, ContentZoomer.DefaultMaxScale);
            this.AddManipulator(new ContentDragger());
            this.AddManipulator(new SelectionDragger());
            this.AddManipulator(new RectangleSelector());

            GridBackground grid = new GridBackground();
            Insert(0, grid);
            grid.StretchToParentSize();
        }

        public void Load(WorkflowGraphAsset asset)
        {
            graphAsset = asset;
            graphViewChanged = OnGraphViewChanged;
            DeleteElements(graphElements.ToList());

            if (graphAsset == null)
            {
                return;
            }

            foreach (WorkflowNodeData nodeData in graphAsset.nodes)
            {
                AddElement(CreateNodeView(nodeData.guid, nodeData.nodeType, nodeData.jsonData, nodeData.position));
            }

            foreach (WorkflowEdgeData edgeData in graphAsset.edges)
            {
                WorkflowGraphNodeView fromNode = FindNode(edgeData.fromNodeGuid);
                WorkflowGraphNodeView toNode = FindNode(edgeData.toNodeGuid);
                if (fromNode == null || toNode == null)
                {
                    continue;
                }

                Port outputPort = fromNode.GetPort(edgeData.outputPort, Direction.Output);
                Port inputPort = toNode.GetPort(edgeData.inputPort, Direction.Input);
                if (outputPort != null && inputPort != null)
                {
                    AddElement(outputPort.ConnectTo(inputPort));
                }
            }

            RefreshEntryStates();
        }

        public void Save()
        {
            if (graphAsset == null)
            {
                return;
            }

            graphAsset.nodes.Clear();
            graphAsset.edges.Clear();

            foreach (WorkflowGraphNodeView nodeView in nodes.ToList().OfType<WorkflowGraphNodeView>())
            {
                Rect position = nodeView.GetPosition();
                graphAsset.nodes.Add(new WorkflowNodeData
                {
                    guid = nodeView.Guid,
                    nodeType = nodeView.NodeType,
                    position = position.position,
                    jsonData = nodeView.JsonData
                });
            }

            foreach (Edge edge in edges.ToList())
            {
                if (edge.output?.node is WorkflowGraphNodeView fromNode &&
                    edge.input?.node is WorkflowGraphNodeView toNode)
                {
                    graphAsset.edges.Add(new WorkflowEdgeData
                    {
                        fromNodeGuid = fromNode.Guid,
                        toNodeGuid = toNode.Guid,
                        outputPort = GetSavedPortName(edge.output),
                        inputPort = GetSavedPortName(edge.input)
                    });
                }
            }

            if (string.IsNullOrEmpty(graphAsset.entryNodeGuid) ||
                graphAsset.nodes.All(node => node.guid != graphAsset.entryNodeGuid))
            {
                graphAsset.entryNodeGuid = graphAsset.nodes.Count > 0 ? graphAsset.nodes[0].guid : string.Empty;
            }

            EditorUtility.SetDirty(graphAsset);
            AssetDatabase.SaveAssets();
            RefreshEntryStates();
        }

        public void AddNode(string nodeType, Vector2 graphMousePosition)
        {
            if (graphAsset == null || string.IsNullOrEmpty(nodeType))
            {
                return;
            }

            WorkflowGraphNodeView nodeView = CreateNodeView(
                System.Guid.NewGuid().ToString("N"),
                nodeType,
                string.Empty,
                graphMousePosition);

            AddElement(nodeView);
            if (string.IsNullOrEmpty(graphAsset.entryNodeGuid))
            {
                graphAsset.entryNodeGuid = nodeView.Guid;
            }

            Save();
        }

        public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
        {
            string startType = GetPortType(startPort);
            return ports.ToList()
                .Where(port => port.direction != startPort.direction &&
                               port.node != startPort.node &&
                               GetPortType(port) == startType)
                .ToList();
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            base.BuildContextualMenu(evt);
            if (graphAsset == null)
            {
                evt.menu.AppendAction(
                    "Create Node/请先选择或新建工作流图",
                    _ => { },
                    _ => DropdownMenuAction.Status.Disabled);
                return;
            }

            Vector2 mousePosition = contentViewContainer.WorldToLocal(evt.mousePosition);
            foreach (WorkflowNodeDescriptor descriptor in WorkflowNodeRegistry.NodeDescriptors)
            {
                evt.menu.AppendAction(
                    $"Create Node/{descriptor.MenuPath}",
                    _ => AddNode(descriptor.TypeId, mousePosition));
            }
        }

        private WorkflowGraphNodeView CreateNodeView(string guid, string nodeType, Vector2 position)
        {
            return CreateNodeView(guid, nodeType, string.Empty, position);
        }

        private WorkflowGraphNodeView CreateNodeView(string guid, string nodeType, string jsonData, Vector2 position)
        {
            return new WorkflowGraphNodeView(guid, nodeType, jsonData, position, SetEntryNode, Save);
        }

        private void SetEntryNode(WorkflowGraphNodeView nodeView)
        {
            if (graphAsset == null || nodeView == null)
            {
                return;
            }

            graphAsset.entryNodeGuid = nodeView.Guid;
            Save();
        }

        private GraphViewChange OnGraphViewChanged(GraphViewChange change)
        {
            if (graphAsset == null)
            {
                return change;
            }

            EditorApplication.delayCall += Save;
            return change;
        }

        private WorkflowGraphNodeView FindNode(string guid)
        {
            return nodes.ToList()
                .OfType<WorkflowGraphNodeView>()
                .FirstOrDefault(node => node.Guid == guid);
        }

        private static string GetPortType(Port port)
        {
            return port?.userData is WorkflowPortDefinition definition ? definition.Type : string.Empty;
        }

        private static string GetSavedPortName(Port port)
        {
            return port?.userData is WorkflowPortDefinition definition ? definition.Name : port?.portName;
        }

        private void RefreshEntryStates()
        {
            foreach (WorkflowGraphNodeView nodeView in nodes.ToList().OfType<WorkflowGraphNodeView>())
            {
                nodeView.SetEntryState(graphAsset != null && nodeView.Guid == graphAsset.entryNodeGuid);
            }
        }
    }
}
