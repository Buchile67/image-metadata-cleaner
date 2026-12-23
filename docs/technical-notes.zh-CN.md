# 技术细节 / Technical notes

[返回中文首页](../README.zh-CN.md) · [English README](../README.md)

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

- 工具保留编码像素的宽高和格式；通常不重新编码，但清除受支持的 NovelAI 透明通道隐写需要重新编码 PNG。显示方向、打印 DPI 和颜色管理是独立属性。依赖 EXIF 方向的 WebP、PNG 等可能改变显示方向。JPEG 和 TIFF 会尽量保留方向。
- 保留的 ICC 配置、专有数据、嵌套容器、压缩码流内注释或水印仍可能携带信息。文件名、可见文字和其他未支持的隐写内容不处理。清理后文件大小可能不变。需要严格匿名时请另行复查。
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

## NovelAI 透明通道

对不超过 6400 万像素的非交错 8 位 RGBA 静态 PNG，检查透明通道的 `stealth_pngcomp` 和 `stealth_pnginfo`。命中后将标记、长度和载荷范围内的透明度最低位置为 1，每个受影响的值最多增加 1。此时需要重编码，文件可能变大。超过上限的这类图会报错。未命中时保留原压缩数据。此检查不涵盖 RGB 隐写或其他自定义方案。
