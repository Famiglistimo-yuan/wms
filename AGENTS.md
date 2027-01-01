# AGENTS.md

> 面向 AI 编程助手的仓库上下文，工具自动读取。人类文档：README.md、docs/CONTRIBUTING.md。

## 项目概述

仓库管理系统（C/S 架构）：JavaFX 21 桌面客户端 + Spring Boot 4.0.8 REST 服务端 + MySQL 8 + MyBatis-Plus 3.5.17。四 Maven 模块，外加一个独立的 .NET 第二客户端：

| 模块 | 职责 |
|------|------|
| `wms-common` | 共享 DTO、常量、错误码、`Result<T>`（两端复用，不依赖 Spring/JavaFX） |
| `wms-server` | Spring Boot 服务端（REST API，内嵌 Tomcat，端口 8080） |
| `wms-client` | JavaFX 客户端（FXML + Controller，classpath 项目，无 module-info.java） |
| `wms-updater` | 独立升级器（纯 JDK + Swing：下载、MD5 校验、原子替换主 jar 并重启主程序，无 JavaFX 依赖） |
| `wms-client-avalonia` | 第二客户端：Avalonia 12 / .NET 10 MVVM 重写版，复用同一 REST API；不入 Maven 反应堆，与 JavaFX 客户端并存（ADR-012） |

## 常用命令

```bash
./mvnw -DskipTests clean compile      # 构建验证（改完代码必须跑）
./mvnw -pl wms-server -am spring-boot:run   # 启动服务端（根目录执行，-am 连带 wms-common）
./mvnw -pl wms-common install -DskipTests   # 前置：改过 wms-common 后须重装，否则 client 从 .m2 加载过期 jar
./mvnw -f wms-client/pom.xml javafx:run      # 启动客户端（须以 client 为当前项目，根目录下 javafx: 前缀解析不到插件）
dotnet build wms-client-avalonia/WmsClient.sln      # Avalonia 客户端构建验证（改完该模块必须跑）
dotnet test wms-client-avalonia/WmsClient.sln       # Avalonia 单元测试 + 视图快照（输出在 WmsClient.Tests/bin/.../snapshots/）
dotnet run --project wms-client-avalonia/WmsClient  # 启动 Avalonia 客户端（服务端同样先起）
```

## 代码规则（强制）

- **服务端分层**：Controller（校验+DTO 转换）→ Service（业务）→ Mapper（持久化），禁止跨层调用、禁止 Controller 写 SQL
- **客户端禁止任何 JDBC/数据库访问**：数据一律走 HTTP 调 server
- **JavaFX 线程规则**：HTTP 请求放后台 Task，UI 更新必须 `Platform.runLater`
- **Avalonia 线程规则**：HTTP 一律 async/await、不得阻塞 UI 线程；绑定属性与集合在 UI 线程更新
- **Lombok**：用法与禁用清单见 docs/CONTRIBUTING.md §3.5（`@Data` 不上 Entity/Controller/Service/Mapper）
- **REST 路径、错误码、分页/时间格式**：一律以 docs/TECHNICAL_DESIGN.md §6 为准，不得私造
- **命名前缀**：前缀为 `rg2402_11_12_13_`（实体 `@TableName` 直书完整表名——MP table-prefix 对显式 @TableName 不生效，项目不配置）——数据表/存储过程名直接拼前缀；「程序名」以 FXML 视图文件名承载（docs/CONTRIBUTING.md §5.1），Java 类名不加前缀

## 禁区（不要做）

- **git 写操作必须先经人工确认**：commit、push、merge、rebase、分支创建/删除、`git reset` 等一律先向人说明将要执行的命令并获得同意；只读命令（status/log/diff/branch）不受限。同意必须针对该写操作本身、逐项给出：对方案中某个子问题（如分支基点、文件位置）的回答不构成对其他写操作（尤其 commit）的授权；commit 须在展示最终 diff 后获得单独的明确同意，**commit 描述（message）同样须人过目**——展示 diff 时可顺带给出拟用的 message
- **创建或修改项目文件前必须先展示内容并获得同意**：新文件（含配置、工作流、脚本）先给出完整内容与放置位置，修改现有文件先给出 diff 预览，经确认后才写入磁盘；纯咨询、讲解类回答除外
- **除只读探测外，未下明确指令的写动作一律不执行，只能提建议**：只读探测指 status/log/diff/grep/ls/cat、编译与测试校验等不改动磁盘状态、不影响远端的动作；写动作包含但不限于文件写入、git 写操作、包管理安装、启动/停止进程、修改环境变量。若判断某动作对完成任务必要但用户未明示，先说明意图与预期效果，等确认后再动手
- **提交/推送前必须自查敏感信息**：暂存区不得含密码、令牌、个人日志或本机路径；本仓库为 **public**，内容一旦推入即永久公开（git 历史不可撤回）。凡新增文件先 `git diff --staged` 过目再提交
- **不要修改/提交** `application-local.yaml`（含个人密码，已被 .gitignore 排除）；模板是 `application-local.yaml.example`
- **不要引入新依赖**：技术栈清单见 docs/TECHNICAL_DESIGN.md §3，新增依赖需团队共识
- **不要提交** `target/`、`.idea/`、`.workbuddy/`（后两者不在公有 .gitignore，靠 .git/info/exclude 本地排除）
- **不要动** MyBatis-Plus 坐标：必须用 `mybatis-plus-spring-boot4-starter`，不可与官方 `mybatis-spring-boot-starter` 共存
- **不要恢复** client 的 `module-info.java`（已刻意删除，classpath 模式是团队决策）

## 提交与分支

- Conventional Commits：`type(scope): 中文描述`，type/scope 清单见 docs/CONTRIBUTING.md §1
- 分支：`feature/<模块>` / `ui/<界面或资产>` / 其余 `<type>/<主题>`（前缀即 type 名，遵循 Conventional Commits）小写中划线；main 走 PR 合并
