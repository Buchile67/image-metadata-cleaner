# Image Metadata Cleaner · 图片元数据清理工具

[![Translate to English](docs/translate-en.svg)](README.md)

清理 ComfyUI 提示词、工作流、常见照片元数据及受支持的 NovelAI 透明通道隐写。普通清理保留原压缩数据；清除透明通道隐写需要重新编码 PNG。支持 Windows 10/11，完全离线运行。

## 快速开始

1. 点击 **Code → Download ZIP** 下载并解压。
2. 双击 `build.cmd`，再打开 `dist\ImageCleaner.exe`。
3. 选择图片或文件夹，也可以直接拖入窗口。
4. 在原图旁的 **Cleaned** 文件夹中找到清理后的副本。

不覆盖原图，已有同名副本会跳过。无需 Python 或 ComfyUI。

## 样例展示

<p align="center"><img src="docs/example.png" width="240" alt="清理后的样例图片" /></p>

![清理前后元数据对比](docs/metadata-comparison.svg)

提示词和工作流文本块全部删除，文件减少 **80,887 字节**，像素及压缩图像数据完全一致。

支持 PNG/APNG、JPEG、GIF、WebP、TIFF、BMP、ICO、AVIF 和 JP2；HEIF/JXL 为有限支持。详见[技术细节、限制与测试](docs/technical-notes.zh-CN.md)。

[Pixiv](https://www.pixiv.net/en/users/118035672) · [GitHub](https://github.com/Buchile67)
