# WorkFlowTool

第一阶段目标是将现有 `PrefabCopyTool` 的一键复制流程拆成可编排的独立节点，并提供一个固定节点链窗口验证执行链路。

入口：

- `BjTools/工作流工具/PrefabCopy 第一阶段`
- `BjTools/工作流工具/工作流图编辑器`

当前节点链：

1. 校验 PrefabCopy 输入
2. 创建 PrefabCopy 分类目录
3. 复制根 Prefab
4. 复制 MeshRenderer 材质
5. 复制粒子材质
6. 复制粒子网格
7. 复制 Image/Text 资源
8. 复制材质贴图
9. 复制 MeshFilter 网格
10. 复制动画 Timeline
11. 可选保存当前 Prefab
12. 刷新 AssetDatabase

说明：

- 当前 `PrefabCopyLegacyService` 是过渡适配层，通过反射调用原 `PrefabCopyTool` 的私有步骤，避免第一阶段大规模搬迁已有逻辑。
- 后续可以逐步把 `PrefabCopyTool` 中的实现迁移到正式服务类，节点接口无需变化。

第二阶段新增：

- `WorkflowGraphAsset` 可作为工作流图资产保存节点与连线。
- `工作流图编辑器` 支持新建图、右键画布添加节点、节点连线、设置入口节点、保存图和运行图。
- 通用图编辑器不再显示 PrefabCopy 专属输入和默认图按钮，具体工具输入应通过节点或独立运行窗口提供。
- 节点端口会显示类型，当前仅允许相同类型端口互连。
- `Behavior/顺序执行` 节点允许连接多个 `Flow Out`，执行时按目标节点在画布上的位置从左到右、从上到下顺序执行。
- `Data/目录` 是纯数据节点，不参与 Flow 流程；支持拖入文件夹或手动填写 Path，并输出 `DirectoryPath` 类型端口。
- `Data/Prefab资源` 是纯数据节点，可拖入 Project 中的 Prefab，并输出 `PrefabAsset` 类型端口。
- PrefabCopy 节点已增加数据端口，例如 `复制根 Prefab` 需要 `Source Prefab(PrefabAsset)` 和 `Output Directory(DirectoryPath)`，并输出 `Copied Prefab(PrefabInstance)`。
