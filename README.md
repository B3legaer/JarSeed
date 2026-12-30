# JarSeed · 小壶识种

Windows 桌面工具。识别《艾尔登法环 黑夜君临》小壶新池暗淡情景原石十连的结果截图，通过 CUDA 搜索对应的进程种子。仅处理本地文件，不抓包、不读取游戏进程，也不修改游戏或 Omnitreign 的设置。

## 使用

1. 解压后保持同目录的 `JarSeed.exe` 和 `JarGPU.exe` 在一起，双击 JarSeed.exe。
2. 选中十连结果中的每一颗，从左到右分别截图。将十张图片一起拖入窗口，检查顺序、颜色、形状、大小和蓝色负面数。
3. 先搜索前 4096 个游标。仅当出现唯一结果时复制种子，之后另行校准。更详细的操作见 [使用说明](使用说明.txt)。

当前二进制针对 Windows x64、.NET Framework 4.8 和 NVIDIA RTX 5080（sm_120，CUDA 13 兼容驱动）。截图识别以 16:9 默认界面为基准。搜索会占用 GPU；换进程、识别错误、游标范围过小或版本变化均可能影响结果。

## 从源码构建

在仓库根目录的 Windows 命令提示符中运行：

    src\ui.cmd
    src\build.cmd

- 界面：C# WinForms，使用系统 .NET Framework 编译器，嵌入 src/icons.bin。
- 计算：CUDA Toolkit 13.0 和 Visual Studio 2022 Build Tools（C++ x64）。其他开发环境请调整 build.cmd 中的 vcvars64.bat 路径和 GPU 架构参数。
- 已包含图标特征数据，正常构建不需要 Python。若需重新生成，请安装 Pillow，运行 python src/features.py "你的 Omnitreign 安装目录"。

## 来源与范围

独立工具，非官方项目。图标特征由本地 [Omnitreign](https://github.com/Smiunion/Omnitreign) 0.97.4.1 的遗物图标提取；抽取分支依据该版本数据。相关游戏及第三方资源权利归原权利人所有。本仓库不包含原版程序、原始图标、个人截图或对局记录。
