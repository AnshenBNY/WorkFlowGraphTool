using UnityEditor;
using WorkFlowTool.Core;

namespace WorkFlowTool.PrefabCopy.Nodes
{
    public abstract class PrefabCopyNodeBase : IWorkflowNode, IWorkflowNodeDataReceiver, IWorkflowDataProviderNode
    {
        private WorkflowNodeData nodeData;

        public string NodeId { get; } = System.Guid.NewGuid().ToString("N");
        public abstract string DisplayName { get; }

        public abstract WorkflowNodeResult Execute(WorkflowContext context);

        public void SetNodeData(WorkflowNodeData nodeData)
        {
            this.nodeData = nodeData;
        }

        public virtual bool TryGetOutputValue(string outputPortName, WorkflowContext context, out object value)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            if (IsAny(outputPortName, "复制后预制体", "Copied Prefab") ||
                IsAny(outputPortName, "工作预制体", "Working Prefab") ||
                IsAny(outputPortName, "已保存预制体", "Saved Prefab"))
            {
                value = prefabContext.WorkingPrefabInstance;
                return value != null;
            }

            if (TryGetFolderOutput(prefabContext, outputPortName, out string folderPath))
            {
                value = folderPath;
                return !string.IsNullOrEmpty(folderPath);
            }

            value = null;
            return false;
        }

        protected PrefabCopyContext GetPrefabCopyContext(WorkflowContext context)
        {
            if (!context.TryGet(PrefabCopyContextKeys.PrefabCopy, out PrefabCopyContext prefabContext))
            {
                prefabContext = new PrefabCopyContext();
                context.Set(PrefabCopyContextKeys.PrefabCopy, prefabContext);
            }

            ApplyPortInputs(context, prefabContext);
            return prefabContext;
        }

        protected static WorkflowNodeResult Success(string message = null)
        {
            return WorkflowNodeResult.Success(message);
        }

        private void ApplyPortInputs(WorkflowContext context, PrefabCopyContext prefabContext)
        {
            if (nodeData == null)
            {
                return;
            }

            if (TryGetAnyInput(context, out UnityEngine.GameObject sourcePrefab, "源预制体", "Source Prefab"))
            {
                prefabContext.SourcePrefab = sourcePrefab;
            }

            if (TryGetAnyInput(context, out UnityEngine.GameObject workingPrefab, "工作预制体", "Working Prefab"))
            {
                prefabContext.WorkingPrefabInstance = workingPrefab;
            }

            if (TryGetAnyInput(context, out string outputRootDirectory, "输出根目录"))
            {
                prefabContext.OutputRootPath = outputRootDirectory;
            }

            if (TryGetAnyInput(context, out string prefabOutputDirectory, "输出目录", "Output Directory"))
            {
                prefabContext.PrefabsPath = prefabOutputDirectory;
            }

            if (TryGetAnyInput(context, out string materialsDirectory, "材质目录", "Materials Directory"))
            {
                prefabContext.MaterialsPath = materialsDirectory;
            }

            if (TryGetAnyInput(context, out string fxMaterialsDirectory, "特效材质目录", "Fx Materials Directory"))
            {
                prefabContext.FxMaterialsPath = fxMaterialsDirectory;
            }

            if (TryGetAnyInput(context, out string meshesDirectory, "网格目录", "Meshes Directory"))
            {
                prefabContext.MeshesPath = meshesDirectory;
            }

            if (TryGetAnyInput(context, out string imageTextDirectory, "图文资源目录", "Image Text Directory"))
            {
                prefabContext.ImageTextPath = imageTextDirectory;
            }

            if (TryGetAnyInput(context, out string materialSourceDirectory, "材质扫描目录", "Material Source Directory"))
            {
                prefabContext.TextureMaterialSourcePath = materialSourceDirectory;
            }

            if (TryGetAnyInput(context, out string texturesDirectory, "贴图目录", "Textures Directory"))
            {
                prefabContext.TexturesPath = texturesDirectory;
            }

            if (TryGetAnyInput(context, out string animationsDirectory, "动画目录", "Animations Directory"))
            {
                prefabContext.AnimationsPath = animationsDirectory;
            }
        }

        private bool TryGetAnyInput<T>(WorkflowContext context, out T value, params string[] portNames)
        {
            foreach (string portName in portNames)
            {
                if (context.TryGet(WorkflowNodeInputKeys.For(nodeData.guid, portName), out value))
                {
                    return true;
                }
            }

            value = default;
            return false;
        }

        private static bool TryGetFolderOutput(PrefabCopyContext prefabContext, string outputPortName, out string folderPath)
        {
            if (IsAny(outputPortName, "预制体目录"))
            {
                folderPath = prefabContext.PrefabsPath;
                return true;
            }

            if (IsAny(outputPortName, "材质目录"))
            {
                folderPath = prefabContext.MaterialsPath;
                return true;
            }

            if (IsAny(outputPortName, "特效材质目录"))
            {
                folderPath = prefabContext.FxMaterialsPath;
                return true;
            }

            if (IsAny(outputPortName, "网格目录"))
            {
                folderPath = prefabContext.MeshesPath;
                return true;
            }

            if (IsAny(outputPortName, "图文资源目录"))
            {
                folderPath = prefabContext.ImageTextPath;
                return true;
            }

            if (IsAny(outputPortName, "贴图目录"))
            {
                folderPath = prefabContext.TexturesPath;
                return true;
            }

            if (IsAny(outputPortName, "动画目录"))
            {
                folderPath = prefabContext.AnimationsPath;
                return true;
            }

            folderPath = null;
            return false;
        }

