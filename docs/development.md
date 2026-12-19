# 小霜 6.2.1 开发指南

[返回首页](../README.md) · [画稿说明](../app/画稿说明.txt) · [跨播放器验证](../checks/independent/README.md)

## 从哪里开始

| 想修改的内容 | 对应文件 |
| --- | --- |
| Codex 事件与多只小龙 | [WorkDirector.cs](../app/WorkDirector.cs)、[Hatchlings.cs](../app/Hatchlings.cs)、[Greeting.cs](../app/Greeting.cs) |
| 状态条点击与返回桌面应用 | [WorkBanner.cs](../app/WorkBanner.cs)、[CodexDesktop.cs](../app/CodexDesktop.cs)、[Companion.cs](../app/Companion.cs)、[LinkCheck.cs](../checks/LinkCheck.cs) |
| 肩肘、手腕、手形和肤色 | [WorkPoseHands.cs](../app/WorkPoseHands.cs)、[WorkGesture.cs](../app/WorkGesture.cs)、[HandArt.cs](../app/HandArt.cs)、[SkinLight.cs](../app/SkinLight.cs) |
| 五指关节与转掌 | [FingerRig.cs](../app/FingerRig.cs)、[HandMotion.cs](../app/HandMotion.cs)、[HandSurface.cs](../app/HandSurface.cs) |
| 动作连续度和手动打断 | [ContinuityTest.cs](../checks/ContinuityTest.cs) |
| 袖口遮挡和肘部轮廓 | [MeshPainter.cs](../app/MeshPainter.cs) 的 `FitOpenings` 和 [GreetingTest.cs](../checks/GreetingTest.cs) 的 `CuffContact` |
| 摸头和击掌的接触测试 | [GreetingTest.cs](../checks/GreetingTest.cs)、[ShowGreeting.cs](../preview/ShowGreeting.cs) |
| 托盘、右键菜单、透明窗口、散步路径和本地设置 | [Companion.cs](../app/Companion.cs)、[PetMenu.cs](../app/PetMenu.cs) |
| 视线、眨眼、歪头和身体跟随 | [Gaze.cs](../app/Gaze.cs)、[Motion.cs](../app/Motion.cs) |
| 待机、挥手、打哈欠和尾巴动作 | [Idle.cs](../app/Idle.cs)、[Standby.cs](../app/Standby.cs) |
| 步幅、脚掌支撑、起步、收步和掉头 | [Walk.cs](../app/Walk.cs)、[walkclip.py](../rig/walkclip.py) |
| 模型求值、层次与眼睛遮罩 | [LiveModel.cs](../app/LiveModel.cs)、[MeshPainter.cs](../app/MeshPainter.cs)、[Puppet.cs](../app/Puppet.cs) |
| 三视图、分件、遮挡和补绘 | [art](../art/)、[94 张透明分件](../art/Pieces/) |
| 参数、变形器与模型导出 | [rig/build.py](../rig/build.py)、[头部](../rig/head.py)、[长发](../rig/mane.py)、[服装与四肢](../rig/dress.py)、[翅膀与尾巴](../rig/wings.py) |

在检查连续度时，先用 `ContinuityTest` 核对关节轨迹和指尖像素。再用 `CuffContact` 沿转动中的前臂测量袖口与皮肤的交界。手腕坐标平滑时，遮挡边缘仍可能滑动。袖口的弧度应随肘部旋转，翻掌时保持同一朝向。

### 状态条与窗口切换

状态条根据绘制边界判断点击，图标到箭头共用一个命中区。按下和释放都在条内才导航。失去鼠标捕获或状态条消失会取消操作。`LinkCheck` 覆盖四档尺寸与四档显示缩放，并检查同名进程、无窗口命令行和辅助窗口的过滤规则。

桌面版可能由 `OpenAI.Codex` 包中的 `ChatGPT.exe` 承载。先检查进程的包身份，再查找当前桌面上可激活的主窗口，必要时尝试恢复。只有显式点击且没有目标窗口时，才通过固定的 AppUserModelID 请求 Windows 打开应用。入口不读取窗口标题或聊天内容，不拼接来自联动事件的命令或地址。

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

## 手臂和手指

