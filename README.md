<p align="center">
  <a href="https://gitcandy.com/"><img src="docs/website/brand/gitcandy-mark.svg" width="96" height="96" alt="GitCandy"></a>
</p>

<h1 align="center">GitCandy</h1>

<p align="center">
  Host Git repositories, review changes and ship releases on your own server.
</p>

<p align="center">
  <strong><a href="https://gitcandy.com/">gitcandy.com</a></strong> ·
  <a href="https://gitcandy.com/explore">Explore</a> ·
  <a href="https://gitcandy.com/account/login">Sign in</a> ·
  <a href="https://gitcandy.com/help/">Help</a> ·
  <a href="https://github.com/IoTSharp/GitCandy/releases/latest">Download</a>
</p>

<p align="center">
  <strong>English</strong> · <a href="README.zh-cn.md">简体中文</a> ·
  <a href="ROADMAP.md">Roadmap</a> · <a href="CHANGES.md">Changelog</a> ·
  <a href="LICENSE.md">MIT license</a>
</p>

GitCandy is a self-hosted Git service built with ASP.NET Core 10 and EF Core. One process serves the web interface, Git over HTTP and SSH, and background jobs. Production data, KV cache and durable job state use an independent SonnetDB Server. GitCandy does not start SonnetDB.Core as an embedded production database.

## Use GitCandy online

Browse [public repositories](https://gitcandy.com/explore) and the [help center](https://gitcandy.com/help/) without an account. Anonymous visitors see the [about page](https://gitcandy.com/about), while signing in takes you to [your home workspace](https://gitcandy.com/home). Self-registration is available at [create account](https://gitcandy.com/account/create). If you need accounts for your team, you can run your own instance.

## From a push to a release

| Task | What you can do |
| --- | --- |
| Host code | Create private or public repositories under a user or team, push over HTTPS or built-in SSH, and track large files with Git LFS. |
| Review changes | Link issues to pull requests, review individual lines, require approvals and protect branches. A default-branch push can close a referenced issue. |
| Plan work | Manage actionable tasks in `/home`, read notifications separately and follow repository activity. Public profiles expose public content only. |
| Publish | Create a release from a tag, attach downloads and send signed webhooks to external build services. |
| Mirror Git refs | Connect GitHub, GitLab or Gitee. Choose one-way pull or push, inspect failures and retry a job from repository settings. Mirrors cover branches and tags, excluding LFS objects, issues and pull requests. |

## Run your own instance

Download the Compose archive from [GitHub Releases](https://github.com/IoTSharp/GitCandy/releases). Extract it, copy the example settings and pin `GITCANDY_IMAGE` in `.env` to the version you intend to run. For a source build, see [Development](#development).

```bash
cp .env.example .env
# Set GITCANDY_IMAGE in .env before pulling.
docker compose pull
docker compose up -d
docker compose ps
curl --fail http://127.0.0.1:8080/health/ready
```

Compose maps HTTP to `8080` and Git SSH to `2222`. Data lives in the `gitcandy-data` volume. **Use HTTPS for web sign-in.** Identity cookies require a secure connection. To use the bundled Caddy configuration, point your domain at the server and make ports 80 and 443 reachable.

```bash
GITCANDY_DOMAIN=git.example.com docker compose -f docker-compose.yml -f docker-compose.tls.yml up -d
```

Prefer a native service? See the [deployment guide](docs/deployment.md) for Linux x64 with systemd, Windows x64 as a Windows Service, database configuration and backup procedures. IIS hosting is unsupported.

## Clone a repository

Replace `acme/demo` with your user or team namespace and repository name. Add your SSH public key to your account before using SSH.

| Connection | Example remote |
| --- | --- |
| gitcandy.com over HTTPS | `https://gitcandy.com/acme/demo.git` |
| gitcandy.com over SSH (port 22) | `ssh://git@gitcandy.com/acme/demo.git` |
| Self-hosted Compose over SSH (default port 2222) | `ssh://git@git.example.com:2222/acme/demo.git` |

If your existing gitcandy.com remote specifies `:2222`, update it with `git remote set-url origin ssh://git@gitcandy.com/acme/demo.git`. Use the current namespace and the `.git` suffix. See the [namespace migration guide](docs/migration/m10-stable-namespaces.md) for legacy paths and renames.

## Operate and upgrade

- Check `/health/live` for the running process and `/health/ready` for the database, storage, Git backend and SSH listener. OpenTelemetry can export telemetry over OTLP.
- Back up the database, repositories, LFS files, SSH host key and Data Protection keys together before upgrading. Startup applies pending migrations. Use `GitCandy --migrate` to run them separately.
- Read the [upgrade and rollback guide](docs/deployment.md), [database notes](docs/database-providers.md) and [release history](CHANGES.md) before moving from a legacy installation.

## Development

Use the .NET 10 SDK, Git and Node.js 20 or later. Clone with submodules so that the SonnetDB provider builds against the revision pinned by GitCandy.

```bash
git clone --recurse-submodules https://github.com/IoTSharp/GitCandy.git
cd GitCandy
dotnet tool restore
dotnet restore GitCandy.slnx
dotnet build GitCandy.slnx
dotnet test GitCandy.slnx
```

For an existing checkout, run `git submodule update --init --recursive`. To build locally with Docker, run `docker compose up --build -d` from the repository root.

The client bundle comes from [ClientApp](src/GitCandy/ClientApp). JekyllNet builds the [help center](docs/help). The public about page is rendered by the ASP.NET Core application and uses its Razor route and static assets.

[Report a bug](https://github.com/IoTSharp/GitCandy/issues) · [Completed milestones](docs/roadmap/completed-milestones.md) · [Hosted deployment](docs/gitcandy-com.md)

GitCandy is released under the [MIT license](LICENSE.md). Thanks to [sonnet.vip](https://sonnet.vip/) for supporting the hosted instance.
