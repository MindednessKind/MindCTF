# MindCTF SSO 接入（comMonitor）

MindCTF 可以通过 comMonitor 客户端完成选手身份认证，并关闭平台本地登录。

## 认证流程

```
comMonitor Agent (系统浏览器)
        │ 1. OAuth2 + PKCE，IdP 回调 loopback
        ▼
comMonitor-Server  ──► 一次性 platform.launchUrl?code=…&deviceId=…
        │
        │ 2. Agent 打开该链接
        ▼
MindCTF  GET /sso/comonitor?code=…&deviceId=…
        │ 3. 存一次性 nonce cookie，302 到 /sso
        ▼
MindCTF 前端 /sso 确认页
        │ 4. POST /sso/exchange（带 cookie）
        ▼
MindCTF 服务端 ──► POST {comMonitor}/api/v1/auth/platform/exchange
        │              X-Platform-Key: <key>
        │              { code, deviceId }
        │  ◄── { contestId, contestantId, displayName, seatNo, deviceId }
        │ 5. 按 contestantId 建/取本地账号，白名单校验，写 Cookie
        ▼
      已登录
```

关键点：

- **服务端到服务端**校验。平台从不相信 URL 里的参数本身，只把它们转交 comMonitor 验证。
- 平台入口票据（`SsoEntryTicket`）是**一次性**的，并绑定浏览器 cookie，防止链接被重放或预取后静默登录。
- 账号按 `contestantId` 绑定（`UserSsoBinding`），同一选手换设备登录仍是同一个账号。

comMonitor-Server 侧需要配置：

```bash
PLATFORM_LAUNCH_URL=https://<ctf-host>/sso/comonitor
PLATFORM_KEY=<shared secret>
```

`PLATFORM_LAUNCH_URL` 必须指向 MindCTF 的入口路由；留空时服务端只会回退到静态提示页，不会建立平台会话。

## 配置

在 **管理后台 → 设置 → SSO** 中配置，或写入数据库配置项。

| 配置 | 说明 |
| --- | --- |
| comMonitor-Server URL | 例如 `https://monitor.example.edu` |
| 平台密钥 | 与 comMonitor-Server 的 `PLATFORM_KEY` 一致；保存后以 `********` 掩码返回 |
| 仅 SSO 登录 | 选手只能用 comMonitor 登录，开放注册关闭 |
| 允许本地密码登录 | 关闭后任何人都不能用密码登录 |
| 同时关闭管理员本地登录 | 管理员也只能 SSO；见下方应急开关 |
| 选手白名单 | 逗号分隔的 `contestantId`，留空允许全部 |
| 限定比赛 ID | 非空时拒绝其他比赛的登录 |
| 入口票据有效期 | 默认 300 秒 |
| exchange 超时 | 默认 10 秒 |
| 接受不安全 TLS | 仅开发用，接受自签证书 |

`SsoConfig` 也会从配置源读取，可用环境变量覆盖：

```bash
GZCTF_SsoConfig__ServerUrl=https://monitor.example.edu
GZCTF_SsoConfig__PlatformKey=<PLATFORM_KEY>
```

## 管理员应急登录

当 `DisableAdminLocalLogin` 打开、comMonitor 又不可用时，设置环境变量后重启即可恢复管理员密码登录：

```bash
GZCTF_ALLOW_LOCAL_ADMIN_LOGIN=1
```

该开关只影响管理员账号，且只从环境变量读取，不会写进数据库，避免被误开启。

## 账号规则

- 首次 SSO 登录自动创建账号：用户名取自 `displayName`（做字符清洗与去重），邮箱为不可投递的占位地址，不设置可用密码。
- 已存在的 `contestantId` 直接复用绑定账号，并刷新显示名、座位号与登录时间。
- 被禁用（Banned）的账号即使通过 SSO 也会被拒绝。
- 白名单非空时，不在名单内的 `contestantId` 一律拒绝。

## 接口

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| GET | `/sso/comonitor?code=&deviceId=` | comMonitor 打开的平台入口，写票据后跳转确认页 |
| GET | `/sso/status` | 确认页读取票据状态 |
| POST | `/sso/exchange` | 校验票据并完成登录 |

## 限制

- 平台入口链接依赖 comMonitor-Server 可达；不可达时返回 403 并提示重试。
- 平台不缓存 comMonitor 的 access token，只建立自己的登录 Cookie。
- 每次登录都需要从 comMonitor 客户端重新打开入口链接。
