![MarkDown Viewer](https://img.shields.io/badge/MarkDown%20Viewer-Markdown%20Preview-blue?style=for-the-badge&logo=unity)

MarkDown Viewer - Markdown Preview for Unity
===

[![Unity](https://img.shields.io/badge/Unity-2020.3+-black.svg)](https://unity3d.com/pt/get-unity/download/archive)
[![MIT License](https://img.shields.io/badge/License-MIT-green.svg)](https://choosealicense.com/licenses/mit/)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-blueviolet)](https://makeapullrequest.com)

A lightweight Unity Editor window for browsing and visualizing Markdown (`.md`) files directly inside the Unity Editor. No external dependencies.

## ✨ Features

- 📂 **Folder Reference** - Drag & drop a project folder to scan for `.md` files recursively
- 🔍 **Searchable File Selector** - Dropdown with real-time search, showing file name + path
- 📄 **Markdown Rendering** - Full IMGUI-based renderer supporting:
  - Headers (H1–H6) with underlines
  - **Bold**, *italic*, ~~strikethrough~~, `inline code`
  - Fenced code blocks (monospace font, dark background)
  - Unordered and ordered lists
  - Blockquotes with left border
  - Tables with header highlighting and alternating row colors
  - Horizontal rules
  - Clickable hyperlinks (opens in browser)
- 💾 **Session Persistence** - Remembers selected folder and file between Editor sessions
- ⌨️ **Keyboard Navigation** - Arrow keys + Enter to select files, Escape to close popup

## 📦 Installation

### Via Git URL (Package Manager)

1. Open Package Manager in Unity (`Window > Package Manager`)
2. Click the `+` button and select `Add package from git URL...`
3. Enter the following URL:

```bash
https://github.com/xavierarpa/MarkDownViewer.git
```

### Manual Installation

1. Download or clone the repository
2. Copy the `MarkDownViewer` folder into your project's `Assets/Plugins/` folder

## 🚀 Usage

1. Open the viewer from the menu: **Window > Markdown Viewer**
2. Drag a folder from your Project window into the **Folder** field
3. Click the dropdown to browse and search available `.md` files
4. Select a file to preview it

## 📜 License

[MIT](LICENSE) © Xavier Arpa
