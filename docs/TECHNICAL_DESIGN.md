# JavaFX + Spring Boot 仓库管理系统（客户机/服务器版）技术方案

## 一句话描述

以 JavaFX 构建跨平台桌面客户端、以 Spring Boot 构建 Web 服务端，通过 HTTP + JSON 通信的客户机/服务器（C/S）架构仓库管理系统，满足《应用软件开发》课程开发课题三的全部必选与可选功能要求。

## 1. 项目背景与课题要求

### 1.1 课题定位

本方案对应《应用软件开发》课程开发课题三「仓库管理系统开发——客户机/服务器版」。课题功能与课题二（桌面版）完全相同，技术要求更高：子系统 1-3 以桌面程序实现，桌面程序通过 HTTP 与后台 Web 服务器通信，数据库操作全部由 Web 服务器完成，**客户端不得持有数据库账号密码**。

### 1.2 课题硬性要求清单

| 编号 | 要求 | 本方案应对 |
|------|------|-----------|
| R1 | 子系统 1-3 以桌面程序（Windows 窗体程序）实现 | JavaFX 桌面客户端，打包为 Windows 可执行程序 |
| R2 | 桌面程序以 HTTP 方式与后台 Web 服务器通信 | RESTful HTTP + JSON，Spring Boot 内嵌 Tomcat |
| R3 | 数据库操作由 Web 服务器实现 | 持久层全部位于服务端，客户端仅调用接口 |
| R4 | 客户端不得使用数据库用户名和密码 | 客户端代码零 JDBC 依赖，数据库凭证仅存于服务端配置 |
| R5 | 通信可选用 RSA 加密 | 预留 RSA 加密通道（选做），支持 HTTPS 部署 |
| R6 | 修改业务逻辑不需要用户重装客户端 | 业务逻辑收敛于服务端，客户端仅负责界面与交互 |
| R7 | 不得设计成 B/S 模式 | 客户端为独立桌面进程，非浏览器访问 |
| R8 | 服务器端将数据库账号密码保存到配置文件中（需求 AR-6） | 凭证仅存于服务端 `application-local.yaml`（不入库），由 R4 一并覆盖 |
| R9 | 后台 WEB 服务器使用 TOMCAT（需求 AR-8，页 7 点名） | Spring Boot 内嵌 Tomcat 10.1（见 §3 技术栈表） |

### 1.3 功能范围（继承课题二）

| 子系统 | 功能要点 |
|--------|---------|
| 子系统一 | 人员档案管理、物料档案管理（增删改查、正则校验、日期控件、模糊查询） |
| 子系统二 | 单物料进仓/出仓（单号自动生成、库存校验、事务控制） |
| 子系统三 | 多物料进出仓（一单多料、同进同出、失败整体回滚） |
| 子系统四 | 用户登录与权限管理（口令加密存储、按权限显隐菜单、可扩展授权） |
| 子系统五 | 统计与报表（进出仓流量统计、月度进出仓单、仓库账本、导出 PDF/Excel） |
| 补充功能 | 自动升级（版本检测、下载替换、重启） |

## 2. 架构全景

### 2.1 总体架构

系统采用经典三层 C/S 架构，客户端与服务端完全解耦，以接口契约（REST API）为唯一耦合点：

```
┌─────────────────────────────────────────────────────┐
│           桌面客户端（JavaFX 21）                     │
│  ┌─────────┐ ┌─────────┐ ┌─────────┐ ┌──────────┐   │
│  │ 档案管理 │ │ 进出仓   │ │ 权限/登录│ │ 报表/升级 │   │
│  └─────────┘ └─────────┘ └─────────┘ └──────────┘   │
│         视图层 FXML + Controller（无业务逻辑）        │
│  HTTP 客户端层：HttpClient + JSON 反序列化 + JWT 携带  │
└───────────────────┬─────────────────────────────────┘
                    │ HTTP + JSON（REST，8080 端口）
                    │ Authorization: Bearer <JWT>
┌───────────────────▼─────────────────────────────────┐
│           Web 服务端（Spring Boot 4.0.8，内嵌 Tomcat）  │
│  ┌──────────────────────────────────────────────┐   │
│  │ Controller 层：参数校验、DTO 转换、统一响应     │   │
│  │ Service 层：业务逻辑、调用存储过程（事务在SP）  │   │
│  │ Mapper 层（MyBatis-Plus）：SQL 与ORM 映射      │   │
│  └──────────────────────────────────────────────┘   │
│  横切：全局异常处理 / JWT 鉴权过滤器 / 日志 AOP       │
└───────────────────┬─────────────────────────────────┘
                    │ JDBC（HikariCP 连接池）
┌───────────────────▼─────────────────────────────────┐
│           MySQL 8.x 数据库                           │
│  人员表 / 物料表 / 进出仓单表 / 明细表 / 用户权限表    │
└─────────────────────────────────────────────────────┘
```

### 2.2 核心请求链路（以多物料出仓为例）

```
用户在界面录入出仓单（物料列表）
  → 客户端 POST /api/stock/orders，JSON 请求体携带明细数组
  → 服务端 JWT 过滤器校验身份与权限
  → Controller 接收 DTO，参数校验
  → Service 组装参数调用存储过程：SP 内校验库存 → 扣减 → 写入单据与明细
  → 任一步失败 SP 内回滚并返回失败原因 → 服务端转统一错误响应
  → 全部成功 SP 内提交 → 返回成功响应
  → 客户端解析响应，弹窗提示成功/失败原因
```

## 3. 技术栈一览

