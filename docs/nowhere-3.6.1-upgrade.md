# Nowhere 3.6.1（v2rayN 7.25.9）

更新：2026-12-07。Windows x64 / macOS arm64 的随包核心、可信安装版本及双 SHA-256 清单统一升级至官方稳定版 **3.6.1**。

## 兼容与升级

- 3.6.1 与 3.6.0 的 TCP/UDP 协议和默认配置兼容，未新增客户端参数；双方 Morph 设置须一致。保留 7.25.8 的新节点 core/aes、既有节点 full/chacha 语义。
- 与 3.5.x 的兼容边界不变：TCP 需匹配有效 Morph 参数，UDP 报文格式不兼容。
- 本次修复发生在实际向目标发送 UDP 的 Direct 出口：Direct 模式优先升级 Portal；Egress 模式优先升级 Egress。只升级本客户端 Vector，不会修复远端旧 Portal/Egress 的重复 DNS 解析问题。
- 每条 Direct UDP flow 最多缓存 64 个域名+端口映射，命中后复用选中的 IP/端口；域名大小写不敏感。缓存无 TTL，随 flow 关闭释放；这不是客户端 DNS 缓存。
- 可信内核选择仍优先验证已安装文件，不匹配时使用可信随包核心，保留旧文件；统一“检查更新”可安装固定 3.6.1。

## 完整性

| 平台 | 官方归档 SHA-256 | 可执行文件 SHA-256 |
| --- | --- | --- |
| Windows x64 | `3dd9a0b0a09d08fa4584a3cc6ed2e498506d26758872627aac4ba48a87f0e2ab` | `b4e725b5136a9b4d34876cb9dc9b37d01de352d0ce3fc428da0dcaff0bab22f8` |
| macOS arm64 | `ad5629e47bf6d7a09a8e802c0668b84c88d56b10d1c340dfa229db007d681c2f` | `59decd3ff977e5a28fb96a25b7a66b955de4a04e6a5b14ede2679ff78c54634e` |

官方归档摘要已与 GitHub 官方资产 digest 核对；安装仍校验包、文件及平台版本输出。

## 验证范围

保留现有解析/持久化/订阅/进程生命周期/安装器回归和 TLS/QUIC × Morph 开关及四种 grade/cipher 的直接与 Xray 桥接矩阵。
新增同一 SOCKS UDP 关联下重复发送 localhost / LOCALHOST 域名，以及同域名不同目标端口的真实回包验证；Portal 出站固定回环 IPv4，避免依赖公网 DNS 或机器的 IPv6 优先顺序。
这些业务测试验证域名报文和回复行为；不声称观测到了内部 DNS 查询次数或覆盖了全部 64 项缓存淘汰策略。后者由上游 Rust 单元测试验证。
直接 Vector 仍验证空 UDP 载荷；Xray 丢弃空载荷的限制保持明确标记。

双端构建和原生回归全部通过后才会上传 Release。GUI/TUN/公网验收仍单独进行；macOS 仍为 ad-hoc 签名、无 Apple 公证。

官方说明：https://github.com/NodePassProject/Nowhere/releases/tag/v3.6.1
差异：https://github.com/NodePassProject/Nowhere/compare/v3.6.0...v3.6.1

## 本机验证记录（2026-12-07）

官方 3.6.1 的直接 Vector 与 Xray 26.11.9 桥接各 10 组通过，覆盖 TLS/QUIC、四种 Morph 组合、未启用 Morph、多目标 UDP、重复大小写域名及同域名不同端口；每条路径另拒绝 48 个错误认证/参数场景。

报告：`nowhere-3.6.1-direct-2026-12-07.json`、`nowhere-3.6.1-xray-2026-12-07.json`。
C# 完整回归和 Windows/macOS 原生打包由本版 GitHub Actions 验证。

macOS 发布 runner 使用 GitHub 官方标准 `macos-26`（arm64）。首次 `macos-15` 标签任务因官方 hosted runner 容量不足，15 分钟未分配机器后被平台取消，因此切换镜像池重跑完整验证。同名标签重试会取消旧任务，不同版本标签互不影响。

## 7.25.9 发布完成

macOS hosted runner 容量不足导致重复标签任务无法取到机器；最终复用精确源码提交 `d1201c5d09dcb4a1aa8562d62a3557906e4a6d52` 已分别通过原生验证的原始产物。Windows 来自运行 `47781535064` 的成功平台任务，macOS 来自运行 `47781523902` 的成功平台任务。发布前再次核对源提交、各平台 job 成功状态、三个包的校验清单、Mac bundle 版本和双端内嵌 3.6.1 核心摘要。

发布验证任务： https://github.com/Mecozea/v2rayN/actions/runs/47785958442
Release： https://github.com/Mecozea/v2rayN/releases/tag/nowhere-v7.25.9
临时复用产物的发布工作流在成功后移除；常规发版仍使用唯一 `nowhere-release.yml` 入口。
