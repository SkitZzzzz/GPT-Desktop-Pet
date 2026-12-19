# GPT-Desktop-Pet · 小霜

一只住在 Windows 桌面上的白龙。移动鼠标，她会先看过来，再轻轻转头。闲下来时，她会踮脚、摇尾巴，或沿桌面走上一小段。

**[下载 Windows 免安装包 · 5.2（16.2 MiB）](https://github.com/SkitZzzzz/GPT-Desktop-Pet/releases/download/v5.2.0/Frostwing-5.2-Windows.zip)**　·　[发布说明](https://github.com/SkitZzzzz/GPT-Desktop-Pet/releases/tag/v5.2.0)　·　[查看三视图](docs/views.png)　·　[模型与开发说明](docs/development.md)

<p align="center">
  <img src="docs/demo.webp" width="600" alt="小霜先看向行走方向，侧身散步、掉头返回，转一圈后挥手。">
</p>

<p align="center"><sub>演示由桌宠的动作控制器和渲染器生成。实际运行时背景透明，只有小霜和互动特效出现在桌面上。</sub></p>

## 第一次见面

1. 在 64 位 Windows 10 或 11 上解压 [Windows 压缩包](https://github.com/SkitZzzzz/GPT-Desktop-Pet/releases/download/v5.2.0/Frostwing-5.2-Windows.zip)，双击 `白龙助手.exe`。运行需要 .NET Framework 4.8，程序已内置模型和贴图。
2. 把鼠标移到她的另一侧，观察视线和肩膀的变化。按住左键就能把她拖到喜欢的位置。
3. 右键点她，选 **走一走**。给她留一点横向空间，她会走出去，再掉头回来。

小霜离线运行，无需 API 密钥、摄像头或外部播放器。她通过动作、表情和预设气泡回应你，不连接聊天服务。

## 互动与设置

| 操作 | 小霜的反应 |
| --- | --- |
| 移动鼠标 | 眼睛追随指针，头和肩膀稍后跟上 |
| 单击 / 双击 | 单击看表情和气泡，双击转一圈 |
| 按住左键拖动 | 拎起并重新摆放，松手后落地 |
| 右键点人物 | 调整尺寸、置顶和气泡，开关自动待机与散步，或让她挥手、表演动作 |
| 双击通知区域头像 | 回到主屏幕右下角。再次运行程序也能找回她 |
| 右键点人物或托盘头像 | 选择退出助手 |

- **大小**　默认是迷你档，人物高约 264 个设备无关像素。另有小号、标准和大号，实际像素数随 Windows 显示缩放变化。
- **待机**　有 13 种小动作，包括眨眼示意、打哈欠、挥手、踮脚和扫尾。关闭自动散步后，仍可手动选择「走一走」。
- **设置**　位置、尺寸和开关保存在 `%LOCALAPPDATA%\FrostwingDesk\settings.txt`。要恢复默认值，可先退出助手，把这个文件改名，再启动程序。

## 模型与构建

![小霜的正面、侧面和背面渲染](docs/views.png)

5.2 版把头、肩、腰胯、裙身和双脚绑定到同一个朝向。掉头时视线提前约 0.2 秒移动，全身随之转动，发梢、水袖和尾尖保留一点惯性。

[模型目录](Frostwing/) 包含 MOC3、4 张贴图和 6 条独立动作。外部播放器请打开 [Frostwing.model3.json](Frostwing/Frostwing.model3.json)，保留整个目录结构。模型由脚本生成，未附 Cubism Editor 的 `.cmo3` 工程。

在 Windows 上用 PowerShell 7 打开仓库根目录，按需选择命令。

```powershell
# 使用已有模型编译，成品在 bin\白龙助手.exe
.\build.ps1

# 编译并运行交互、步态、转身与模型测试
.\build.ps1 -QA

# 从三视图重建模型并运行测试，另需 Python 3.10 或更新版本
.\Rebuild.ps1 -QA
```

想改动作、替换画稿或重新渲染演示，请看[开发指南](docs/development.md)和[画稿说明](app/画稿说明.txt)。

<details>
<summary>核对 5.2 版下载文件</summary>

在 PowerShell 中用 `Get-FileHash .\Frostwing-5.2-Windows.zip -Algorithm SHA256` 核对压缩包。下方第二项适用于包内的原版程序，自行编译的文件可能不同。也可以在[仓库下载目录](downloads/Frostwing-5.2-Windows.zip)获取相同的压缩包。

| 文件 | SHA-256 |
| --- | --- |
| `Frostwing-5.2-Windows.zip` | `8116E6653560844CD47E7ABF2A34CBBA4E279025004E7AB6034D823CAF8296F2` |
| `白龙助手.exe` | `6D4817F03CBF3E0BB9914E92D3B1DBC1ECC34885DA1BB81DC41BBBB549FC04CE` |

</details>

## 画稿与第三方代码

本项目为非官方个人桌宠，角色基于所提供的[白龙三视图](art/Views.png)制作。以下 MIT 许可只适用于对应的第三方代码。本仓库未为其余代码或画稿指定统一许可，公开分发或商用前请先确认相关权限。

- MOC3 封装采用 [live2d-autorig-claude](https://github.com/henceketh/live2d-autorig-claude/tree/9c21423559cd4dafebf4c4304f1b2dacdd9f7d31) 的 moc3 模块，见 [MIT 许可](rig/moc3/LICENSE)。
- 越界变形插值参考 [Mochi2D v0.24.1](https://github.com/waifucave/Mochi2D/tree/c9076b1e1454332750061774a80dccf999231264) 的 `warp-map.ts`，并用该版本独立验证模型，见 [MIT 许可](docs/licenses/LICENSE-Mochi2D.txt)。
