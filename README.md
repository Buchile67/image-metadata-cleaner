# Image Metadata Cleaner

[![Translate to Chinese](docs/translate-zh.svg)](README.zh-CN.md)

Remove ComfyUI prompts/workflows, common photo metadata and supported NovelAI alpha-channel payloads. Ordinary cleaning preserves compressed image data; removing hidden alpha payloads requires PNG re-encoding. Runs offline on Windows 10/11.

## Quick start

1. Click **Code → Download ZIP** and extract the folder.
2. Double-click `build.cmd`, then open `dist\ImageCleaner.exe`.
3. Select or drag images/folders into the window.
4. Find the cleaned copies in the **Cleaned** folder next to the original images.

Originals are untouched. Existing cleaned copies are skipped. No Python or ComfyUI needed.

## See the result

<p align="center"><img src="docs/example.png" width="240" alt="Sample image after cleaning" /></p>

![Before and after metadata comparison](docs/metadata-comparison.svg)

Both the prompt and workflow text chunks were removed. The sample is **80,887 bytes smaller**, with identical pixels and compressed image data.

Supports PNG/APNG, JPEG, GIF, WebP, TIFF, BMP, ICO, AVIF and JP2; limited HEIF/JXL support. See [details, limitations and testing](docs/technical-notes.zh-CN.md) (Chinese).

[Pixiv](https://www.pixiv.net/en/users/118035672) · [GitHub](https://github.com/Buchile67)
