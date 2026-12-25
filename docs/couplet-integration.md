# GitCandy 与 Couplet 集成边界

## 目标

GitCandy 将 Couplet 作为代码与文档检索能力的独立维护项目接入。Couplet 源码继续维护在 [IoTSharp/Couplet](https://github.com/IoTSharp/Couplet)，GitCandy 不复制 Couplet 源码，也不把 Couplet 的代码索引 schema 下沉到 GitCandy.Data。

## 运行拓扑

```text
GitCandy Web / Git HTTP / SSH
          |
          | 远程 SonnetDB Server 连接
          v
      SonnetDB Server
          ^
          | 远程 SonnetDB Server 连接
          |
       Couplet
```

SonnetDB Server 是唯一数据库、KV、对象和消息队列底座。GitCandy 和 Couplet 都作为客户端连接它。GitCandy 进程不得调用 `Tsdb.Open`、创建 SonnetDB 本地数据库目录或通过 Couplet 项目引用把 `SonnetDB.Core` 嵌入生产进程。

## 配置边界

GitCandy 使用 `ConnectionStrings:GitCandy` 连接 SonnetDB 的 `gitcandy` 数据库。Couplet 使用自己的数据库名和同一 SonnetDB Server 地址。两个产品的 database、keyspace、topic 和对象 bucket 使用明确前缀，避免跨产品写入。

示例连接串只展示结构，token 必须从部署 secret 或环境变量注入。

```text
Data Source=sonnetdb+http://sonnetdb:5080/gitcandy;Token=${SONNETDB_TOKEN}
Data Source=sonnetdb+http://sonnetdb:5080/couplet;Token=${SONNETDB_TOKEN}
```

## 当前交付状态

- GitCandy production host 已强制注册 SonnetDB provider。
- GitCandy 应用缓存已接入 SonnetDB KV keyspace `gitcandy_cache`。
- Couplet 仓库已增加独立 SonnetDB Server 连接解析和 `sonnetdb-server-probe`。
- Couplet C1 generation store 仍保留迁移期的嵌入式实现。远程 Document、FullText、KV、generation publish、cursor 和恢复合同尚未全部切换完成。

在 Couplet 远程 store 切换和证据完成前，GitCandy 不宣称 Couplet 代码索引已经 server-backed，也不把其 MCP 索引结果作为 GitCandy 的生产功能开放。

## 后续验收

1. Couplet 的 C1 store 使用 SonnetDB Server 远程 Document、FullText 和 KV API。
2. generation 原子发布、cursor lease、cleanup 和恢复在真实 Server 进程重启下通过合同测试。
3. GitCandy 按仓库权限过滤 Couplet 查询，并验证撤权后的立即失效。
4. SonnetDB Server 的 database、KV、SonnetMQ、对象 bucket 和 Couplet 索引一起完成备份、恢复和容量证据。
