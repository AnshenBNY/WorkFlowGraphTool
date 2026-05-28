using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using WorkFlowTool.Core;
using WorkFlowTool.Nodes;

namespace WorkFlowTool.Graph
{
    public sealed class WorkflowGraphNodeView : Node
    {
        private readonly Action<WorkflowGraphNodeView> setEntryCallback;

        public WorkflowGraphNodeView(
            string guid,
            string nodeType,
            string jsonData,
            Vector2 position,
            Action<WorkflowGraphNodeView> setEntryCallback,
            Action saveCallback)
        {
            Guid = string.IsNullOrEmpty(guid) ? System.Guid.NewGuid().ToString("N") : guid;
            NodeType = nodeType;
            JsonData = jsonData;
            this.setEntryCallback = setEntryCallback;
            this.saveCallback = saveCallback;

            title = GetNodeTitle(nodeType);
            BuildPorts(nodeType);
            BuildNodeConfigUI();

            SetPosition(new Rect(position, new Vector2(240, 120)));
            RefreshExpandedState();
            RefreshPorts();
        }

        private readonly Action saveCallback;

        public string Guid { get; }
        public string NodeType { get; }
        public string JsonData { get; private set; }
        public IReadOnlyList<Port> InputPorts => inputPorts;
        public IReadOnlyList<Port> OutputPorts => outputPorts;

        private readonly List<Port> inputPorts = new List<Port>();
        private readonly List<Port> outputPorts = new List<Port>();

        public void SetEntryState(bool isEntry)
        {
            title = isEntry ? $"{GetNodeTitle(NodeType)}  [入口]" : GetNodeTitle(NodeType);
        }

        public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
        {
            base.BuildContextualMenu(evt);
            evt.menu.AppendAction("设为入口节点", _ => setEntryCallback?.Invoke(this));
        }

        public Port GetPort(string portName, Direction direction)
        {
            return direction == Direction.Input
                ? inputPorts.FirstOrDefault(port => IsMatchingPort(port, portName))
                : outputPorts.FirstOrDefault(port => IsMatchingPort(port, portName));
        }

        private void BuildPorts(string nodeType)
        {
            foreach (WorkflowPortDefinition portDefinition in WorkflowNodeRegistry.GetPortDefinitions(nodeType))
            {
                Port port = CreatePort(portDefinition);
                port.userData = portDefinition;

                if (portDefinition.Direction == Direction.Input)
                {
                    inputPorts.Add(port);
                    inputContainer.Add(port);
                }
                else
                {
                    outputPorts.Add(port);
                    outputContainer.Add(port);
                }
            }
        }

        private void BuildNodeConfigUI()
        {
            if (NodeType != "data/directory")
            {
                if (NodeType == "data/prefab-asset")
                {
                    BuildPrefabAssetConfigUI();
                }
                return;
            }

            DirectoryNodeConfig config = WorkflowJsonUtility.FromJsonOrDefault<DirectoryNodeConfig>(JsonData);

            ObjectField folderField = new ObjectField("文件夹")
            {
                objectType = typeof(DefaultAsset),
                allowSceneObjects = false,
                value = string.IsNullOrEmpty(config.folderAssetPath)
                    ? null
                    : AssetDatabase.LoadAssetAtPath<DefaultAsset>(config.folderAssetPath)
            };
            folderField.RegisterValueChangedCallback(evt =>
            {
                config.folderAssetPath = evt.newValue == null ? string.Empty : AssetDatabase.GetAssetPath(evt.newValue);
                JsonData = JsonUtility.ToJson(config);
                saveCallback?.Invoke();
            });

            TextField pathField = new TextField("路径")
            {
                value = config.manualPath ?? string.Empty
            };
            pathField.RegisterValueChangedCallback(evt =>
            {
                config.manualPath = evt.newValue;
                JsonData = JsonUtility.ToJson(config);
                saveCallback?.Invoke();
            });

            TextField keyField = new TextField("输出键")
            {
                value = string.IsNullOrEmpty(config.outputKey) ? "目录路径" : config.outputKey
            };
            keyField.RegisterValueChangedCallback(evt =>
            {
                config.outputKey = string.IsNullOrEmpty(evt.newValue) ? "目录路径" : evt.newValue;
                JsonData = JsonUtility.ToJson(config);
                saveCallback?.Invoke();
            });

            extensionContainer.Add(folderField);
            extensionContainer.Add(pathField);
            extensionContainer.Add(keyField);
        }

