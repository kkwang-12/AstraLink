# AstraLink 一个多vpn调度小工具

**多节点管理，自动择优切换。**

[下载 Windows x64 版](https://github.com/kkwang-12/Astra-Line-Assistant/releases/latest/download/Astra-Windows-x64.zip)　·　[安装与使用](#安装与使用)　·　[发行说明](https://github.com/kkwang-12/Astra-Line-Assistant/releases/latest)

![一键测速，自动选优。Astra 主窗口展示当前连接和多客户端线路列表。](docs/overview.png)

## 适合谁

适合有多个代理节点、想随网络变化自动切换的人。

**逐个测速**　Astra 可在兼容的 Clash Verge Rev 日本节点组内逐个检测，自动切换到更优节点。

**跨客户端选优**　在一个窗口比较多条线路的响应时间和成功率。点「一键选优」，立即重新检测，选出综合表现最好的可用线路。

**自动切换**　Astra 通常每两分钟复测一次。当前线路持续失效，或另一条线路持续领先时，自动切换并复测。

你需要自备客户端和线路。其他客户端自行管理组内节点。

![线路不稳，自动切换。在线路列表下方开启「自动优选」。](docs/auto-switch.png)

## 安装与使用

1. **解压即用。** [下载压缩包](https://github.com/kkwang-12/Astra-Line-Assistant/releases/latest/download/Astra-Windows-x64.zip)，全部解压，双击 `Astra.exe`。适用于 Windows 10 22H2 和 Windows 11 x64。
2. **添加客户端。** 打开常用的代理客户端，在 Astra 点「＋ 添加」。选择程序，填入 HTTP 或混合端口。看到 `127.0.0.1:7890`，就填 `7890`。每个客户端用不同的端口。
3. **一键选优。** 看到「已连接」和「使用中」，就知道选中了哪条线路。

> **只想测速？** 「自动优选」默认开启，可能会更改 Windows 系统代理。先关掉它，添加客户端后再点「重新测速」。

## 只开今天要用的

点开客户端，查看最近 12 轮测速。轻点柱状图，切换到最近 30 轮。

![Clash Verge 详情页显示最近 12 轮的测试结果、成功率和响应中位数。](docs/history.png)

| 想做什么 | 怎么做 |
| --- | --- |
| 指定一条线路 | 点这一行的「切换」。想一直用它，先关闭「自动优选」。 |
| 今天不用 | 点「停用」。Astra 会尝试退出对应程序，保留配置和历史。下次点「启用」即可。 |
| 以后都不用 | 点「删除」并确认。只移除 Astra 中的配置和记录，保留原程序。 |
| 在后台运行 | 点窗口右上角的 ×，选「收到托盘」。要完全退出，右键托盘图标，选「退出监测，保留代理」。 |

停用或删除当前线路前，Astra 会先尝试切到备用线路。没有可用备选时，会保留当前连接。

## 常见问题

<details>
<summary>找不到客户端，或端口不匹配？</summary>

先启动客户端，再点「＋ 添加」。也可以点「选择程序」，手动选取 `.exe`。仅开启 TUN 或 SOCKS 时，还需启用 HTTP 或混合端口。

如果端口由独立程序监听，展开「代理核心」，选取对应文件，例如 `verge-mihomo.exe`。只添加信任的程序，Astra 会尝试启动已启用的客户端。停用时，若正常退出失败，它会尝试结束已确认归属的程序和专属代理核心。

</details>

<details>
<summary>为什么显示「其他代理」？</summary>

Windows 正在使用自动配置脚本（PAC）或未加入 Astra 的代理地址。Astra 会保留原设置，仅测速。请核对系统代理地址，尽量只让一个程序管理系统代理。只有跟随系统代理的应用才会随之切换。

</details>

<details>
<summary>节点延迟和响应中位数有什么区别？</summary>

图中的 **74 ms** 是单个节点的延迟，**177 ms** 是通过客户端访问检测网址的响应中位数。比较线路时，先看请求是否成功，再看耗时。

![当前连接特写。节点延迟 74 ms，响应中位数 177 ms，成功率 100%。](docs/connection.png)

每轮至少通过 2 项检测才有资格入选。Astra 结合本轮表现、最近最多 30 轮的成功率和响应中位数评分。正常情况下约每两分钟复测一次。切换后复测失败，会尝试恢复原设置。[查看选优规则](Engine.cs)

</details>

<details>
<summary>「日本优先」适用于哪些客户端？</summary>

Astra 识别到 Clash Verge Rev、对应的本地控制管道和包含日本节点的选择组时，可以逐节点检测并切换。其他客户端自行管理节点。

</details>

<details>
<summary>启动时提示缺少组件？</summary>

请检查 .NET Framework 4.8 或更高版本、Windows 自带的 `curl.exe` 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。若 WebView2 初始化失败，请安装或修复 Evergreen Runtime x64。

</details>

<details>
<summary>测速会访问哪些网站？数据存在哪里？</summary>

Astra 通过各客户端访问 `www.gstatic.com`、`www.google.com` 和 `cp.cloudflare.com` 的 `/generate_204`，并直连 `www.baidu.com` 检查基础网络。

配置、程序路径、测速历史、节点信息和日志保存在 `%LOCALAPPDATA%\AstraLineAssistant`。提交问题前，请遮住私人路径、节点名称和订阅信息。

</details>

<details>
<summary>从源码构建</summary>

在 Windows x64 上使用 Git 和 PowerShell 7。首次构建会下载 WebView2 SDK 并校验 SHA-256。

```powershell
git clone https://github.com/kkwang-12/Astra-Line-Assistant.git
Set-Location Astra-Line-Assistant
.\build.ps1
.\dist\Astra.exe
```

用 `/preview` 预览示例数据，或运行离线检查。

```powershell
Start-Process .\dist\Astra.exe -ArgumentList '/verify' -Wait
Get-Content .\check.txt
```

</details>

---

[反馈问题](https://github.com/kkwang-12/Astra-Line-Assistant/issues)　·　[MIT 许可证](LICENSE)

Astra 是独立个人项目。MIT 许可证适用于项目代码。应用图标及第三方标识归各自权利人所有。WebView2 许可和声明随压缩包提供。
