# Nowhere 分享链接显式参数（v2rayN 7.25.10）

更新：2026-12-08。对齐官方提交 `16bc701f9bd0e978b5e7884824d968ea9c988fdc`。
该提交仅澄清生成规范，输入仍允许省略参数并使用默认值。

## 分享、二维码与订阅

- 生成 `nowhere://` 分享 URL 时始终输出 `net` 和 `morph`。
- Morph 开启时始终输出有效 `grade`、`cipher`，包括默认的 core/aes。
- Morph 关闭时省略 grade/cipher。
- 分享文本和二维码复用同一个公共导出器，格式一致。
- 订阅、剪贴板和二维码导入继续接受旧的紧凑链接；缺省值仍为 tcp、Morph 开启、core/aes。
- 已保存旧节点的 full/chacha 语义仍保留，SNI、证书 pin 和显示名不丢失。

示例（KEY/HOST/NAME 为占位）：

```text
nowhere://KEY@HOST:PORT?net=tcp&morph=1&grade=core&cipher=aes#NAME
nowhere://KEY@HOST:PORT?net=udp&morph=0#NAME
```

Vector 的内部 `vector://` 启动 URL 保持原逻辑：承载位于路径，回环端口由运行时分配，不加入仅供分享的 net 参数。
核心继续固定官方 Nowhere 3.6.1，无需升级 Portal/Egress 即可使用本次客户端导出调整；3.6.x 与旧版的既有 UDP 兼容边界不变。

## 验证

更新紧凑输入/显式输出回归，新增 tcp/udp × Morph 开关的公共分享入口断言及重新导入检查；保留 grade/cipher 四组合、证书 pin、名称编码、持久化和旧节点语义回归。
双端 GitHub Actions 执行完整 ServiceLib/WebAPI 回归、打包、Nowhere 原生回环后发布。GUI 扫码/浏览器/TUN 仍按原清单验收，macOS 仍为 ad-hoc 签名、无 Apple 公证。

2026-12-08 本地完整 ServiceLib 回归 269/269 通过；双端打包与原生内核测试仍由本版标签流水线验证。

## 7.25.10 发布验证

Windows 原生构建及完整回归通过： https://github.com/Mecozea/v2rayN/actions/runs/48046046820 。GitHub 的 macOS 26 / 15 hosted runner 持续无法分配，最终 Mac 包从同一标签源码在真实 Apple Silicon 机器构建，完成 ServiceLib 269/269、WebAPI 388/388、代理模拟 5/5，以及直接/Xray 各 10 组回环、各 48 个拒绝场景。深度严格签名、ZIP 结构和 DMG 校验通过。

发布任务另按预先固定的 Mac ZIP/DMG/清单哈希、包内版本及核心摘要校验，再合并同提交已通过的 Windows 原始产物上传： https://github.com/Mecozea/v2rayN/actions/runs/48051712293 。临时只读传输完成后已关闭，备用工作流仅用于本次发布的临时分支，未纳入主线。

下载： https://github.com/Mecozea/v2rayN/releases/tag/nowhere-v7.25.10
