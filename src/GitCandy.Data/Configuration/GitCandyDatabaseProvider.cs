namespace GitCandy.Data.Configuration;

/// <summary>
/// GitCandy 支持的 EF Core 数据库 provider。
/// </summary>
public enum GitCandyDatabaseProvider
{
    /// <summary>历史 SQLite 迁移测试 provider。生产 host 不注册此 provider。</summary>
    Sqlite,

    /// <summary>历史 SQL Server 迁移测试 provider。生产 host 不注册此 provider。</summary>
    SqlServer,

    /// <summary>历史 PostgreSQL 迁移测试 provider。生产 host 不注册此 provider。</summary>
    PostgreSql,

    /// <summary>
    /// SonnetDB provider。GitCandy 的所有持久化、缓存和队列数据都通过独立的 SonnetDB Server 访问。
    /// </summary>
    SonnetDB
}
