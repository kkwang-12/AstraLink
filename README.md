![Astra 线路助手，Windows 多客户端测速和自动切换工具](docs/hero.png)

# Astra 线路助手

**[下载 Windows x64 版](https://github.com/kkwang-12/Astra-Line-Assistant/releases/latest/download/Astra-Windows-x64.zip)**　·　[发行说明与校验值](https://github.com/kkwang-12/Astra-Line-Assistant/releases/latest)　·　[反馈问题](https://github.com/kkwang-12/Astra-Line-Assistant/issues)

电脑里装了几个代理客户端，突然变慢时，怎么知道该切到哪一个？

打开 Astra，点 **一键选优**。它会比较已启用的线路，结合这轮的成功次数、最近的稳定性和响应时间，选出一条线路，切换 Windows 系统代理，再测一次确认连接。

你需要自备客户端和线路。**只用一个客户端也可以测速**，有两条以上可用线路时就能自动切换。图中显示的是一次使用场景，首次启动时列表为空。

## 三步上手

1. **打开软件**　下载上方 ZIP，解压后双击 `Astra.exe`。先启动你常用的代理客户端，在设置中找到 **HTTP 端口** 或 **混合端口（Mixed Port）**。
2. **添加客户端**　在「线路列表」旁点 **＋ 添加**。选中识别到的程序，或点「选择程序」找到它的 `.exe`。如果客户端显示 `127.0.0.1:7890`，端口就填 `7890`。每个客户端需要独立端口。
3. **选择线路**　点「重新测速」看结果，点「一键选优」让 Astra 帮你选，或直接点某行的「切换」。

默认开启自动优选。Astra 会尝试启动已启用的客户端，并可修改当前用户的 Windows 系统代理。只想看测速结果时，先关闭「自动优选」再添加。建议只让一个程序管理系统代理，以免互相覆盖。

![添加客户端、查看测速记录和停用线路](docs/clients.png)

## 哪些数字值得看？

| 指标 | 怎么看 |
| --- | --- |
| 本轮通过 | 每轮请求三个检测地址，至少两个成功才有资格入选。 |
| 成功率 | 最近最多 30 轮中成功请求的占比。点开详情里的小柱条，可切换 12 轮和 30 轮。 |
| 响应中位数 | 本轮成功请求耗时的中间值，越低越快，单位是毫秒。 |
| 节点延迟 | 部分 Clash Verge Rev 配置可提供单节点检测结果。它和整条线路的响应时间分开显示。 |

正常情况下约每两分钟复测一次。开启自动优选后，如果当前线路连续两轮不达标，且距上次切换至少 45 秒，Astra 会尝试切到备用线路。切换后复核失败时，会尝试恢复原线路。使用 Windows 系统代理的应用会跟随切换。

「日本优先」适用于识别到 Clash Verge Rev、相应本地控制管道和日本节点选择组的情况。选优可能切换该组中的节点。通用客户端自行管理节点。

## 想暂时少开一个客户端？

- **停用** 会保留配置和历史，停止测速，并请求退出对应客户端。如果仍挂在后台，Astra 会尝试结束已确认归属的客户端和专属代理核心。需要时点「启用」即可重新加入。
- **删除** 需再点一次确认，会移除 Astra 中的配置和成功率记录。客户端仍安装在电脑上。
- **停用或删除当前线路** 时，Astra 会先尝试切到可用的备用线路。如果没有可用替代，会保留当前连接。想主动断开最后一条线路，请先关闭「系统代理」。
- **完全退出** 请右键托盘图标，点「退出监测，保留代理」。要同时关闭系统代理，请先在主窗口关闭对应开关。

## 兼容性和常见问题

面向 Windows 10 22H2 / Windows 11 x64。需要 .NET Framework 4.8 或更高版本、Windows 自带的 `curl.exe` 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。毛玻璃效果取决于系统版本和透明效果设置。

**搜不到客户端？** 先启动客户端再点「添加」，或手动选择程序。若只开启了 TUN 或纯 SOCKS，需要在客户端中另外启用 HTTP 或混合端口。

**端口归属不匹配？** 有些客户端把代理交给独立的核心程序。展开「代理核心」，选择实际监听端口的程序，例如 `verge-mihomo.exe`。若端口冲突，请先在客户端中修改。

**显示「其他代理」？** 检测到 PAC 或未纳入管理的代理地址时，Astra 会保留已有设置。请先确认当前由哪个程序管理系统代理。

**提示 WebView2 初始化失败？** 安装或修复上方链接里的 WebView2 运行时，然后重新打开 Astra。

## 网络与本地数据

测速通过各客户端访问 `www.gstatic.com`、`www.google.com` 和 `cp.cloudflare.com` 的 `/generate_204`，并直连 `www.baidu.com` 辅助判断基础网络是否可用。检测地址受限时，结果会受影响。

配置、客户端路径、测速历史、节点信息和本地日志位于 `%LOCALAPPDATA%\AstraLineAssistant`。提交问题时，请遮住私人路径、节点名称和订阅信息。

## 从源码构建

用 PowerShell 7 在 Windows x64 项目根目录运行以下命令。首次构建会从 NuGet 下载固定版本的 WebView2 SDK 并校验 SHA-256。

```powershell
.\build.ps1
.\dist\Astra.exe
```

以下命令用于预览示例数据和运行离线检查。

```powershell
Start-Process .\dist\Astra.exe -ArgumentList '/preview'
Start-Process .\dist\Astra.exe -ArgumentList '/verify' -Wait
Get-Content .\check.txt
```

`/render` 会输出界面截图和 `report.txt`，建议从空目录运行。发布包在 Windows x64 的干净目录中完成了源码构建、单文件加载、回环端口归属检查和模拟切换测试。实际线路表现取决于客户端和网络环境。

## 许可

项目代码采用 [MIT 许可证](LICENSE)。WebView2 许可和声明随 Windows 压缩包提供。应用图标及第三方标识的权利归各自权利人所有。Astra 是独立个人项目。