| 层次 | 选型 | 版本 | 说明 |
|------|------|------|------|
| 客户端 UI | JavaFX | 21.0.x（LTS） | Maven 依赖引入，无需单独安装 SDK |
| 客户端 UI 组件库 | vfx | 1.4.0 | VStage/VScene 骨架＋深色主题＋抽屉菜单（ADR-010）；传递引入 jnativehook、io.vproxy:commons |
| 第二客户端 UI | Avalonia | 12.0.x（LTS） | .NET 10 + CommunityToolkit.Mvvm，复用同一 REST API，详见 ADR-012 |
| 客户端 HTTP | java.net.http.HttpClient | JDK 内置 | 无第三方依赖 |
| JSON 序列化 | Jackson | 3.x | Spring Boot 4 默认（包名 `tools.jackson`，annotations 仍为 `com.fasterxml`）；客户端服务端同库，DTO 结构两端一致 |
| 服务端框架 | Spring Boot | 4.0.8 | 内嵌 Tomcat 10.1，JDK 21 基线（IDEA 向导无 3.x 可选故上调 4.0.8；MyBatis-Plus/JJWT 配套可用） |
| 持久层 | MyBatis-Plus | 3.5.17 | 通用 CRUD + 分页插件；用 `mybatis-plus-spring-boot4-starter`（3.5.13+ 支持 Spring Boot 4，**不可**同时引 mybatis-spring-boot-starter） |
| 数据库 | MySQL | 8.x（≥ 8.0.16） | 本地 3306 开发，服务端独占访问；本机与 CI 实测 8.4 |
| 连接池 | HikariCP | Spring Boot 默认 | — |
| 鉴权 | JJWT | 0.12.x | 无状态 token |
| 口令加密 | spring-security-crypto（BCrypt） | 7.x | 单独引入 crypto 模块，不引入全家桶（随 Spring Boot 4 配套） |
| 校验注解 | jakarta.validation-api | 3.1.x | 纯注解 API，版本随 Spring Boot BOM；wms-common 共享 DTO（`LoginRequest` 等）双端校验用，不引实现——hibernate-validator 仅 server 端经 `spring-boot-starter-validation` 传递引入 |
| 报表导出 | Apache POI | 5.5.x | 单库出 Excel(.xlsx) + Word(.docx)，不做 PDF，见 ADR-009 |
| 构建 | Maven | 3.9.x | 四模块反应堆构建，根 pom 挂 SB starter parent 统一版本与插件配置 |
| 打包 | jpackage | JDK 21 内置 | Windows 队友机器上出 exe/msi |
| 版本控制 | Git | — | GitHub 公开仓库（Collaborator 模式） |

**运行环境**：JDK 21（LTS，任意发行版均可：Oracle OpenJDK / Temurin 均无差异），Mac 队友装 aarch64 版，Win 队友装 x64 版。JavaFX 21 LTS 与 JDK 21 同代配套，Spring Boot 4.0.x 官方支持 JDK 21。

## 4. 核心设计决策（ADR）

### ADR-001：客户端框架选择 JavaFX

- **状态**：已采纳
- **上下文**：团队为 Mac/Windows 混合开发环境，全员 Java 背景，正在系统学习 Spring Boot。课题要求桌面程序，且期末答辩由主观打分，方案争议越小越好。
- **候选方案对比**：

| 维度 | JavaFX | Electron | C# WinForms |
|------|--------|----------|-------------|
| 满足"桌面程序"要求 | 完全满足 | 打擦边球（HTML 渲染，答辩需自证） | 完全满足且最贴合原文 |
| Mac 上开发调试 | 原生支持 | 原生支持 | 不支持，需虚拟机 |
| 与团队技术栈契合 | 全 Java，DTO 复用 | 需引入 JS/TS 生态 | 全员转 C# |
| 学习成本 | 低（同语言） | 中高 | 中 |
| 界面开发效率 | 中（Scene Builder） | 高 | 高 |
| 自动升级 | 需自研（简单） | electron-updater 开箱即用 | 需自研或 ClickOnce |

- **决策**：采用 JavaFX 21 LTS。
- **理由**：唯一同时满足「桌面程序无争议 + Mac/Win 双平台开发 + 零语言切换成本」的选项；Electron 的界面效率优势不足以抵消答辩争议风险与生态引入成本。
- **后果**：界面美观度上限低于 Web 技术（用 CSS 可弥补大部分）；自动升级需自行实现（约一天工作量，方案见 §7.5）。

### ADR-002：通信协议采用 REST + JSON

- **状态**：已采纳
- **上下文**：课题考核点明确包含「网络通信：加密与否、数据封装效率，XML、JSON、字符串」的对比分析。
- **候选方案对比**：

| 维度 | JSON | XML | 自定义字符串 |
|------|------|-----|-------------|
| 传输体积（同一批数据） | 基准 | 约 1.3~1.8 倍 | 最小 |
| 可读性/调试便利 | 好 | 好 | 差 |
| 解析库生态 | Jackson 一行搞定 | 需处理节点树 | 手写解析器，易出错 |
| 字段自描述 | 有 | 有 | 无 |
| 与 Java 对象映射 | 直接映射 DTO | 需注解配置 | 手动拼装 |

- **决策**：REST + JSON 为主协议。
- **理由**：体积、可读性、开发效率三者平衡最优；自定义字符串仅在报告性能对比小节中作为实验基线出现，不用于生产代码。
- **后果**：报告中可附一份「同一批进出仓数据三种封装的字节数对比」实测数据，直接命中考核点。

### ADR-003：鉴权采用 JWT 无状态令牌

- **状态**：已采纳
- **上下文**：客户端是独立桌面进程而非浏览器，传统 Session 方案需处理 Cookie 跨域与桌面端存储，且 C/S 架构下服务端保持无状态更利于考核点「可扩展性」的论述。
- **决策**：登录成功后服务端签发 JWT（含用户 ID、权限摘要、过期时间），客户端存储于本地文件并在每次请求的 `Authorization` 头携带；服务端过滤器统一校验。
- **后果**：令牌注销需依赖短过期时间 + 服务端黑名单（演示级实现可不加黑名单，报告中说明取舍）。

### ADR-004：并发扣库存采用数据库乐观锁

- **状态**：已采纳
- **上下文**：课题考核点「多用户并发冲突处理：同一功能多个用户同时使用时是否会出现问题」——多个用户同时对同一物料出仓时，简单「读库存 → 判断 → 更新」会产生超卖。
- **候选方案对比**：

| 维度 | 乐观锁（条件更新） | 悲观锁（SELECT ... FOR UPDATE） | 分布式锁 |
|------|------------------|-------------------------------|---------|
| 实现复杂度 | 一条 SQL | 需事务包裹，锁范围控制 | 引入 Redis，过重 |
| 冲突低时性能 | 优 | 中 | 差 |
| 冲突高时 | 需重试 | 稳定 | 稳定 |
| 课程场景适配 | 最优 | 可行 | 杀鸡用牛刀 |

- **决策**：扣减库存使用条件更新语句 `UPDATE material SET stock = stock - #{qty} WHERE id = #{id} AND stock >= #{qty}`（置于存储过程内执行），影响行数为 0 即判定库存不足，事务回滚并返回明确错误信息。
- **后果**：单条 SQL 即原子完成「校验 + 扣减」，天然防超卖；答辩时可现场演示两个客户端并发出仓同一物料的冲突场景。

### ADR-005：业务逻辑全部收敛于服务端

- **状态**：已采纳
- **决策**：客户端只做「界面渲染 + 输入校验 + 接口调用」，一切业务规则（库存校验、单号生成、权限判断、事务控制）都在服务端实现。
- **理由**：直接满足课题 R6（改业务逻辑不用重装客户端）与 R4（客户端无数据库凭证）；答辩讲解分层架构时论据清晰。

