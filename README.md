# OpenClass Server

**教师用的独立课堂服务器。** 如果课件已经在 OpenClass Studio 里做好并导出了 HTML，上课时只需把课件和一个 EXE 带到教师电脑上。学生用浏览器加入课堂，无须安装软件。纯离线放映无需启动服务器。

## 下载 Windows 64 位单文件版

[国内下载 EXE（CNB）](https://cnb.cool/Haigetsuwang/OpenClass-Server/-/releases/download/v0.9.0-dev.3/OpenClass-Server-0.9.0-dev.3-win-x64.exe) · [GitHub 下载 EXE](https://github.com/Wolf-Moon/OpenClass-Server/releases/download/v0.9.0-dev.3/OpenClass-Server-0.9.0-dev.3-win-x64.exe)

首次公开预览版 **0.9.0-dev.3**，配套 [OpenClass Studio](https://github.com/Wolf-Moon/OpenClass-Studio) 同版本。只下载以 `.exe` 结尾的文件即可，源码包、校验文件和模型配置示例都不是运行必需品。若使用课件文件夹导出，请把配套素材文件夹一起带走。

## 第一次开课

1. 让教师电脑与学生设备接入彼此可访问的网络。在教师电脑双击 EXE，首次运行会将内置运行环境释放到本机用户目录。管理页会在浏览器中打开，服务窗口请保持运行。
2. 在管理页点 **复制教师连接码**。如果没有自动打开页面，点服务器窗口的 **打开管理页**。
3. 在**同一台教师电脑**上用浏览器打开导出的 HTML 课件。打开 **联网课堂**，粘贴教师连接码，点 **连接本机课堂服务**，再点 **开启课堂**。
4. 展示学生二维码。学生扫码后填写名称加入，或打开学生入口，填写课堂码和名称。教师连接码只用于本机配对，请勿发给学生。
5. 在课件中进入相应活动，按组件提示开始投票、收集作品、展示便签或投射网页。学生看到的任务取决于课件内容。
6. 下课前先导出需要留存的作品与统计。普通课堂的会话数据是临时的。停止、重启服务或关闭服务器窗口会断开连接，关闭浏览器管理页不会停止服务。

## 常见问题

- **只启动服务器，为什么没有二维码？** 在课件里完成连接并开启课堂后才会显示。已经通过 Studio 便携包启动课堂服务的老师，无需再开第二份。
- **学生扫不到或打不开？** 确认教师电脑选用了学生能访问的网卡地址，学生没有使用隔离的访客网络。先用一台学生设备试连。
- **是否一定要联网到校外？** 本地课堂通信使用局域网。外部网站、在线模型等仍需访问相应服务。
- **需要 HTTPS？** 默认使用 HTTP。若活动需要 HTTPS，请在开课前勾选“使用 HTTPS”，核对与访问地址相符的证书和私钥，点“启动 / 重启”。同目录下匹配的文件可自动识别。学生设备需信任相应证书。发布包不提供私人证书或密钥。
- **支持 Scratch 吗？** 本版与 Studio 公开预览版一致，不提供 Scratch、TurboWarp 离线工作台及其联网创作环境。依赖这些环境的课件请继续使用相应完整版。

## 可选的 AI 配置

不使用模型时跳过此节。将 [配置模板](.env.example) 下载或复制到 EXE 同目录，改名为 `.env`，用 UTF-8 保存并重启服务。Windows 请显示文件扩展名，避免实际名称是 `.env.txt`。

可分别设置教师模型和学生小组的文本、看图、文字识别、语音识别与语音合成服务。学生默认授权留空，按活动需要在管理页开放。模板不含密钥。自己填写的 `.env` 含明文配置，请留在教师端，不要随课件分享。管理页临时更改不会写回模板。

## 开发与构建

本仓库独立于编辑器。发布构建使用 Windows x64、Node.js 22.16.0、npm 和系统 .NET Framework 4.x 的 64 位 C# 编译器。仓库中包含该 Node 版本的许可文件。若切换构建版本，须同时提供匹配的许可文件。

```sh
npm ci
npm test
npm run package:win
```

生成的单文件 EXE 和校验文件在 `outputs/OpenClass-Server-0.9.0-dev.3-win-x64/`。也可用 `npm start` 在终端启动服务，再在本机浏览器打开终端显示的管理地址。该地址包含本次管理凭据，请勿公开。

## 反馈与许可

通过 [CNB ISSUE](https://cnb.cool/Haigetsuwang/OpenClass-Server/-/issues) 或 [GitHub Issues](https://github.com/Wolf-Moon/OpenClass-Server/issues) 反馈版本、操作步骤和现象。请隐去学生信息、连接码、管理地址和模型密钥。暂不接收代码合并请求。

© 2026 Tuckson_Moon。非商业教学和个人非商业使用免费，允许保留署名、许可及修改说明后非商业修改与分享，暂不开放商业授权。详见 [许可全文](LICENSE.md)。Node.js、二维码生成库及其他第三方依赖按各自许可提供。启动后可在本机 `%LOCALAPPDATA%\OCServer` 对应版本目录查看 `licenses`、`electron/vendor` 与 `node_modules` 内的第三方声明。
