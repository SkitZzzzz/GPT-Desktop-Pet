# GPT-Desktop-Pet · 小霜

小霜是一只住在 Windows 桌面上的白龙。平时她会追着鼠标看、踮脚、摇尾巴。接入 Codex 后，她会边读边翻书，思考时托着下巴，还会伸手摸摸飞回来的小龙。

**[下载 6.2.1 免安装包 · Windows · 19.9 MiB](https://github.com/SkitZzzzz/GPT-Desktop-Pet/releases/download/v6.2.1/Frostwing-6.2.1-Windows.zip)**　·　[发布说明](https://github.com/SkitZzzzz/GPT-Desktop-Pet/releases/tag/v6.2.1)　·　[三视图](docs/views.png)　·　[开发指南](docs/development.md)

<p align="center">
  <img src="docs/greeting.webp" width="720" alt="小霜用手背托腮，转腕轻抚飞到肩头的小龙，等它伸出前爪后击掌。">
</p>

<p align="center"><sub>6.2.1 中，腕饰贴着前臂。小霜松开托腮的手，指尖越过龙角，再轻轻落在额头上。夜空仅用于演示。</sub></p>

## 先和小霜打个招呼

1. 在 64 位 Windows 10 或 11 上解压 [Windows 免安装包](https://github.com/SkitZzzzz/GPT-Desktop-Pet/releases/download/v6.2.1/Frostwing-6.2.1-Windows.zip)，双击 <code>白龙助手.exe</code>。需要 .NET Framework 4.8，模型和贴图已内置。
2. 移动鼠标，看看她的眼睛和肩膀如何跟过来。按住左键可以把她拖到喜欢的位置。
3. 空闲时右键小霜，选 **演示小龙协作**。三只小龙会依次飞来。演示在本机播放，无需安装 Codex，也不会创建真实任务。再选 **结束演示** 即可停止。

**从旧版升级**　先右键通知区域的小霜头像，选择「退出白龙助手」，再把 6.2.1 解压到单独的文件夹启动。小霜会沿用原来的位置、大小和偏好。要换回 [6.2.0](https://github.com/SkitZzzzz/GPT-Desktop-Pet/releases/tag/v6.2.0) 或 [5.2](https://github.com/SkitZzzzz/GPT-Desktop-Pet/releases/tag/v5.2.0)，先退出当前版本。

## 与 Codex 一起工作

联动可选。只想养一只桌宠时，可以直接使用散步、转圈和小龙演示。

1. 右键小霜，打开 **Codex 联动**，首次使用时选 **登记联动**。如果面板提示「需要更新」，可选「更新登记」。
2. 在 Codex 的 Hooks 设置或命令行 <code>/hooks</code> 中审阅小霜的 9 条规则，再新开一个任务。面板显示「已收到事件」后，工作状态就会跟着任务变化。
3. **点击头顶的状态条回到 Codex**。图标、文字、用时和箭头都能点，最小化的主窗口也会恢复。按下后移到条外再松手可取消。工作事件本身不会抢走焦点。

| 工作进度 | 小霜的反应 |
| --- | --- |
| 思考、读写代码、检查 | 掌心向下，用指根背面轻托下巴。切到读写或检查时换动作，头顶显示状态和用时 |
| 子代理开始协作 | 小龙飞到身边，靠近肩头时小霜会转头、抬手摸摸它。点击小龙可查看它的状态 |
| 小龙完成任务 | 它会伸爪击掌。任务很短时，小霜能从摸头直接转掌，等它伸爪 |
| 需要确认 | 小霜提醒你回到 Codex，由你决定是否批准 |

联动面板可以暂停接收、隐藏小龙或气泡，设置长任务结束提醒，也可以选择 **解除联动** 移除小霜的规则。

<details>
<summary>联动会改动哪些文件？</summary>

登记会把本机辅助程序放在 <code>%LOCALAPPDATA%\FrostwingDesk\Codex</code>，将规则写入当前用户 Codex 目录的 <code>hooks.json</code>。已有配置会在同目录备份。规则对该用户的 Codex 项目生效。重新编译辅助程序后，文件标识可能变化，可按面板提示更新登记并重新审阅。

辅助程序在本机处理事件，将动作类别和匿名标识交给桌宠。小霜不保存对话或命令，也不会替你授权。点击状态条优先恢复原有桌面窗口，找不到窗口时会尝试打开 Windows 已注册的 Codex 桌面应用。它保留当前页面，不指定某个会话。

实现见 [事件分类](bridge/HookMain.cs)、[规则登记](app/CodexRegistration.cs) 和 [窗口切换](app/CodexDesktop.cs)。

</details>

## 日常操作

| 操作 | 小霜的反应 |
| --- | --- |
| 单击 / 双击 | 单击看表情和气泡，双击转一圈 |
| 按住左键拖动 | 拎起并重新摆放，松开后落地 |
| 右键选「走一走」 | 侧身出发，掉头走回来。可以先看看[散步和转圈演示](docs/demo.webp) |
| 右键点人物 | 调整四档大小、置顶、气泡、自动待机和散步，也可以让她挥手或表演动作 |
| 双击通知区域头像 | 回到主屏幕右下角。再次运行程序也能找回她 |
| 右键点人物或通知区域头像 | 退出助手 |

设置保存在 <code>%LOCALAPPDATA%\FrostwingDesk\settings.txt</code>。要恢复默认值，可在退出助手后把这个文件改名，再启动程序。

## 模型与构建

![小霜的正面、侧面和背面渲染](docs/views.png)

[模型目录](Frostwing/) 包含 MOC3、4 张贴图和 6 条独立动作。使用外部播放器时请打开 [Frostwing.model3.json](Frostwing/Frostwing.model3.json)，保留整个目录结构。手指、小龙和工作互动由桌面程序实时驱动。模型由脚本生成，未附 Cubism Editor 的 <code>.cmo3</code> 工程。

在 Windows 上用 PowerShell 7 进入仓库根目录，按需选择命令。

```powershell
# 使用现有模型编译，成品在 bin\白龙助手.exe
.\build.ps1

# 试播三只小龙的协作演示
.\bin\白龙助手.exe --demo

# 编译并检查联动、手臂和手指轨迹、小龙飞行、步态与模型
.\build.ps1 -QA

# 从三视图重建模型并运行测试，另需 Python 3.10 或更新版本
.\Rebuild.ps1 -QA
```

如何修改动作、替换画稿或渲染演示，见[开发指南](docs/development.md)和[画稿说明](app/画稿说明.txt)。

<details>
<summary>核对 6.2.1 版下载文件</summary>

可以在 PowerShell 中用 <code>Get-FileHash .\Frostwing-6.2.1-Windows.zip -Algorithm SHA256</code> 核对压缩包。[仓库下载目录](downloads/Frostwing-6.2.1-Windows.zip)保留同一份文件。第二项适用于包内程序，自行编译的结果可能不同。

| 文件 | SHA-256 |
| --- | --- |
| <code>Frostwing-6.2.1-Windows.zip</code> | <code>F9FE9C7288B605684BA9A822D9CA19953F17DE792A6C8B47F929AAB15F63B0A0</code> |
| <code>白龙助手.exe</code> | <code>4256E3147CAFB189E8AC7671E5C33480E7C8AE2C975BEE8F3FA3558107BC5655</code> |

</details>

## 画稿与第三方代码

本项目为非官方个人桌宠，角色基于所提供的[白龙三视图](art/Views.png)制作。以下 MIT 许可只适用于对应的第三方代码。本仓库未为其余代码或画稿指定统一许可，公开分发或商用前请先确认相关权限。

- MOC3 封装采用 [live2d-autorig-claude](https://github.com/henceketh/live2d-autorig-claude/tree/9c21423559cd4dafebf4c4304f1b2dacdd9f7d31) 的 moc3 模块，见 [MIT 许可](rig/moc3/LICENSE)。
- 越界变形插值参考 [Mochi2D v0.24.1](https://github.com/waifucave/Mochi2D/tree/c9076b1e1454332750061774a80dccf999231264) 的 `warp-map.ts`，并用该版本独立验证模型，见 [MIT 许可](docs/licenses/LICENSE-Mochi2D.txt)。