        private static bool IsAny(string value, params string[] candidates)
        {
            foreach (string candidate in candidates)
            {
                if (value == candidate)
                {
                    return true;
                }
            }

            return false;
        }
    }

    [WorkflowNodeMetadata("prefab-copy/validate-input", "Prefab复制/校验输入")]
    public sealed class ValidatePrefabCopyInputNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "校验 PrefabCopy 输入";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            if (prefabContext.SourcePrefab == null)
            {
                return WorkflowNodeResult.Failure("请设置源 Prefab。");
            }

            string sourcePath = AssetDatabase.GetAssetPath(prefabContext.SourcePrefab);
            if (string.IsNullOrEmpty(sourcePath))
            {
                return WorkflowNodeResult.Failure("源对象必须是 Project 中的 Prefab 资源，不能是场景实例。");
            }

            if (string.IsNullOrEmpty(prefabContext.OutputRootPath) ||
                !AssetDatabase.IsValidFolder(prefabContext.OutputRootPath))
            {
                return WorkflowNodeResult.Failure("请设置有效的输出目录。");
            }

            return Success("PrefabCopy 输入校验通过。");
        }
    }

    [WorkflowNodeMetadata("prefab-copy/create-folders", "Prefab复制/创建分类目录")]
    public sealed class CreatePrefabCopyFoldersNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "创建 PrefabCopy 分类目录";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            prefabContext.GetLegacyService().SetupCategorizedOutputPaths(prefabContext);
            return Success("PrefabCopy 分类目录创建完成。");
        }
    }

    [WorkflowNodeMetadata("prefab-copy/copy-root-prefab", "Prefab复制/复制根Prefab")]
    public sealed class CopyRootPrefabNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "复制根 Prefab";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            prefabContext.GetLegacyService().CopyRootPrefab(prefabContext);
            return prefabContext.WorkingPrefabInstance == null
                ? WorkflowNodeResult.Failure("复制根 Prefab 失败。")
                : Success("根 Prefab 复制完成。");
        }
    }

    [WorkflowNodeMetadata("prefab-copy/copy-mesh-renderer-materials", "Prefab复制/复制MeshRenderer材质")]
    public sealed class CopyMeshRendererMaterialsNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "复制 MeshRenderer 材质";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            prefabContext.GetLegacyService().CopyMeshRendererMaterials(prefabContext);
            return Success("MeshRenderer 材质复制完成。");
        }
    }

    [WorkflowNodeMetadata("prefab-copy/copy-particle-materials", "Prefab复制/复制粒子材质")]
    public sealed class CopyParticleMaterialsNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "复制粒子材质";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            prefabContext.GetLegacyService().CopyParticleMaterials(prefabContext);
            return Success("粒子材质复制完成。");
        }
    }

    [WorkflowNodeMetadata("prefab-copy/copy-particle-meshes", "Prefab复制/复制粒子网格")]
    public sealed class CopyParticleMeshesNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "复制粒子网格";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            prefabContext.GetLegacyService().CopyParticleMeshes(prefabContext);
            return Success("粒子网格复制完成。");
        }
    }

    [WorkflowNodeMetadata("prefab-copy/copy-image-text-resources", "Prefab复制/复制ImageText资源")]
    public sealed class CopyImageTextResourcesNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "复制 Image/Text 资源";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            string status = prefabContext.GetLegacyService().CopyImageTextResources(prefabContext);
            return Success(status);
        }
    }

    [WorkflowNodeMetadata("prefab-copy/copy-material-textures", "Prefab复制/复制材质贴图")]
    public sealed class CopyMaterialTexturesNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "复制材质贴图";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            string status = prefabContext.GetLegacyService().CopyMaterialTextures(prefabContext);
            return Success(status);
        }
    }

    [WorkflowNodeMetadata("prefab-copy/copy-mesh-filter-meshes", "Prefab复制/复制MeshFilter网格")]
    public sealed class CopyMeshFilterMeshesNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "复制 MeshFilter 网格";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            prefabContext.GetLegacyService().CopyMeshFilterMeshes(prefabContext);
            return Success("MeshFilter 网格复制完成。");
        }
    }

    [WorkflowNodeMetadata("prefab-copy/copy-animation-timeline", "Prefab复制/复制动画Timeline")]
    public sealed class CopyAnimationTimelineNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "复制动画 Timeline";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            prefabContext.GetLegacyService().CopyAnimationTimeline(prefabContext);
            return Success("动画 Timeline 复制完成。");
        }
    }

    [WorkflowNodeMetadata("prefab-copy/save-prefab", "Prefab复制/保存Prefab")]
    public sealed class SavePrefabNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "保存当前 Prefab";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            PrefabCopyContext prefabContext = GetPrefabCopyContext(context);
            bool saved = prefabContext.GetLegacyService().SaveCurrentPrefab(prefabContext);
            return saved ? Success("Prefab 保存完成。") : WorkflowNodeResult.Failure("Prefab 保存失败。");
        }
    }

    [WorkflowNodeMetadata("asset-database/refresh", "资源数据库/刷新")]
    public sealed class AssetDatabaseRefreshNode : PrefabCopyNodeBase
    {
        public override string DisplayName => "刷新 AssetDatabase";

        public override WorkflowNodeResult Execute(WorkflowContext context)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return Success("AssetDatabase 已刷新。");
        }
    }
}
