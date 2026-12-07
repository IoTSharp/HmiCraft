# HmiCraft · 可编程人机界面平台协作约定

## 名称、知识和商业边界

- 中文名称为“可编程人机界面平台”，英文品牌为 HmiCraft；GitHub `IoTSharp/HmiCraft` 已建立，用户最新明确要求保持公开。品牌不加 IoTSharp 前缀。当前 `HmiStudio` 技术标识和 `.hmistudio.json` 保持兼容，不能为文档改名而静默破坏现有工程。
- 项目知识保存于 `docs/knowledge/`，以 `decisions.md` 追溯确认来源和路线任务；不把项目知识写入机器全局记忆。新决定同步知识库、ROADMAP、README、CHANGELOG、HANDOFF，历史提案不能覆盖后续用户决定。
- 用户确认面向开发者/小团队与设备厂商，自售设备、支持第三方 OEM、提供定制服务。社区基础闭环、商业效率工具、量产硬件资料和客户专属成果分开管理，详见知识库。
- 开源范围是规划基线，MIT/MPL-2.0/商业许可的文件分配仍需定稿；不在未完成权属与第三方检查时添加全仓 LICENSE 或宣称已开源发行。源码公开、取得许可、设备通过、对外发布分别记录。
- 通用平台修复与客户业务代码分开；客户工艺/配方/凭据、量产生产资料和未获授权资源不得混入公共仓库。OEM 贴牌、兼容接入、硬件设计授权、品牌认证不互相替代。

## 目标与事实边界

- 2026-12-07 的 D41 将活动路线改为 AI-first 的 C/LVGL 生成式 HMI，2026-12-08 的 D42 保留并演进 `external/LvglEditor` 作为生成式 UI 与 Web 设计器之间的主要参考和承载工作台。新的生成器和设备合同见 `docs/adr/0004-generative-ui-lvgl.md` 与 `docs/design/generative-ui-lvgl.md`。
- 原有跨平台桌面切片使用 .NET 10 / Avalonia，核心不依赖桌面 UI。`external/LvglEditor` 的 Web 画布、组件库、预览和交互层属于活动参考与集成面，旧三目标输出和 PR 记录按历史证据追溯；D42 之后的新生成器通过稳定 IR/profile 接入，不整体删除或另造平行 Web 设计器。现有 C# 切片与工程兼容基线保留。
- `external/LvglEditor` 固定上游提交接入。后续改动按实际 diff、依赖权属和验证结果选择性采纳，不能把 GitHub 可合并状态当作设备能力证明。删除、替换或迁移其内容前必须完成独立 diff、资源和验证检查。
- D41 活动路线由父仓维护 `hmicraft.genui/1`、组件目录、C/LVGL lowering、纯 C runtime 和设备验收。不得把 OpenUI Web renderer、网络 query 或任意模型代码带入 MCU。历史三目标生成器仍按旧文档追踪，不能与新 C/LVGL 合同混写。
- D43 的源码判断限定复用范围：LvglEditor 的 Web 画布、组件/资源工作台、host preview、profile/预算和 C source-map 可作为活动参考；流式模型协议、HmiSceneIR、目标编译、纯 C runtime 和板卡验收必须有 HmiCraft 自己的证据。
- 研究覆盖多类商业与开源产品；具体样本身份、原始资料和详细回执存放在仓库外的独立本地研究目录。源安装只读，分析输出必须显式指定私有目录；不把身份映射写入仓库。仓库采用匿名来源编号、功能结论与本项目选择，不写竞品名称、识别路径、型号或可回查的源文件摘要。实际采用的开源依赖与许可归属仍准确标注；详见研究规范。
- 区分文档声明、静态配置、PE 事实、REA Evidence、原程序运行、新实现测试和真实硬件证明。
- 不把目录名、字符串、导出名称或成功构建当作行为/格式/硬件兼容证明。
- 原工程兼容、宏兼容和原设备交付是独立路线；当前 `.hmistudio.json` 是新格式。

## 设计器与设备执行层分工

