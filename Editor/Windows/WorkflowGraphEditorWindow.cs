using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using WorkFlowTool.Core;
using WorkFlowTool.Graph;

namespace WorkFlowTool.Windows
{
    public sealed class WorkflowGraphEditorWindow : EditorWindow
    {
        private WorkflowGraphAsset graphAsset;
        private WorkflowGraphView graphView;

        private bool enableStepTimingLog = true;
        private Vector2 logScrollPosition;
        private readonly List<string> executionLogs = new List<string>();

        [MenuItem("BjTools/工作流工具/工作流图编辑器", false, 21)]
        public static void Open()
        {
            WorkflowGraphEditorWindow window = GetWindow<WorkflowGraphEditorWindow>();
            window.titleContent = new GUIContent("工作流图编辑器");
            window.Show();
        }

        public void CreateGUI()
        {
            rootVisualElement.Clear();

            Toolbar toolbar = BuildToolbar();
            rootVisualElement.Add(toolbar);

            graphView = new WorkflowGraphView();
            graphView.Load(graphAsset);
            rootVisualElement.Add(graphView);

            IMGUIContainer inspector = new IMGUIContainer(DrawExecutionArea)
            {
                style =
                {
                    minHeight = 140,
                    maxHeight = 220
                }
            };
            rootVisualElement.Add(inspector);
        }

        private Toolbar BuildToolbar()
        {
            Toolbar toolbar = new Toolbar();

            ObjectField graphField = new ObjectField("Graph")
            {
                objectType = typeof(WorkflowGraphAsset),
                allowSceneObjects = false,
                value = graphAsset
            };
            graphField.style.minWidth = 280;
            graphField.RegisterValueChangedCallback(evt =>
            {
                graphAsset = evt.newValue as WorkflowGraphAsset;
                graphView?.Load(graphAsset);
            });
            toolbar.Add(graphField);

            toolbar.Add(new Button(CreateGraphAsset) { text = "新建图" });
            toolbar.Add(new Button(() => graphView?.Save()) { text = "保存图" });
            toolbar.Add(new Button(RunGraph) { text = "运行图" });

            return toolbar;
        }

        private void DrawExecutionArea()
        {
            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("工作流执行", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("右键画布创建节点；节点上的端口会显示类型，只有同类型端口可以连线。", MessageType.Info);
            enableStepTimingLog = EditorGUILayout.ToggleLeft("启用节点耗时日志", enableStepTimingLog);
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical("box");
            EditorGUILayout.LabelField("执行日志", EditorStyles.boldLabel);
            logScrollPosition = EditorGUILayout.BeginScrollView(logScrollPosition, GUILayout.Height(80));
            foreach (string log in executionLogs)
            {
                EditorGUILayout.LabelField(log, EditorStyles.wordWrappedLabel);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void CreateGraphAsset()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "新建工作流图",
                "WorkflowGraph",
                "asset",
                "请选择工作流图保存位置");

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            WorkflowGraphAsset asset = CreateInstance<WorkflowGraphAsset>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            graphAsset = asset;
            graphView?.Load(graphAsset);
            CreateGUI();
        }

        private void RunGraph()
        {
            executionLogs.Clear();
            if (graphAsset == null)
            {
                EditorUtility.DisplayDialog("工作流图", "请先选择或创建工作流图。", "确定");
                return;
            }

            graphView?.Save();

            WorkflowContext workflowContext = new WorkflowContext();

            WorkflowExecutor executor = new WorkflowExecutor
            {
                EnableStepTiming = enableStepTimingLog,
                StopOnFailure = true
            };

            WorkflowNodeResult result = executor.ExecuteGraph(graphAsset, workflowContext);
            executionLogs.AddRange(workflowContext.Logs);

            if (result.Succeeded)
            {
                EditorUtility.DisplayDialog("工作流图", "执行完成。", "确定");
            }
            else
            {
                EditorUtility.DisplayDialog("工作流图执行失败", result.Message, "确定");
            }
        }
    }
}