### ADR-006：进出仓共用一组「主表＋明细」表

- **状态**：已采纳
- **上下文**：课题 FR-2-10 明确「进出仓表可用一个表或两个表，表设计思路须在报告中描述」；FR-3 又要求一个单号对多种物料同进或同出（一单多料），且同单号日期、操作人完全一致、不能进出混存（FR-3-4/3-5）。
- **候选方案对比**：

| 维度 | A 进/出仓各一套表 | B 共用主表＋明细、类型字段区分（已选） | C 单张平表不拆主明细 |
|------|------------------|--------------------------------------|---------------------|
| 一单多料（FR-3） | 各自配明细表可支撑 | 明细表支撑 | 无法支撑，直接出局 |
| 统计报表（FR-5） | 流量/账本需 UNION 两套表 | 按类型字段一条 GROUP BY | 同左且字段冗余严重 |
| 代码/SP 复用 | 进、出各写一遍 | 一套 SP/Service，方向只是参数 | 最少但不可行 |
| 同单同向（FR-3-5） | 物理隔离天然满足 | 主表类型字段 CHECK 兜底 | 只能靠应用层判断 |
| 表数量与维护成本 | 翻倍 | 基准 | 最少 |

- **决策**：方案 B——进出仓共用 `wms_stock_order`（主表）＋ `wms_stock_order_item`（明细），主表 `order_type`（IN/OUT）区分方向；「主/明细拆分」是为一单多料，与「进/出是否分表」是两个正交问题。
- **理由**：单物料进出仓（FR-2）只是明细长度为 1 的特例，两套课题要求共用同一实现；报表聚合与存储过程均只维护一份；方案 A 的物理隔离在课程场景收益为零，代价是全部查询与逻辑翻倍。
- **后果**：DDL 已按此落地（`docs/sql/schema.sql`，MySQL 8.4 实测建库通过）；报告「进出仓表设计思路」章节直接引用本 ADR；方向合法性由 CHECK 约束兜底，业务校验在存储过程内完成。

### ADR-007：客户端界面形态采用「单窗口切换 ＋ Dialog」

- **状态**：已采纳（单窗口决策不变；2026-10 起面板切换机制演进为 vfx VScene 场景切换，见 ADR-010）
- **上下文**：课题 FR-1-1 要求「主界面可以通过菜单调用到其它所有子程序」，阶段 2 三人并行开发各自的子系统界面，需先统一窗口形态（候选：主界面内切换单窗口 vs 每个子程序独立顶层窗口），避免各写一套导航。
- **候选方案对比**：

| 维度 | A 单窗口切换＋Dialog（已选） | B 子程序独立窗口 |
|------|------------------------------|------------------|
| 编辑后列表刷新 | 同一场景树内重查/回填即得 | 需窗口间通信（回调/监听），每对窗口一套胶水 |
| 窗口管理成本 | 零（复用 primaryStage） | 每窗 initOwner/initModality/关闭处理 |
| 三人并行冲突面 | 共享点仅 App.showPanel 注册，每人约 1 行 | 窗口工厂＋刷新协议需全组约定 |
| 「程序名」承载（CONTRIBUTING §5.1） | 满足：每功能仍有独立前缀 FXML＋Controller | 满足 |
| 演示形态 | 集中，管理后台风格 | 多窗口层叠，投影易乱 |

- **决策**：方案 A——全客户端单一顶层窗口：菜单点击经统一的 `App.showPanel(fxmlName)` 在主界面 center 区切换子程序面板；「记录定位 → 修改」等二级交互用 `Dialog`/`Alert` 承载（`showAndWait` 取结果后由调用方刷新列表），不新建顶层 Stage。每个功能仍对应独立的 `rg2402_11_12_13_*.fxml` ＋ Controller，「程序名」承载不变。
- **理由**：CRUD 应用核心循环是「列表 → 编辑 → 列表」，A 的数据刷新天然一致；排期无缓冲，A 的样板代码最少；B 的解耦优势可用轻量路由约定补齐，其窗口间刷新成本却无法用约定消除。
- **后果**：`App.showPanel` 是全组共享的导航入口，阶段 2 各界面骨架从该模板复制；二级表单一律 Dialog，确需独立顶层窗口时先在组内说明；本对比直接用于报告「复杂问题多方案比较择优」章节。

### ADR-008：升级包为「固定名 fat jar」，Updater 复用主程序自带 runtime

- **状态**：已采纳
- **上下文**：FR-6 自动升级（方法二）需明确「下载并替换」的对象与方式。约束有三：① jpackage 启动配置 `WMS.cfg` 将 classpath 文件名写死于打包时刻；② wms-common 作为两端共享模块会持续演进（VersionInfo 等契约 DTO 随 FR-4/FR-5 落地），仅替换主 jar 时其旧版本仍留在 app/ 目录；③ 用户机器不装 Java，Updator 自身也需要运行环境。
- **候选方案对比**：

| 维度 | A 主 jar 固定名 fat jar（已选） | B 主 jar 带版本号 | C 整包 zip 覆盖 | D msi 静默重装 |
|------|-------------------------------|------------------|----------------|---------------|
| 升级后可启动性 | ✓（cfg 的 classpath 名不变） | ✗ cfg 找不到新文件名，新版起不来 | ✓ | ✓ |
| 共享模块（wms-common）演进 | 随 fat jar 一并升级 | 同左 | 随整包 | 随整包 |
| 贴合课题「下载主程序文件并替换」 | ✓ 单文件 | ✓ | ✗ 更近重装 | ✗ 重装 |
| 演示直观性 | 换一个文件即完成 | — | 覆盖大量文件 | msiexec 细节多 |
| Updater 运行环境 | 复用 app-image 自带 runtime | — | 需自带 | 需自带 |

- **决策**：主 jar 用 maven-shade 打成 fat jar（打入 wms-common 与 Jackson 等纯 Java 依赖、**排除 JavaFX**——含 native lib 平台相关且不随升级变更，由 app/ 目录提供），**固定文件名 `wms-client.jar`**；版本号由 jar 内 `version.txt`（打包期注入）承载，jpackage 的 `--app-version` 由打包脚本参数传入。Updater 由主程序用 `appRoot/runtime/bin/java` 启动，免二次 jpackage。
- **理由**：固定名是「升级后能启动」的硬约束（cfg 不随升级更新）；fat jar 是「只换一个文件就能完成升级」的前提（共享模块与业务代码依赖版本随主 jar 走，杜绝新旧混载的 ClassNotFoundException）；复用 runtime 让用户机器彻底免装 Java。
- **后果**：**升级粒度**——业务代码、wms-common 契约 DTO、Jackson 等纯 Java 依赖随主 jar 升级；JavaFX 及其 native lib 不随升级变更，需整包重装（报告说明此边界）。打包脚本负责把已被 shade 的坐标从 `dependency:copy-dependencies` 平铺产物中剔除，避免 app/ 目录同时存在「主 jar 内嵌版本」与「独立 jar 版本」造成类加载二义性。.bak 备份滚动保留一个版本，回滚为手动改名。

