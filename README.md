# ⚡ OmniLink (Alpha)

> Fast, secure, and minimalist desktop FTP/SFTP client for Windows 11, designed with a focus on clean Fluent Design and maximum fluidity.

Part of the **[strakos.dev](https://strakos.dev) tool ecosystem (R&D Lab section)**.

---

## ⚠️ Project Status: ALPHA (Work in Progress)
This project is currently in early development (Alpha version). Basic features like folder browsing, deleting, and basic file copying are functional; however, the application is still actively being tuned. Some edge cases might not be fully handled yet (e.g., connection drops during large file transfers). 

**Please note that you use this software at your own risk.**

## ✨ Key Features
* **Lightning-fast UX:** Strict asynchrony – all network operations run in the background, the user interface never freezes.
* **Native Windows 11 Look & Feel:** Built on WinUI 3. It features Mica effects, modern fluid animations, and feels like a natural part of the operating system.
* **Zero-Friction Node Management:** Quick switching and editing of FTP accesses (Omni Nodes) without complex wizards.
* **Security:** All saved server passwords are encrypted locally using Windows DPAPI.

## 🗺️ Roadmap
The application will continue to evolve. Here is a list of planned features:
- [ ] Transfer Queue and visual Progress Bar for ongoing file operations.
- [ ] English localization (UI translation).
- [ ] Full Drag & Drop support for transferring files directly from/to Windows Explorer.
- [ ] Advanced SFTP options (SSH key support).

## 🛠️ Tech Stack & Credits
The application is written in **C# (.NET 8+)** and uses the **WinUI 3 (Windows App SDK)** framework.

The heart of the network communication is this excellent open-source library:
* **[FluentFTP](https://github.com/robinrodricks/FluentFTP)** - A powerful and robust FTP/FTPS client for .NET.

## 📄 License and Liability (MIT License)
This project is released under the **MIT License**.

The software is provided "as is", without warranty of any kind, express or implied. The author assumes no liability for any data loss, system damage, loss of profit, or other damages arising from the use of this software. We recommend the utmost caution before using it on critical production data.

*Made by [strakos.dev](https://strakos.dev)*