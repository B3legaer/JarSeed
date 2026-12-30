# JarSeed · 小壶识种

Windows 桌面工具。识别《艾尔登法环 黑夜君临》小壶新池暗淡情景原石十连的结果截图，通过 CUDA 搜索对应的进程种子。仅处理本地文件，不抓包、不读取游戏进程，也不修改游戏或 Omnitreign 的设置。

## 使用

1. 解压后保持同目录的 `JarSeed.exe` 和 `JarGPU.exe` 在一起，双击 JarSeed.exe。
2. 选中十连结果中的每一颗，从左到右分别截图。将十张图片一起拖入窗口，检查顺序、颜色、形状、大小和蓝色负面数。
3. 先搜索前 4096 个游标。仅当出现唯一结果时复制种子，之后另行校准。更详细的操作见 [使用说明](使用说明.txt)。

## v1.1.0 显卡支持

[下载 Windows x64 便携版](https://github.com/B3legaer/JarSeed/releases/download/v1.1.0/JarSeed-v1.1.0-win64.zip)。请同时更新两个 EXE。需要 .NET Framework 4.8 和兼容 CUDA 13 的 NVIDIA 驱动，不需要另装 CUDA Toolkit 或 Python。

| GeForce 系列 | 内置原生内核 | 验证情况 |
| --- | --- | --- |
| RTX 30 | sm_86 | 编译和内核检查，未真机验证 |
| RTX 40 | sm_89 | 编译和内核检查，未真机验证 |
| RTX 50 | sm_120 | RTX 5080 真机验证 |

启动时检测可用设备和内核，多卡优先选择 SM 数量最多的兼容设备。批次依 SM 数量设为 4096、8192 或 16384，与游标搜索范围无关。可运行 `JarGPU.exe --probe` 查看设备，或在仓库根目录运行 `src\test.cmd` 做短测试。不支持 CPU 回退。

截图识别以 16:9 默认界面为基准。搜索会占用 GPU；换进程、识别错误、游标范围过小或版本变化均可能影响结果。

## 从源码构建

在仓库根目录的 Windows 命令提示符中运行：

    src\ui.cmd
    src\build.cmd

- 界面：C# WinForms，使用系统 .NET Framework 编译器，嵌入 src/icons.bin。
- 计算：CUDA Toolkit 13.0 和 Visual Studio 2022 Build Tools（C++ x64）。其他开发环境请调整 build.cmd 中的 vcvars64.bat 路径和 GPU 架构参数。
- 已包含图标特征数据，正常构建不需要 Python。若需重新生成，请安装 Pillow，运行 python src/features.py "你的 Omnitreign 安装目录"。

## 来源与范围

独立工具，非官方项目。图标特征由本地 [Omnitreign](https://github.com/Smiunion/Omnitreign) 0.97.4.1 的遗物图标提取；抽取分支依据该版本数据。相关游戏及第三方资源权利归原权利人所有。本仓库不包含原版程序、原始图标、个人截图或对局记录。