### ADR-009：报表导出采用 Apache POI 单库，不做 PDF

- **状态**：已采纳
- **上下文**：FR-5 要求报表输出 PDF 或 Word、Excel（三者或关系，满足其一即可）；组内决策放弃 PDF，且两个报表（月度进出仓单、仓库账本）均开放 Excel 与 Word 双格式。原 §3 预留选型 EasyExcel（阿里已停更归档）与 iText 7（AGPL 许可）需重新评估。
- **候选方案对比**：

| 维度 | A Apache POI 单库（已选） | B Fesod＋POI | C POI＋poi-tl 模板 | D EasyExcel＋iText（原预留） |
|------|------|------|------|------|
| 覆盖 Word＋Excel | 单库全覆盖 | Excel 注解式＋Word 仍需 POI | Word 模板省＋Excel 手写 | 两库各管一种（iText 仅 PDF） |
| 许可 | Apache 2.0 | MIT＋Apache 2.0 | Apache 2.0 | iText 为 AGPL |
| 版本稳定 | 基石库 5.5.1 稳定 | 孵化期，坐标两年三跳（EasyExcel→FastExcel→Fesod） | 稳定 | EasyExcel 已停更归档 |
| 依赖数量 | 1 条 | 2 条 | 2 条＋模板资源文件 | 2 条 |
| 代码量 | 边框/表头手写 helper（两报表共用） | Excel 端省代码 | Word 端省、Excel 端同 A | 两库各写一遍 |

- **决策**：引 `org.apache.poi:poi-ooxml:5.5.1` 单依赖；数据组装与渲染分离——每个报表一份行数据构建器，Excel/Word 两个薄渲染器共用「报表头＋边框」helper；接口以 `format=excel|word` 参数分流。
- **理由**：需要的恰好只有 Word＋Excel，POI 单库全覆盖且是 EasyExcel 系底层的事实标准，避开其孵化期坐标迁移风险与 iText AGPL 顾虑；手写样式 helper 为一次性成本，两报表摊薄。
- **后果**：§3 技术栈表同步更新；本对比直接用于报告「复杂问题识别与多方案比较择优」章节（NFR-8）；后续若恢复 PDF 需求需新增依赖并另立 ADR。

### ADR-010：客户端 UI 骨架深度集成 vfx

- **状态**：已采纳
- **上下文**：原客户端为 JavaFX 原生 Stage/Scene ＋ FXML MenuBar 骨架，视觉与交互（场景切换动画、抽屉菜单、统一主题、自定义标题栏）均需手写，观感上限低（NFR 界面美观度）。备选：手写 CSS 美化、仅引组件级库、深度集成 UI 框架（非 JavaFX 方案已由 ADR-001 排除）。
- **候选方案对比**：

| 维度 | A vfx 深度集成：骨架替换＋面板渐进迁移（已选） | B vfx 仅引组件 | C 手写 CSS 美化 |
|------|----------------------------------------------|----------------|-----------------|
| 界面观感提升 | 大（标题栏/主题/动画/抽屉一站式） | 中（组件级，骨架仍原生） | 小-中（受原生控件上限） |
| 改动面 | 骨架层重写（入口/菜单），面板 FXML 不动 | 零骨架改动 | 零新增依赖 |
| 长期维护 | 库作者声明可能不兼容升级，需锁版本评估 | 同左但接触面小 | 全自主 |
| 与 FXML 体系兼容 | 面板可继续 FXML（VScene 包装） | 完全兼容 | 完全兼容 |

- **决策**：方案 A——引入 `io.vproxy:vfx:1.4.0`（Maven Central），应用骨架替换为 vfx：`VStage` 单窗口（自定义标题栏）＋ `VSceneGroup` 场景切换（滑入动画）＋ `DRAWER_VERTICAL` 抽屉菜单（替代 MenuBar）＋ 浅/深双主题（`ThemeManager` 按落盘偏好启动注入）；子程序面板暂保持 FXML ＋ Controller，经 `PanelScene` 包装进 VScene，后续逐面板替换为 vfx 原生组件。
- **理由**：课题答辩重视界面演示效果，vfx 以单一依赖一站式获得标题栏/主题/动画/抽屉；面板不动保证各子系统界面零回归；ADR-007 的单窗口与统一导航入口（`App.showPanel`）约定完整保留。
- **后果**：§3 技术栈表同步更新；窗口关闭需 `TaskManager.terminate()` ＋ `GlobalScreenUtils.unregister()` 清理；vfx 1.4.x 无运行时主题切换机制（`Theme.setTheme` 仅进程启动注入一次），主题为浅色（自研 `LightTheme` ＋ `styles.css`）/深色（vfx `DarkTheme` ＋ `styles-dark.css`）双份，经「更多」面板确认后落盘并重启客户端生效（打包模式重启 jpackage 启动器；dev 模式重拉 java 进程，classpath 不含 JavaFX 的环境兜底提示手动重启）；深色下 JavaFX 原生控件经面板级样式表＋CSS 变量继承派生深色（Modena 保持为 UA stylesheet——`setUserAgentStylesheet` 为替换语义会丢控件皮肤，`StyleManager.addUserAgentStylesheet` 叠加优先级不足，均已探针实测排除），弹窗分两类、机制不同（探针实证）：Dialog 类（Alert/自建 Dialog）是独立 Stage/scene，拿不到面板级样式表，须经 `Alerts.of()`/`Alerts.theme()` 挂载 dialogPane 样式表跟随；popup 类浮层（ComboBox/DatePicker 下拉、右键菜单等）经 `PopupControl.getStyleableParent()` 链自动吃到 owner 场景的 author 样式表，无需单独处理；fat jar 体积增大（jnativehook 原生库随包）；vfx 发布 POM 已剥离 openjfx 依赖，consumer 自行声明所需 JavaFX 模块（已补 javafx-swing；javafx-media 仅音视频功能需要，当前未用——后续引入 vfx 音频组件时需补声明）；原 `MainController`/`rg2402_11_12_13_main.fxml` 删除，菜单权限显隐逻辑平移至 `MenuScene`；升级 vfx 前需评估 API 兼容性（作者声明可能不兼容升级）。

### ADR-011：登录口令传输采用 RSA-2048/OAEP 字段级加密

