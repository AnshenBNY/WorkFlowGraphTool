using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor.Experimental.GraphView;

namespace WorkFlowTool.Core
{
    public static class WorkflowNodeRegistry
    {
        private static readonly Dictionary<string, Type> nodeTypes = new Dictionary<string, Type>();
        private static readonly Dictionary<string, WorkflowNodeMetadataAttribute> metadataByTypeId =
            new Dictionary<string, WorkflowNodeMetadataAttribute>();

        public static IReadOnlyDictionary<string, Type> NodeTypes
        {
            get
            {
                EnsureInitialized();
                return nodeTypes;
            }
        }

        public static IEnumerable<WorkflowNodeDescriptor> NodeDescriptors
        {
            get
            {
                EnsureInitialized();
                return metadataByTypeId
                    .Select(pair => new WorkflowNodeDescriptor(pair.Key, pair.Value.MenuPath, nodeTypes[pair.Key]))
                    .OrderBy(descriptor => descriptor.MenuPath);
            }
        }

        public static bool TryGetMetadata(string typeId, out WorkflowNodeMetadataAttribute metadata)
        {
            EnsureInitialized();
            return metadataByTypeId.TryGetValue(typeId, out metadata);
        }

        public static IWorkflowNode Create(string typeId)
        {
            EnsureInitialized();
            if (!nodeTypes.TryGetValue(typeId, out Type nodeType))
            {
                throw new KeyNotFoundException($"Workflow node type not registered: {typeId}");
            }

            return (IWorkflowNode)Activator.CreateInstance(nodeType);
        }

        public static IReadOnlyList<WorkflowPortDefinition> GetPortDefinitions(string typeId)
        {
            if (typeId == "behavior/sequence")
            {
                return new[]
                {
                    new WorkflowPortDefinition("流程输入", WorkflowPortTypes.Flow, Direction.Input, Port.Capacity.Multi),
                    new WorkflowPortDefinition("流程输出", WorkflowPortTypes.Flow, Direction.Output, Port.Capacity.Multi)
                };
            }

            if (typeId == "data/directory")
            {
                return new[]
                {
                    new WorkflowPortDefinition("目录路径", WorkflowPortTypes.DirectoryPath, Direction.Output, Port.Capacity.Multi)
                };
            }

            if (typeId == "data/prefab-asset")
            {
                return new[]
                {
                    new WorkflowPortDefinition("预制体资源", WorkflowPortTypes.PrefabAsset, Direction.Output, Port.Capacity.Multi)
                };
            }

            if (typeId == "prefab-copy/create-folders")
            {
                return new[]
                {
                    new WorkflowPortDefinition("流程输入", WorkflowPortTypes.Flow, Direction.Input, Port.Capacity.Multi),
                    new WorkflowPortDefinition("输出根目录", WorkflowPortTypes.DirectoryPath, Direction.Input, Port.Capacity.Single),
                    new WorkflowPortDefinition("流程输出", WorkflowPortTypes.Flow, Direction.Output, Port.Capacity.Single),
                    new WorkflowPortDefinition("预制体目录", WorkflowPortTypes.DirectoryPath, Direction.Output, Port.Capacity.Multi),
                    new WorkflowPortDefinition("材质目录", WorkflowPortTypes.DirectoryPath, Direction.Output, Port.Capacity.Multi),
                    new WorkflowPortDefinition("特效材质目录", WorkflowPortTypes.DirectoryPath, Direction.Output, Port.Capacity.Multi),
                    new WorkflowPortDefinition("网格目录", WorkflowPortTypes.DirectoryPath, Direction.Output, Port.Capacity.Multi),
                    new WorkflowPortDefinition("图文资源目录", WorkflowPortTypes.DirectoryPath, Direction.Output, Port.Capacity.Multi),
                    new WorkflowPortDefinition("贴图目录", WorkflowPortTypes.DirectoryPath, Direction.Output, Port.Capacity.Multi),
                    new WorkflowPortDefinition("动画目录", WorkflowPortTypes.DirectoryPath, Direction.Output, Port.Capacity.Multi)
                };
            }

            if (typeId == "prefab-copy/copy-root-prefab")
            {
                return new[]
                {
                    new WorkflowPortDefinition("流程输入", WorkflowPortTypes.Flow, Direction.Input, Port.Capacity.Multi),
                    new WorkflowPortDefinition("源预制体", WorkflowPortTypes.PrefabAsset, Direction.Input, Port.Capacity.Single),
                    new WorkflowPortDefinition("输出目录", WorkflowPortTypes.DirectoryPath, Direction.Input, Port.Capacity.Single),
                    new WorkflowPortDefinition("流程输出", WorkflowPortTypes.Flow, Direction.Output, Port.Capacity.Single),
                    new WorkflowPortDefinition("复制后预制体", WorkflowPortTypes.PrefabInstance, Direction.Output, Port.Capacity.Multi)
                };
            }

            if (typeId == "prefab-copy/copy-mesh-renderer-materials")
            {
                return CreatePrefabProcessingPorts("材质目录");
            }

            if (typeId == "prefab-copy/copy-particle-materials")
            {
                return CreatePrefabProcessingPorts("特效材质目录");
            }

            if (typeId == "prefab-copy/copy-particle-meshes" ||
                typeId == "prefab-copy/copy-mesh-filter-meshes")
            {
                return CreatePrefabProcessingPorts("网格目录");
            }

            if (typeId == "prefab-copy/copy-image-text-resources")
            {
                return CreatePrefabProcessingPorts("图文资源目录");
            }

            if (typeId == "prefab-copy/copy-material-textures")
            {
                return new[]
                {
                    new WorkflowPortDefinition("流程输入", WorkflowPortTypes.Flow, Direction.Input, Port.Capacity.Multi),
                    new WorkflowPortDefinition("材质扫描目录", WorkflowPortTypes.DirectoryPath, Direction.Input, Port.Capacity.Single),
                    new WorkflowPortDefinition("贴图目录", WorkflowPortTypes.DirectoryPath, Direction.Input, Port.Capacity.Single),
                    new WorkflowPortDefinition("流程输出", WorkflowPortTypes.Flow, Direction.Output, Port.Capacity.Single)
                };
            }

            if (typeId == "prefab-copy/copy-animation-timeline")
            {
                return CreatePrefabProcessingPorts("动画目录");
            }

            if (typeId == "prefab-copy/save-prefab")
            {
                return new[]
                {
                    new WorkflowPortDefinition("流程输入", WorkflowPortTypes.Flow, Direction.Input, Port.Capacity.Multi),
                    new WorkflowPortDefinition("工作预制体", WorkflowPortTypes.PrefabInstance, Direction.Input, Port.Capacity.Single),
                    new WorkflowPortDefinition("流程输出", WorkflowPortTypes.Flow, Direction.Output, Port.Capacity.Single),
                    new WorkflowPortDefinition("已保存预制体", WorkflowPortTypes.PrefabInstance, Direction.Output, Port.Capacity.Multi)
                };
            }

            return new[]
            {
                new WorkflowPortDefinition("流程输入", WorkflowPortTypes.Flow, Direction.Input, Port.Capacity.Multi),
                new WorkflowPortDefinition("流程输出", WorkflowPortTypes.Flow, Direction.Output, Port.Capacity.Single)
            };
        }