        private void BuildPrefabAssetConfigUI()
        {
            PrefabAssetNodeConfig config = WorkflowJsonUtility.FromJsonOrDefault<PrefabAssetNodeConfig>(JsonData);

            ObjectField prefabField = new ObjectField("Prefab资源")
            {
                objectType = typeof(GameObject),
                allowSceneObjects = false,
                value = string.IsNullOrEmpty(config.prefabAssetPath)
                    ? null
                    : AssetDatabase.LoadAssetAtPath<GameObject>(config.prefabAssetPath)
            };
            prefabField.RegisterValueChangedCallback(evt =>
            {
                config.prefabAssetPath = evt.newValue == null ? string.Empty : AssetDatabase.GetAssetPath(evt.newValue);
                JsonData = JsonUtility.ToJson(config);
                saveCallback?.Invoke();
            });

            extensionContainer.Add(prefabField);
        }

        private static Port CreatePort(WorkflowPortDefinition portDefinition)
        {
            Type portType = GetPortSystemType(portDefinition.Type);
            Port port = Port.Create<Edge>(
                Orientation.Horizontal,
                portDefinition.Direction,
                portDefinition.Capacity,
                portType);
            port.portName = $"{portDefinition.Name} ({portDefinition.Type})";
            return port;
        }

        private static Type GetPortSystemType(string workflowPortType)
        {
            if (workflowPortType == WorkflowPortTypes.DirectoryPath)
            {
                return typeof(string);
            }

            if (workflowPortType == WorkflowPortTypes.PrefabAsset ||
                workflowPortType == WorkflowPortTypes.PrefabInstance)
            {
                return typeof(GameObject);
            }

            return typeof(bool);
        }

        private static bool IsMatchingPort(Port port, string portName)
        {
            if (port == null)
            {
                return false;
            }

            if (port.portName == portName)
            {
                return true;
            }

            return port.userData is WorkflowPortDefinition definition &&
                   (definition.Name == portName || IsLegacyPortAlias(definition.Name, portName));
        }

        private static bool IsLegacyPortAlias(string currentName, string savedName)
        {
            return (currentName == "流程输入" && savedName == "Flow In") ||
                   (currentName == "流程输出" && savedName == "Flow Out") ||
                   (currentName == "目录路径" && savedName == "Directory Path") ||
                   (currentName == "预制体资源" && savedName == "Prefab Asset") ||
                   (currentName == "源预制体" && savedName == "Source Prefab") ||
                   (currentName == "输出目录" && savedName == "Output Directory") ||
                   (currentName == "输出根目录" && savedName == "Output Directory") ||
                   (currentName == "复制后预制体" && savedName == "Copied Prefab") ||
                   (currentName == "工作预制体" && savedName == "Working Prefab") ||
                   (currentName == "已保存预制体" && savedName == "Saved Prefab") ||
                   (currentName == "材质目录" && savedName == "Materials Directory") ||
                   (currentName == "特效材质目录" && savedName == "Fx Materials Directory") ||
                   (currentName == "网格目录" && savedName == "Meshes Directory") ||
                   (currentName == "图文资源目录" && savedName == "Image Text Directory") ||
                   (currentName == "材质扫描目录" && savedName == "Material Source Directory") ||
                   (currentName == "贴图目录" && savedName == "Textures Directory") ||
                   (currentName == "动画目录" && savedName == "Animations Directory");
        }

        private static string GetNodeTitle(string nodeType)
        {
            return WorkflowNodeRegistry.TryGetMetadata(nodeType, out WorkflowNodeMetadataAttribute metadata)
                ? metadata.MenuPath
                : nodeType;
        }
    }
}