- **状态**：已采纳（实现落地于 `feature/auth-rsa` 分支；因排期暂缓合入 main，恢复时间另行安排）
- **上下文**：登录口令此前以明文经 HTTP 传输（内网/课程环境）。数据库侧已 BCrypt 落库（§5.1），登录后业务数据有 Bearer JWT 保护，但口令属最高敏感字段，传输侧明文是安全短板；课题允许选做 RSA 加密通信（§7.6）。备选：全链路 HTTPS、RSA+AES 信封加密全 API、仅字段级 RSA。
- **候选方案对比**：

| 维度 | A 字段级 RSA-2048/OAEP（已选） | B 全链路 HTTPS | C RSA+AES 信封全 API 加密 |
|------|------|------|------|
| 新增依赖 | 零（纯 JDK `java.security`） | 证书 + SSL 配置（零代码依赖） | 零（仍纯 JDK） |
| 改动面 | 8 文件（登录链路局部） | 部署配置为主，代码零改动 | 全 Controller 入口拦截，切面 + 契约改造 |
| 性能 | 登录时一次 RSA（毫秒级） | TLS 握手一次，后续对称加密 | 每请求一次 RSA + AES，开销与复杂度双高 |
| 覆盖范围 | 仅登录口令 | 全流量（含业务数据） | 全 API body |
| 运维成本 | 生产需配私钥 | 证书签发/续期 | 会话密钥生命周期管理 |

- **决策**：方案 A——服务端持有 RSA-2048 密钥对（`RsaKeyHolder`），公钥经 `GET /api/auth/public-key` 动态下发（JWT 白名单放行），客户端缓存（`RsaClient` volatile 单例）后以 `RSA/ECB/OAEPWithSHA-256AndMGF1Padding` 加密口令，置于 `LoginRequest.encryptedPassword` 传输；服务端私钥解密后走原 BCrypt 校验链路。明文 `password` 字段保留作开发联调回退（服务端 log.warn）。
- **理由**：口令是唯一必须字段级加密的数据（业务数据有 JWT + 分页脱敏即可）；2048 位 OAEP 单次明文上限 190 字节装口令绰绰有余，无需 AES 信封；公钥动态下发使服务端换钥无需重发客户端（优于 §7.6 原「公钥内置客户端」设想）；零依赖零部署变化，课程环境即刻可演示。
- **后果**：`LoginRequest` 增 `encryptedPassword` 字段、`password` 去 `@NotBlank`（两者至少一个非空的校验收敛至 `AuthService.resolvePassword`）；开发模式未配 `wms.rsa.private-key-base64` 时每次重启临时生成密钥（客户端下次登录自动重拉）；生产从 PKCS#8 Base64 私钥加载、公钥由私钥 modulus + e=65537 推导；HTTP 下公钥下发存在中间人替换风险（可选加固：客户端固化公钥指纹比对）；应用层加密是 defense-in-depth，不替代 HTTPS——生产部署仍建议启用 SSL（§7.6）；§6.2 接口清单与 §7.6 已同步更新。

### ADR-012：第二客户端采用 Avalonia（.NET）并行重写

- **状态**：已采纳（`feature/avalonia-client` 分支开发；JavaFX 客户端与 ADR-001 决策不变）
- **上下文**：课程答辩已结束，项目转入个人完善与学习。JavaFX 客户端功能完整但界面观感有上限（ADR-001 后果条已预期），希望以现代 XAML 框架重写一遍客户端作为学习与对比。约束：不得影响既有 JavaFX 客户端与服务端。
- **候选方案对比**：

| 维度 | A Avalonia 并行第二客户端（已选） | B 继续打磨 JavaFX（CSS/vfx） | C 替换 JavaFX 客户端 |
|------|------|------|------|
| 对现有交付物的影响 | 零（独立目录、服务端零改动） | 零 | 高（升级器、打包脚本全部重做） |
| 学习价值 | 高（.NET + XAML + MVVM） | 低 | 高 |
| 界面观感上限 | 高（Fluent 主题、实时深浅色、动画） | 中 | 高 |
| 工作量 | 重写约 4.5k 行客户端 | 小 | 中（在 A 之上再去掉 JavaFX） |

- **决策**：在 `wms-client-avalonia/` 新建 .NET 10 + Avalonia 12（LTS）解决方案，以 MVVM（CommunityToolkit.Mvvm）重写全部 11 个视图与导航壳，作为与 JavaFX 并存的第二客户端；服务端、`wms-common`、JavaFX 客户端一行不改。
- **理由**：客户端本就是纯 HTTP 消费者（ADR-002/003/005），接口契约（`Result` 信封、JWT、RSA 公钥下发、文件下载）与语言无关，是零成本复用的前提；并行而非替换，既保留已验证的 FR-6 升级链路，又把新框架的风险完全隔离在新目录。
- **后果**：该目录不进 Maven 反应堆，`./mvnw` 构建与 CI 不受影响；数据契约在 C# 侧手写镜像（`Contracts/`），服务端接口变更须同步两份；三个校验正则原样复用（均为显式字符类，无方言差异）；RSA 用 `System.Security.Cryptography` 的 OAEP-SHA256 + MGF1-SHA256，与 `RsaUtil` 参数一致；FR-6 自动升级在 Avalonia 版只做「检查并提示」——现有升级链路只认 jar + MD5，.NET 产物的升级方案另行设计；线程规则为 async/await 不阻塞 UI 线程（替代 `Platform.runLater`）；`CONTRIBUTING` scope 清单新增 `avalonia`。

## 5. 数据库设计

### 5.1 表清单

按课题命名规范，所有表名以「班级＋座号」为前缀。本组前缀为 **`rg2402_11_12_13_`**（实体 `@TableName` 直书完整表名——MP 的 `table-prefix` 对显式 `@TableName` 不生效，项目不配置，见 docs/CONTRIBUTING.md §7.2 口径）；下表以 `wms_` 简写代替实际前缀以便阅读；**完整可执行 DDL 与存储过程签名契约以 `docs/sql/schema.sql` 为准**（MySQL 8.4 实测建库通过）：

| 表名 | 用途 | 关键字段 |
|------|------|---------|
| `wms_person` | 人员档案 | id、人员代码(唯一)、姓名、性别、出生日期、身份证号、籍贯、住址、电话 |
| `wms_user` | 登录用户 | id、人员代码(外键)、用户名、口令(BCrypt 密文，**varchar(60)**——BCrypt 固定输出 60 字符，参考样本设 varchar(20) 会截断失效)、状态（口令独立成表而非挂在人员表，等价满足需求 FR-4-1，答辩口径：口令仍属人员数据，拆表仅为登录职责分离） |
| `wms_role` / `wms_permission` | 角色/权限（菜单项资源） | 权限编码对应菜单项标识 |
| `wms_user_role` / `wms_role_permission` | 授权关系表 | 多对多，支撑「可对后续新增权限管理而无需改代码」 |
| `wms_material` | 物料档案 | id、物料代码(唯一)、名称、规格型号、计量单位、库存数量(非负约束)、备注 |
| `wms_stock_order` | 进出仓单主表 | 单号(唯一)、日期、类型(进/出)、操作人、经手人、备注 |
| `wms_stock_order_item` | 进出仓单明细 | 单号(外键)、物料代码、数量 |

