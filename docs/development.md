# 小霜 5.2 开发指南

[返回首页](../README.md) · [画稿说明](../app/画稿说明.txt) · [跨播放器验证](../checks/independent/README.md)

## 从哪里开始

| 想修改的内容 | 对应文件 |
| --- | --- |
| 托盘、右键菜单、透明窗口、散步路径和本地设置 | [Companion.cs](../app/Companion.cs)、[PetMenu.cs](../app/PetMenu.cs) |
| 视线、眨眼、歪头和身体跟随 | [Gaze.cs](../app/Gaze.cs)、[Motion.cs](../app/Motion.cs) |
| 待机、挥手、打哈欠和尾巴动作 | [Idle.cs](../app/Idle.cs)、[Standby.cs](../app/Standby.cs) |
| 步幅、脚掌支撑、起步、收步和掉头 | [Walk.cs](../app/Walk.cs)、[walkclip.py](../rig/walkclip.py) |
| 模型求值、层次与眼睛遮罩 | [LiveModel.cs](../app/LiveModel.cs)、[MeshPainter.cs](../app/MeshPainter.cs)、[Puppet.cs](../app/Puppet.cs) |
| 三视图、分件、遮挡和补绘 | [art](../art/)、[94 张透明分件](../art/Pieces/) |
| 参数、变形器与模型导出 | [rig/build.py](../rig/build.py)、[头部](../rig/head.py)、[长发](../rig/mane.py)、[服装与四肢](../rig/dress.py)、[翅膀与尾巴](../rig/wings.py) |

## 从源码编译

使用 64 位 Windows 10 或 11、.NET Framework 4.8 和 PowerShell 7。编译脚本调用 Windows 自带的 .NET Framework C# 编译器。仓库已经包含模型，只改桌面交互时可以直接编译。

```powershell
.\build.ps1
.\bin\白龙助手.exe
```

如果旧版本仍在通知区域运行，再次启动会唤回已有实例。检查新编译的版本前，请先从旧版托盘菜单退出。

### 替换画稿或重建模型

完整重建还需要 `python` 命令指向 Python 3.10 或更高版本。生成器只使用标准库和随附的 [moc3 模块](../rig/moc3/)。

1. 在 [art/Pieces](../art/Pieces/) 中选取部件，按相对路径复制到 `art/Overrides`。例如，替换眼睛时把 `Head/Iris.png` 复制为 `art/Overrides/Head/Iris.png`。
2. 编辑副本，保留图像尺寸、原点和透明通道。重建会重新生成 `Pieces` 中的分件，并优先使用 `Overrides` 里的同名文件。
3. 运行以下命令之一。要恢复原稿，把覆盖文件移出 `Overrides` 后重新生成即可。

```powershell
# 只重建图层、贴图和模型
.\Rebuild.ps1 -ModelOnly

# 重建、运行检查，并生成桌面程序
.\Rebuild.ps1 -QA
```

## 模型与动作

外部播放器从 [Frostwing.model3.json](../Frostwing/Frostwing.model3.json) 读取模型、参数名、四张 2048 × 2048 图集和动作。请一起保留 `Frostwing` 下的所有文件。桌面程序内嵌 MOC3、图集和呼吸轨道，通过专用 C# 播放器求值，其余交互由桌面端实时驱动。程序不依赖官方 Cubism SDK，目前只适配小霜的参数和贴图布局。

| 动作组 | 条数 | 播放表现 |
| --- | ---: | --- |
| `Idle` | 1 | 呼吸、重心、手臂和尾巴的循环动作。13 种待机互动由桌面端另行调度 |
| `Walk` | 2 | 依次为向右、向左。外部播放器原地循环，桌面端由支撑脚与步幅决定窗口位移 |
| `Turnaround` | 2 | 从右向左、从左向右的掉头，各 1.65 秒 |
| `Spin` | 1 | 2.75 秒展示一整圈，桌面端另有起跳落地和星光特效 |

### 全身朝向

模型有 39 个参数、214 个网格和 62,131 个顶点。头部与发根共用颈部变形器，袖口、裙腰和双脚跟随同一条全身转向轨道。行走中单击或拖动时，衣摆与脚步沿用当下的朝向。

| `ParamSpin` | 0° | 90° | 180° | 270° | 360° |
| --- | --- | --- | --- | --- | --- |
| 朝向 | 正面 | 屏幕右侧 | 背面 | 屏幕左侧 | 回到正面 |

- `ParamPivot` 取 `sin(ParamSpin × π / 180)`，用于定位肩肘等局部支点。`ParamOrbit` 标记转向状态。局部追视和歪头由 `ParamAngleX`、`ParamAngleY`、`ParamAngleZ` 控制。
- 从旧版迁移动作时，移除 `ParamFaceYaw`、`ParamFacing` 和 `ParamTwist`，只保留一条 `ParamSpin` 朝向轨道。跨过 0° 时，使用阶跃段连接 0° 与 360°，防止播放器在相邻帧间插入一次整圈转动。
- 如果外部播放器同时启用了跟踪或自动眨眼，注意避免多条轨道同时写入相同参数。
- 原稿只有一个侧面。反向侧脸、斜后方和遮挡处由镜像、补绘与网格变形推算。放大暂停时，侧脸刘海、脚踝纹样和斜后方裙褶仍可能出现局部接缝。

## 运行检查

```powershell
.\build.ps1 -QA
.\qa\Test.ps1 -Mode focus
.\qa\Test.ps1 -Mode actions
.\qa\Test.ps1 -Mode bust -Angles '0,40,90,120,180,270'
```

- [ModelTest.cs](../checks/ModelTest.cs) 检查朝向同步、眼动提前量、步态、动作中断、网格和转圈首尾衔接。
- [Silhouette.cs](../checks/Silhouette.cs) 在四种窗口尺寸下逐帧测量左右掉头与转圈时的人物轮廓。检查时关闭星光和气泡。
- [cross-runtime.tsv](../checks/cross-runtime.tsv) 保存本版模型在独立播放器中的采样。更改拓扑、参数或关节后，请先复核变化，再按[独立验证说明](../checks/independent/README.md)更新基准。
- `qa/Test.ps1` 生成的校对图位于 `qa/all`，可对照正侧背面检查发丝、衣摆和尾尖。

## 渲染演示

在仓库根目录执行。前两条命令分别生成三视图和动作缩略图。完整视频需要先生成帧序列，再用 PATH 中或 `preview` 目录中的 FFmpeg 编码。

```powershell
.\preview\Run.ps1 -Sheet
.\preview\Run.ps1 -ContactOnly
.\preview\Run.ps1
.\preview\Encode.ps1 .\preview\frames .\preview\Frostwing.mp4
```

全尺寸视频为 1440 × 840、60 帧每秒。首页的 [WebP 演示](demo.webp) 使用 600 × 350、24 帧每秒的压缩版本，以减小下载量。