动画时钟在 `WorkPose.Update` 中选择抬臂路线。渲染可以跳过若干帧，下一次绘制时仍沿同一路线取样。托腮时从脸部网格读取下颌位置，以指根定位手腕。手臂抬高或转向时，袖口遮挡随前臂方向调整。手动转圈和散步可根据手臂已抬起的幅度留出收手时间，自动庆祝沿用原时序。

`FingerRig` 以弯腕处为原点，Y 轴正方向朝向指尖，Z 轴正方向朝向观察者。每根手指用四个点表示指根、两处关节和指尖。绘制时先计算手掌与五指的表面深度，再对最靠前的部位着色。

`WorkPose.BandSetback` 将腕饰中心沿前臂向肘部移 4.72 个舞台单位。`HandMotion.Aim` 让腕饰跟随前臂方向。`MeshPainter.FitOpenings` 把原前臂的末端裁在腕饰下面，`HandSurface.Wrist` 从这里画一段曲线接到掌根。检查弯腕时，留意宝石与掌根之间是否仍能看见皮肤。

托腮转摸头时，`HandMotion.PassThrough` 先让手指松开，再转向小龙。`FingerKeys.Stroke` 单独定义了手指贴合额头时的弧度。`WorkPose.Greet` 让手先越过龙角，再降到头顶。击掌后收手用 `FingerKeys.Release` 控制拇指和其余手指合拢的时机。

桌面程序启动时，[HandArt.cs](../app/HandArt.cs) 中的 `WorkPose.TurnHand` 会将放松的手和腕饰画入内存里的 `FPalm` 区域，用于侧身和背身的遮挡。硬盘上的模型图集保持原样。旧版手形参考保留在 `art/Gesture.png` 与 `art/Fingers.png`，6.2.1 编译时无需加载这两张图。

小龙在第一次摸头收手前完成任务时，`Greeting` 会把同一次抬手接到击掌，两个动作之间保持注视和飞行轨迹。联动事件、任务计数和 Codex 注册方式沿用已有实现。

## 运行检查

肩头的原图轮廓由 `art/Dress.cs` 中的 `SUpper` 定义。仅在袖边取样刺绣，肩部皮肤由同一条曲线绘制。肩后发束来自 `art/Mane.cs` 中的 `FrostLine` 和 `Length`。这两张发束贴图需沿发丝边界取样，以免动作拉开间距时露出原图的手臂。

`checks/GreetingTest.cs` 会读取模型的实际贴图坐标，检查肩头轮廓中有无二次变暗、两束头发中有无肤色残片。它也会在思考、摸头和击掌时统计实际显示的臂部网格，并检查小霜的手和下颌、龙头、龙爪之间的距离。

[ContinuityTest.cs](../checks/ContinuityTest.cs) 在 30、60 和 144 Hz 下检查两侧腕饰的位置和方向。`Reach` 将手和小龙分别绘制到透明画布上，沿腕饰中心到腕关节检查皮肤是否连续，再比较两幅图的非透明区域，检查指尖有没有提前穿过龙角、落手时有没有碰到小龙。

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

检查托腮和翻掌时，可以直接用固定镜头回放一只小龙快速完成任务的情况。两条命令均使用模拟事件。第一条生成缩略图，第二条输出 660 帧、每秒 60 帧的 `preview/Flow.mp4`。

```powershell
.\preview\Run.ps1 -Flow -ContactOnly
.\preview\Run.ps1 -Flow -Encoder "C:\Tools\ffmpeg.exe"
```

在仓库根目录执行。前两条命令分别生成三视图和动作缩略图。完整视频需要先生成帧序列，再用 PATH 中或 `preview` 目录中的 FFmpeg 编码。

```powershell
.\preview\Run.ps1 -Sheet
.\preview\Run.ps1 -ContactOnly
.\preview\Run.ps1
.\preview\Encode.ps1 .\preview\frames .\preview\Frostwing.mp4
```

全尺寸视频为 1440 × 840、60 帧每秒。上面几条命令用于基础行走。检查工作动画时用 `.\preview\Run.ps1 -Greetings -ContactOnly` 生成三张动作表，或用 `.\preview\Run.ps1 -Greetings -Encoder "C:\Tools\ffmpeg.exe"` 输出单龙特写。请把示例路径换成本机的 FFmpeg 程序路径。