### 5.2 设计要点

1. **主表 + 明细表**拆分支撑子系统三「一单多料」：同一单号的多条明细共享主表的单号、日期、操作人，且类型字段保证同单号不混进混出。
2. **单号生成规则**：服务端生成，格式 `类型前缀 + yyyyMMdd + 4 位当日流水号`（如 `IN202609080001`），流水号用数据库序列或 `SELECT ... FOR UPDATE` 保证并发下不重复，规则在报告中说明（课题要求）。
3. **索引**：`wms_material(物料代码)`、`wms_material(名称)`、`wms_stock_order(日期, 类型)`、`wms_stock_order_item(单号)` 建索引；姓名/物料名模糊查询前缀匹配场景可走索引，报告中说明 `LIKE '%x%'` 不走索引的取舍。
4. **约束兜底**：库存数量列加 `CHECK (stock >= 0)`，作为乐观锁之外的最后一道防线（需 MySQL ≥ 8.0.16，更低版本会静默忽略 CHECK）。
5. **存储过程**：课题原文（课题二子系统二/三）**硬性要求**进出仓通过存储过程实现（FR-2-8 / FR-3-6），本方案**以存储过程为默认实现**——事务提交/回滚、物料存在与库存非负校验、乐观锁（`WHERE stock >= ?` 或 version 列）均在 SP 内完成，锁与事务不分离；Java 侧通过 MyBatis XML mapper 的 `CALL` 语句调用。应用层 `@Transactional` 版本仅作为报告对比素材——说明「事务边界在应用层 vs 数据库层」的优劣，转化为答辩加分项。
6. **库存一致性纪律（参考样本项目的反面教训，答辩可讲改进点）**：库存增减必须与单据的增/删/改在**同一事务**内冲正——删除或修改单据时同步回滚/调整库存；**禁止用触发器维护库存**（触发器只覆盖 INSERT，删单即漏，样本项目正犯此错）。无论最终用应用层事务还是存储过程，课题要求的两项校验——物料存在、库存非负——必须真实生效并返回明确失败信息（样本的存储过程校验形同虚设，不可效仿）。

### 5.3 权限模型（直授 allow − deny，角色仅作标签）

```
用户 ──< 用户直接权限 >── 权限(菜单项)
                └─ effect: allow / deny

用户 ──< 用户角色 >── 角色（仅标签，不参与有效权限计算）
```

- 有效权限 = 该用户所有 `allow` 项 − 所有 `deny` 项。角色相关表仅作展示标签（种子数据维护，无管理接口），自 2026-10 起不参与有效权限计算（历史 RBAC 继承模型已移除）。
- 每个菜单项即一个权限资源，编码如 `menu.material.add`。
- 登录后服务端返回该用户的权限编码集合（直授 allow 扣除 deny），客户端据此显隐/禁用菜单项（无权菜单不可见）。
- 新增功能菜单 = 权限表插一行 + 授权界面配置，**无需修改子系统四代码**（课题明确要求）。
- 自救防护：`menu.auth.grant`（保存授权）和 `menu.auth.user`（加载用户列表）的持有者不可被停/删，客户端对当前登录用户的这两项权限禁用「禁止」选项，服务端 `grantPermissions` 保底检查。

## 6. REST 接口设计

### 6.1 统一响应格式

```json
{
  "code": 0,
  "message": "success",
  "data": { }
}
```

| code | 含义 |
|------|------|
| 0 | 成功 |
| 401 | 未登录 / 令牌过期 |
| 403 | 无权限 |
| 400 | 参数校验失败（message 说明具体字段） |
| 409 | 业务冲突（如库存不足、代码重复） |
| 422 | 登录口令解密失败（服务端已换钥；客户端刷新公钥后自动重试一次，ADR-011） |
| 500 | 服务端异常 |

> **HTTP 状态恒 200**：业务成败不在状态行表达，一律以响应体 `code` 为准（客户端统一解析
> body 后按 code 分流，网络层异常另行处理）。本节 code 为应用层业务码，数字沿用 HTTP
> 语义仅为可读性，与状态行无关。

### 6.2 接口清单（节选）

| 方法 | 路径 | 功能 |
|------|------|------|
| POST | `/api/auth/login` | 登录（公开），返回 JWT + 权限码集合 |
| GET | `/api/auth/public-key` | 下发 RSA-2048 公钥（Base64），客户端登录前拉取并缓存用于加密口令（公开；ADR-011） |
| GET | `/api/auth/me` | 当前用户信息+最新权限集（启动恢复校验+权限刷新；受保护） |
| POST | `/api/auth/logout` | 注销（语义入口，公开） |
| GET | `/api/persons?name={字}&page=&size=` | 人员分页查询（支持单字模糊） |
| POST/PUT/DELETE | `/api/persons` `/api/persons/{id}` | 人员增删改；POST 支持可选 `createUser/username/password`，为 true 时同事务创建关联登录账号（FR-4-1） |
| GET | `/api/materials?keyword=&page=&size=` | 物料分页模糊查询 |
| POST/PUT/DELETE | `/api/materials` `/api/materials/{id}` | 物料增删改 |
| POST | `/api/stock/orders` | 提交进出仓单（单物料/多物料同一接口，明细数组长度 ≥ 1；进/出按 orderType 动态校验 menu.stock.in / menu.stock.out。事务与乐观锁在存储过程 `rg2402_11_12_13_order_create` 内（见 docs/sql/schema.sql SP 契约节），SP 出口码 409xx 映射 409，message 原样透传） |
| GET | `/api/stock/orders?dateFrom=&dateTo=&material=&operator=&remark=&orderType=&page=&size=` | 单据组合查询（服务端分页，需 menu.stock.query） |
| GET | `/api/stock/orders/{id}` | 单据详情：主表行 + 明细列表（含物料档案信息），需 menu.stock.query |
| GET | `/api/stock/person-options` | 经手人下拉选项（进出仓面板共用；持有 menu.stock.in / menu.stock.out 任一即可加载） |
| GET | `/api/stats/material-flow?from=&to=` | 物料流量统计（图表数据） |
| GET | `/api/stats/material-options` | 物料选项列表（统计/账本面板下拉用，避开档案查询接口） |
| GET | `/api/reports/monthly-orders/{yyyyMM}?format=excel\|word` | 导出月度进出仓单（Excel/Word，缺省 excel） |
| GET | `/api/reports/monthly-orders/{yyyyMM}/preview?page=&size=` | 月度进出仓单分页预览（导出前页面展示，同查询同排序） |
| GET | `/api/reports/ledger/{materialCode}/{yyyy}?format=excel\|word` | 导出仓库账本（Excel/Word，缺省 excel） |
| GET | `/api/reports/ledger/{materialCode}/{yyyy}/preview?page=&size=` | 仓库账本预览（物料摘要+期初结存+分页行） |
| GET | `/api/users?keyword=`；PUT `/api/users/{id}` | 用户模糊查询（keyword≤50 字符、LIKE 通配符已转义；匹配用户名/人员编号/真实姓名，缺省全量）/新增/修改（口令重置——admin 亦可改密但状态锁定恒启用；停用需保留至少一个启用账号且不能停用当前登录账号），需 `menu.auth.user` |
| GET | `/api/users/person-options` | 人员下拉选项（新增用户时选关联人员），需 `menu.auth.user` |
| DELETE | `/api/users/{id}` | 删除用户（同事务连带解除其角色关系；禁止删除当前登录账号），需 `menu.auth.user` |
| GET/POST | `/api/users/{id}/permissions` | 用户直接授权：GET 回显 allow/deny 集合；POST 全量覆盖 allow/deny（有效权限=allow−deny，不含角色继承，角色仅作标签），需 `menu.auth.grant` |
| GET | `/api/roles/permissions` | 权限资源列表（菜单项，授权界面用），需 `menu.auth.grant` |
| GET | `/api/version` | 客户端版本检测（自动升级） |

