# 独立模型检查

日常编译和桌面测试可以直接使用随附的 cross-runtime.tsv。这组脚本仅用于使用 Mochi2D 重新生成采样基准，依赖项不随源码打包。

在当前目录准备 Node.js 20 或更新版本、esbuild 0.28.2、pngjs 7、fflate 0.8.3 以及 [Mochi2D](https://github.com/waifucave/Mochi2D) 代码，提交 c9076b1e1454332750061774a80dccf999231264。将 Mochi2D 放在本目录的同名子目录。在 PowerShell 7 执行以下命令。

```powershell
.\node_modules\.bin\esbuild.cmd Mochi2D/src/lib/node.ts --bundle --format=esm --target=node20 --platform=node --external:playwright --outfile=mochi.mjs
node .\validate5.mjs ..\..\Frostwing\Frostwing.model3.json --render
node .\reference5.mjs ..\..\Frostwing\Frostwing.model3.json | Set-Content -Encoding UTF8 ..\cross-runtime.tsv
```

检查项目包括模型结构、纹理及动作引用、JS 和 WebAssembly 两种求值方式、视线先行与全身统一朝向、120 帧每秒下的正面过渡、整圈的角速度，以及给 C# 播放器核对的关节和透明度样本。
