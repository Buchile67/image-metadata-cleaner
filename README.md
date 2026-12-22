# Image Metadata Cleaner (ImageCleaner)

**A lightweight, offline Windows tool for batch-cleaning image metadata without re-encoding pixels.** Remove common ComfyUI prompt/workflow text and photo metadata, while saving a separate copy beside the original.

Windows 10/11 · .NET Framework 4.8 · No runtime Python or ComfyUI dependency

Windows 批量图片元数据清理工具。按文件头识别格式，直接处理容器和数据块，不解码重存图片。适合分享 ComfyUI 出图前删除提示词、工作流，以及清理照片中的常见定位、设备和作者信息。

[Pixiv 主页](https://www.pixiv.net/en/users/118035672) · [GitHub 主页](https://github.com/Buchile67)

## 快速开始

1. 下载或克隆本仓库，运行 `build.cmd`，再打开 `dist\ImageCleaner.exe`。已有便携 EXE 的用户直接双击即可。
2. 选择多张图片、选择文件夹，或将图片和文件夹拖到窗口或 EXE 图标。
3. 查看处理结果。每个原目录下会生成 `Cleaned` 子目录，文件名和扩展名保持原样。

例如，处理 `D:\Art\sample.png` 会得到 `D:\Art\Cleaned\sample.png`。原文件保持不变。请分享副本。

- 文件夹只扫描当前层。重复输入会去重，已有同名副本会跳过。如果原图改过，请先移走旧副本。
- 即使原图没有待删除字段，也会输出副本。扩展名错误时按真实格式处理，不自动改名。
- 单文件上限为 512 MiB。程序逐个读入内存，使用临时文件写完后再改名。图片处理完全离线。仅在点击窗口底部的主页链接时调用默认浏览器。
- 使用 Windows 10/11 和 .NET Framework 4.8，通常系统已自带。单个 EXE 即可运行，无需 Python、ComfyUI 或额外图像编解码器。

## 实测：清理前后对比 / Before & after

以下为一张真实 ComfyUI PNG 的匿名化检测结果。展示清理后的同像素副本、字段类型、数据量与校验结论；不公开原始文件名、提示词或工作流内容。

<p align="center"><img src="docs/example.png" width="320" alt="Example image, with metadata removed" /></p>
<p align="center">样例画面 / Example image (cleaned, pixel-identical)</p>

![Before and after: 80,887 bytes of PNG text chunks removed; pixels and compressed image data unchanged](docs/metadata-comparison.svg)

| 检查项 / Metric | 清理前 / Before | 清理后 / After |
| --- | ---: | ---: |
| 图像尺寸 / Dimensions | 1536 × 1744 | 1536 × 1744 |
| `prompt` 文本块（含块开销） | 9,472 B | 0 B |
| `workflow` 文本块（含块开销） | 71,415 B | 0 B |
| 文本块数 / Text chunks | 2 | 0 |
| 文件大小 / File size | 2,627,849 B | 2,546,962 B |
| 解码 RGBA 像素 SHA-256 | 相同 | 相同 |
| 压缩 IDAT 数据 SHA-256 | 相同 | 相同 |

本次清理共删除 80,887 字节（约 79.0 KiB，文件缩小 3.08%），两个文本块全部移除；39 个 IDAT 数据块保持原样。以上是该样例的实测结果，不代表每种图片都会缩小相同比例。

## 格式和边界

| 格式 | 处理内容 | 本地验证 |
| --- | --- | --- |
| PNG、APNG | 清理 tEXt、zTXt、iTXt、eXIf 等，保留透明度、色彩和动画块，检查 CRC | ComfyUI 原图、改错扩展名、动画 |
| JPEG、JPG、JFIF | 移除注释、EXIF、XMP、IPTC 等，必要时重建仅含方向的 EXIF，保留 ICC、JFIF 显示参数和 Adobe 标记 | 无扩展名渐进式 JPEG、方向标签 |
| GIF | 移除注释和非常用应用扩展，保留画面控制和常见循环扩展 | 多帧动画 |
| WebP | 删除 EXIF、XMP 并更新 RIFF 长度及标志位 | 静态和动画 |
| TIFF、TIF | 经典 TIFF 按显示字段白名单重建目录，复制原始条带或瓦片，清零其他区域 | 多页 LZW |
| AVIF | 静态图删除 EXIF、MIME 等描述项及其数据，保持媒体偏移 | 静态图，含重叠元数据 |
| HEIF、HEIC | 与 AVIF 共用静态图解析器，仅支持部分布局 | 实验性，尚未用真实 HEIC 验证 |
| BMP | 清空保留字段和文件声明长度以外的尾部，保留像素和配置 | 普通 BMP |
| ICO | 清理内嵌 PNG 并更新目录，普通 DIB 图层原样保留 | 多尺寸 PNG 图标 |
| JPEG 2000（JP2） | 删除顶层 XML、UUID 等描述框 | 带 XML 样本 |
| JPEG XL（JXL） | 处理盒装文件的顶层 EXIF、XML 及相应压缩框 | 实验性，尚未用真实 JXL 验证 |

### 使用前须知

- 工具保留编码像素的宽高和格式，不转码。显示方向、打印 DPI 和颜色管理是独立属性。依赖 EXIF 方向的 WebP、PNG 等可能改变显示方向。JPEG 和 TIFF 会尽量保留方向。
- 保留的 ICC 配置、专有数据、嵌套容器、压缩码流内注释或水印仍可能携带信息。文件名、可见文字和隐写内容不处理。清理后文件大小可能不变。需要严格匿名时请另行复查。
- 不支持 SVG、PSD、相机 RAW、BigTIFF、裸 JXL 码流等。不要对 RAW 目录运行，部分 RAW 具有 TIFF 文件头。多图 JPEG、含视频轨道的 HEIF 和复杂子图布局可能报错。未识别文件会跳过。程序检查容器结构，不对每份输出做完整解码验证。
- 仅处理可信来源的图片。程序沿用原文件名，扩展名异常时请先核实格式。

## 构建和测试

在 Windows 上双击 `build.cmd`，或在项目根目录运行以下 PowerShell 命令。构建脚本使用 .NET Framework 自带的 C# 编译器，无需 NuGet。发布时将生成的 EXE 和 README 放进同一个 ZIP 即可。

```powershell
.\build.cmd
.\dist\ImageCleaner.exe --batch "D:\Art" "D:\Photos\a.jpg" | Out-Host
$LASTEXITCODE
```

批处理模式向标准输出写入 UTF-8 日志，返回失败文件计数（含路径读取错误），未提供路径时返回 2。跳过的文件不计入失败。图形界面程序在 PowerShell 中可通过管道等待完成。

自动测试可选，需要 Python 和带 AVIF、WebP、JPEG 2000 支持的 Pillow，已用 Pillow 12.3.0 验证。

```powershell
python -m pip install Pillow==12.3.0
python tests/smoke.py
# 可附加一张本地 ComfyUI PNG，测试会复制到临时目录
python tests/smoke.py "D:\Art\sample.png"
```

测试覆盖原文件完整性、输出格式、逐帧尺寸与 RGBA 像素、动画时间和循环、测试隐私字段、重复执行及截断 PNG。测试图片在临时目录生成；仓库仅包含用于上方展示的已清理样例副本，不含原始样例。

## English quick start

1. Clone or download the repository, then run `build.cmd` on Windows.
2. Open `dist\ImageCleaner.exe`, select or drag in images/folders, and review the log.
3. Use the copies in each input directory's `Cleaned` folder. Originals are never overwritten; existing copies are skipped.

Command line: `dist\ImageCleaner.exe --batch "D:\Art"`. Supports PNG/APNG, JPEG, GIF, WebP, classic TIFF, BMP, ICO, static AVIF, JP2, and limited experimental HEIF/HEIC and boxed JXL. The cleaner retains essential display data; this is not a guarantee of complete anonymization. It does not remove visible text, watermarks, steganography, or every possible proprietary/embedded field.
