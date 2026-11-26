# OpenWinter 中文社区维护版

[![License: GPL v3](https://img.shields.io/badge/license-GPL--3.0-blue)](LICENSE)

[OpenWinter](https://github.com/Ambitosis/OpenWinter) 的非官方中文分叉，由中文社区维护。目标是让简体中文汉化与扩充版 PRC 内容能在 OpenWinter 上完整运作。
原版英文说明见 [README.en.md](README.en.md)。

> 本分叉与上游作者没有隶属关系。**本分叉的问题请在本仓库反馈**，不要发到上游。

---

## 本分叉改了什么

以下是在上游 0.2.0 之上增加的内容。逐项细节见 [FORK_ZH.md](FORK_ZH.md)。

### 职业画面（目前只做在经典界面）

| 功能 | 说明 |
|---|---|
| **职业搜索框** | 建角与升级的职业列表旁，按中文名或 `classes.2da` 的 Label 即时筛选。多个关键字须全部命中，忽略大小写、空格、下划线和间隔号 |
| **拼音首字母搜索** | 例如输入 `zsls` 找到「真死灵师」 |
| **「可选」按钮** | 只显示现在能选的职业 |
| **不能选的原因** | 升级时点灰色职业，说明上方用中文列出原因（建角画面不列原因；尚未进游戏实测） |

### 中文显示与界面汉化

- 能读取 UTF-8 的汉化字串，经典界面可以显示中文，中文自动换行，支持中文角色名与存档名。
- OpenWinter 自己写死的英文改由 [`localization/cn.tsv`](localization/cn.tsv) 提供译文（约 1000 条）。**改译文不用写程序，也不用编译**，参与方法见 [docs/TRANSLATING.md](docs/TRANSLATING.md)。

### 规则、存档与 PRC 相容性

| 修改 | 说明 |
|---|---|
| 职业 / 套组编号超过 255 | 存档不再截断编号 |
| 兼职上限 | 改读 `ruleset.2da` 的 `MULTICLASS_LIMIT`（原本写死 3；PRC8 为 8）。角色卡职业多于 2 个时两个一行 |
| 基础职业判定 | `EpicLevel` 为 -1 的算基础职业，PRC8 的战士、法师等在 1 级可以选（依数据推断，未与原版对照） |
| 借用套组 | 没有自己套组的职业，可以使用职业表指定的默认套组 |
| PRC 施法者等级 | 第 256 列以后的职业，其施法者加级能传给 PRC8 法术脚本（延迟指令与范围效果心跳除外） |

### 其他

- 读档后旧的游戏世界能被回收，避免内存持续增加。
- `config\local.json` 只写 `language` 时，仍会自动寻找游戏与用户文件夹。

### 目前的限制

- 部分界面文字还是英文，多为程序拼接出来的句子。
- 现代界面的汉化，实机只确认过主菜单、模块列表、选项、按键页、DM 工具栏和对生物打开的轮盘菜单。
- **本仓库只有程序和界面译文，不含 PRC8、游戏汉化或任何扩充职业内容。**

---

## 编译与游玩

本分叉目前只发布源代码。

### 需要准备

- Windows 10 或 11（64 位），显卡支持 Vulkan 或 Direct3D 12。
- 你自己拥有的《无冬之夜：增强版》（Neverwinter Nights: Enhanced Edition），从 Steam、GOG 或 Beamdog 安装。
- 「无冬之夜 EE 简体汉化完整版」（提供中文 `dialog.tlk` 与 `lang\cn\data\ovr` 的中文字体）。
- .NET 10 SDK。
- 上游同版本的发行包 [`OpenWinter-0.2.0-windows-x64.zip`](https://github.com/Ambitosis/OpenWinter/releases)。

### 打包中文版

不需要 Godot：只重新编译 .NET 组件，套在上游发行包上。在仓库根目录执行：

```powershell
dotnet test tests\OpenWinter.Tests
powershell -File build\zh\make-release.ps1 -Upstream OpenWinter-0.2.0-windows-x64.zip -Out out\OpenWinter-ZH
```

运行 `out\OpenWinter-ZH\OpenWinter\OpenWinter.exe`。它会自动寻找游戏安装位置。

找不到游戏时，在程序旁的 `config\local.json` 加上含有游戏 `data` 文件夹的路径：

```json
{ "language": "cn", "gameRoot": "D:/Games/Neverwinter Nights" }
```

用上面的脚本打包时，存档和新角色写在程序旁的 `userdata\`，不会改动「文档\Neverwinter Nights」。重新打包会生成新文件夹，旧的 `userdata\` 需要手动复制过去。

OpenWinter 默认使用经典界面（原版外观）。重新设计的现代界面在「选项 → 界面」切换。

---

## 关于上游 OpenWinter

以下内容翻译整理自上游说明，描述的是**上游项目**的情况；以 [README.en.md](README.en.md) 的英文原文为准。

### OpenWinter 是什么

OpenWinter 是《无冬之夜：增强版》引擎的完整**净室重写**，用 C#（.NET 10）编写，客户端使用 Godot 4.7。范围包括游戏服务器、NWScript 虚拟机、D&D 规则、持久化、网络和负责画面的客户端。上游开发者从未看过原版引擎的专有代码；他们依据公开文档、游戏自带的数据与脚本、对原版的黑箱测量，以及不含代码、内部名称或地址的行为描述来实现，并尽可能与原版对照验证（见 [docs/METHODOLOGY.md](docs/METHODOLOGY.md)）。

它直接读取游戏自带的数据，因此官方战役、社区模块、hak 和永久世界可以原样运行，并且仍然用原版工具集制作。

兼容是基础，但不是上限。原版引擎是封闭的二进制程序：模块只能做它的 1187 个脚本函数允许的事。OpenWinter 则是整个引擎都可以阅读和修改的 C# 代码。

**OpenWinter 不包含任何游戏素材**，运行时从你拥有的游戏里读取。

### 目前可以运作的部分（上游 0.2.0，早期预发布版）

- **格式：** GFF（读写）、2DA、TLK、KEY/BIF、ERF/HAK、MDL、DDS/TGA/PLT、TXI 与 `.gui` 版面，全程支持模块 hak。
- **NWScript：** 带分层 JIT 的 NCS 虚拟机、`nwscript.nss` 的全部 1187 个引擎函数，以及内建编译器。上游表示 13 个官方战役模块与 68 个社区模块载入运行时没有脚本错误。
- **规则：** 属性、职业、专长、技能、D20 战斗、效果、法术、潜行、陷阱、休息、死亡、建角与升级，全部由 2DA 数据驱动。
- **世界：** 对话、日志、物品栏、商店与交易、容器、门、触发器、遭遇、寻路、过场动画与 NUI 窗口。
- **永久世界：** 专用服务器、服务器角色库、原版格式的战役数据库与 SQLite、DM 客户端、队伍与 PvP、缺少的 hak 与 TLK 自动下载。
- **存档：** 单人游戏以完整世界快照存读档（含尚未执行的脚本），也能读原版游戏的存档。
- **界面：** 经典界面（默认，依游戏数据重建原版界面）与现代界面（OpenWinter 重新设计）。
- **NWNX：** 调用 NWNX 的脚本不用安装 NWNX 就能运行；NWNX:EE 脚本接口的 633 个函数都在引擎内实现。
- **NWN:EE 服务器：** 客户端也能加入运行 NWNX_WSNetLayer 插件的 NWN:EE 服务器（见 [docs/NETWORKING.md](docs/NETWORKING.md)）。

### 进行中与计划中

- **进行中：** 通关测试官方战役；经典界面尚未重建的画面（角色选择、读存档、选项页、模块列表、加入服务器）；部分画面差异（翅膀与尾巴动画、护甲部件颜色、头盔遮头发、地块动画、树木摇摆、部分室内偏暗）；规则缺口（进阶职业给基础施法职业增加已知法术、术士与吟游诗人换法术）；性能改进。
- **计划中：** 新版内容分发、原生平台 API（以 NWNX 与 Anvil 作为兼容层）、服务器扩展包。详见 [ROADMAP.md](ROADMAP.md)。

### 架设服务器

上游提供专用服务器，用 `--module "<.mod 文件或模块文件夹>"` 启动，默认监听 UDP 5121 端口（`--port` 可改）。服务器与所有玩家必须使用**同一个版本**。本分叉与上游版本不能混用联机；本分叉的联机功能尚未测试。

### 为扩展而设计

专用服务器是普通的 .NET 10 程序，不依赖显卡，Windows、Linux 或容器都能运行。引擎的组织方式让常见扩展可以写成独立的小模块，例如新的世界系统（`IWorldSystem`）、不同的战斗规则（`ICombatRules`）、新的脚本函数（`[NwFunc]`）、NWNX 风格函数（`[NwnxFunc]`）和新的客户端请求（`[ClientRequest]`）。很多游戏内容本来就是数据：规则在运行时读取各种 2DA 表，改了这些表的 hak 也会改变 OpenWinter 的行为。具体说明见 [README.en.md](README.en.md)。

### 源代码结构

| 目录 | 内容 |
|---|---|
| `src/OpenWinter.Content` | 中立的内容类型（模型、贴图） |
| `src/OpenWinter.Aurora` | Aurora 格式解析 |
| `src/OpenWinter.Game` | 权威模拟：世界、脚本、规则、AI、持久化、NWNX（不依赖 Godot） |
| `src/OpenWinter.Net` | 协议与传输 |
| `src/OpenWinter.Server` | 专用服务器 |
| `src/OpenWinter.Tools` | 诊断与对照测试工具 |
| `client/` | Godot .NET 客户端 |
| `tests/` | xUnit 测试 |
| `parity/` | 与原版游戏对照的规则与画面测试 |

---

## 参与贡献

- **翻译：** 看 [docs/TRANSLATING.md](docs/TRANSLATING.md)。
- **反馈问题：** 开 issue，附上模块名称、截图和日志（日志在 Godot 的用户数据目录下 `logs\godot.log`）。
- **改程序：** 只提交自己写的代码。**不要**放入从原版 `nwmain.exe` 反汇编或反编译得到的任何内容，也不要提交任何游戏文件。每个修改要有测试。上游的贡献规则见 [CONTRIBUTING.md](CONTRIBUTING.md)。

## 授权与法律声明

OpenWinter 是自由软件，采用 [GNU 通用公共许可证第 3 版](LICENSE)授权，本分叉相同。
Copyright © 2026 Ambitosis and the OpenWinter contributors. 本分叉新增部分的版权属于各自的贡献者。分发修改版的程序时，必须以同一授权提供源代码并保留版权声明。

**本项目与 Wizards of the Coast、Hasbro、Beamdog 或 BioWare 没有隶属关系，也未获其认可。** 本项目不含游戏数据：游玩需要你拥有正版《无冬之夜：增强版》。我们不支持盗版。资产授权与商标说明见 [LEGAL.md](LEGAL.md)。
