using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using WorkFlowTool.Core;
using WorkFlowTool.PrefabCopy;
using WorkFlowTool.PrefabCopy.Nodes;

namespace WorkFlowTool.Windows
{
    public sealed class PrefabCopyWorkflowWindow : EditorWindow
    {
        private GameObject sourcePrefab;
        private DefaultAsset outputFolder;
        private readonly List<DefaultAsset> excludeFolders = new List<DefaultAsset>();
        private bool saveAfterCopy = true;
        private bool enableVerboseLog;
        private bool enableStepTimingLog = true;
        private Vector2 excludeScrollPosition;
        private Vector2 logScrollPosition;
        private readonly List<string> executionLogs = new List<string>();

        [MenuItem("BjTools/工作流工具/PrefabCopy 第一阶段", false, 20)]
        public static void Open()
        {
            PrefabCopyWorkflowWindow window = GetWindow<PrefabCopyWorkflowWindow>();
            window.titleContent = new GUIContent("PrefabCopy 工作流");
            window.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("PrefabCopy 第一阶段节点工作流", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "该窗口使用固定节点链运行 PrefabCopy：校验输入 -> 创建目录 -> 复制 Prefab -> 复制材质/网格/UI/动画资源 -> 可选保存。",
                MessageType.Info);

            DrawInputArea();
            DrawExecutionArea();
            DrawLogArea();
        }

        private void DrawInputArea()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("输入", EditorStyles.boldLabel);
            sourcePrefab = (GameObject)EditorGUILayout.ObjectField("源 Prefab", sourcePrefab, typeof(GameObject), false);
            outputFolder = (DefaultAsset)EditorGUILayout.ObjectField("输出目录", outputFolder, typeof(DefaultAsset), false);
            saveAfterCopy = EditorGUILayout.ToggleLeft("复制完成后保存 Prefab", saveAfterCopy);
            enableVerboseLog = EditorGUILayout.ToggleLeft("启用详细日志", enableVerboseLog);
            enableStepTimingLog = EditorGUILayout.ToggleLeft("启用节点耗时日志", enableStepTimingLog);

            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("排除目录", EditorStyles.boldLabel);
            if (GUILayout.Button("添加", GUILayout.Width(80)))
            {
                excludeFolders.Add(null);
            }
            EditorGUILayout.EndHorizontal();

            excludeScrollPosition = EditorGUILayout.BeginScrollView(excludeScrollPosition, GUILayout.Height(90));
            for (int i = 0; i < excludeFolders.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                excludeFolders[i] = (DefaultAsset)EditorGUILayout.ObjectField(
                    $"目录 {i + 1}",
                    excludeFolders[i],
                    typeof(DefaultAsset),
                    false);

                if (GUILayout.Button("移除", GUILayout.Width(60)))
                {
                    excludeFolders.RemoveAt(i);
                    i--;
                }

                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawExecutionArea()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("执行", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(sourcePrefab == null || outputFolder == null))
            {
                if (GUILayout.Button("运行 PrefabCopy 节点工作流", GUILayout.Height(32)))
                {
                    RunWorkflow();
                }
            }

            EditorGUILayout.EndVertical();
        }

        private void DrawLogArea()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("执行日志", EditorStyles.boldLabel);

            logScrollPosition = EditorGUILayout.BeginScrollView(logScrollPosition, GUILayout.MinHeight(120));
            foreach (string log in executionLogs)
            {
                EditorGUILayout.LabelField(log, EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.EndScrollView();

            if (GUILayout.Button("清空日志"))
            {
                executionLogs.Clear();
            }

            EditorGUILayout.EndVertical();
        }

        private void RunWorkflow()
        {
            executionLogs.Clear();

            WorkflowContext workflowContext = new WorkflowContext();
            PrefabCopyContext prefabCopyContext = BuildPrefabCopyContext();
            workflowContext.Set(PrefabCopyContextKeys.PrefabCopy, prefabCopyContext);

            List<IWorkflowNode> nodes = BuildPresetNodes();
            WorkflowExecutor executor = new WorkflowExecutor
            {
                EnableStepTiming = enableStepTimingLog,
                StopOnFailure = true
            };

            WorkflowNodeResult result = executor.ExecuteLinear(nodes, workflowContext);
            executionLogs.AddRange(workflowContext.Logs);

            if (result.Succeeded)
            {
                EditorUtility.DisplayDialog("PrefabCopy 工作流", "执行完成。", "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("PrefabCopy 工作流失败", result.Message, "确定");
            }
        }

        private PrefabCopyContext BuildPrefabCopyContext()
        {
            PrefabCopyContext context = new PrefabCopyContext
            {
                SourcePrefab = sourcePrefab,
                OutputRootPath = AssetDatabase.GetAssetPath(outputFolder),
                EnableVerboseLog = enableVerboseLog,
                EnableStepTimingLog = enableStepTimingLog
            };

            foreach (DefaultAsset excludeFolder in excludeFolders)
            {
                if (excludeFolder == null)
                {
                    continue;
                }

                string path = AssetDatabase.GetAssetPath(excludeFolder);
                if (AssetDatabase.IsValidFolder(path))
                {
                    context.ExcludeFolderPaths.Add(path);
                }
            }

            return context;
        }

        private List<IWorkflowNode> BuildPresetNodes()
        {
            List<IWorkflowNode> nodes = new List<IWorkflowNode>
            {
                new ValidatePrefabCopyInputNode(),
                new CreatePrefabCopyFoldersNode(),
                new CopyRootPrefabNode(),
                new CopyMeshRendererMaterialsNode(),
                new CopyParticleMaterialsNode(),
                new CopyParticleMeshesNode(),
                new CopyImageTextResourcesNode(),
                new CopyMaterialTexturesNode(),
                new CopyMeshFilterMeshesNode(),
                new CopyAnimationTimelineNode()
            };

            if (saveAfterCopy)
            {
                nodes.Add(new SavePrefabNode());
            }

            nodes.Add(new AssetDatabaseRefreshNode());
            return nodes;
        }
    }
}
