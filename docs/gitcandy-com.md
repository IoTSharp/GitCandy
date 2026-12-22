# gitcandy.com 英国站

2026-12-23（北京时间）部署和回读记录。

## 域名与 HTTPS

GitCandy 以 [https://gitcandy.com/](https://gitcandy.com/) 为正式入口。西部数码的 `ns5.west.cn` 和 `ns6.west.cn` 均返回根域 A 记录 `212.135.40.214`，TTL 600 秒。此次没有发布 AAAA 或 www。HTTP 以 308 转向 HTTPS，英国机上的 Caddy 管理证书和续期，保留 80 端口供 HTTP-01 验证使用。

旧记录通过 `sonnet.vip`、`tibo.pw` 指向美国入口，那里原先没有 GitCandy 的 TLS 站点。在过渡期，美国入口临时转发到英国机。两台权威服务器返回新地址并经过一个完整 TTL 后，已撤掉临时转发并确认其他站点正常。不要恢复旧 CNAME。

## 运行与发布

| 组件 | 位置与用途 |
| --- | --- |
| 服务 | `gitcandy.service`，开机自启，错误退出后限次重试。应用以独立非特权身份运行，内存上限 340 MiB，单核 CPU 配额 65%。 |
| 主程序 | `/opt/gitcandy/app`，.NET 10，Web 监听 `127.0.0.1:18164`，内置 Git SSH 直接监听 TCP `22`。 |
| 运行环境 | `/opt/gitcandy/ops/launch` 和 `/opt/gitcandy/start` 启动独立挂载命名空间。沿用本机已有的 Jammy 环境及 .NET 10.0.15 运行时。Git 2.34.1 来自 Ubuntu Jammy 更新源的 `1:2.34.1-1ubuntu1.20`，应用内路径为 `/opt/gitcandy/git/usr/bin/git`。 |
| 官网 | 使用 JekyllNet 0.2.5 分别构建 `docs/website` 和 `docs/help`，帮助文件放在站点的 `help/` 下。线上目录为 `/opt/gitcandy/website`。发布前核对三种语言、`product/site.css`、`product/candy.svg`、JS 和帮助清单。 |
| 持久数据 | `/opt/gitcandy/data` 映射为应用内 `/var/lib/gitcandy`，保存 SQLite、仓库、SSH 主机密钥和 Data Protection 密钥。发布时不得覆盖。 |

上线使用新建的 SQLite 数据库。旧 SonnetDB 实例的用户、仓库、LFS 和 SSH 主机密钥均未导入。禁止将旧数据直接覆盖现有数据。恢复历史内容前先核对两端备份和账号归属，另行验证恢复结果。新 Git SSH 的 RSA 公钥指纹经管理连接和公网分别核对，为 `SHA256:wlQHcDIXxiWi1i/ZciunatSY59oR8niPIdCMIaf6OhI`。

## Git SSH 端口

公共实例使用 `ssh://git@gitcandy.com/{namespace}/{repository}.git`。原 `2222` 已停止监听。自托管默认值保持不变。系统运维 SSH 使用独立端口，切换 Git SSH 时无需改动 sshd。

`/opt/gitcandy/start` 设置 `GitCandy__Application__SshPort=22`。仅该服务的启动器 `ops/launch` 通过 `setpriv` 将 `net_bind_service` 加入可继承和环境能力集合。保留非 root 身份与 `--no-new-privs`，无需给共享的 .NET 运行时文件设置能力。更新启动器时须保留这两项配置。

如需回滚，先核对 `/opt/gitcandy/ops/before-ssh22/` 与当前配置的差异，恢复启动器及应用启动脚本中配套的端口与权限设置。重启 GitCandy 后核对监听进程、对外主机指纹和就绪状态，更新恢复清单与克隆说明。

## 登录和验收

1. 匿名访问根路径显示静态官网，右上角的登录链接直达 `/Account/Login`。关闭自助注册时，登录页不显示创建账号链接。
2. 有身份 Cookie 时，入口让应用执行 Identity 校验。无效 Cookie 仍显示官网。已认证用户访问 `/` 或 `/index.html` 进入 `/me`。退出后回到官网，再访问工作台需要登录。
3. 查看 `/health/ready` 的 HTTP 状态和正文，预期为 200 和 `Healthy`。同时核对 `/explore`、`/help/`、登录页、工作台及 SSH 握手。就绪检查不能代替真实仓库读写和 LFS 验收。
4. 回滚应用时先核对数据库迁移兼容性，保护持久数据并保留一致备份。优先在英国机上恢复上一版应用和静态文件。若仅应用不可用，保留 Caddy 的官网与帮助路径，单独检查 `gitcandy.service`。入口配置与区域监控共用，改动前需比对当前文件、备份和校验，加载后也要回读区域监控。