        private static IReadOnlyList<WorkflowPortDefinition> CreatePrefabProcessingPorts(string directoryPortName)
        {
            return new[]
            {
                new WorkflowPortDefinition("流程输入", WorkflowPortTypes.Flow, Direction.Input, Port.Capacity.Multi),
                new WorkflowPortDefinition("工作预制体", WorkflowPortTypes.PrefabInstance, Direction.Input, Port.Capacity.Single),
                new WorkflowPortDefinition(directoryPortName, WorkflowPortTypes.DirectoryPath, Direction.Input, Port.Capacity.Single),
                new WorkflowPortDefinition("流程输出", WorkflowPortTypes.Flow, Direction.Output, Port.Capacity.Single),
                new WorkflowPortDefinition("工作预制体", WorkflowPortTypes.PrefabInstance, Direction.Output, Port.Capacity.Multi)
            };
        }

        private static void EnsureInitialized()
        {
            if (nodeTypes.Count > 0)
            {
                return;
            }

            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = ex.Types.Where(type => type != null).ToArray();
                }

                foreach (Type type in types)
                {
                    if (type.IsAbstract || !typeof(IWorkflowNode).IsAssignableFrom(type))
                    {
                        continue;
                    }

                    WorkflowNodeMetadataAttribute metadata = type.GetCustomAttribute<WorkflowNodeMetadataAttribute>();
                    if (metadata == null)
                    {
                        continue;
                    }

                    nodeTypes[metadata.TypeId] = type;
                    metadataByTypeId[metadata.TypeId] = metadata;
                }
            }
        }
    }

    public readonly struct WorkflowNodeDescriptor
    {
        public WorkflowNodeDescriptor(string typeId, string menuPath, Type nodeType)
        {
            TypeId = typeId;
            MenuPath = menuPath;
            NodeType = nodeType;
        }

        public string TypeId { get; }
        public string MenuPath { get; }
        public Type NodeType { get; }
    }
}
