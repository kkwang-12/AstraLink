# Astra 线路助手

**Windows 多代理客户端管理工具。统一测速，一键选优，线路失效时自动切换到可用的备用线路。**

平时用 Clash Verge，偶尔切到 Firefly。网页突然打不开时，你得挨个打开客户端、测节点、切系统代理，再回浏览器刷新。用 Astra，点一次 **一键选优** 就能完成比较和切换。切过去以后，Astra 还会再测一次。

**[下载 Windows x64 免安装版](https://github.com/kkwang-12/Astra-Line-Assistant/releases/latest/download/Astra-Windows-x64.zip)**　·　[版本说明与校验值](https://github.com/kkwang-12/Astra-Line-Assistant/releases/latest)　·　[反馈问题](https://github.com/kkwang-12/Astra-Line-Assistant/issues)

[适合谁](#适合谁) · [解决的痛点](#解决的痛点) · [下载安装](#下载安装) · [第一次使用](#第一次使用) · [日常使用](#日常使用) · [选优原理](#选优原理) · [常见问题](#常见问题) · [源码构建](#源码构建)

![Astra 主窗口。三个客户端中只启用了 Clash Verge，Firefly 和二猫云已停用。](docs/hero.png)

## 适合谁

- **手头有几条备用线路的人**。开会或写代码时，想让电脑在当前线路失效时自动切到备用线路。
- **经常用手机热点的人**。从家里的 Wi-Fi 换到热点后，想快速确认哪条线路还能用。
- **只用一个客户端的人**。想看看今天是偶尔超时，还是最近十几轮都不稳定。一个客户端就能测速和看历史。

你需要自备代理客户端和可用线路。Astra 不提供节点或订阅。要在客户端之间自动切换，至少需要启用两个客户端。

## 解决的痛点

| 你遇到的麻烦 | Astra 怎么处理 |
| --- | --- |
| 两个客户端各测各的，延迟数字很难比较 | 通过各自的本地代理请求相同的三个网址，把结果放在同一张表里。 |
| 节点显示 75 ms，网页却经常超时 | 把节点延迟、请求耗时和成功率分开显示。选优时也会考虑最近的失败记录。 |
| 主力线路断了，手动切过去才发现备用也不通 | 先测备用，再切换 Windows 系统代理。切换后复测失败，会尝试恢复原设置。 |
| 装了三个客户端，今天只想开两个 | 点开第三个客户端，选 **停用**。Astra 会尝试退出它，保留配置，下次点 **启用** 就能加回来。 |

## 下载安装

1. 下载 **[Astra-Windows-x64.zip](https://github.com/kkwang-12/Astra-Line-Assistant/releases/latest/download/Astra-Windows-x64.zip)**。如果从 [Releases](https://github.com/kkwang-12/Astra-Line-Assistant/releases/latest) 页面进入，请在 **Assets** 里选这个文件。普通用户无需下载 `Source code`。
2. 右键压缩包，选择 **全部解压**，放到你打算长期保留的文件夹。
3. 双击 **`Astra.exe`**。第一次打开时，线路列表为空，这是正常的。

**运行环境**　Windows 10 22H2 或 Windows 11（x64），需要 .NET Framework 4.8 或更高版本、系统自带的 `curl.exe` 和 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。直接使用发布包无需安装开发工具。

> [!IMPORTANT]
> **自动优选默认开启**。Astra 会尝试启动已启用的客户端，并可能更改当前用户的 Windows 系统代理。只想先测速？在添加第一个客户端前，先关掉窗口底部的 **自动优选**，然后使用 **重新测速**。

## 第一次使用

### 1. 找到客户端的本地端口

先打开你平时用的客户端，确认线路能用。在它的设置里找 **HTTP 端口** 或 **混合端口（Mixed Port）**。如果看到 `127.0.0.1:7890`，需要填的就是最后的 **`7890`**。

下面用两个客户端举例。请按自己电脑上的实际值填写，每个客户端要用不同的端口。

| 客户端 | 客户端设置里显示的地址 | 在 Astra 填写的代理端口 |
| --- | --- | --- |
| Clash Verge | `127.0.0.1:7890` | `7890` |
| Firefly | `127.0.0.1:7891` | `7891` |

### 2. 添加到线路列表

点 **添加第一个客户端** 或 **线路列表 → ＋ 添加**，从下拉列表选择客户端。没找到就点 **选择程序**，选中客户端的 `.exe` 文件。核对名称和代理端口，点 **添加**。有备用客户端就重复一次。

只添加你信任的程序。如果提示端口由其他程序占用，请先看[端口排查](#常见问题)。

![添加客户端时核对程序和端口，点击已添加的线路可查看历史、停用或删除。](docs/clients.png)

### 3. 测一次，确认切换成功

点 **重新测速**，等每行出现结果。**本轮通过** 显示 `2/3` 或 `3/3` 的线路可以参与选优。

点 **一键选优**。当顶部显示 **已连接**、对应行出现 **使用中**，就能看到 Windows 正在用哪个客户端。只有跟随 Windows 系统代理的应用才会随之切换。

## 日常使用

| 我想做什么 | 在哪里操作 |
| --- | --- |
| 只测一下，自己决定用哪条 | 关闭 **自动优选**，点 **重新测速**。需要时点某一行的 **切换**。 |
| 现在就帮我选一次 | 点 **一键选优**。即使关闭了自动优选，这次手动选择仍会生效。 |
| 主力不稳定时自动换备用 | 启用主力和备用客户端，打开 **自动优选**。建议只让 Astra 管理系统代理，避免多个程序反复覆盖设置。 |
| 看最近几次是否经常掉线 | 点客户端名称，再点详情里的柱状图，在最近 12 轮和 30 轮之间切换。 |
| 今天不用某个客户端 | 点客户端名称 → **停用**。下次在同一个位置点 **启用**。 |
| 订阅到期，移除客户端 | 点客户端名称 → **删除** → **确认删除**。移除 Astra 中的配置和成功率记录，原程序仍保留在电脑上。 |
| 收到托盘或彻底退出 | 点窗口右上角 **×** → **收到托盘** 可继续监测。要退出，右键托盘图标 → **退出监测，保留代理**。 |

**停用会尝试退出对应程序。** 如果正常退出失败，Astra 会尝试结束已确认归属的客户端及专属代理核心。停用或删除正在使用的线路时，Astra 会先尝试切到可用的备用线路。没有备用时会保留当前连接。要停用最后一条正在使用的线路，请先关闭 **系统代理**。

## 选优原理

**为什么截图里同时有 75 ms 和 238 ms？** 前者是客户端测到的单个节点延迟，后者是 Astra 通过这个客户端发出请求后测到的响应中位数。比较不同客户端时，先看有几次请求成功，再看耗时。这里的测速不衡量下载带宽。

| 指标 | 含义 |
| --- | --- |
| 本轮通过 | 每轮请求三个检测地址，至少成功两次才参与选优。即使唯一一次成功只用了 50 ms，`1/3` 也不会入选。 |
| 成功率 | 最近最多 30 轮中成功请求的占比。可以用它区分偶发超时和持续不稳。 |
| 响应中位数 | 本轮成功请求耗时的中间值。例如 180、238、920 ms 的中位数是 238 ms。 |

<details>
<summary>自动优选多久检查一次？会频繁来回切换吗？</summary>

正常情况下约每两分钟复测一次。Astra 综合本轮通过次数、近期成功率和响应中位数打分。自动优选在首次检查后会区分两种情况。

- **当前线路失效**。连续两轮不达标，且距上次切换至少 45 秒，才尝试切到可用的备用线路。首次失败后会提前复测。
- **当前线路仍然可用**。同一条备用线路连续两轮领先至少 7 分，且距上次切换超过 5 分钟，才会自动换过去。

切换后会再发起三次请求。如果不足两次成功，Astra 会尝试恢复原代理。具体规则见 [Engine.cs](Engine.cs)。

</details>

## 常见问题

<details>
<summary>能用其他客户端吗？为什么搜不到我的客户端？</summary>

可以手动添加能在本机提供 HTTP 或混合代理端口的 Windows 客户端。先启动程序再点 **＋ 添加**，或直接点 **选择程序**。只有 TUN 模式或纯 SOCKS 端口时，需要先在客户端里启用 HTTP 或混合端口。

</details>

<details>
<summary>端口填对了，为什么还提示归属不匹配？</summary>

先检查两个客户端是否用了同一个端口。如果端口不同，有些客户端会让独立的代理核心负责监听。展开 **代理核心 → 选择核心程序**，选实际监听端口的文件，例如 Clash Verge Rev 的 `verge-mihomo.exe`。

</details>

<details>
<summary>为什么显示「其他代理」，一键选优也点不了？</summary>

Windows 可能正在使用自动配置脚本（PAC），或系统代理指向 Astra 未管理的地址。这时 Astra 会保留原设置，仅测速。请先确认当前由哪个程序管理代理，以及端口是否和添加的客户端一致。

</details>

<details>
<summary>「日本优先」会替所有客户端切换节点吗？</summary>

只有识别到 Clash Verge Rev、对应的本地控制管道和包含日本节点的选择组时，Astra 才能逐节点检测并可能更换组内节点。其他客户端自行管理内部节点，Astra 比较它们各自的代理端口。

</details>

<details>
<summary>启动时提示 WebView2 初始化失败怎么办？</summary>

安装或修复 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)，选择 Evergreen Runtime 的 x64 版本，再重新打开 Astra。

</details>

## 网络与本地数据

测速会通过各客户端请求 `www.gstatic.com`、`www.google.com` 和 `cp.cloudflare.com` 的 `/generate_204`，并直连 `www.baidu.com` 辅助判断基础网络是否可用。检测地址受限会影响结果。

配置、客户端路径、测速历史、节点信息和日志保存在 `%LOCALAPPDATA%\AstraLineAssistant`。遇到问题可以 [提交 Issue](https://github.com/kkwang-12/Astra-Line-Assistant/issues/new)，请附上 Windows 版本、客户端版本、操作步骤和错误提示。发截图前请遮住私人路径、节点名称和订阅信息。

## 源码构建

在 Windows x64 上使用 Git 和 PowerShell 7。首次构建会从 NuGet 下载固定版本的 WebView2 SDK 并校验 SHA-256。

```powershell
git clone https://github.com/kkwang-12/Astra-Line-Assistant.git
Set-Location Astra-Line-Assistant
.\build.ps1
.\dist\Astra.exe
```

<details>
<summary>预览界面和运行离线测试</summary>

在项目根目录执行以下命令。

```powershell
Start-Process .\dist\Astra.exe -ArgumentList '/preview'
Start-Process .\dist\Astra.exe -ArgumentList '/verify' -Wait
Get-Content .\check.txt
```

`/preview` 加载示例数据。`/verify` 检查本地端口归属、配置读写和模拟切换等行为。`/render` 会生成界面截图和 `report.txt`，建议在空目录中运行。离线测试不覆盖第三方客户端在真实网络中的表现。

</details>

## 许可

项目代码采用 [MIT 许可证](LICENSE)。WebView2 许可和声明随 Windows 压缩包提供。应用图标和第三方标识的权利归各自权利人所有。Astra 是独立个人项目。
