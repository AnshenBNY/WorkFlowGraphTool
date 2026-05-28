using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace WorkFlowTool.PrefabCopy
{
    internal sealed class PrefabCopyLegacyService
    {
        private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly object toolInstance;
        private readonly Type toolType;

        public PrefabCopyLegacyService()
        {
            toolType = typeof(ToolSet.PrefabCopyTool);
            toolInstance = ScriptableObject.CreateInstance(toolType);
        }

        public void SetupCategorizedOutputPaths(PrefabCopyContext context)
        {
            PrepareTool(context);
            Invoke("SetupCategorizedOutputPaths", context.OutputRootPath);
            SyncFromTool(context);
        }

        public GameObject CopyRootPrefab(PrefabCopyContext context)
        {
            PrepareTool(context);
            GameObject instance = Invoke<GameObject>("CopyRootPrefab");
            SetField("rootPrefab", instance);
            context.WorkingPrefabInstance = instance;
            SyncFromTool(context);
            return instance;
        }

        public void CopyMeshRendererMaterials(PrefabCopyContext context)
        {
            PrepareTool(context);
            Invoke("CopyMaterialsFromMeshRender", RequireWorkingPrefab(context));
            SyncFromTool(context);
        }

        public void CopyParticleMaterials(PrefabCopyContext context)
        {
            PrepareTool(context);
            Invoke("CopyMaterialsFromParticle", RequireWorkingPrefab(context));
            SyncFromTool(context);
        }

        public void CopyParticleMeshes(PrefabCopyContext context)
        {
            PrepareTool(context);
            Invoke("CopyMeshFromParticle", RequireWorkingPrefab(context));
            SyncFromTool(context);
        }

        public string CopyImageTextResources(PrefabCopyContext context)
        {
            PrepareTool(context);
            string status = Invoke<string>("CopyImageAndTextResources", RequireWorkingPrefab(context));
            SyncFromTool(context);
            return status;
        }

        public string CopyMaterialTextures(PrefabCopyContext context)
        {
            PrepareTool(context);
            string sourcePath = string.IsNullOrEmpty(context.TextureMaterialSourcePath)
                ? context.OutputRootPath
                : context.TextureMaterialSourcePath;
            string targetPath = string.IsNullOrEmpty(context.TexturesPath)
                ? context.OutputRootPath
                : context.TexturesPath;
            string status = Invoke<string>("CopyTexturesFromMaterials", sourcePath, targetPath);
            SyncFromTool(context);
            return status;
        }

        public void CopyMeshFilterMeshes(PrefabCopyContext context)
        {
            PrepareTool(context);
            Invoke("CopyMeshFromMeshFilter", RequireWorkingPrefab(context));
            SyncFromTool(context);
        }

        public void CopyAnimationTimeline(PrefabCopyContext context)
        {
            PrepareTool(context);
            Invoke("CopyAnimationAndTimeline", RequireWorkingPrefab(context));
            SyncFromTool(context);
        }

        public bool SaveCurrentPrefab(PrefabCopyContext context)
        {
            PrepareTool(context);
            bool saved = Invoke<bool>("TrySaveCurrentPrefab", false);
            SyncFromTool(context);
            return saved;
        }

        private void PrepareTool(PrefabCopyContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            SetField("rootPrefab", context.WorkingPrefabInstance != null ? context.WorkingPrefabInstance : context.SourcePrefab);
            SetField("rootPrefabCopy", context.CopiedPrefabAsset);
            SetField("rootPrefabCopyPath", context.CopiedPrefabPath);
            SetField("outputFolder", LoadFolder(context.OutputRootPath));
            SetField("excludeFolders", LoadFolders(context.ExcludeFolderPaths));
            SetField("newFolderPath", Prefer(context.PrefabsPath, context.OutputRootPath));
            SetField("materialsCopyPath", Prefer(context.MaterialsPath, context.OutputRootPath));
            SetField("FxMaterialsCopyPath", Prefer(context.FxMaterialsPath, context.OutputRootPath));
            SetField("FxModelCopyPath", Prefer(context.MeshesPath, context.OutputRootPath));
            SetField("imageTextCopyPath", Prefer(context.ImageTextPath, context.OutputRootPath));
            SetField("texturesCopyPath", Prefer(context.TexturesPath, context.OutputRootPath));
            SetField("textureMaterialSourcePath", Prefer(context.TextureMaterialSourcePath, context.OutputRootPath));
            SetField("animationCopyPath", Prefer(context.AnimationsPath, context.OutputRootPath));
            SetField("enableVerboseLog", context.EnableVerboseLog);
            SetField("enableStepTimingLog", context.EnableStepTimingLog);
        }

        private void SyncFromTool(PrefabCopyContext context)
        {
            context.WorkingPrefabInstance = GetField<GameObject>("rootPrefab");
            context.CopiedPrefabAsset = GetField<GameObject>("rootPrefabCopy");
            context.CopiedPrefabPath = GetField<string>("rootPrefabCopyPath");
            context.PrefabsPath = GetField<string>("newFolderPath");
            context.MaterialsPath = GetField<string>("materialsCopyPath");
            context.FxMaterialsPath = GetField<string>("FxMaterialsCopyPath");
            context.MeshesPath = GetField<string>("FxModelCopyPath");
            context.ImageTextPath = GetField<string>("imageTextCopyPath");
            context.TexturesPath = GetField<string>("texturesCopyPath");
            context.TextureMaterialSourcePath = GetField<string>("textureMaterialSourcePath");
            context.AnimationsPath = GetField<string>("animationCopyPath");
        }

        private GameObject RequireWorkingPrefab(PrefabCopyContext context)
        {
            if (context.WorkingPrefabInstance == null)
            {
                throw new InvalidOperationException("PrefabCopy 工作实例为空，请先执行复制根预制体节点。");
            }

            return context.WorkingPrefabInstance;
        }

        private static string Prefer(string value, string fallback)
        {
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private static DefaultAsset LoadFolder(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                return null;
            }

            return AssetDatabase.LoadAssetAtPath<DefaultAsset>(assetPath);
        }

        private static List<DefaultAsset> LoadFolders(List<string> assetPaths)
        {
            List<DefaultAsset> folders = new List<DefaultAsset>();
            if (assetPaths == null)
            {
                return folders;
            }

            foreach (string assetPath in assetPaths)
            {
                DefaultAsset folder = LoadFolder(assetPath);
                if (folder != null)
                {
                    folders.Add(folder);
                }
            }

            return folders;
        }

        private void SetField(string fieldName, object value)
        {
            FieldInfo field = toolType.GetField(fieldName, InstancePrivate);
            if (field == null)
            {
                throw new MissingFieldException(toolType.FullName, fieldName);
            }

            field.SetValue(toolInstance, value);
        }

        private T GetField<T>(string fieldName)
        {
            FieldInfo field = toolType.GetField(fieldName, InstancePrivate);
            if (field == null)
            {
                throw new MissingFieldException(toolType.FullName, fieldName);
            }

            object value = field.GetValue(toolInstance);
            return value is T typedValue ? typedValue : default;
        }

        private void Invoke(string methodName, params object[] args)
        {
            MethodInfo method = toolType.GetMethod(methodName, InstancePrivate);
            if (method == null)
            {
                throw new MissingMethodException(toolType.FullName, methodName);
            }

            try
            {
                method.Invoke(toolInstance, args);
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                throw ex.InnerException;
            }
        }

        private T Invoke<T>(string methodName, params object[] args)
        {
            MethodInfo method = toolType.GetMethod(methodName, InstancePrivate);
            if (method == null)
            {
                throw new MissingMethodException(toolType.FullName, methodName);
            }

            object result;
            try
            {
                result = method.Invoke(toolInstance, args);
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                throw ex.InnerException;
            }

            return result is T typedResult ? typedResult : default;
        }
    }
}
