# Nowhere 3.6 升级（v2rayN 7.25.8）

当前 7.25.10 已对齐[显式分享参数规范](nowhere-share-links.md)（不再省略 net/morph 与启用的 grade/cipher）。7.25.9 已更新到稳定版 3.6.1，见 [3.6.1 升级](nowhere-3.6.1-upgrade.md)。以下保留 7.25.8 / 3.6.0 的原始记录。

更新：2026-12-05。直接适配官方 **v3.6.0 预发布版**，同时实现 3.5 新增的 grade/cipher；不先发布 3.5 过渡版。
官方源码标签提交：`000005994f2a41f8cd5bb4a9d337d39e0a5967b0`。

## 参数与旧数据

- 新建节点、新导入链接：Morph 默认启用，`grade=core`、`cipher=aes`。
- `grade=core/full` 与 `cipher=aes/chacha` 均可在 Windows/macOS 编辑、持久化、分享、订阅导入。
- 既有数据库节点未保存这两个字段时，运行、编辑和重新分享均按 `full/chacha` 处理，保留此前语义，不批量重写用户数据库。
- 新导入的无 grade/cipher 链接遵循 3.6 默认值。旧链接无法携带其生成时间；连接旧设置的服务端时，请显式加上 `grade=full&cipher=chacha`，或在节点编辑器中选择。
- 运行 URL 显式传入有效 Morph 参数，分享链接省略 3.6 默认值；`morph=0` 时两者均省略 grade/cipher，但仍拒绝非法输入参数。
- 订阅中 grade/cipher 改变会更新连接身份并要求重连。Morph 关闭时，这两个未生效的选项不影响连接身份。

## UDP 与服务端升级

3.6 的业务 UDP 使用单个 Flow 携带多个目标，每个报文包含地址与载荷，和 3.5.x 及更早版本的 UDP 格式不兼容。
请同步升级 Vector、Portal，以及 UDP 转发路径上的 Egress。仅切换 full/chacha 不能恢复旧 UDP 格式，不会自动降级。
TCP 帧格式未改变；双方 Morph 开关、grade、cipher 仍须一致。此处保留旧设置不等于保证所有旧版本内核可互通。

UDP 核心统计/限速现在包含地址编码与载荷，由官方核心负责处理。v2rayN 的 UI 流量统计仍来自 Xray/sing-box 前置入口，不额外累加 Nowhere 统计，也不把前置统计标称为 Portal 的精确计费数据。

## 核心、完整性与升级

双端打包清单及应用内可信安装清单均固定 v3.6.0，官方归档摘要与归档内可执行文件摘要分别校验：

| 平台 | 归档 SHA-256 | 可执行文件 SHA-256 |
| --- | --- | --- |
| Windows x64 | `5f2fda6fae1397dde0b87467767b309242d75e1d62542547475137618a45d8b8` | `71e8efc12b357c77428d4680aaef4fb58aa4aae8747de306ee49dbdcbd43ea82` |
| macOS arm64 | `ce9faa4ad7ad2f361446e9a3d01cef39ded3022c4311c8817fe455d9e046aa72` | `a20294087d4f3b4777cc3007bf0507bdbf95f8ce26bfcd83b5397c474a27a3be` |

旧用户核心不再遮蔽随包的可信新核心：先验证已安装版本，不匹配时验证并使用随包版本，原文件保留。没有可信版本时给出明确错误，可在统一“检查更新”中安装当前固定版本。不执行未经摘要验证的旧文件；不自动下载安装不在清单中的 latest。

## 已完成的本机验证

- macOS arm64 原生 ServiceLib 265/265、WebAPI 388/388。
- Avalonia 桌面编译通过；只有现存 GlobalHotKeys CS8625 警告。
- 官方 3.6.0 直接 Vector 和 Xray 26.11.9 桥接各 10 组实测：TLS/QUIC，各含未开启 Morph 及四种 grade/cipher 组合；TCP、单 SOCKS UDP 关联的两个目标、回包源地址正确。
- 两条路径各拒绝 48 个错误 pin/key/Morph/grade/cipher 和不可信证书场景。
- 直接 Vector 的空 UDP 载荷通过。Xray 前置会丢弃空 UDP 载荷，桥接报告明确标记这一限制，不将其记作通过。
- 解析/分享往返、旧数据语义、非法/重复参数、订阅参数变更重连、可信 bundle 优先等回归通过。

原生报告：`nowhere-3.6-direct-2026-12-05.json`、`nowhere-3.6-xray-2026-12-05.json`。
双端 GitHub Actions 会在新标签上重新构建和验证，全部通过后才上传安装包与 SHA-256 清单。

浏览器唤起、GUI 编辑、真实公网及 TUN 仍需人工验收。macOS 保持 ad-hoc 签名，尚无 Apple 公证。

## 官方参考

- https://github.com/NodePassProject/Nowhere/releases/tag/v3.6.0
- https://github.com/NodePassProject/Nowhere/blob/v3.6.0/docs/configuration.md
- https://github.com/NodePassProject/Nowhere/blob/v3.6.0/docs/udp-socket.md