### 6.3 设计约定

1. 分页统一 `page`（从 1 起）+ `size`（默认 20，上限 100）参数，响应携带 `total`。
2. 所有写操作以 DTO 接收，`@Valid` 注解 + `BindingResult` 输出字段级错误信息。
3. 报表导出接口返回文件流（`Content-Type: application/octet-stream`），客户端经 FileChooser 保存后不自动打开，保存路径显示在面板状态栏，由用户自行打开。
4. 接口契约以本节 §6.2 清单 + wms-common 共享 DTO 为准；未引入 SpringDoc/OpenAPI（新增依赖需团队共识，见 AGENTS.md）。

## 7. 关键功能实现方案

### 7.1 档案管理（子系统一）

- 身份证号校验正则：`^\d{17}[\dXx]$`（最后位数字或 X，课题明确要求正则验证）；用户名/口令格式校验同样用正则，在客户端与服务端双重校验。
- 性别用单选/下拉（男、女），出生日期用 `DatePicker` 控件（课题要求日期控件）。
- 人员查询支持「姓名中任意单字」：`WHERE name LIKE CONCAT('%', ?, '%')`。
- 物料计量单位：下拉可选（件、套、公斤、吨、升、米、毫米、个）+ 允许自定义输入，用可编辑 `ComboBox` 实现。
- 物料代码自动生成（可选规则）或手动输入，服务端唯一性校验，重复返回 409。

### 7.2 进出仓管理（子系统二、三）

- 单物料与多物料共用一条提交接口：明细数组长度为 1 即单物料场景，界面两个入口共用同一后端。
- 事务边界：默认走存储过程（§5.2 第 5 条），校验、条件更新扣库存、写单据均在 SP 内，任一步失败整体回滚；应用层 `@Transactional` 版本仅作报告对比素材。
- 操作人默认取 JWT 中的当前登录用户；经手人从人员档案下拉选择（课题要求）。
- 同一单号内「进/出」类型由主表单选决定，服务端校验同单不混类型。
- 单据删除与修改同样走存储过程，库存同步冲正（删单/改小→回补，改大→再扣），防止「只删单不改库存」。

### 7.3 权限管理（子系统四）

- 登录流程：客户端提交用户名口令 → 服务端 BCrypt 比对 → 查询该用户有效权限（直授 allow − deny）→ 签发 JWT（含权限码）→ 客户端按权限码渲染菜单，无权菜单 `setVisible(false)` 且 `setDisable(true)` 双保险。
- 授权界面：单级直授模型——左侧用户列表、右侧权限逐项分配「允许 / 禁止」（全量覆盖保存），有效权限 = allow − deny；角色仅作展示标签（种子数据维护），不参与有效权限计算。
- 服务端接口级鉴权：自定义注解 `@RequirePermission("menu.xxx")` + 拦截器校验——即使客户端被绕过，接口仍然安全（答辩论述纵深）。
- 安全防护：删除/停用路径禁止移除最后一个持有 `menu.auth.grant` 或 `menu.auth.user` 的启用账号；授权保存时保底检查。

### 7.4 统计与报表（子系统五）

- 流量统计：服务端聚合查询返回 JSON，客户端用 JavaFX 自带 `BarChart`/`LineChart` 渲染；分析流动量最小物料直接在统计结果中排序得出。
- 月度进出仓单：EasyExcel 生成，含报表头（标题行、生成时间、制表人）、表格边框、按单号排序。
- 仓库账本：给定年份 + 物料，按日期行列出进仓、出仓、结存，iText 输出 PDF。
- 两个文件导出（月度单、账本）均带报表头与边框，排版对照课题「规范的报表」样例自查。

### 7.5 自动升级（补充功能，分工必选项）

实现路线采用课题提示的方法二（独立升级程序），流程：

```
主程序启动 → GET /api/version 比对版本号
  → 版本一致：正常进入登录
  → 版本更新：弹窗提示 → 用户确认后启动 Updater.exe 并退出主程序
      → Updater 从服务端下载新版安装包（HTTP）
      → 校验文件 MD5 → 替换主程序文件 → 重启主程序 → Updater 退出
```

- 版本号与下载地址由服务端 `/api/version` 下发，服务端改动即可控制发布节奏。
- Updater 是一个不含业务逻辑的极小 Java 程序，单独打包；主程序被占用无法自替换的问题由「先退主程序再替换」解决。

**发布流程（运维视角）**：

1. `./mvnw versions:set -DnewVersion=x.y.z -DgenerateBackupPoms=false`（版本单一来源，`version.txt` 经 resources filtering 随之注入主 jar）
2. `./scripts/package-appimage.sh x.y.z`——产物 `target/jpackage/WMS.app`（Windows 同参数），末尾打印主 jar 的 MD5
3. 主 jar（固定名 `wms-client.jar`）拷入服务端启动 CWD 下的 `downloads/` 目录（由 `WebMvcConfig` 映射到 `/download/**`，详见 ADR-008）
4. 版本号与 MD5 填入 `application.yaml` 的 `wms.update` 块并重启服务端（yaml 仅启动时读取，重启不可省）。客户端下次启动即检测到新版本

