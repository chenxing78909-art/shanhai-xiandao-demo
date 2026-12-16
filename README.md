# 山海仙岛 · 玄武行舟

**一只玄龟，十五块地，八昼到港。** 这是一个用团结引擎制作的 3D 回合制建造游戏。你要在龟背上经营一座小岛，种粮、聚光，在风暴来临之前点亮引航灯。

![玄武行舟 · 青屿湾起航](images/departure.png)

## 第一局怎么玩

先把灵田种在归元殿左边第二格，再把木坊放在两者之间。这样木坊靠着主殿多产木材，灵田也能从木坊多得口粮。第三昼是顺风，把星阁放在灵田旁边，当天就能收获 6 点灵光。

每昼可以建一座建筑，点「行舟」结算。空着手行舟会改为采集，额外获得 3 木材和 3 口粮。顶部的增减数字预告本次结算的净变化。选中建筑后把鼠标悬停在空地上，底部会预览扣除造价后的结余。新建筑当日生效，邻接只看上下左右，同种邻居不叠加。

| 建筑 | 造价 | 每昼效果 |
| --- | --- | --- |
| 归元殿 | 初始建筑 | 木材 +1 |
| 木坊 | 2 木 | 木材 +2，邻归元殿再 +1 |
| 灵田 | 2 木 | 口粮 +2，邻木坊再 +1，甘霖再 +2 |
| 星阁 | 3 木 | 灵光 +2，邻灵田再 +2，顺风再 +2 |
| 引航灯 | 5 木和 6 光 | 风暴额外耗粮从 3 开始，每盏减 1，最低为 0 |

**口粮低于零会立即失败。** 最后一昼结算时，引航灯数量和剩余灵光都要达标。花在灯上的灵光不计入余量。

| 航线 | 航程 | 每昼耗粮 | 引航灯 | 剩余灵光 |
| --- | ---: | ---: | ---: | ---: |
| 青屿湾 | 8 昼 | 2 | 2 | 10 |
| 栖霞渡 | 9 昼 | 2 | 3 | 18 |
| 星沉海 | 10 昼 | 3 | 4 | 28 |

![龟背近景 · 建造选址](images/settlement.png)
![日暮 · 末昼的收成与航行目标](images/dusk.png)

## 运行

1. 安装 **团结引擎 1.11.2（2022.3.62t19）**。本项目使用 C#、Unity URP 的团结引擎版本 `14.2.0-t1`、ShaderLab / HLSL 和 uGUI。开发与验证平台为 Windows x64，建议使用带微软雅黑的系统。
2. 克隆项目，在团结 Hub 中添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的仓库根目录。首次打开需等待依赖解析、模型导入和着色器编译。
3. 打开 [Voyage.unity](Assets/Scenes/Voyage.unity)，按 Play。场景中的玄龟、海面和建筑在运行时创建。标准 Unity 编辑器需要另行适配团结引擎的包版本和序列化格式。

```sh
git clone https://github.com/chenxing78909-art/shanhai-xiandao-demo.git
cd shanhai-xiandao-demo
```

| 操作 | 输入 |
| --- | --- |
| 选建筑、落子 | 按 1–4 或点底部卡片，再左键点空地 |
| 查看建筑效果 | 左键点已有建筑 |
| 取消选择、撤销当昼建造 | 右键取消选择，Z 撤销未结算的建造 |
| 结算或采集 | 空格或右下角按钮 |
| 环视、缩放 | 按住右键拖动，滚轮缩放，Tab 切换远近 |
| 换航线、重开 | Esc 或「海图」。选择航线会覆盖当前进度 |

每次行舟后用本机 PlayerPrefs 保存进度和通关记录。退出前尚未结算的建造不会保存。没有服务器或账号依赖。

## 开发与验证

- [Passage.cs](Assets/Scripts/Passage.cs) 是不依赖 Unity 的规则层。修改航线、邻接加成或资源结算从这里开始。
- [Island.cs](Assets/Scripts/Island.cs) 负责场景、模型、光照和地块拾取。[Sea.shader](Assets/Resources/Sea.shader) 绘制海面与尾流。
- [Voyage.cs](Assets/Scripts/Voyage.cs) 管理输入、界面、本地存档、合成音效和演示回放。
- [Resources](Assets/Resources) 包含玄龟、主殿及四种建筑的 OBJ 和对应底色贴图。六个网格合计约 21.5 万三角面。原有 [GLB 模型](models/) 和 [早期设计文档](docs/) 仍保留，设计文档中的长期设想超出当前试玩范围。

在编辑器选择 **Voyage → Run checks** 运行[规则测试](Assets/Editor/CheckVoyage.cs)。测试覆盖非法落子、资源不足、相邻判定、回合限制、存档往返、失败结局与三条通关路径。修改平衡时请同时更新测试。

安装 Windows 构建模块后，选择 **Voyage → Build Windows**。构建会先运行测试，成功后可打开 `Builds/Voyage.exe`。在 Builds 目录运行以下命令会自动演示首关并输出三张 PNG，演示不读写玩家存档。

```powershell
.\Voyage.exe -voyageGallery -screen-width 1600 -screen-height 1000 -screen-fullscreen 0
```

## 授权范围

[Apache License 2.0](LICENSE) 仅适用于本次新增并标有 `SPDX-License-Identifier: Apache-2.0` 的 [运行时代码](Assets/Scripts/)、[编辑器代码](Assets/Editor/) 和 [海面着色器](Assets/Resources/Sea.shader)。模型、贴图、截图、引擎资源、设计文档和仓库原有内容均不在本次授权范围内。
