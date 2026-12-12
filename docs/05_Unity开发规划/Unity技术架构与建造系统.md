# Unity技术架构与建造系统

## 推荐技术路线
- 引擎：Unity 3D。
- 渲染：URP作为首版默认选择；若目标为高端PC且团队有经验，可评估HDRP。
- 建模：Blender。
- 角色/巨龟动画：Animator，必要时使用Rig。
- 逻辑：C#。
- 数据：ScriptableObject管理静态配置，JSON或本地数据库保存玩家存档。
- 输入：Unity Input System。
- UI：UGUI或UI Toolkit，首版选团队熟悉的一种即可。

## 场景层级建议
World
- Lighting
- Environment
- TurtleRoot
  - TurtleBody
  - TurtleRig
  - ShellIslandRoot
    - Terrain
    - Waterfalls
    - Vegetation
    - BuildableAreas
    - BuildingsRoot
- Player
- CameraRig
- UI

**关键原则：** 建筑放在 `BuildingsRoot` 下，`BuildingsRoot` 是岛屿的子物体。建筑位置保存为岛屿本地坐标，巨龟移动、转向时，岛屿和建筑一起跟随。

## 建造系统基本流程
1. 玩家打开建造菜单，选择建筑配置。
2. 创建半透明建筑预览体（Ghost）。
3. 从摄像机向地面发射Raycast。
4. 将命中点转换为岛屿本地坐标。
5. 根据网格尺寸吸附位置。
6. 检查是否在可建设区域、是否与其他建筑重叠、坡度是否允许。
7. 合法显示绿色预览，不合法显示红色预览。
8. 玩家确认后扣除资源，生成正式建筑。
9. 保存建筑类型、等级、位置、旋转和状态。

## 建筑数据建议
每栋建筑配置至少包含：
- buildingId
- displayName
- prefab
- footprintWidth
- footprintDepth
- buildCost
- buildDuration
- maxLevel
- allowedTerrain
- collider/footprint
- upgradeCostByLevel

## 建筑位置保存
保存岛屿本地坐标，不保存世界坐标。示例逻辑：
```csharp
building.transform.SetParent(buildingsRoot, false);
building.transform.localPosition = snappedLocalPosition;
building.transform.localRotation = localRotation;
```

## 防止建筑穿模/悬空
- 用建筑占地网格检测重叠。
- 通过地面采样确定建筑底座高度。
- 限制最大坡度。
- 重要建筑使用专用平整地基。
- 对瀑布、悬崖、树木等设置不可建造区域。

## 巨龟移动与岛屿
- TurtleRoot控制整体移动和转向。
- ShellIslandRoot作为TurtleRoot子物体。
- 岛屿地形、建筑、植被统一挂在ShellIslandRoot下。
- 首版可让巨龟整体移动；身体摆动动画与岛屿的视觉稳定需要单独调试，避免建筑出现明显晃动。
- 若需要更真实的步态，可让龟身骨骼动画独立运行，但岛屿根节点保持稳定跟随。

## 存档结构示例
```json
{
  "turtleLevel": 1,
  "islandLevel": 1,
  "buildings": [
    {
      "buildingId": "BLDG_Residence",
      "level": 1,
      "localPosition": [5.0, 0.0, 3.0],
      "localRotationY": 90.0
    }
  ],
  "resources": {
    "wood": 120,
    "stone": 80,
    "spiritStone": 15
  }
}
```

## 开发里程碑
### M1：可视化原型
巨龟、岛屿、角色、相机、基础移动；不追求最终画质。

### M2：建造验证
完成网格吸附、建筑预览、合法性检查、放置、旋转、拆除。

### M3：经营循环
资源采集、库存、建筑生产、建筑升级、存档读取。

### M4：巨龟成长
巨龟等级、岛屿扩展、建设区域解锁。

### M5：探索内容
区域地图、资源点、秘境、异兽与任务。