**升级包的替换粒度与文件名（实现约束，详见 ADR-008）**：主 jar 为 shade fat jar（含 wms-common 与 Jackson 等纯 Java 依赖）且**固定名 `wms-client.jar` 不带版本号**——jpackage 启动配置 `WMS.cfg` 写死 classpath 文件名，带版本号会导致升级后启动器找不到文件；版本信息由 jar 内 `version.txt` 承载。JavaFX 及其 native lib 不随升级变更（由打包的 `app/` 目录提供，升级需整包重装）。

### 7.6 RSA 加密通信（选做，已实现）

- 模式：服务端生成/加载密钥对（`RsaKeyHolder`），公钥经 `GET /api/auth/public-key` 动态下发（客户端 `RsaClient` 缓存，服务端换钥自动重拉）；登录口令以 RSA-2048/OAEP 公钥加密传输（`LoginRequest.encryptedPassword`），服务端私钥解密后走原 BCrypt 校验；令牌与普通业务数据仍走 JSON 明文。选型与候选对比见 ADR-011。
- 密钥管理：开发模式启动时临时生成 2048 位密钥对；生产配置 `wms.rsa.private-key-base64`（PKCS#8 Base64）固化，公钥由私钥 modulus 推导。
- 生产替代：部署时启用 HTTPS（Spring Boot 配置 SSL 证书即可），报告中说明「传输层加密 vs 字段级加密」的适用场景对比；应用层 RSA 为 defense-in-depth，两者可叠加。

## 8. 非功能性需求应对（考核点映射）

| 考核点 | 应对措施 | 验证方式 |
|--------|---------|---------|
| 事务处理 | 存储过程内事务 + 乐观锁，多物料单整体回滚；`CHECK` 约束兜底 | 演示：明细中第 3 条物料库存不足 → 整单失败，库存不变 |
| 异常处理 | 服务端 `@RestControllerAdvice` 统一转 code/message；客户端按错误码分类弹窗 | 构造各错误码场景截图入报告 |
| 人机界面 | Scene Builder 统一布局规范（间距、按钮位置、快捷键） | 对照课题「规范报表/合格界面」自查 |
| 大数据表检索优化 | 全量查询一律分页；高频字段建索引；预生成 10 万条测试数据 | 报告附分页前后响应时间对比 |
| 网络通信 | JSON 封装 +（选做）RSA/HTTPS | 报告附三种封装字节数实测对比 |
| 多用户并发冲突 | 条件更新乐观锁防超卖 | 双客户端并发出仓演示 |
| 功能时空优化 | 连接池复用、批量插入明细、索引覆盖 | 答辩讲解 + 报告分析 |

## 9. 工程结构（单仓库四模块）

```
wms/
├── pom.xml               # 根 pom（SB parent 继承链 + 聚合）
├── wms-server/          # Spring Boot 服务端（独立 Maven 模块）
│   ├── pom.xml
│   └── src/main/java/...
├── wms-client/          # JavaFX 客户端（独立 Maven 模块）
│   ├── pom.xml
│   ├── src/main/java/...      # Controller、HTTP 客户端、DTO
│   └── src/main/resources/fxml/  # 界面文件
├── wms-common/          # 两端共享 DTO / 常量 / Result<T>
├── wms-updater/         # 独立升级器（纯 JDK + Swing，替换主 jar 并重启主程序）
├── docs/                # 需求、技术方案、开发规范、SQL 脚本
├── scripts/             # jpackage 打包脚本、图标矢量源
└── .gitignore
```

环境搭建与跨平台协作规范、分支与合并规范统一见 [`CONTRIBUTING.md`](CONTRIBUTING.md) §0、§2、§8。

## 10. 开发计划与分工

按「每人一个子系统纵向负责（界面 + 接口 + 表）」分工，避免按层横向切分导致的集成地狱：

| 阶段 | 周次 | 内容 |
|------|------|------|
| 环境与骨架 | 第 1-3 周 | 仓库初始化、两端工程骨架、CI 与协作规则、登录垂直切片（客户端→服务端→数据库全链路模板）、全量表结构与存储过程签名定稿 |
| 子系统并行开发 | 第 4-5 周 | zheng-qifan：人员/物料档案（FR-1）+ 登录与权限（FR-4）；Desireless11：进出仓（FR-2 单物料 + FR-3 多物料）；Famiglistimo-yuan：统计报表（FR-5）+ 自动升级（FR-6） |
| 集成与联调 | 第 6 周 | 全流程串联、异常场景补全、10 万级测试数据灌入、性能对比实测、Windows 打包、阶段检查 |
| 开发报告 | 第 7 周 | 报告撰写（含复杂问题识别与方案对比章节）、答辩演练 |

每位成员至少独立负责一个「多物料进仓 / 多物料出仓 / 权限管理 / 自动升级」中的功能（课题分工要求），上表已覆盖：zheng-qifan（权限管理）、Desireless11（多物料进出仓）、Famiglistimo-yuan（自动升级）。

## 11. 风险与边界

1. **JavaFX 界面美观度**：默认控件朴素，需投入统一 CSS 样式（`resources/styles.css` 全局美化）；接受「工整清晰」而非「炫酷」的定位。
2. **存储过程要求**：课题原文硬性要求进出仓走存储过程（FR-2-8 / FR-3-6），本方案**以存储过程为默认实现**（事务提交/回滚与乐观锁均在 SP 内，锁与事务不分离），应用层事务版本仅作为报告中的方案对比素材（§5.2 第 5 条）。
3. **RSA 选做的工期风险**：优先级排在所有必选功能之后，第 6 周仍未有余力则只保留 HTTPS 部署演示。
4. **打包只限 Windows**：jpackage 不支持交叉编译，最终打包绑定在 Windows 成员机器；打包预演提前到骨架期完成一次，避免期末单点故障。
5. **适用边界**：本方案面向课程场景（2-3 人团队、单库单服务、几十并发以内）；若扩展到真实生产（高并发、多仓库、云端部署），需引入网关、缓存与消息队列，报告中作为「可扩展性」讨论素材。

## 元信息

- 目标读者：本课程开发小组全体成员（Java 初中级）与指导教师
- 前置知识：Java 基础、Maven 基本用法、SQL 基本语法
- 技术栈版本：JDK 21（LTS，发行版不限）、JavaFX 21.0.x LTS、Spring Boot 4.0.8、MyBatis-Plus 3.5.x、MySQL 8.x（≥ 8.0.16）
- 预计阅读时间：15 分钟
