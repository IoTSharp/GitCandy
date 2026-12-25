<p align="center">
  <a href="https://gitcandy.com/"><img src="docs/website/brand/gitcandy-mark.svg" width="96" height="96" alt="GitCandy"></a>
</p>

<h1 align="center">GitCandy</h1>

<p align="center">
  在自己的服务器上托管代码、评审改动、发布版本。
</p>

<p align="center">
  <strong><a href="https://gitcandy.com/">gitcandy.com</a></strong> ·
  <a href="https://gitcandy.com/explore">浏览仓库</a> ·
  <a href="https://gitcandy.com/account/login">登录</a> ·
  <a href="https://gitcandy.com/help/">帮助中心</a> ·
  <a href="https://github.com/IoTSharp/GitCandy/releases/latest">下载</a>
</p>

<p align="center">
  <a href="README.md">English</a> · <strong>简体中文</strong> ·
  <a href="ROADMAP.md">路线图</a> · <a href="CHANGES.md">更新记录</a> ·
  <a href="LICENSE.md">MIT 许可证</a>
</p>

GitCandy 是基于 ASP.NET Core 10 和 EF Core 的自托管 Git 服务。一个进程就能提供网页、Git HTTP、内置 SSH 和后台任务。生产数据、KV 缓存和 durable job 状态统一使用独立 SonnetDB Server。GitCandy 不在生产进程内嵌入 SonnetDB.Core 作为数据库。

## 在线使用

访问 [gitcandy.com](https://gitcandy.com/) 即可浏览[公开仓库](https://gitcandy.com/explore)和[帮助中心](https://gitcandy.com/help/)。未登录用户会看到[关于页面](https://gitcandy.com/about)，登录后进入[个人工作台](https://gitcandy.com/home)，新用户可以直接[创建账号](https://gitcandy.com/account/create)。需要自行管理成员和仓库的团队可以部署自己的实例。

## 从提交到发布

| 任务 | 可以做什么 |
| --- | --- |
| 托管代码 | 在个人或团队名下创建公开、私有仓库，通过 HTTPS 或内置 SSH 推送，用 Git LFS 管理大文件。 |
| 评审改动 | 关联 Issue 和 Pull Request，逐行讨论代码，设置审批人数和分支保护规则。向默认分支推送时可自动关闭关联的 Issue。 |
| 安排工作 | 在 `/home` 处理待办、查看通知、跟进仓库动态。读过通知后，待办仍会保留，直到你主动完成它。 |
| 发布版本 | 从标签创建 Release，附上下载文件，通过签名 Webhook 通知外部构建服务。 |
| 单向镜像 | 连接 GitHub、GitLab 或 Gitee，选择拉取或推送方向，在仓库设置中检查失败原因并重试。镜像同步分支和标签，不包含 LFS 对象、Issue 或合并请求。 |

## 部署自己的实例

从 [GitHub Releases](https://github.com/IoTSharp/GitCandy/releases) 下载并解压 Compose 包。复制配置文件后，先在 `.env` 中把 `GITCANDY_IMAGE` 设为准备运行的版本。需要从源码构建时，参见下方的[开发说明](#开发说明)。

```bash
cp .env.example .env
# 在 .env 中设置 GITCANDY_IMAGE 后再拉取镜像
docker compose pull
docker compose up -d
docker compose ps
curl --fail http://127.0.0.1:8080/health/ready
```

Compose 默认映射 HTTP `8080` 和 Git SSH `2222`，持久化数据存放在 `gitcandy-data` 卷中。**网页登录需要 HTTPS**，浏览器只会通过安全连接发送身份 Cookie。使用随包提供的 Caddy 配置前，先把自己的域名解析到服务器，并确保 80 和 443 端口可达。

```bash
GITCANDY_DOMAIN=git.example.com docker compose -f docker-compose.yml -f docker-compose.tls.yml up -d
```

GitCandy 也可以作为 Linux x64 的 systemd 服务或 Windows x64 的 Windows 服务运行。安装、数据库配置、备份与回滚步骤见[部署指南](docs/deployment.md)。目前不支持 IIS 托管。

## 克隆仓库

把下表中的 `acme/demo` 换成自己的命名空间和仓库名。使用 SSH 前，先在个人账号中登记 SSH 公钥。

| 连接方式 | 仓库地址示例 |
| --- | --- |
| 官网 HTTPS | `https://gitcandy.com/acme/demo.git` |
| 官网 Git SSH，端口 22 | `ssh://git@gitcandy.com/acme/demo.git` |
| 自托管 Compose，默认端口 2222 | `ssh://git@git.example.com:2222/acme/demo.git` |

如果原有地址仍带 `gitcandy.com:2222`，可运行 `git remote set-url origin ssh://git@gitcandy.com/acme/demo.git` 更新。仓库地址使用当前命名空间并保留 `.git` 后缀。旧路径和改名规则见[命名空间迁移说明](docs/migration/m10-stable-namespaces.md)。

## 运维与升级

- `/health/live` 检查进程存活状态，`/health/ready` 检查数据库、存储、Git 后端与 SSH 监听。可通过 OpenTelemetry 和 OTLP 导出遥测数据。
- 升级前请对数据库、仓库、LFS 文件、SSH 主机密钥和 Data Protection 密钥做一致性备份。应用启动时会执行待应用的迁移，也可以用 `GitCandy --migrate` 单独迁移。
- 从历史版本升级前，先阅读[升级与回滚指南](docs/deployment.md)、[数据库说明](docs/database-providers.md)和[更新记录](CHANGES.md)。

## 开发说明

准备 .NET 10 SDK、Git 和 Node.js 20 或更高版本。克隆时带上子模块，确保 SonnetDB 使用项目锁定的版本。

```bash
git clone --recurse-submodules https://github.com/IoTSharp/GitCandy.git
cd GitCandy
dotnet tool restore
dotnet restore GitCandy.slnx
dotnet build GitCandy.slnx
dotnet test GitCandy.slnx
```

已有源码目录可执行 `git submodule update --init --recursive`。从源码构建本地容器时，在仓库根目录运行 `docker compose up --build -d`。

前端资源由 [ClientApp](src/GitCandy/ClientApp) 构建。JekyllNet 生成[帮助中心](docs/help)，关于页面由 ASP.NET Core Razor 和应用静态资源提供。发布后的服务直接提供本地资源，无需 CDN。

[提交问题](https://github.com/IoTSharp/GitCandy/issues) · [已完成的里程碑](docs/roadmap/completed-milestones.md) · [线上部署记录](docs/gitcandy-com.md)

GitCandy 采用 [MIT 许可证](LICENSE.md)。感谢 [sonnet.vip](https://sonnet.vip/) 为线上实例提供服务器资源。