- 活动实现只围绕宿主端组件目录、受限流、`hmicraft.genui/1`、确定性 LVGL lowering 和纯 C runtime 展开。模型输出必须经过 schema、能力、布局、资源、事件和内存预算校验，设备端不能运行模型、JavaScript、Web renderer 或任意脚本。
- D32～D40 曾确认 C/LVGL、LispBM/VESC、BASIC/IoTEmbedded 三条输出主线和各自用户代码隔离，这些规则保留给历史工程追溯。D41 活动范围只实现 C/LVGL 生成式 HMI，旧工程、C 宏、旧屏下装继续后置。
- 活动生成结果使用稳定控件 ID、source map、snapshot 和结构 diff。历史 BASIC 生成代码与用户事件代码的隔离规则仍适用于旧路线，不扩展新的 BASIC 后端。
- IoTEmbedded 以 `external/IoTEmbedded` 固定 Git 子模块引入；通用 MCU/RTOS/BSP、显示/输入驱动、GPIO/ADC/PWM/总线/协议、BASIC 内核与存储改进归子项目，遵守其 AGENTS。
- 本仓 `firmware/` 拥有纯 C 的 HMI 控件封装、LVGL port、脚本 HMI 扩展、包/事件/变量/IO绑定及产品集成。IoTEmbedded 不得反向依赖本仓或 HMI 包格式；不复制永久私有版通用驱动。
- 普通界面变化更新资源/脚本包；新增原生控件/API/驱动才要求固件升级。编辑 schema、包格式、runtime/API、board profile 和 LVGL/框架版本分别管理。
- BASIC 持续事件调度必须有预算/取消/让出；UI任务独占普通 LVGL 调用，外设工作不得阻塞刷屏。高速计数交给硬件，首版不承担轴运动闭环。
- 首版 OPC UA 经独立网关转 Modbus/TCP，不把 native OPC UA 栈放入 MCU；网关值/质量/时间戳/写反馈必须有端到端合同。
- 硬件候选/预算、参考配置、源码能力、主机测试、板卡/工业验收分别记录。没有实测不宣称 FPS、内存余量、全部传感器兼容或工业认证。
- 子模块修改先独立验证/提交，父仓只更新可获取的固定 gitlink；不使用自动追新。不得把未提交脏子模块写成可复现依赖。

## 结构与实现

- `src/HmiStudio.Core`：文档、校验、源生成 JSON、离线模拟；不能引用 Avalonia 或旧的设备 DLL。
- `src/HmiStudio.Desktop`：Avalonia 编辑工作台；所有文件异步操作须阻止编辑与工程切换重入，失败不能清除未保存状态。
- `tests/HmiStudio.Core.Tests` 是可执行合同测试，使用 `dotnet run`，不能误报为 `dotnet test` 已运行。
- 代码 nullable/编译警告作为错误；依赖使用中央固定版本。未知 schema/字段拒绝，不能在持久化时静默丢失。
- 改行为或验收边界时同步 README、ROADMAP、CHANGELOG 和 HANDOFF。
- 不拷贝原软件资源到新产品、不添加未经决定的 LICENSE，不发布原二进制和提取文档。

## 验证与交接

- 有界入口 `eng/verify.ps1`；最终树需要 Release build、核心合同测试、format verify。桌面改动还要执行 Windows GUI smoke 并检查截图。
- Linux/macOS 需在各自宿主验证窗口、字体、文件选择、输入法、DPI、保存与模拟；Windows smoke 不能代表它们通过。
- 保留失败和后续成功回执。最终报告写准确路径、退出码、未验证部分和进程/临时资源状态。
- 工作区最初没有 Git；子模块接入时已本地初始化。每轮核对当前提交/远端状态，不能沿用旧状态或声称未完成的提交/发布。先检查并保留其他会话改动，精确限定本任务文件。

## 机器规则

继承用户提供的机器级约束：只用 `C:\Program Files\PowerShell\7\pwsh.exe`；循环、搜索、重试均同时限定次数/文件数与墙钟；记录任务进程 PID、创建时间、完整命令和父链，只清理核实归属的树，不按名称杀进程。工具发现用 PATH、已知配置或小目录，禁止大目录扫描；不使用或安装 Graphify。外网直连失败仅对该请求回退 `http://127.0.0.1:7890`。本机无 Windows gcc，不扫描寻找。分析不能自动扩展成设备下载、固件更新或 PLC 写入。
