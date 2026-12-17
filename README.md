# AstraLink

 **嘿 Astra，**

**我实在受不了三个梯子打架，去写了个助手调度它们 ！！！！**


封装订阅拿不到链接，跨客户端自动选优只能靠它。多节点管理，自动择优切换

[下载 Windows x64 版](https://github.com/kkwang-12/AstraLink/releases/latest/download/Astra-Windows-x64.zip)　·　[快速开始](#快速开始)　·　[发行说明](https://github.com/kkwang-12/AstraLink/releases/latest)

![AstraLink 主窗口，显示当前连接和不同客户端的测速结果](docs/overview.png)

## 怎么选线，什么时候切换？

**一键选优**　点击后，AstraLink 会重新检测已启用的线路，结合本轮结果、近期成功率和响应时间，选出一条可用线路。延迟最低的那条，未必最稳。

**自动优选**　开启后，AstraLink 通常每两分钟复测一次。日常使用时，偶尔一次延迟升高不会触发换线。只有当前线路连续检测不通过，或同一条备用线路连续多轮明显领先，才会尝试切换。

每次切换后，AstraLink 都会再测一次。如果新线路未通过检测，它会尝试恢复原来的代理设置。

![自动优选开关位于线路列表下方](docs/auto-switch.png)

## 快速开始

适用于 Windows 10 22H2 和 Windows 11 的 x64 版本。请先准备好自己的代理客户端和线路。

> **只想测速？** 「自动优选」默认开启，可能会更改 Windows 系统代理。请在添加客户端前关闭它，添加后点「重新测速」即可。

1. **打开 AstraLink**　[下载压缩包](https://github.com/kkwang-12/AstraLink/releases/latest/download/Astra-Windows-x64.zip)，完整解压后双击 `Astra.exe`。
2. **添加客户端**　启动代理客户端，在 AstraLink 里点「＋ 添加」，选择程序并填写 HTTP 或混合端口。例如，地址是 `127.0.0.1:7890`，就填 `7890`。不同客户端要用不同的端口。
3. **选一条线路**　点「一键选优」。窗口顶部显示「已连接」后，列表里标有「使用中」的就是当前线路。

默认情况下，AstraLink 比较的是不同客户端的线路。使用 Clash Verge Rev 时，如果能识别本地控制管道和包含日本节点的选择组，还可以逐个检测并切换日本节点。其他客户端的组内节点仍由客户端自己管理。

## 查看测速记录

点开一条线路，可以看到最近 12 轮检测结果。点击柱状图，切换到最近 30 轮。

![线路详情中的响应中位数、成功率和最近 12 轮检测结果](docs/history.png)

## 手动管理线路

| 想做什么 | 怎么做 |
| --- | --- |
| 固定使用一条线路 | 关闭「自动优选」，再点目标线路的「切换」。 |
| 暂时不用某个客户端 | 点「停用」。AstraLink 会尝试退出该客户端，保留配置和历史。需要时再点「启用」。 |
| 移除客户端 | 点「删除」并确认。只删除 AstraLink 里的配置和记录，原程序会保留。 |
| 在后台运行 | 点窗口右上角的 ×，选择「收到托盘」。 |
| 退出并保留当前代理 | 右键托盘图标，选择「退出监测，保留代理」。 |

停用或删除当前线路前，AstraLink 会先尝试切到备用线路。如果没有可用的备选，会保留当前连接。

## 常见问题

<details>
<summary>找不到客户端，或端口不匹配？</summary>

先启动客户端，再点「＋ 添加」。也可以点「选择程序」，手动选取 `.exe`。仅开启 TUN 或 SOCKS 时，还需启用 HTTP 或混合端口。

如果端口由独立程序监听，展开「代理核心」，选取对应文件，例如 `verge-mihomo.exe`。只添加信任的程序，AstraLink 会尝试启动已启用的客户端。停用时，若正常退出失败，它会尝试结束已确认归属的程序和专属代理核心。

</details>

<details>
<summary>为什么显示「其他代理」？</summary>

Windows 正在使用自动配置脚本（PAC）或未加入 AstraLink 的代理地址。AstraLink 会保留原设置，仅测速。请核对系统代理地址，尽量只让一个程序管理系统代理。只有跟随系统代理的应用才会随之切换。

</details>

<details>
<summary>节点延迟和响应中位数有什么区别？</summary>

图中的 **74 ms** 是单个节点的延迟，**177 ms** 是通过客户端访问检测网址的响应中位数。比较线路时，先看请求是否成功，再看耗时。

![当前连接特写。节点延迟 74 ms，响应中位数 177 ms，成功率 100%。](docs/connection.png)

每轮至少通过 2 项检测才有资格入选。AstraLink 综合本轮通过数、最近最多 30 轮的成功率和本轮响应中位数评分。[查看选优规则](Engine.cs)

</details>

<details>
<summary>启动时提示缺少组件？</summary>

请检查 .NET Framework 4.8 或更高版本、Windows 自带的 `curl.exe` 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。若 WebView2 初始化失败，请安装或修复 Evergreen Runtime x64。

</details>

<details>
<summary>测速会访问哪些网站？数据存在哪里？</summary>

AstraLink 通过各客户端访问 `www.gstatic.com`、`www.google.com` 和 `cp.cloudflare.com` 的 `/generate_204`，并直连 `www.baidu.com` 检查基础网络。

配置、程序路径、测速历史、节点信息和日志保存在 `%LOCALAPPDATA%\AstraLineAssistant`。提交问题前，请遮住私人路径、节点名称和订阅信息。

</details>

<details>
<summary>从源码构建</summary>

在 Windows x64 上使用 Git 和 PowerShell 7。首次构建会下载 WebView2 SDK 并校验 SHA-256。

```powershell
git clone https://github.com/kkwang-12/AstraLink.git
Set-Location AstraLink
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

[反馈问题](https://github.com/kkwang-12/AstraLink/issues)　·　[MIT 许可证](LICENSE)

AstraLink 是独立个人项目。MIT 许可证适用于项目代码。应用图标及第三方标识归各自权利人所有。WebView2 许可和声明随压缩包提供。
