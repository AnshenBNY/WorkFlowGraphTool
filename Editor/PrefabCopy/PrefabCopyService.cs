using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace WorkFlowTool.PrefabCopy
{
    internal sealed class PrefabCopyService
    {
        private GameObject rootPrefab;
        private GameObject rootPrefabCopy;
        private string rootPrefabCopyPath;
        private List<DefaultAsset> excludeFolders = new List<DefaultAsset>();
        private DefaultAsset outputFolder;

        private string newFolderPath;
        private string materialsCopyPath;
        private string FxMaterialsCopyPath;
        private string FxModelCopyPath;
        private string animationCopyPath;
        private string imageTextCopyPath;
        private string textureMaterialSourcePath;
        private string texturesCopyPath;

        private const string SubDirPrefabs = "Prefabs";
        private const string SubDirMaterials = "Materials";
        private const string SubDirFxMaterials = "FxMaterials";
        private const string SubDirMeshes = "Meshes";
        private const string SubDirAnimations = "Animations";
        private const string SubDirImageText = "ImageText";
        private const string SubDirTextures = "Textures";

        private string currentStatus = "等待开始";
        private bool enableVerboseLog;
        private bool enableStepTimingLog = true;

        public void SetupCategorizedOutputPaths(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            SetupCategorizedOutputPaths(context.OutputRootPath);
            SyncToContext(context);
        }

        public GameObject CopyRootPrefab(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            GameObject instance = CopyRootPrefab();
            rootPrefab = instance;
            SyncToContext(context);
            return instance;
        }

        public void CopyMeshRendererMaterials(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            CopyMaterialsFromMeshRender(RequireWorkingPrefab(context));
            SyncToContext(context);
        }

        public void CopyParticleMaterials(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            CopyMaterialsFromParticle(RequireWorkingPrefab(context));
            SyncToContext(context);
        }

        public void CopyParticleMeshes(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            CopyMeshFromParticle(RequireWorkingPrefab(context));
            SyncToContext(context);
        }

        public string CopyImageTextResources(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            string status = CopyImageAndTextResources(RequireWorkingPrefab(context));
            SyncToContext(context);
            return status;
        }

        public string CopyMaterialTextures(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            string sourcePath = string.IsNullOrEmpty(context.TextureMaterialSourcePath)
                ? context.OutputRootPath
                : context.TextureMaterialSourcePath;
            string targetPath = string.IsNullOrEmpty(context.TexturesPath)
                ? context.OutputRootPath
                : context.TexturesPath;
            string status = CopyTexturesFromMaterials(sourcePath, targetPath);
            SyncToContext(context);
            return status;
        }

        public void CopyMeshFilterMeshes(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            CopyMeshFromMeshFilter(RequireWorkingPrefab(context));
            SyncToContext(context);
        }

        public void CopyAnimationTimeline(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            CopyAnimationAndTimeline(RequireWorkingPrefab(context));
            SyncToContext(context);
        }

        public bool SaveCurrentPrefab(PrefabCopyContext context)
        {
            PrepareFromContext(context);
            bool saved = TrySaveCurrentPrefab(false);
            SyncToContext(context);
            return saved;
        }

        private void PrepareFromContext(PrefabCopyContext context)
        {
            if (context == null)
            {
                throw new System.ArgumentNullException(nameof(context));
            }

            rootPrefab = context.WorkingPrefabInstance != null ? context.WorkingPrefabInstance : context.SourcePrefab;
            rootPrefabCopy = context.CopiedPrefabAsset;
            rootPrefabCopyPath = context.CopiedPrefabPath;
            outputFolder = LoadFolder(context.OutputRootPath);
            excludeFolders = LoadFolders(context.ExcludeFolderPaths);
            newFolderPath = Prefer(context.PrefabsPath, context.OutputRootPath);
            materialsCopyPath = Prefer(context.MaterialsPath, context.OutputRootPath);
            FxMaterialsCopyPath = Prefer(context.FxMaterialsPath, context.OutputRootPath);
            FxModelCopyPath = Prefer(context.MeshesPath, context.OutputRootPath);
            imageTextCopyPath = Prefer(context.ImageTextPath, context.OutputRootPath);
            texturesCopyPath = Prefer(context.TexturesPath, context.OutputRootPath);
            textureMaterialSourcePath = Prefer(context.TextureMaterialSourcePath, context.OutputRootPath);
            animationCopyPath = Prefer(context.AnimationsPath, context.OutputRootPath);
            enableVerboseLog = context.EnableVerboseLog;
            enableStepTimingLog = context.EnableStepTimingLog;
        }

        private void SyncToContext(PrefabCopyContext context)
        {
            context.WorkingPrefabInstance = rootPrefab;
            context.CopiedPrefabAsset = rootPrefabCopy;
            context.CopiedPrefabPath = rootPrefabCopyPath;
            context.PrefabsPath = newFolderPath;
            context.MaterialsPath = materialsCopyPath;
            context.FxMaterialsPath = FxMaterialsCopyPath;
            context.MeshesPath = FxModelCopyPath;
            context.ImageTextPath = imageTextCopyPath;
            context.TexturesPath = texturesCopyPath;
            context.TextureMaterialSourcePath = textureMaterialSourcePath;
            context.AnimationsPath = animationCopyPath;
        }

        private GameObject RequireWorkingPrefab(PrefabCopyContext context)
        {
            if (context.WorkingPrefabInstance == null)
            {
                throw new System.InvalidOperationException("PrefabCopy 工作实例为空，请先执行复制根预制体节点。");
            }

            return context.WorkingPrefabInstance;
        }

        private static string Prefer(string value, string fallback)
        {
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        private static DefaultAsset LoadFolder(string assetPath)
        {
            return string.IsNullOrEmpty(assetPath) ? null : AssetDatabase.LoadAssetAtPath<DefaultAsset>(assetPath);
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

        private void SetupCategorizedOutputPaths(string rootOutputPath)
        {
            newFolderPath = EnsureAssetFolder(rootOutputPath, SubDirPrefabs);
            materialsCopyPath = EnsureAssetFolder(rootOutputPath, SubDirMaterials);
            FxMaterialsCopyPath = EnsureAssetFolder(rootOutputPath, SubDirFxMaterials);
            FxModelCopyPath = EnsureAssetFolder(rootOutputPath, SubDirMeshes);
            imageTextCopyPath = EnsureAssetFolder(rootOutputPath, SubDirImageText);
            texturesCopyPath = EnsureAssetFolder(rootOutputPath, SubDirTextures);
            textureMaterialSourcePath = rootOutputPath;
            animationCopyPath = EnsureAssetFolder(rootOutputPath, SubDirAnimations);
            LogVerbose($"[一键复制] 输出目录已分类：{rootOutputPath}");
        }

        private string EnsureAssetFolder(string parentPath, string folderName)
        {
            if (string.IsNullOrEmpty(parentPath) || string.IsNullOrEmpty(folderName))
            {
                return parentPath;
            }

            string targetPath = parentPath + "/" + folderName;
            if (AssetDatabase.IsValidFolder(targetPath))
            {
                return targetPath;
            }

            AssetDatabase.CreateFolder(parentPath, folderName);
            AssetDatabase.Refresh();
            return targetPath;
        }

        private GameObject CopyRootPrefab()
        {
            rootPrefabCopyPath = CopyChildPrefabs(rootPrefab);
            if (!string.IsNullOrEmpty(rootPrefabCopyPath))
            {
                rootPrefabCopy = AssetDatabase.LoadAssetAtPath<GameObject>(rootPrefabCopyPath);
            }

            AssetDatabase.Refresh();
            return rootPrefabCopy != null ? (GameObject)PrefabUtility.InstantiatePrefab(rootPrefabCopy) : null;
        }

        private string CopyChildPrefabs(GameObject prefabRoot)
        {
            Dictionary<string, string> prefabUIDs = new Dictionary<string, string>();
            AssetDatabase.Refresh();
            List<string> excludePaths = BuildExcludePaths("预制体复制");

            EditorUtility.DisplayProgressBar("处理中", "正在复制子预制体...", 0.1f);
            try
            {
                foreach (Transform child in prefabRoot.GetComponentsInChildren<Transform>(true))
                {
                    if (child.gameObject == prefabRoot)
                    {
                        continue;
                    }

                    if (!PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject))
                    {
                        continue;
                    }

                    GameObject srcObj = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
                    if (srcObj == null)
                    {
                        Debug.LogWarning($"[预制体复制] 无法获取 '{child.name}' 的原始预制体");
                        continue;
                    }

                    string path = AssetDatabase.GetAssetPath(srcObj);
                    if (IsAssetPathExcluded(path, excludePaths))
                    {
                        continue;
                    }

                    string id = GetAssetGuid(srcObj);
                    if (string.IsNullOrEmpty(id) || prefabUIDs.ContainsKey(id))
                    {
                        continue;
                    }

                    string childCopyPath = Path.GetExtension(path) != ".prefab"
                        ? CopyAssets(srcObj, newFolderPath)
                        : CopyChildPrefabs(srcObj);
                    if (string.IsNullOrEmpty(childCopyPath))
                    {
                        continue;
                    }

                    string childCopyId = AssetDatabase.AssetPathToGUID(childCopyPath);
                    if (!string.IsNullOrEmpty(childCopyId))
                    {
                        prefabUIDs.Add(id, childCopyId);
                    }
                }

                string copyPath = ReplaceUID(prefabRoot, prefabUIDs);
                AssetDatabase.Refresh();
                return copyPath;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void CopyMaterialsFromMeshRender(GameObject instance)
        {
            HashSet<string> sourceMatIDs = new HashSet<string>();
            Dictionary<string, Material> copiedMatCache = new Dictionary<string, Material>();
            List<string> excludePaths = BuildExcludePaths("材质复制");
            EditorUtility.DisplayProgressBar("处理中", "正在复制材质...", 0.3f);

            try
            {
                CopyMaterialFromRenderer(instance.GetComponentsInChildren<MeshRenderer>(true), materialsCopyPath, sourceMatIDs, copiedMatCache, excludePaths, "材质复制");
                CopyMaterialFromRenderer(instance.GetComponentsInChildren<SkinnedMeshRenderer>(true), materialsCopyPath, sourceMatIDs, copiedMatCache, excludePaths, "材质复制");
                AssetDatabase.Refresh();
                LogVerbose($"[材质复制] 预制体路径: {AssetDatabase.GetAssetPath(rootPrefabCopy)}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void CopyMaterialFromRenderer(Renderer[] renderers, string copyPath, HashSet<string> sourceMatIDs,
            Dictionary<string, Material> copiedMatCache, List<string> excludePaths, string logTag)
        {
            foreach (Renderer render in renderers)
            {
                if (render == null)
                {
                    continue;
                }

                CopyAndReplaceRendererMaterials(render, copyPath, sourceMatIDs, copiedMatCache, excludePaths, logTag);
            }
        }

        private string CopyImageAndTextResources(GameObject instance)
        {
            if (instance == null)
            {
                Debug.LogError("[ImageText资源] 目标预制体实例为空，无法处理。");
                return "Image/Text资源复制失败：目标实例为空";
            }

            HashSet<string> sourceMatIDs = new HashSet<string>();
            Dictionary<string, Material> copiedMatCache = new Dictionary<string, Material>();
            List<string> excludePaths = BuildExcludePaths("ImageText资源");
            string targetCopyPath = !string.IsNullOrEmpty(imageTextCopyPath) ? imageTextCopyPath : materialsCopyPath;
            if (string.IsNullOrEmpty(targetCopyPath))
            {
                Debug.LogError("[ImageText资源] 输出目录为空，无法复制。");
                return "Image/Text资源复制失败：输出目录为空";
            }

            EditorUtility.DisplayProgressBar("处理中", "正在复制Image/Text资源...", 0.45f);
            try
            {
                bool hasTargets = CopyImageAndTextMaterialsAndAssets(instance, targetCopyPath, sourceMatIDs, copiedMatCache, excludePaths);
                return hasTargets ? "Image/Text资源复制完成" : "Image/Text资源处理完成：未检测到Image或Text组件";
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                return "Image/Text资源复制失败";
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private bool CopyImageAndTextMaterialsAndAssets(GameObject instance, string copyPath, HashSet<string> sourceMatIDs,
            Dictionary<string, Material> copiedMatCache, List<string> excludePaths)
        {
            Image[] images = instance.GetComponentsInChildren<Image>(true);
            Text[] texts = instance.GetComponentsInChildren<Text>(true);
            if (images.Length == 0 && texts.Length == 0)
            {
                return false;
            }

            Dictionary<string, string> sourceSpriteIDs = new Dictionary<string, string>();
            Dictionary<string, string> sourceFontIDs = new Dictionary<string, string>();

            foreach (Image image in images)
            {
                if (image == null)
                {
                    continue;
                }

                Material copiedImageMaterial = CopySingleMaterialIfNeeded(image.material, copyPath, sourceMatIDs, copiedMatCache, excludePaths, "Image材质");
                if (copiedImageMaterial != null && copiedImageMaterial != image.material)
                {
                    image.material = copiedImageMaterial;
                    EditorUtility.SetDirty(image);
                }

                Sprite sourceImageSprite = image.sprite;
                Sprite copiedSprite = CopySpriteIfNeeded(sourceImageSprite, copyPath, sourceSpriteIDs, excludePaths, "Image贴图");
                if (copiedSprite != null && copiedSprite != sourceImageSprite)
                {
                    image.sprite = copiedSprite;
                    EditorUtility.SetDirty(image);
                }

                Sprite sourceOverrideSprite = image.overrideSprite;
                if (sourceOverrideSprite != null && sourceOverrideSprite != sourceImageSprite)
                {
                    Sprite copiedOverrideSprite = CopySpriteIfNeeded(sourceOverrideSprite, copyPath, sourceSpriteIDs, excludePaths, "Image贴图");
                    if (copiedOverrideSprite != null && copiedOverrideSprite != sourceOverrideSprite)
                    {
                        image.overrideSprite = copiedOverrideSprite;
                        EditorUtility.SetDirty(image);
                    }
                }
            }

            foreach (Text text in texts)
            {
                if (text == null)
                {
                    continue;
                }

                Material sourceTextMaterial = text.material;
                Material copiedTextMaterial = CopySingleMaterialIfNeeded(sourceTextMaterial, copyPath, sourceMatIDs, copiedMatCache, excludePaths, "Text材质");
                if (copiedTextMaterial != null && copiedTextMaterial != sourceTextMaterial)
                {
                    text.material = copiedTextMaterial;
                    EditorUtility.SetDirty(text);
                }

                string copiedFontAssetPath;
                Font copiedFont = CopyFontIfNeeded(text.font, copyPath, sourceFontIDs, excludePaths, "Text字体", out copiedFontAssetPath);
                if (copiedFont != null && copiedFont != text.font)
                {
                    text.font = copiedFont;
                    EditorUtility.SetDirty(text);
                }

                Material sourceFontMaterial = copiedFont != null ? copiedFont.material : null;
                Material copiedFontMaterial = CopySingleMaterialIfNeeded(sourceFontMaterial, copyPath, sourceMatIDs, copiedMatCache, excludePaths, "Text字体材质");
                RelinkCopiedFontMaterialReference(copiedFontAssetPath, sourceFontMaterial, copiedFontMaterial);
                if (copiedFontMaterial != null && (text.material == null || text.material == sourceFontMaterial))
                {
                    text.material = copiedFontMaterial;
                    EditorUtility.SetDirty(text);
                }
            }

            AssetDatabase.Refresh();
            return true;
        }

        private string CopyTexturesFromMaterials(string sourceMaterialsPath, string targetTexturesPath)
        {
            if (string.IsNullOrEmpty(sourceMaterialsPath) || !AssetDatabase.IsValidFolder(sourceMaterialsPath))
            {
                Debug.LogError($"[材质贴图] 无效的材质输入目录: {sourceMaterialsPath}");
                return "材质贴图复制失败：材质输入目录无效";
            }

            if (string.IsNullOrEmpty(targetTexturesPath) || !AssetDatabase.IsValidFolder(targetTexturesPath))
            {
                Debug.LogError($"[材质贴图] 无效的贴图输出目录: {targetTexturesPath}");
                return "材质贴图复制失败：贴图输出目录无效";
            }

            List<string> excludePaths = BuildExcludePaths("材质贴图");
            List<string> materialPaths = ResolveMaterialPathsForTextureCopy(sourceMaterialsPath);
            int copiedTextureCount = 0;
            int updatedMaterialCount = 0;
            int skippedTextureCount = 0;
            int failedTextureCount = 0;
            Dictionary<string, Texture> copiedTextureCache = new Dictionary<string, Texture>();

            try
            {
                foreach (string materialPath in materialPaths)
                {
                    if (IsAssetPathExcluded(materialPath, excludePaths))
                    {
                        continue;
                    }

                    Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if (material == null)
                    {
                        continue;
                    }

                    if (CopyTexturesFromMaterial(material, targetTexturesPath, excludePaths, copiedTextureCache, ref copiedTextureCount, ref skippedTextureCount, ref failedTextureCount))
                    {
                        updatedMaterialCount++;
                    }
                }
            }
            finally
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                EditorUtility.ClearProgressBar();
            }

            return $"材质贴图处理完成：更新材质 {updatedMaterialCount} 个，复制贴图 {copiedTextureCount} 张，跳过 {skippedTextureCount} 张，失败 {failedTextureCount} 张";
        }

        private bool CopyTexturesFromMaterial(Material material, string targetTexturesPath, List<string> excludePaths,
            Dictionary<string, Texture> copiedTextureCache, ref int copiedTextureCount, ref int skippedTextureCount, ref int failedTextureCount)
        {
            bool materialModified = false;
            SerializedObject serializedMaterial = new SerializedObject(material);
            SerializedProperty texEnvs = serializedMaterial.FindProperty("m_SavedProperties.m_TexEnvs");
            if (texEnvs == null)
            {
                return false;
            }

            for (int i = 0; i < texEnvs.arraySize; i++)
            {
                SerializedProperty textureProperty = texEnvs.GetArrayElementAtIndex(i);
                SerializedProperty textureValue = textureProperty.FindPropertyRelative("second.m_Texture");
                Texture sourceTexture = textureValue != null ? textureValue.objectReferenceValue as Texture : null;
                if (sourceTexture == null)
                {
                    continue;
                }

                string sourceTexturePath = AssetDatabase.GetAssetPath(sourceTexture);
                if (string.IsNullOrEmpty(sourceTexturePath) || !sourceTexturePath.StartsWith("Assets/") ||
                    sourceTexturePath.StartsWith(targetTexturesPath + "/") || IsAssetPathExcluded(sourceTexturePath, excludePaths))
                {
                    skippedTextureCount++;
                    continue;
                }

                string sourceGuid = AssetDatabase.AssetPathToGUID(sourceTexturePath);
                if (string.IsNullOrEmpty(sourceGuid))
                {
                    skippedTextureCount++;
                    continue;
                }

                if (!copiedTextureCache.TryGetValue(sourceGuid, out Texture copiedTexture) || copiedTexture == null)
                {
                    string copiedPath = GenerateUniqueCopyPath(sourceTexturePath, targetTexturesPath);
                    bool copied = File.Exists(GetFullAssetPath(copiedPath)) || AssetDatabase.CopyAsset(sourceTexturePath, copiedPath);
                    if (!copied)
                    {
                        failedTextureCount++;
                        continue;
                    }

                    if (!File.Exists(GetFullAssetPath(copiedPath)))
                    {
                        failedTextureCount++;
                        continue;
                    }

                    if (!AssetDatabase.AssetPathToGUID(copiedPath).Equals(sourceGuid))
                    {
                        copiedTextureCount++;
                    }

                    AssetDatabase.ImportAsset(copiedPath, ImportAssetOptions.ForceSynchronousImport);
                    copiedTexture = AssetDatabase.LoadAssetAtPath<Texture>(copiedPath);
                    copiedTextureCache[sourceGuid] = copiedTexture;
                }

                if (copiedTexture != null && textureValue.objectReferenceValue != copiedTexture)
                {
                    textureValue.objectReferenceValue = copiedTexture;
                    materialModified = true;
                }
            }

            if (materialModified)
            {
                serializedMaterial.ApplyModifiedProperties();
                EditorUtility.SetDirty(material);
            }

            return materialModified;
        }

        private void CopyMaterialsFromParticle(GameObject instance)
        {
            HashSet<string> sourceMatIDs = new HashSet<string>();
            Dictionary<string, Material> copiedMatCache = new Dictionary<string, Material>();
            List<string> excludePaths = BuildExcludePaths("粒子材质");
            EditorUtility.DisplayProgressBar("处理中", "正在复制粒子材质...", 0.6f);

            try
            {
                foreach (ParticleSystem particle in instance.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ParticleSystemRenderer renderer = particle.GetComponent<ParticleSystemRenderer>();
                    if (renderer == null)
                    {
                        continue;
                    }

                    if (renderer.renderMode != ParticleSystemRenderMode.None)
                    {
                        renderer.sharedMaterial = CopySingleMaterialIfNeeded(renderer.sharedMaterial, FxMaterialsCopyPath, sourceMatIDs, copiedMatCache, excludePaths, "粒子材质");
                    }

                    if (particle.trails.enabled)
                    {
                        renderer.trailMaterial = CopySingleMaterialIfNeeded(renderer.trailMaterial, FxMaterialsCopyPath, sourceMatIDs, copiedMatCache, excludePaths, "粒子材质");
                    }
                }

                foreach (TrailRenderer trailRenderer in instance.GetComponentsInChildren<TrailRenderer>(true))
                {
                    CopyAndReplaceRendererMaterials(trailRenderer, FxMaterialsCopyPath, sourceMatIDs, copiedMatCache, excludePaths, "Trail材质");
                }

                AssetDatabase.Refresh();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private Material CopySingleMaterialIfNeeded(Material sourceMat, string copyPath, HashSet<string> sourceMatIDs,
            Dictionary<string, Material> copiedMatCache, List<string> excludePaths, string logTag)
        {
            if (sourceMat == null)
            {
                return null;
            }

            string path = AssetDatabase.GetAssetPath(sourceMat);
            if (Path.GetExtension(path) != ".mat" || path.StartsWith(copyPath + "/") || IsAssetPathExcluded(path, excludePaths))
            {
                return sourceMat;
            }

            string id = AssetDatabase.AssetPathToGUID(path);
            if (!string.IsNullOrEmpty(id) && copiedMatCache.TryGetValue(id, out Material cachedMat) && cachedMat != null)
            {
                return cachedMat;
            }

            string copyFilePath;
            if (sourceMatIDs.Contains(id))
            {
                copyFilePath = GenerateCopyPath(sourceMat, copyPath);
            }
            else
            {
                sourceMatIDs.Add(id);
                copyFilePath = CopyAssets(sourceMat, copyPath);
            }

            Material copiedMat = !string.IsNullOrEmpty(copyFilePath)
                ? AssetDatabase.LoadAssetAtPath<Material>(copyFilePath)
                : null;
            if (copiedMat != null && !string.IsNullOrEmpty(id))
            {
                copiedMatCache[id] = copiedMat;
                LogVerbose($"[{logTag}] 已复制材质: {sourceMat.name} -> {copyFilePath}");
                return copiedMat;
            }

            return sourceMat;
        }

        private void CopyAndReplaceRendererMaterials(Renderer renderer, string copyPath, HashSet<string> sourceMatIDs,
            Dictionary<string, Material> copiedMatCache, List<string> excludePaths, string logTag)
        {
            if (renderer == null)
            {
                return;
            }

            Material[] sharedMats = renderer.sharedMaterials;
            if (sharedMats == null || sharedMats.Length == 0)
            {
                return;
            }

            Material[] updateList = new Material[sharedMats.Length];
            for (int i = 0; i < sharedMats.Length; i++)
            {
                updateList[i] = CopySingleMaterialIfNeeded(sharedMats[i], copyPath, sourceMatIDs, copiedMatCache, excludePaths, logTag);
            }

            renderer.sharedMaterials = updateList;
            EditorUtility.SetDirty(renderer);
        }

        private Font CopyFontIfNeeded(Font sourceFont, string copyPath, Dictionary<string, string> sourceFontIDs,
            List<string> excludePaths, string logTag, out string copiedFontPath)
        {
            copiedFontPath = null;
            string copiedPath = CopyAssetPathIfNeeded(sourceFont, copyPath, sourceFontIDs, excludePaths, logTag);
            if (string.IsNullOrEmpty(copiedPath))
            {
                return sourceFont;
            }

            copiedFontPath = copiedPath;
            Font copiedFont = AssetDatabase.LoadAssetAtPath<Font>(copiedPath);
            return copiedFont != null ? copiedFont : sourceFont;
        }

        private void RelinkCopiedFontMaterialReference(string copiedFontPath, Material sourceFontMaterial, Material copiedFontMaterial)
        {
            if (string.IsNullOrEmpty(copiedFontPath) || sourceFontMaterial == null || copiedFontMaterial == null)
            {
                return;
            }

            string fontExtension = Path.GetExtension(copiedFontPath).ToLowerInvariant();
            if (fontExtension != ".fontsettings" && fontExtension != ".asset")
            {
                return;
            }

            string sourceMatPath = AssetDatabase.GetAssetPath(sourceFontMaterial);
            string copiedMatPath = AssetDatabase.GetAssetPath(copiedFontMaterial);
            string oldMatGuid = AssetDatabase.AssetPathToGUID(sourceMatPath);
            string newMatGuid = AssetDatabase.AssetPathToGUID(copiedMatPath);
            if (string.IsNullOrEmpty(oldMatGuid) || string.IsNullOrEmpty(newMatGuid) || oldMatGuid == newMatGuid)
            {
                return;
            }

            string copiedFontFullPath = GetFullAssetPath(copiedFontPath);
            if (!File.Exists(copiedFontFullPath))
            {
                return;
            }

            string content = File.ReadAllText(copiedFontFullPath);
            if (!content.Contains(oldMatGuid))
            {
                return;
            }

            File.WriteAllText(copiedFontFullPath, content.Replace(oldMatGuid, newMatGuid));
            AssetDatabase.ImportAsset(copiedFontPath, ImportAssetOptions.ForceUpdate);
        }

        private Sprite CopySpriteIfNeeded(Sprite sourceSprite, string copyPath, Dictionary<string, string> sourceSpriteIDs,
            List<string> excludePaths, string logTag)
        {
            string copiedPath = CopyAssetPathIfNeeded(sourceSprite, copyPath, sourceSpriteIDs, excludePaths, logTag);
            if (string.IsNullOrEmpty(copiedPath))
            {
                return sourceSprite;
            }

            foreach (Object subAsset in AssetDatabase.LoadAllAssetsAtPath(copiedPath))
            {
                if (subAsset is Sprite copiedSprite && copiedSprite.name == sourceSprite.name)
                {
                    return copiedSprite;
                }
            }

            Sprite fallback = AssetDatabase.LoadAssetAtPath<Sprite>(copiedPath);
            return fallback != null ? fallback : sourceSprite;
        }

        private string CopyAssetPathIfNeeded(Object sourceAsset, string copyPath, Dictionary<string, string> sourceIDs,
            List<string> excludePaths, string logTag)
        {
            if (sourceAsset == null)
            {
                return null;
            }

            string sourcePath = AssetDatabase.GetAssetPath(sourceAsset);
            if (string.IsNullOrEmpty(sourcePath) || sourcePath.StartsWith(copyPath + "/") || IsAssetPathExcluded(sourcePath, excludePaths))
            {
                return null;
            }

            string sourceGuid = AssetDatabase.AssetPathToGUID(sourcePath);
            if (string.IsNullOrEmpty(sourceGuid))
            {
                return null;
            }

            if (sourceIDs.TryGetValue(sourceGuid, out string copiedPath))
            {
                return copiedPath;
            }

            string newCopiedPath = CopyAssets(sourceAsset, copyPath);
            if (string.IsNullOrEmpty(newCopiedPath))
            {
                return null;
            }

            sourceIDs[sourceGuid] = newCopiedPath;
            LogVerbose($"[{logTag}] 已复制资源: {sourcePath} -> {newCopiedPath}");
            return newCopiedPath;
        }

        private void CopyMeshFromParticle(GameObject instance)
        {
            HashSet<string> sourceMeshIDs = new HashSet<string>();
            List<string> excludePaths = BuildExcludePaths("粒子网格");
            EditorUtility.DisplayProgressBar("处理中", "正在复制粒子网格...", 0.9f);

            try
            {
                foreach (ParticleSystem particle in instance.GetComponentsInChildren<ParticleSystem>(true))
                {
                    string meshPath = FindMeshInParticleSystem(particle);
                    if (string.IsNullOrEmpty(meshPath) || IsAssetPathExcluded(meshPath, excludePaths))
                    {
                        continue;
                    }

                    string id = AssetDatabase.AssetPathToGUID(meshPath);
                    Object sourceAsset = AssetDatabase.LoadAssetAtPath<Object>(meshPath);
                    string copyFilePath = sourceMeshIDs.Contains(id)
                        ? GenerateCopyPath(sourceAsset, FxModelCopyPath)
                        : CopyAssets(sourceAsset, FxModelCopyPath);
                    sourceMeshIDs.Add(id);

                    if (!string.IsNullOrEmpty(copyFilePath))
                    {
                        ReplaceParticleMesh(particle, copyFilePath);
                    }
                }

                AssetDatabase.Refresh();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void CopyMeshFromMeshFilter(GameObject instance)
        {
            HashSet<string> sourceMeshIDs = new HashSet<string>();
            List<string> excludePaths = BuildExcludePaths("MeshFilter网格");
            EditorUtility.DisplayProgressBar("处理中", "正在复制 MeshFilter 网格...", 0.5f);

            try
            {
                foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter == null || filter.sharedMesh == null || IsInsideModelPrefabInstance(filter.gameObject, instance))
                    {
                        continue;
                    }

                    string meshPath = AssetDatabase.GetAssetPath(filter.sharedMesh);
                    if (string.IsNullOrEmpty(meshPath) || IsAssetPathExcluded(meshPath, excludePaths))
                    {
                        continue;
                    }

                    string id = AssetDatabase.AssetPathToGUID(meshPath);
                    Object sourceAsset = AssetDatabase.LoadAssetAtPath<Object>(meshPath);
                    string copyFilePath = sourceMeshIDs.Contains(id)
                        ? GenerateCopyPath(sourceAsset, FxModelCopyPath)
                        : CopyAssets(sourceAsset, FxModelCopyPath);
                    sourceMeshIDs.Add(id);

                    if (!string.IsNullOrEmpty(copyFilePath))
                    {
                        ReplaceMeshFilterMesh(filter, copyFilePath);
                    }
                }

                AssetDatabase.Refresh();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void ReplaceMeshFilterMesh(MeshFilter filter, string meshPath)
        {
            Object loaded = AssetDatabase.LoadAssetAtPath<Object>(meshPath);
            if (loaded is Mesh meshAsset)
            {
                filter.sharedMesh = meshAsset;
                EditorUtility.SetDirty(filter);
                return;
            }

            if (loaded is GameObject modelGo)
            {
                Mesh originalMesh = filter.sharedMesh;
                foreach (MeshFilter f in modelGo.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.sharedMesh != null && originalMesh != null && f.sharedMesh.name == originalMesh.name)
                    {
                        filter.sharedMesh = f.sharedMesh;
                        EditorUtility.SetDirty(filter);
                        return;
                    }
                }
            }
        }

        private void CopyAnimationAndTimeline(GameObject instance)
        {
            List<string> copiedAssetIDs = new List<string>();
            Dictionary<string, string> guidMap = new Dictionary<string, string>();
            Dictionary<string, string> sourcePathToCopyPath = new Dictionary<string, string>();
            List<string> excludePaths = BuildExcludePaths("动画Timeline");
            HashSet<AnimationClip> animationClips = new HashSet<AnimationClip>();
            Dictionary<string, RuntimeAnimatorController> animatorControllers = new Dictionary<string, RuntimeAnimatorController>();
            Dictionary<string, PlayableAsset> playableAssets = new Dictionary<string, PlayableAsset>();

            EditorUtility.DisplayProgressBar("处理中", "正在收集动画与 Timeline 资源...", 0.2f);
            try
            {
                Animator[] animators = instance.GetComponentsInChildren<Animator>(true);
                PlayableDirector[] directors = instance.GetComponentsInChildren<PlayableDirector>(true);
                foreach (Animator animator in animators)
                {
                    CollectAssetsFromAnimator(animator, animationClips, animatorControllers);
                }

                foreach (PlayableDirector director in directors)
                {
                    CollectAssetsFromPlayableDirector(director, animationClips, playableAssets);
                }

                foreach (AnimationClip clip in animationClips)
                {
                    CopyAnimationClipIfNeeded(clip, animationCopyPath, copiedAssetIDs, excludePaths, guidMap, sourcePathToCopyPath);
                }

                List<string> copiedYamlPaths = new List<string>();
                foreach (PlayableAsset playableAsset in playableAssets.Values)
                {
                    string copyPath = CopyMainAssetIfNeeded(playableAsset, animationCopyPath, copiedAssetIDs, excludePaths, guidMap, sourcePathToCopyPath, "动画Timeline");
                    if (!string.IsNullOrEmpty(copyPath))
                    {
                        copiedYamlPaths.Add(copyPath);
                    }
                }

                foreach (RuntimeAnimatorController controller in animatorControllers.Values)
                {
                    string copyPath = CopyMainAssetIfNeeded(controller, animationCopyPath, copiedAssetIDs, excludePaths, guidMap, sourcePathToCopyPath, "动画Timeline");
                    if (!string.IsNullOrEmpty(copyPath))
                    {
                        copiedYamlPaths.Add(copyPath);
                    }
                }

                foreach (string copiedYamlPath in copiedYamlPaths)
                {
                    ReplaceGuidReferencesInFile(copiedYamlPath, guidMap);
                }

                AssetDatabase.Refresh();
                foreach (Animator animator in animators)
                {
                    ReplaceAnimatorControllerReference(animator, sourcePathToCopyPath);
                }

                foreach (PlayableDirector director in directors)
                {
                    ReplacePlayableDirectorReference(director, sourcePathToCopyPath, instance);
                }

                AssetDatabase.Refresh();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void CollectAssetsFromAnimator(Animator animator, HashSet<AnimationClip> clips,
            Dictionary<string, RuntimeAnimatorController> controllers)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            RuntimeAnimatorController controller = animator.runtimeAnimatorController;
            RegisterAnimatorController(controllers, controller);
            if (controller is AnimatorOverrideController overrideController)
            {
                RegisterAnimatorController(controllers, overrideController.runtimeAnimatorController);
            }

            foreach (AnimationClip clip in controller.animationClips)
            {
                AddAnimationClip(clips, clip);
            }

            CollectDependenciesIntoSets(new Object[] { controller }, clips, controllers, null);
        }

        private void CollectAssetsFromPlayableDirector(PlayableDirector director, HashSet<AnimationClip> clips,
            Dictionary<string, PlayableAsset> playableAssets)
        {
            if (director == null || director.playableAsset == null)
            {
                return;
            }

            RegisterPlayableAsset(playableAssets, director.playableAsset);
            if (director.playableAsset is TimelineAsset timeline)
            {
                foreach (TrackAsset track in timeline.GetRootTracks())
                {
                    CollectAssetsFromTrackRecursive(track, clips, playableAssets);
                }
            }

            CollectDependenciesIntoSets(new Object[] { director.playableAsset }, clips, null, playableAssets);
        }

        private void CollectAssetsFromTrackRecursive(TrackAsset track, HashSet<AnimationClip> clips,
            Dictionary<string, PlayableAsset> playableAssets)
        {
            if (track == null)
            {
                return;
            }

            if (track is AnimationTrack animationTrack && animationTrack.infiniteClip != null)
            {
                AddAnimationClip(clips, animationTrack.infiniteClip);
            }

            foreach (TimelineClip timelineClip in track.GetClips())
            {
                if (timelineClip.asset is AnimationPlayableAsset animationPlayable && animationPlayable.clip != null)
                {
                    AddAnimationClip(clips, animationPlayable.clip);
                }

                if (timelineClip.asset is PlayableAsset playableAsset)
                {
                    RegisterPlayableAsset(playableAssets, playableAsset);
                }
            }

            foreach (TrackAsset childTrack in track.GetChildTracks())
            {
                CollectAssetsFromTrackRecursive(childTrack, clips, playableAssets);
            }
        }

        private void CollectDependenciesIntoSets(Object[] roots, HashSet<AnimationClip> clips,
            Dictionary<string, RuntimeAnimatorController> controllers, Dictionary<string, PlayableAsset> playableAssets)
        {
            foreach (Object dependency in EditorUtility.CollectDependencies(roots))
            {
                if (dependency is AnimationClip clip)
                {
                    AddAnimationClip(clips, clip);
                }
                else if (dependency is RuntimeAnimatorController controller && controllers != null)
                {
                    RegisterAnimatorController(controllers, controller);
                }
                else if (dependency is PlayableAsset playableAsset && playableAssets != null)
                {
                    RegisterPlayableAsset(playableAssets, playableAsset);
                }
            }
        }

        private void RegisterAnimatorController(Dictionary<string, RuntimeAnimatorController> controllers, RuntimeAnimatorController controller)
        {
            string path = controller != null ? AssetDatabase.GetAssetPath(controller) : null;
            if (!string.IsNullOrEmpty(path))
            {
                controllers[path] = controller;
            }
        }

        private void RegisterPlayableAsset(Dictionary<string, PlayableAsset> playableAssets, PlayableAsset playableAsset)
        {
            string path = playableAsset != null ? AssetDatabase.GetAssetPath(playableAsset) : null;
            if (!string.IsNullOrEmpty(path))
            {
                playableAssets[path] = playableAsset;
            }
        }

        private void AddAnimationClip(HashSet<AnimationClip> clips, AnimationClip clip)
        {
            if (clip == null || clip.name.StartsWith("__preview__") || string.IsNullOrEmpty(AssetDatabase.GetAssetPath(clip)))
            {
                return;
            }

            clips.Add(clip);
        }

        private void CopyAnimationClipIfNeeded(AnimationClip clip, string copyPath, List<string> copiedAssetIDs,
            List<string> excludePaths, Dictionary<string, string> guidMap, Dictionary<string, string> sourcePathToCopyPath)
        {
            string assetPath = clip != null ? AssetDatabase.GetAssetPath(clip) : null;
            if (string.IsNullOrEmpty(assetPath) || IsAssetPathExcluded(assetPath, excludePaths))
            {
                return;
            }

            Object assetToCopy = IsModelAssetPath(assetPath) ? AssetDatabase.LoadMainAssetAtPath(assetPath) : clip;
            CopyMainAssetIfNeeded(assetToCopy, copyPath, copiedAssetIDs, excludePaths, guidMap, sourcePathToCopyPath, "动画Timeline");
        }

        private string CopyMainAssetIfNeeded(Object sourceAsset, string copyPath, List<string> copiedAssetIDs,
            List<string> excludePaths, Dictionary<string, string> guidMap, Dictionary<string, string> sourcePathToCopyPath,
            string logTag)
        {
            string assetPath = sourceAsset != null ? AssetDatabase.GetAssetPath(sourceAsset) : null;
            if (string.IsNullOrEmpty(assetPath) || IsAssetPathExcluded(assetPath, excludePaths))
            {
                return null;
            }

            string id = AssetDatabase.AssetPathToGUID(assetPath);
            if (copiedAssetIDs.Contains(id) && sourcePathToCopyPath.TryGetValue(assetPath, out string existingCopyPath))
            {
                return existingCopyPath;
            }

            copiedAssetIDs.Add(id);
            string copyFilePath = CopyAssetAtPath(assetPath, copyPath);
            if (string.IsNullOrEmpty(copyFilePath))
            {
                return null;
            }

            sourcePathToCopyPath[assetPath] = copyFilePath;
            string newId = AssetDatabase.AssetPathToGUID(copyFilePath);
            if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(newId))
            {
                guidMap[id] = newId;
            }

            LogVerbose($"[{logTag}] 已复制资源: {Path.GetFileName(assetPath)} -> {copyFilePath}");
            return copyFilePath;
        }

        private string CopyAssetAtPath(string assetPath, string parentFolder)
        {
            string targetPath = GenerateCopyPathFromAssetPath(assetPath, parentFolder);
            if (string.IsNullOrEmpty(targetPath))
            {
                return null;
            }

            if (File.Exists(GetFullAssetPath(targetPath)))
            {
                return targetPath;
            }

            return AssetDatabase.CopyAsset(assetPath, targetPath) ? targetPath : null;
        }

        private void ReplaceGuidReferencesInFile(string assetPath, Dictionary<string, string> guidMap)
        {
            if (string.IsNullOrEmpty(assetPath) || guidMap == null || guidMap.Count == 0)
            {
                return;
            }

            string fullPath = GetFullAssetPath(assetPath);
            if (!File.Exists(fullPath))
            {
                return;
            }

            string content = File.ReadAllText(fullPath);
            foreach (KeyValuePair<string, string> pair in guidMap.OrderByDescending(pair => pair.Key.Length))
            {
                content = content.Replace(pair.Key, pair.Value);
            }

            File.WriteAllText(fullPath, content);
        }

        private void ReplaceAnimatorControllerReference(Animator animator, Dictionary<string, string> sourcePathToCopyPath)
        {
            string sourcePath = animator != null && animator.runtimeAnimatorController != null
                ? AssetDatabase.GetAssetPath(animator.runtimeAnimatorController)
                : null;
            if (string.IsNullOrEmpty(sourcePath) || !sourcePathToCopyPath.TryGetValue(sourcePath, out string copiedPath))
            {
                return;
            }

            RuntimeAnimatorController copiedController = LoadMatchingAssetFromCopy(animator.runtimeAnimatorController, copiedPath) as RuntimeAnimatorController;
            if (copiedController != null)
            {
                animator.runtimeAnimatorController = copiedController;
                EditorUtility.SetDirty(animator);
            }
        }

        private void ReplacePlayableDirectorReference(PlayableDirector director, Dictionary<string, string> sourcePathToCopyPath,
            GameObject prefabInstanceRoot)
        {
            string sourcePath = director != null && director.playableAsset != null ? AssetDatabase.GetAssetPath(director.playableAsset) : null;
            if (string.IsNullOrEmpty(sourcePath) || !sourcePathToCopyPath.TryGetValue(sourcePath, out string copiedPath))
            {
                return;
            }

            PlayableAsset copiedAsset = LoadMatchingAssetFromCopy(director.playableAsset, copiedPath) as PlayableAsset;
            if (copiedAsset == null)
            {
                return;
            }

            director.playableAsset = copiedAsset;
            director.RebuildGraph();
            EditorUtility.SetDirty(director);
            PrefabUtility.RecordPrefabInstancePropertyModifications(director);
        }

        private Object LoadMatchingAssetFromCopy(Object sourceAsset, string copiedAssetPath)
        {
            Object copiedMainAsset = AssetDatabase.LoadMainAssetAtPath(copiedAssetPath);
            if (copiedMainAsset != null && sourceAsset != null &&
                copiedMainAsset.GetType() == sourceAsset.GetType() && copiedMainAsset.name == sourceAsset.name)
            {
                return copiedMainAsset;
            }

            foreach (Object copiedSubAsset in AssetDatabase.LoadAllAssetsAtPath(copiedAssetPath))
            {
                if (copiedSubAsset != null && sourceAsset != null &&
                    copiedSubAsset.GetType() == sourceAsset.GetType() && copiedSubAsset.name == sourceAsset.name)
                {
                    return copiedSubAsset;
                }
            }

            return copiedMainAsset;
        }

        private string GenerateCopyPathFromAssetPath(string assetPath, string parentFolder)
        {
            if (string.IsNullOrEmpty(assetPath) || string.IsNullOrEmpty(parentFolder))
            {
                return null;
            }

            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            string extension = Path.GetExtension(assetPath);
            return parentFolder + "/" + fileName + "_Copy" + extension;
        }

        private bool TrySaveCurrentPrefab(bool showSuccessDialog = true)
        {
            if (rootPrefab == null)
            {
                Debug.LogError("[预制体保存] 预制体实例丢失，保存失败。");
                return false;
            }

            if (!PrefabUtility.IsAnyPrefabInstanceRoot(rootPrefab))
            {
                Debug.LogError("[预制体保存] 当前预制体已解包，保存失败。");
                return false;
            }

            ApplyModificationsRecursively(rootPrefab.transform);
            currentStatus = "保存成功";
            return true;
        }

        private string GenerateUniqueCopyPath(string assetPath, string parentFolder)
        {
            string targetPath = GenerateCopyPathFromAssetPath(assetPath, parentFolder);
            if (string.IsNullOrEmpty(targetPath) || !File.Exists(GetFullAssetPath(targetPath)))
            {
                return targetPath;
            }

            string fileName = Path.GetFileNameWithoutExtension(assetPath);
            string extension = Path.GetExtension(assetPath);
            int index = 1;
            do
            {
                targetPath = $"{parentFolder}/{fileName}_Copy_{index}{extension}";
                index++;
            }
            while (File.Exists(GetFullAssetPath(targetPath)));

            return targetPath;
        }

        private List<string> ResolveMaterialPathsForTextureCopy(string sourceMaterialsPath)
        {
            HashSet<string> materialPaths = new HashSet<string>();
            string[] preferredSubDirs = { SubDirMaterials, SubDirFxMaterials, SubDirImageText };
            foreach (string subDir in preferredSubDirs)
            {
                string folderPath = $"{sourceMaterialsPath}/{subDir}";
                if (!AssetDatabase.IsValidFolder(folderPath))
                {
                    continue;
                }

                foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folderPath }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!string.IsNullOrEmpty(path))
                    {
                        materialPaths.Add(path);
                    }
                }
            }

            if (materialPaths.Count == 0)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { sourceMaterialsPath }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!string.IsNullOrEmpty(path))
                    {
                        materialPaths.Add(path);
                    }
                }
            }

            return materialPaths.ToList();
        }

        private bool IsAssetPathExcluded(string assetPath, List<string> excludePaths)
        {
            if (string.IsNullOrEmpty(assetPath) || excludePaths == null || excludePaths.Count == 0)
            {
                return false;
            }

            foreach (string excludePath in excludePaths)
            {
                if (IsPathInFolderOrSubFolder(assetPath, excludePath))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsPathInFolderOrSubFolder(string assetPath, string folderPath)
        {
            if (string.IsNullOrEmpty(assetPath) || string.IsNullOrEmpty(folderPath))
            {
                return false;
            }

            string normalizedAssetPath = assetPath.Replace("\\", "/").TrimEnd('/');
            string normalizedFolderPath = folderPath.Replace("\\", "/").TrimEnd('/');
            return normalizedAssetPath == normalizedFolderPath || normalizedAssetPath.StartsWith(normalizedFolderPath + "/");
        }

        private bool IsModelAssetPath(string assetPath)
        {
            return AssetImporter.GetAtPath(assetPath) is ModelImporter;
        }

        private string GetFullAssetPath(string assetPath)
        {
            return Application.dataPath.Substring(0, Application.dataPath.Length - "Assets".Length) + assetPath;
        }

        private string GenerateCopyPath(Object asset, string parentFolder)
        {
            if (asset == null)
            {
                return null;
            }

            return GenerateCopyPathFromAssetPath(AssetDatabase.GetAssetPath(asset), parentFolder);
        }

        private string CopyAssets(Object asset, string parentFolder)
        {
            if (asset == null)
            {
                Debug.LogError("[资源复制] 资源对象为空！");
                return null;
            }

            string assetPath = AssetDatabase.GetAssetPath(asset);
            string targetPath = GenerateCopyPath(asset, parentFolder);
            if (string.IsNullOrEmpty(assetPath) || string.IsNullOrEmpty(targetPath))
            {
                return null;
            }

            if (File.Exists(GetFullAssetPath(targetPath)))
            {
                LogVerbose($"[资源复制] 文件已存在，跳过: {targetPath}");
                return targetPath;
            }

            if (AssetDatabase.CopyAsset(assetPath, targetPath))
            {
                LogVerbose($"[资源复制] 复制成功: {targetPath}");
                return targetPath;
            }

            Debug.LogError($"[资源复制] 复制失败: {assetPath} -> {targetPath}");
            return null;
        }

        private string ReplaceUID(GameObject prefab, Dictionary<string, string> idDictionary)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError("[GUID替换] 无法获取预制体路径");
                return null;
            }

            string fullPath = GetFullAssetPath(path);
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[GUID替换] 文件不存在: {fullPath}");
                return null;
            }

            string content = File.ReadAllText(fullPath);
            string copyFilePath = GenerateCopyPath(prefab, newFolderPath);
            if (string.IsNullOrEmpty(copyFilePath))
            {
                return null;
            }

            if (idDictionary != null)
            {
                foreach (KeyValuePair<string, string> ids in idDictionary)
                {
                    content = content.Replace(ids.Key, ids.Value);
                }
            }

            File.WriteAllText(GetFullAssetPath(copyFilePath), content);
            AssetDatabase.Refresh();
            return copyFilePath;
        }

        private List<string> BuildExcludePaths(string logTag)
        {
            List<string> excludePaths = new List<string>();
            foreach (DefaultAsset excludeFolder in excludeFolders)
            {
                if (excludeFolder == null)
                {
                    continue;
                }

                string excludePath = AssetDatabase.GetAssetPath(excludeFolder);
                if (AssetDatabase.IsValidFolder(excludePath))
                {
                    excludePaths.Add(excludePath);
                    LogVerbose($"[{logTag}] 已添加排除目录: {excludePath}");
                }
            }

            return excludePaths;
        }

        private string GetAssetGuid(Object obj)
        {
            string path = obj != null ? AssetDatabase.GetAssetPath(obj) : null;
            return string.IsNullOrEmpty(path) ? string.Empty : AssetDatabase.AssetPathToGUID(path);
        }

        private string FindMeshInParticleSystem(ParticleSystem particleSystem)
        {
            ParticleSystemRenderer renderer = particleSystem != null ? particleSystem.GetComponent<ParticleSystemRenderer>() : null;
            if (renderer == null || renderer.renderMode != ParticleSystemRenderMode.Mesh || renderer.mesh == null)
            {
                return null;
            }

            return AssetDatabase.GetAssetPath(renderer.mesh);
        }

        private void ReplaceParticleMesh(ParticleSystem particle, string meshPath)
        {
            ParticleSystemRenderer renderer = particle != null ? particle.GetComponent<ParticleSystemRenderer>() : null;
            if (renderer == null || renderer.renderMode != ParticleSystemRenderMode.Mesh)
            {
                return;
            }

            Object loaded = AssetDatabase.LoadAssetAtPath<Object>(meshPath);
            if (loaded is Mesh mesh)
            {
                renderer.mesh = mesh;
                EditorUtility.SetDirty(renderer);
                return;
            }

            if (loaded is GameObject model)
            {
                Mesh foundMesh = renderer.mesh;
                foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
                {
                    if (filter.sharedMesh != null && foundMesh != null && filter.sharedMesh.name == foundMesh.name)
                    {
                        renderer.mesh = filter.sharedMesh;
                        EditorUtility.SetDirty(renderer);
                        return;
                    }
                }
            }
        }

        private void ApplyModificationsRecursively(Transform parent)
        {
            if (parent == null || !PrefabUtility.IsAnyPrefabInstanceRoot(parent.gameObject))
            {
                return;
            }

            PrefabUtility.ApplyPrefabInstance(parent.gameObject, InteractionMode.AutomatedAction);
            PrefabUtility.UnpackPrefabInstance(parent.gameObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child == parent || !PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject))
                {
                    continue;
                }

                GameObject prefabRoot = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
                string childPath = AssetDatabase.GetAssetPath(prefabRoot);
                if (Path.GetExtension(childPath) == ".prefab")
                {
                    ApplyModificationsRecursively(child);
                }
            }
        }

        private bool IsInsideModelPrefabInstance(GameObject go, GameObject rootInstance)
        {
            if (go == null || rootInstance == null || go == rootInstance || !PrefabUtility.IsPartOfPrefabInstance(go))
            {
                return false;
            }

            string nearestPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            string rootPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(rootInstance);
            return !string.IsNullOrEmpty(nearestPath) && nearestPath != rootPath && AssetImporter.GetAtPath(nearestPath) is ModelImporter;
        }

        private bool IsGameObjectInScene(GameObject gameObject)
        {
            try
            {
                Scene scene = gameObject.scene;
                return scene.IsValid();
            }
            catch
            {
                return false;
            }
        }

        private void ExecuteWithStepTiming(string stepName, System.Action action)
        {
            if (action == null)
            {
                return;
            }

            if (!enableStepTimingLog)
            {
                action();
                return;
            }

            System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                action();
            }
            finally
            {
                stopwatch.Stop();
                Debug.Log($"[耗时] {stepName}: {stopwatch.ElapsedMilliseconds} ms");
            }
        }

        private T ExecuteWithStepTiming<T>(string stepName, System.Func<T> action)
        {
            if (action == null)
            {
                return default;
            }

            if (!enableStepTimingLog)
            {
                return action();
            }

            System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                return action();
            }
            finally
            {
                stopwatch.Stop();
                Debug.Log($"[耗时] {stepName}: {stopwatch.ElapsedMilliseconds} ms");
            }
        }

        private void LogVerbose(string message)
        {
            if (enableVerboseLog)
            {
                Debug.Log(message);
            }
        }
    }
}
