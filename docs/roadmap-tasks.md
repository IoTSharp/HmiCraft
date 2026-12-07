# HmiCraft · 路线图子任务清单

更新：2026-12-07，Asia/Shanghai。D41 将活动路线转为 AI-first 的 C/LVGL 生成式 HMI。原 [主路线图](../ROADMAP.md) 的 **113 个历史主任务和 376 个历史子任务**继续保留以追溯旧实现；本页新增 GENUI-01～10 活动任务，它们是新的生成器、纯 C runtime 和设备验证合同。

LvglEditor 的实施细化已在子仓路线中保留为历史记录。新活动任务不在子仓另建生成器，父仓直接维护 `hmicraft.genui/1`、C/LVGL lowering、纯 C runtime 和设备验收。

## GENUI · OpenUI-inspired 生成式 LVGL HMI

依据：[ADR 0004](adr/0004-generative-ui-lvgl.md)、[生成式 UI 设计](design/generative-ui-lvgl.md)。

### GENUI-01

**交付：组件目录、设备 profile 与 prompt 编译。状态：🟡 `partial`。** 已实现首版组件/属性白名单和 profile/预算模型；prompt 编译与完整 OpenUI library schema 待实现。

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-01.01 | 注册首版 LVGL 组件 | `screen/panel/label/button/bar/switch/image` 的 props、事件、native lowering 和资源约束可序列化 | 无 |
| GENUI-01.02 | 冻结 `hmi-lvgl-c/1` profile | LVGL/API、屏幕、旋转、颜色、输入 ABI、buffer、节点/文本/资源/事件预算齐全 | GENUI-01.01 |
| GENUI-01.03 | 生成模型提示合同 | 只暴露已注册组件、白名单动作和 profile 预算，凭据不进入项目 | GENUI-01.01、GENUI-01.02 |

### GENUI-02

**交付：受限流 parser、增量合并与取消。状态：🟡 `partial`。** 已实现有界 `Kind id key=value` parser、取消、未知组件/属性拒绝；完整 OpenUI Lang adapter 和增量 patch merge 待实现。

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-02.01 | 解析首版逐行 statement | 支持 `Kind id key=value`、行号、引号转义和 bounded input；OpenUI Lang root/表达式兼容待后续 adapter | GENUI-01 |
| GENUI-02.02 | 实现流式状态 | incomplete、unresolved、orphaned、errors 有固定诊断，流块和总时间有界 | GENUI-02.01 |
| GENUI-02.03 | 合并增量 patch | 按稳定 statement/component ID 合并，重复定义、任意函数和未知组件拒绝 | GENUI-02.01 |

### GENUI-03

**交付：`hmicraft.genui/1` HmiSceneIR。状态：🟡 `partial`。** 已实现 profile/几何/绑定/资源/预算拒绝和原子 snapshot；独立 IR schema、迁移和 provenance 待实现。

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-03.01 | 定义 IR schema | pages、nodes、semantic role、layout、style、bindings、events、resources、budgets、provenance 有版本 | GENUI-02 |
| GENUI-03.02 | 实现 schema/引用/预算校验 | 未知字段、未来版本、重复 ID、悬空绑定、深度/节点/文本/资源超限拒绝 | GENUI-03.01 |
| GENUI-03.03 | 实现语义布局解析 | stack/grid/flow 和 bounded-absolute 在 profile 内生成稳定整数像素 | GENUI-03.02、GENUI-01.02 |

### GENUI-04

**交付：patch 事务、snapshot、diff 和 source map。状态：🟡 `partial`。** 已实现 bounded create/set/remove、操作预算、确定性 source 重序列化和失败保留原 source；结构 diff、锁定、provenance/source map 待实现。

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-04.01 | 原子 Apply/拒绝 | 任一 patch 错误保持旧 snapshot，成功 Apply 只有一个可撤销提交 | GENUI-03 |
| GENUI-04.02 | 结构 diff 与锁定 | 用户可锁定节点/绑定/事件，模型不能覆盖锁定内容 | GENUI-04.01 |
| GENUI-04.03 | provenance/source map | 请求 hash、model/provider、patch、IR、C 文件行号和 artifact hash 可回查 | GENUI-04.01 |

### GENUI-05

**交付：语义布局解析与 LVGL native lowering。状态：🟡 `partial`。** 已实现 bounded-absolute 整数几何；stack/grid/flow、完整 native capability mapping 和布局诊断待实现。

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-05.01 | 解析 stack/grid/flow | 在 profile 屏幕和最小尺寸约束内生成稳定整数矩形 | GENUI-03.03、GENUI-01.02 |
| GENUI-05.02 | 映射 LVGL native 控件 | 语义角色只展开到 profile 允许的 LVGL 控件和 API | GENUI-01.01、GENUI-03.02 |
| GENUI-05.03 | 处理布局诊断 | 越界、重叠策略、不可满足约束和整数舍入有固定结果 | GENUI-05.01 |

### GENUI-06

**交付：确定性 C/LVGL lowering、资源和 manifest。状态：🟡 `partial`。** 已实现 bounded-absolute 几何、确定性 `ui_generated.c/.h` 文本和 host manifest/hash；资源、设备包和 source map 待实现。

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-06.01 | 生成对象树和样式 | 固定 IR 生成 `ui_generated.c/.h`，对象创建、属性和生命周期顺序稳定 | GENUI-03、GENUI-04 |
| GENUI-06.02 | 生成绑定和事件 | 只输出固定变量绑定和动作 ID，拒绝任意 C/脚本片段 | GENUI-06.01 |
| GENUI-06.03 | 生成资源和 manifest | host manifest 已包含 profile、display、provenance 和 artifact hash；图片/字体/索引、设备包和 source map 待实现 | GENUI-06.01 |

### GENUI-07

**交付：纯 C 包校验与 LVGL runtime。状态：⬜ `planned`。** 尚未创建固件模块，需等待 LVGL 版本、ABI 和板卡 profile 冻结。

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-07.01 | package verifier/loader | schema、profile、LVGL/API、长度、哈希、资源和代际拒绝向量通过 | GENUI-06 |
| GENUI-07.02 | UI 任务与事件预算 | LVGL 调用只在 UI 任务，事件有容量/超时/取消/重入处理 | GENUI-07.01 |
| GENUI-07.03 | 激活与回滚 | 新旧包原子切换，损坏、断电和启动失败回到上一版本 | GENUI-07.01 |

### GENUI-08

**交付：主机/设备预览和具名板卡验证。状态：⬜ `planned`。**

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-08.01 | host LVGL/framebuffer 预览 | 同一 C runtime 和固定输入轨迹可重放，结果不推导实板通过 | GENUI-06、GENUI-07 |
| GENUI-08.02 | 具名板卡闭环 | 触摸、变量、报警、资源和回滚有设备版本/屏幕/profile 回执 | GENUI-08.01 |

### GENUI-09

**交付：异常语料和可重复性。状态：🟡 `partial`。** 已有 17/17 核心合同，覆盖未知输入、源大小、取消、屏幕分配、manifest、patch 和 C 确定性；多层 fixtures、资源和 runtime 门禁待实现。

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-09.01 | malformed/预算/超时 fixtures | 流、IR、C、资源和包每层有拒绝/取消/恢复案例 | GENUI-02、GENUI-03、GENUI-07 |
| GENUI-09.02 | deterministic/reproducibility | 相同请求/profile/输入生成同一 IR、C 和资源 hash | GENUI-04、GENUI-06 |

### GENUI-10

**交付：OpenUI 依赖和发行治理。状态：⬜ `planned`。**

| ID | 交付 | 验收 | 前置 |
|---|---|---|---|
| GENUI-10.01 | OpenUI 依赖与 telemetry 审查 | MIT、依赖树、离线构建和 telemetry 配置有结论后再决定直接依赖 | GENUI-01、GENUI-02 |

## 编号、状态与使用规则

历史主任务采用 `E0-04`，历史子任务采用 `E0-04.01`，后续只追加编号，不重排已引用的 ID。当前活动任务使用 `GENUI-01.01` 这样的独立编号。这里的编号是本地交付标识，不是 GitHub issue 编号。旧子仓 `GEN` 只用于历史追溯，活动生成器由父仓维护。

| 标记 | 状态 | 完成边界 | 子任务数 |
|---|---|---|---|
| 📘 | `done-doc` | 需求、方案或知识已写入文档；实现另验 | 15 |
| ✅ | `done-local` | 明确列出的本地实现、检查或已存本地回执通过 | 54 |
| 🌐 | `done-remote` | 明确列出的远端合并、CI 或部署回执已存 | 2 |
| 🟡 | `partial` | 已有一部分，仍有明确缺口，不表示当前正在执行 | 2 |
| ⬜ | `planned` | 待实施或待指定环境验收 | 303 |

主任务状态沿用已有证据：19 项文档/本地完成、16 项部分完成、78 项待实施。主任务与子任务是两层视图，数量不能相加计算进度；子任务等权也不能代表工作量百分比。一个局部 ✅ 或 🌐 不关闭整条输出、runtime 或设备链路。

每行是一份可独立交付和验收的工作：交付结果、关闭条件及直接前置一起记录。引用子任务时只依赖该行；引用主任务或 R 系列时依赖该完整交付。已完成行的前置关系用于追溯已有证据，不要求重做历史交付。共用功能通过一次合同，三种目标的编译/解释执行/实板结果仍分别保留。

未来标记完成时，补充对应提交、固定环境、命令与退出码、报告路径和未测范围；失败及后续成功分别保存。本次细化文档并校验引用，父仓 .NET 与子仓文档/Vitest/完整构建回归通过；浏览器、远端和 Windows GUI 结果继续引用下列已存报告的原时间与范围。

## D41 当前可派发队列

| 顺序 | 先关闭的活动任务 | 出口条件 |
|---|---|---|
| 1 | [GENUI-01](#genui-01)、[GENUI-02](#genui-02) | 组件目录、profile 和有界 parser 固定 |
| 2 | [GENUI-03](#genui-03)、[GENUI-04](#genui-04) | HmiSceneIR、引用预算和原子 Apply 有合同 |
| 3 | [GENUI-06](#genui-06)、[GENUI-09](#genui-09) | C 文本、事件白名单和异常语料可重复 |
| 4 | [GENUI-07](#genui-07)、[GENUI-08](#genui-08) | 纯 C loader、host LVGL/framebuffer 预览与证据边界固定 |
| 5 | [GENUI-08](#genui-08)、[GENUI-07](#genui-07)、[GENUI-10](#genui-10) | 具名板卡、回滚、依赖和 telemetry 决策闭合 |

## 历史路线近期可派发队列

| 顺序 | 先关闭的子任务 | 出口条件 |
|---|---|---|
| 1 | [E0-04.01](#e0-04-01)、[E0-04.02](#e0-04-02)、[E0-04.03](#e0-04-03)、[E0-04.04](#e0-04-04)、[E0-04.05](#e0-04-05) | 版本/API/包/IO固定向量及三个仓库会签 |
| 2 | [LVE-04.01](#lve-04-01)、[OUT-05.01](#out-05-01)、[LVE-05.01](#lve-05-01)、[LVE-05.02](#lve-05-02) | 实际HmiCraft入口接入统一工作台、目标与profile |
| 3 | [IEB-01](#ieb-01)、[IEB-05](#ieb-05)、[IEB-06](#ieb-06)、[IEB-11](#ieb-11) | 通用主机/BASIC/存储合同可构建并有预算取消 |
| 4 | [HMI-03.05](#hmi-03-05)、[HMI-04](#hmi-04)、[HMI-05](#hmi-05)、[HMI-06.03](#hmi-06-03)、[HMI-09.03](#hmi-09-03) | 正式包可被同一C runtime消费并运行真实LVGL对象 |
| 配套硬件线 | [E0-05](#e0-05)、[INT-01](#int-01)、[IEB-08](#ieb-08) | 具名首板/屏/工具链/profile及资源测量固定 |
| 5 | [HMI-07](#hmi-07)、[HMI-08](#hmi-08)、[INT-03](#int-03) | 真实输入/IO、包更新和重启回读闭环 |
| 6 | [HMI-10](#hmi-10)、[INT-04](#int-04)、[INT-05](#int-05) | 网关质量/写反馈、故障恢复及并发测量有独立证据 |

主机闭环使用固定主机 profile 和可注入的通用存储/时钟/外设服务，先验证相同 BASIC 内核、包和 LVGL；实际 board profile、DMA、引脚、资源余量和断电恢复在板卡线独立关闭。主机通过不增加设备完成标记。

依赖满足后分别推进 [OUT-02](#out-02) 的三个 C profile 构建、[OUT-03](#out-03) 的解释器/VESC 路线、[OUT-04](#out-04) 的 BASIC runtime 路线。许可 [LVE-02](#lve-02)/[GOV-04](#gov-04) 在对应公开制品发行前关闭。旧工程、旧宏和旧屏路线继续后置；账户、云协作、服务器编译不进入本次 MVP 的前置清单。

## GOV · 名称、知识、仓库和发行治理

已有依据与边界：[决策登记](knowledge/decisions.md)、[仓库与命名](knowledge/repository-and-naming.md)、[匿名化验证](verification-research-anonymization-2026-10-10.md)。

### GOV-01

**交付：项目知识库与决策登记。状态：📘 `done-doc`。** 主归属：产品/架构。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| GOV-01.01 | 📘 done-doc | <a id="gov-01-01"></a>建立项目知识入口 | 知识库区分确认、规划、源码事实与待定项 | 无 |
| GOV-01.02 | 📘 done-doc | <a id="gov-01-02"></a>登记决策及追溯关系 | D01～D38关联路线与职责；本次编号规则补D39 | [GOV-01.01](#gov-01-01) |
| GOV-01.03 | 📘 done-doc | <a id="gov-01-03"></a>连接路线、README和交接 | 各入口能定位同一任务及历史证据 | [GOV-01.02](#gov-01-02) |

### GOV-02

**交付：HmiCraft 英文名与中文名、产品族。状态：📘 `done-doc`。** 主归属：产品。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| GOV-02.01 | 📘 done-doc | <a id="gov-02-01"></a>冻结中英文品牌 | HmiCraft及中文名已确认，组织归属另列 | 无 |
| GOV-02.02 | 📘 done-doc | <a id="gov-02-02"></a>记录技术标识兼容边界 | HmiStudio与.hmistudio.json暂保留，迁移另验 | [GOV-02.01](#gov-02-01) |

### GOV-03

**交付：IoTSharp/HmiCraft 仓库及初始推送。状态：✅ `done-local`。** 主归属：仓库维护。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| GOV-03.01 | ✅ done-local | <a id="gov-03-01"></a>建立父仓并完成首次推送回读 | 已存首次推送及main回读记录；不声明本轮重新推送 | 无 |
| GOV-03.02 | ✅ done-local | <a id="gov-03-02"></a>核对固定子模块提交 | 本地gitlink与HEAD一致；可获取性见原交付回执 | [E0-02.01](#e0-02-01)、[LVE-01.01](#lve-01-01) |
| GOV-03.03 | ✅ done-local | <a id="gov-03-03"></a>登记公开可见性决定 | D31和原回读记录区分初始私有、后续公开 | [GOV-03.01](#gov-03-01) |

### GOV-04

**交付：分目录许可、第三方清单和贡献政策。状态：⬜ `planned`。** 主归属：发布/权属。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| GOV-04.01 | ⬜ planned | <a id="gov-04-01"></a>盘点源码、资源和生成输出权属 | 逐目录列作者、来源、许可与缺口 | [LVE-02.01](#lve-02-01) |
| GOV-04.02 | ⬜ planned | <a id="gov-04-02"></a>定稿分目录许可与notice | MIT/MPL-2.0及商业范围经权属检查后落文件 | [GOV-04.01](#gov-04-01)、[GOV-05](#gov-05) |
| GOV-04.03 | ⬜ planned | <a id="gov-04-03"></a>明确模板及生成代码许可 | 用户手写模块、模板与产物条款可独立追溯 | [GOV-04.02](#gov-04-02) |
| GOV-04.04 | ⬜ planned | <a id="gov-04-04"></a>建立贡献与发行检查规则 | 贡献权属声明及第三方清单进入发行检查 | [GOV-04.03](#gov-04-03) |

### GOV-05

**交付：开源、商业、客户与生产资料边界。状态：📘 `done-doc`。** 主归属：产品/架构。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| GOV-05.01 | 📘 done-doc | <a id="gov-05-01"></a>界定社区基础闭环 | 基础设计、接口与设备路径的开放范围有文档 | 无 |
| GOV-05.02 | 📘 done-doc | <a id="gov-05-02"></a>界定商业、客户与生产资料 | Pro、客户专属、私钥及量产资料独立管理 | [GOV-05.01](#gov-05-01) |

### GOV-06

**交付：社区源码公开与正式发行检查。状态：🟡 `partial`。** 主归属：发布/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| GOV-06.01 | ✅ done-local | <a id="gov-06-01"></a>完成源码匿名公开内容检查 | 匿名化及历史检查见原验证；许可不由公开状态推导 | [GOV-08](#gov-08) |
| GOV-06.02 | ⬜ planned | <a id="gov-06-02"></a>形成源码发行候选清单 | 源码、依赖、notice及固定子模块可复现 | [GOV-04](#gov-04)、[LVE-02](#lve-02) |
| GOV-06.03 | ⬜ planned | <a id="gov-06-03"></a>验证版本兼容和恢复 | 编辑器、包、API与设备范围逐项列通过或未测 | [GOV-06.02](#gov-06-02)、[INT-04](#int-04)、[R9-04](#r9-04) |
| GOV-06.04 | ⬜ planned | <a id="gov-06-04"></a>执行正式发行检查 | 候选制品、说明及授权回执齐备后独立发布 | [GOV-06.03](#gov-06-03) |

### GOV-07

**交付：品牌与技术标识迁移。状态：⬜ `planned`。** 主归属：各端维护者。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| GOV-07.01 | ⬜ planned | <a id="gov-07-01"></a>建立品牌与技术名映射 | UI、程序集、路径、扩展名和兼容入口有迁移表 | [GOV-02](#gov-02) |
| GOV-07.02 | ⬜ planned | <a id="gov-07-02"></a>迁移对外品牌文案 | 中文与HmiCraft呈现统一，工程标识按兼容表处理 | [GOV-07.01](#gov-07-01)、[LVE-04](#lve-04) |
| GOV-07.03 | ⬜ planned | <a id="gov-07-03"></a>验收旧工程及宿主回归 | 旧文件重开、Web旅程和涉及的桌面smoke通过 | [GOV-07.02](#gov-07-02) |

### GOV-08

**交付：匿名研究表达、外部本地资料与历史清理。状态：✅ `done-local`。** 主归属：研究/仓库维护。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| GOV-08.01 | ✅ done-local | <a id="gov-08-01"></a>匿名化当前研究文档 | 仓库只留来源编号、能力结论及本项目选择 | 无 |
| GOV-08.02 | ✅ done-local | <a id="gov-08-02"></a>隔离私有研究资料 | 原始材料与身份映射移至仓库外；盘点脚本参数化 | [GOV-08.01](#gov-08-01) |
| GOV-08.03 | ✅ done-local | <a id="gov-08-03"></a>清理并核对可达历史 | 原验证保留重写、带lease推送及零命中回执 | [GOV-08.02](#gov-08-02) |

### GOV-09

**交付：多类商业与开源方案统一任务集比较。状态：⬜ `planned`。** 主归属：产品/研究。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| GOV-09.01 | ⬜ planned | <a id="gov-09-01"></a>冻结统一比较任务集 | 六控件、变量、事件、资源、保存、交付与恢复同口径 | [GOV-05](#gov-05)、[GOV-08](#gov-08) |
| GOV-09.02 | ⬜ planned | <a id="gov-09-02"></a>采集匿名分层研究证据 | 资料、源码、运行和设备分别记录，详细来源私有 | [GOV-09.01](#gov-09-01) |
| GOV-09.03 | ⬜ planned | <a id="gov-09-03"></a>形成平台选择及验收差距 | 每项结论链接路线编号，避免新增未证实能力 | [GOV-09.02](#gov-09-02) |

## LVE · 在线编辑器接入与 PR 选择

已有依据与边界：[三目标整合回执](verification-pr3-2026-10-11.md)、[固定子仓 GEN 路线](../external/LvglEditor/ROADMAP.zh-CN.md)。原 CI/Pages 和浏览器结果采用该报告的时间边界，本轮未重新联网回读或重跑 Web。

### LVE-01

**交付：LvglEditor 固定子模块与事实基线。状态：✅ `done-local`。** 主归属：HmiCraft 集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-01.01 | ✅ done-local | <a id="lve-01-01"></a>接入固定Web子模块 | 接入基线0d0d62f；沿用上游源码与独立仓库 | 无 |
| LVE-01.02 | ✅ done-local | <a id="lve-01-02"></a>固定修订后的可获取提交 | 当前gitlink/HEAD为0ef198a；原远端回执可追溯 | [LVE-03.03](#lve-03-03) |

### LVE-02

**交付：上游源码/资源/WASM 许可与来源。状态：⬜ `planned`。** 主归属：维护者/发布。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-02.01 | ⬜ planned | <a id="lve-02-01"></a>核对LvglEditor代码权属结论| README声明与缺LICENSE问题有来源和处理结论；跨仓追踪：[GEN-06.10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-10) | [LVE-01](#lve-01) |
| LVE-02.02 | ⬜ planned | <a id="lve-02-02"></a>核对字体图标及WASM来源清单| 资源逐项列原作者、版本、许可与再分发条件；跨仓追踪：[GEN-06.10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-10) | [LVE-02.01](#lve-02-01) |
| LVE-02.03 | ⬜ planned | <a id="lve-02-03"></a>协调发行归属材料闭合| 权属确认后补notice/许可，不能擅自重授权；跨仓追踪：[GEN-06.10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-10) | [LVE-02.02](#lve-02-02) |

### LVE-03

**交付：PR #2/#3 选择性采纳。状态：🟡 `partial`。** 主归属：编辑器维护。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-03.01 | 🌐 done-remote | <a id="lve-03-01"></a>修订PR3并取得正式合并回执 | GEN-11；原报告记录9e458f8合并、head及时间；跨仓追踪：[GEN-11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-11) | 无 |
| LVE-03.02 | ✅ done-local | <a id="lve-03-02"></a>补修Node20包哈希回归 | 保留首次Pages失败；跨realm哈希补修源码与合同已测；跨仓追踪：[GEN-11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-11) | [LVE-03.01](#lve-03-01) |
| LVE-03.03 | 🌐 done-remote | <a id="lve-03-03"></a>保存最终main与CI/Pages回执 | 原报告记录0ef198a回读和最终CI/部署成功，设备仍未验；跨仓追踪：[GEN-11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-11) | [LVE-03.02](#lve-03-02) |
| LVE-03.04 | ⬜ planned | <a id="lve-03-04"></a>选择PR2菜单与宿主适用改动 | 独立差异/包源/平台评审，不由PR3合并推导通过；跨仓追踪：[GEN-11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-11) | [LVE-10](#lve-10) |

### LVE-04

**交付：在线主入口与离线/桌面共用 UI 方案。状态：⬜ `planned`。** 主归属：产品/前端/.NET。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-04.01 | ⬜ planned | <a id="lve-04-01"></a>建立HmiCraft Web产品入口 | 同一LvglEditor工作台挂载；C#兼容合同保留；跨仓追踪：[GEN-02.09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-09)、[GEN-10.03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-03)、[GEN-10.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-05) | [LVE-08.01](#lve-08-01)、[LVE-08.02](#lve-08-02) |
| LVE-04.02 | ⬜ planned | <a id="lve-04-02"></a>验收浏览器本地工程消费流程| 新建、编辑、文件导入导出及未保存保护旅程通过；跨仓追踪：[GEN-02.09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-09)、[GEN-10.03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-03)、[GEN-10.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-05) | [LVE-04.01](#lve-04-01)、[OUT-05.01](#out-05-01) |
| LVE-04.03 | ⬜ planned | <a id="lve-04-03"></a>验收离线缓存与崩溃恢复| 断网、关闭重开、缓存升级及冲突可恢复原文档；跨仓追踪：[GEN-02.09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-09)、[GEN-10.03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-03)、[GEN-10.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-05) | [LVE-04.02](#lve-04-02) |
| LVE-04.04 | ⬜ planned | <a id="lve-04-04"></a>确定桌面与本地桥边界 | 按实际文件/设备访问缺口选宿主，复用同一UI；跨仓追踪：[GEN-02.09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-09)、[GEN-10.03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-03)、[GEN-10.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-05) | [LVE-04.03](#lve-04-03) |

### LVE-05

**交付：初始化 LvglEditor 目标配置并消费输出。状态：⬜ `planned`。** 主归属：HmiCraft 宿主集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-05.01 | ⬜ planned | <a id="lve-05-01"></a>将宿主配置传入初始化入口 | GEN-01/10；默认BASIC、允许目标及切换限制实接线；跨仓追踪：[GEN-10.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-04)、[GEN-10.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-05)、[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [OUT-01.01](#out-01-01)、[LVE-04.01](#lve-04-01) |
| LVE-05.02 | ⬜ planned | <a id="lve-05-02"></a>接入设备与API profile | 校验版本、能力与预算；冲突保留工程并给诊断；跨仓追踪：[GEN-10.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-04)、[GEN-10.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-05)、[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [LVE-05.01](#lve-05-01)、[E0-04](#e0-04) |
| LVE-05.03 | ⬜ planned | <a id="lve-05-03"></a>消费产物与source map诊断 | 文件、manifest、摘要与定位进入宿主流程；跨仓追踪：[GEN-10.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-04)、[GEN-10.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-05)、[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [LVE-05.02](#lve-05-02)、[HMI-03](#hmi-03) |
| LVE-05.04 | ⬜ planned | <a id="lve-05-04"></a>完成真实宿主集成旅程 | 创建/导入/重开/预览/导出使用同配置，非mock验收；跨仓追踪：[GEN-10.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-04)、[GEN-10.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-05)、[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [LVE-05.03](#lve-05-03)、[OUT-05](#out-05) |

### LVE-06

**交付：Web LVGL 预览与设备语义一致性。状态：⬜ `planned`。** 主归属：runtime/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-06.01 | ⬜ planned | <a id="lve-06-01"></a>标记各预览层级 | Canvas、固定WASM、脚本runtime及设备各自显示证据范围；跨仓追踪：[GEN-08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-08) | [LVE-05](#lve-05) |
| LVE-06.02 | ⬜ planned | <a id="lve-06-02"></a>接入同包BASIC主机预览 | HmiCraft消费同生成包并运行同一C runtime；跨仓追踪：[GEN-08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-08) | [LVE-06.01](#lve-06-01)、[HMI-09.03](#hmi-09-03) |
| LVE-06.03 | ⬜ planned | <a id="lve-06-03"></a>对照资源与事件轨迹 | 固定页面、控件、变量和事件按预览/板卡分别核对；跨仓追踪：[GEN-08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-08) | [LVE-06.02](#lve-06-02)、[INT-03](#int-03) |

### LVE-07

**交付：在线版设备下载和可选本地桥。状态：⬜ `planned`。** 主归属：交付/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-07.01 | ⬜ planned | <a id="lve-07-01"></a>实现浏览器传输能力探测 | 用户选择设备、来源约束及不支持提示可验证；跨仓追踪：[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [LVE-04](#lve-04)、[LVE-05](#lve-05)、[E0-05.04](#e0-05-04) |
| LVE-07.02 | ⬜ planned | <a id="lve-07-02"></a>实现有界下载和取消 | 长度、分块、超时、取消及失败状态不误报成功；跨仓追踪：[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [LVE-07.01](#lve-07-01)、[HMI-08](#hmi-08) |
| LVE-07.03 | ⬜ planned | <a id="lve-07-03"></a>验证可选本地桥和设备回读 | 明确桥权限、传输媒介与包代际回读记录；跨仓追踪：[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [LVE-07.02](#lve-07-02)、[INT-03](#int-03) |

### LVE-08

**交付：固定 Web 基线修复与完整门禁。状态：🟡 `partial`。** 主归属：编辑器维护/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-08.01 | ✅ done-local | <a id="lve-08-01"></a>修复类型与字体基线回归 | 原tsc/4字体失败保留；后续类型和实际build退出0；跨仓追踪：[GEN-00](../external/LvglEditor/ROADMAP.zh-CN.md#gen-00)、[GEN-09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09) | [LVE-01](#lve-01) |
| LVE-08.02 | ✅ done-local | <a id="lve-08-02"></a>取得源码测试与小样例浏览器证据 | 原509通过/48跳过；三目标导出和BASIC恢复通过；跨仓追踪：[GEN-00](../external/LvglEditor/ROADMAP.zh-CN.md#gen-00)、[GEN-09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09) | [LVE-08.01](#lve-08-01) |
| LVE-08.03 | ⬜ planned | <a id="lve-08-03"></a>核对C编译测试及目标工具链回执| 原48跳过项实际运行并记录工具链；不把跳过当通过；跨仓追踪：[GEN-00](../external/LvglEditor/ROADMAP.zh-CN.md#gen-00)、[GEN-09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09) | [OUT-02.03](#out-02-03) |
| LVE-08.04 | ⬜ planned | <a id="lve-08-04"></a>验收完整编辑及资源旅程| 控件、资源、撤销、事件、导入及异常恢复覆盖矩阵；跨仓追踪：[GEN-00](../external/LvglEditor/ROADMAP.zh-CN.md#gen-00)、[GEN-09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09) | [LVE-08.02](#lve-08-02)、[R2-03](#r2-03)、[R2-06](#r2-06) |

### LVE-09

**交付：PR #3 通用能力分项采纳。状态：🟡 `partial`。** 主归属：编辑器维护。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-09.01 | ✅ done-local | <a id="lve-09-01"></a>选择性接入LispBM及国际化来源 | 原审查/合并保留main C，三后端测试仍可运行；跨仓追踪：[GEN-02.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-06)、[GEN-07.08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-08)、[GEN-09.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09-04) | [LVE-03.01](#lve-03-01) |
| LVE-09.02 | ⬜ planned | <a id="lve-09-02"></a>确认通用改动的宿主收益与范围| 画布、状态、资源每项列收益、依赖和回退点；跨仓追踪：[GEN-02.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-06)、[GEN-07.08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-08)、[GEN-09.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09-04) | [LVE-09.01](#lve-09-01)、[LVE-08.04](#lve-08-04) |
| LVE-09.03 | ⬜ planned | <a id="lve-09-03"></a>核对采纳改动的子仓回归与接入| 修改各自验证后再提交子仓和固定gitlink；跨仓追踪：[GEN-02.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-06)、[GEN-07.08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-08)、[GEN-09.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09-04) | [LVE-09.02](#lve-09-02) |

### LVE-10

**交付：PR #2 菜单与宿主分项采纳。状态：⬜ `planned`。** 主归属：桌面/本地集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-10.01 | ⬜ planned | <a id="lve-10-01"></a>评审并复用PR2菜单接口 | 菜单动作、工程状态和权限与同一Web工作台一致；跨仓追踪：[GEN-10.03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-03)、[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [LVE-04.04](#lve-04-04) |
| LVE-10.02 | ⬜ planned | <a id="lve-10-02"></a>验证Windows宿主 | OmniHost包源/.NET/资源路径与本地权限有真实回执；跨仓追踪：[GEN-10.03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-03)、[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [LVE-10.01](#lve-10-01) |
| LVE-10.03 | ⬜ planned | <a id="lve-10-03"></a>分别补齐Linux和macOS宿主 | 各宿主构建与窗口旅程；workflow跳过不算包通过；跨仓追踪：[GEN-10.03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-03)、[GEN-10.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10-06) | [LVE-10.02](#lve-10-02)、[R9-02](#r9-02)、[R9-03](#r9-03) |

### LVE-11

**交付：子仓三语门面、双语路线和 UI 国际化。状态：🟡 `partial`。** 主归属：LvglEditor 文档/UI。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| LVE-11.01 | ✅ done-local | <a id="lve-11-01"></a>同步子仓门面及双语路线 | GEN-12；三README/双ROADMAP revision .6已有一致性检查；跨仓追踪：[GEN-12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-12) | [LVE-03.03](#lve-03-03) |
| LVE-11.02 | ✅ done-local | <a id="lve-11-02"></a>验证三语切换及BASIC恢复小样例 | 原Chrome回执证明无reload切换和语言slot保留；跨仓追踪：[GEN-12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-12) | [LVE-11.01](#lve-11-01) |
| LVE-11.03 | ⬜ planned | <a id="lve-11-03"></a>验收全部UI文本及三语旅程| 新建/设置/诊断/导出/恢复及缺翻译逐页检查；跨仓追踪：[GEN-12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-12) | [LVE-11.02](#lve-11-02)、[LVE-08.04](#lve-08-04) |

## OUT · 统一设计器与三条输出

已有依据与边界：[三目标整合回执](verification-pr3-2026-10-11.md)、[共同样例](../external/LvglEditor/samples/three-targets.lvgl.json)、[GEN 实施路线](../external/LvglEditor/ROADMAP.zh-CN.md)。包仍为 source-contract / deployable=false。

### OUT-01

**交付：子仓初始化/模型/目标合同与宿主接线。状态：🟡 `partial`。** 主归属：LvglEditor 公共 API；HmiCraft 对接。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| OUT-01.01 | ✅ done-local | <a id="out-01-01"></a>提供统一目标解析与输出入口 | GEN-01/10；默认/允许目标/切换限制及冲突合同已测；跨仓追踪：[GEN-01](../external/LvglEditor/ROADMAP.zh-CN.md#gen-01)、[GEN-02](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02)、[GEN-10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10) | [LVE-08.01](#lve-08-01) |
| OUT-01.02 | 🟡 partial | <a id="out-01-02"></a>会签公共模型及profile并跟踪子仓接线| GEN-02已有基础模型；能力/预算及迁移待冻结；跨仓追踪：[GEN-01](../external/LvglEditor/ROADMAP.zh-CN.md#gen-01)、[GEN-02](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02)、[GEN-10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10) | [OUT-01.01](#out-01-01) |
| OUT-01.03 | ⬜ planned | <a id="out-01-03"></a>完成HmiCraft宿主初始化消费 | 真实宿主接profile、产物和诊断后才关闭集成；跨仓追踪：[GEN-01](../external/LvglEditor/ROADMAP.zh-CN.md#gen-01)、[GEN-02](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02)、[GEN-10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-10) | [OUT-01.02](#out-01-02)、[LVE-05](#lve-05) |

### OUT-02

**交付：C/LVGL 正式输出链路。状态：🟡 `partial`。** 主归属：LvglEditor C 后端；目标集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| OUT-02.01 | ✅ done-local | <a id="out-02-01"></a>保留C并接统一backend | GEN-03；原C源码/测试保留，统一输出合同已测；跨仓追踪：[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-13](../external/LvglEditor/ROADMAP.zh-CN.md#gen-13) | [OUT-01.01](#out-01-01) |
| OUT-02.02 | ✅ done-local | <a id="out-02-02"></a>交付三个C profile目录与导出合同 | GEN-13；generic/HAL/RT持久化及浏览器ZIP已验；跨仓追踪：[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-13](../external/LvglEditor/ROADMAP.zh-CN.md#gen-13) | [OUT-02.01](#out-02-01) |
| OUT-02.03 | ⬜ planned | <a id="out-02-03"></a>验收generic固定LVGL编译产物| GEN-03；native/emcc分别运行，完整编译结果可复现；跨仓追踪：[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-13](../external/LvglEditor/ROADMAP.zh-CN.md#gen-13) | [OUT-02.02](#out-02-02) |
| OUT-02.04 | ⬜ planned | <a id="out-02-04"></a>验收指定CubeIDE/HAL构建| GEN-13；固定.ioc/MCU/编译器，生成C接入并链接；跨仓追踪：[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-13](../external/LvglEditor/ROADMAP.zh-CN.md#gen-13) | [OUT-02.03](#out-02-03) |
| OUT-02.05 | ⬜ planned | <a id="out-02-05"></a>验收指定RT-Thread BSP构建| GEN-13；固定BSP/配置/工具链，源码与资源链接通过；跨仓追踪：[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-13](../external/LvglEditor/ROADMAP.zh-CN.md#gen-13) | [OUT-02.03](#out-02-03) |
| OUT-02.06 | ⬜ planned | <a id="out-02-06"></a>分别验收C目标实板控件及事件 | generic/HAL/RT各具名设备、触控/资源/重启回执；跨仓追踪：[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-13](../external/LvglEditor/ROADMAP.zh-CN.md#gen-13) | [OUT-02.04](#out-02-04)、[OUT-02.05](#out-02-05) |

### OUT-03

**交付：LispBM/VESC 正式输出链路。状态：🟡 `partial`。** 主归属：LvglEditor LispBM 后端；VESC 集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| OUT-03.01 | ✅ done-local | <a id="out-03-01"></a>接入LispBM源码和资源输出 | GEN-04/06；原源码/编码合同与小样例导出通过；跨仓追踪：[GEN-04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-04) | [OUT-01.01](#out-01-01)、[LVE-09.01](#lve-09-01) |
| OUT-03.02 | ⬜ planned | <a id="out-03-02"></a>会签VESC解释器与bridge profile| API、固件、资源格式、预算及能力版本逐项固定；跨仓追踪：[GEN-04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-04) | [OUT-03.01](#out-03-01) |
| OUT-03.03 | ⬜ planned | <a id="out-03-03"></a>验收固定解释器及桥接语料| 布局/事件/用户模块在固定解释器/桥上实际执行；跨仓追踪：[GEN-04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-04) | [OUT-03.02](#out-03-02) |
| OUT-03.04 | ⬜ planned | <a id="out-03-04"></a>完成指定VESC上传和回读 | 脚本/资源实际上传、重启回读与设备事件结果齐备；跨仓追踪：[GEN-04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-04) | [OUT-03.03](#out-03-03) |

### OUT-04

**交付：BASIC/IoTEmbedded 正式输出链路。状态：🟡 `partial`。** 主归属：LvglEditor BASIC 后端；HmiCraft runtime。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| OUT-04.01 | ✅ done-local | <a id="out-04-01"></a>生成基础BASIC布局和用户事件模块 | GEN-05/07；像素布局、稳定ID、独立slot和source map已测；跨仓追踪：[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [OUT-01.01](#out-01-01) |
| OUT-04.02 | ✅ done-local | <a id="out-04-02"></a>导出draft设计包及恢复工程 | GEN-06；manifest/摘要、ZIP/JSON和BASIC重开已有回执；跨仓追踪：[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [OUT-04.01](#out-04-01) |
| OUT-04.03 | ⬜ planned | <a id="out-04-03"></a>会签并注册正式HMI BASIC API | draft转固定合同；IoTEmbedded实际注册并拒绝不支持项；跨仓追踪：[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [E0-04](#e0-04)、[IEB-06](#ieb-06)、[HMI-05](#hmi-05) |
| OUT-04.04 | ⬜ planned | <a id="out-04-04"></a>运行同包主机布局与事件 | 同一BASIC内核、LVGL真实对象及预算/取消通过；跨仓追踪：[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [OUT-04.02](#out-04-02)、[OUT-04.03](#out-04-03)、[HMI-09.03](#hmi-09-03) |
| OUT-04.05 | ⬜ planned | <a id="out-04-05"></a>关闭BASIC设备更新与回读链路 | 实板资源转换/IO/部署/重启/失败恢复独立完成；跨仓追踪：[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [OUT-04.04](#out-04-04)、[INT-03](#int-03)、[INT-04](#int-04) |

### OUT-05

**交付：旧切片迁移与各目标用户代码保护。状态：⬜ `planned`。** 主归属：HmiCraft 旧工程适配；LvglEditor 模型/代码。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| OUT-05.01 | ⬜ planned | <a id="out-05-01"></a>定义旧切片到公共模型映射 | .hmistudio.json画面/变量/控件/引用显式映射；跨仓追踪：[GEN-02.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-04)、[GEN-07.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-04)、[GEN-07.10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-10) | [OUT-01.01](#out-01-01)、[R1-01](#r1-01) |
| OUT-05.02 | ⬜ planned | <a id="out-05-02"></a>实现可诊断且保留原文的导入 | 未知项拒绝或报告；源文件不变，转换可重复；跨仓追踪：[GEN-02.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-04)、[GEN-07.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-04)、[GEN-07.10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-10) | [OUT-05.01](#out-05-01) |
| OUT-05.03 | ⬜ planned | <a id="out-05-03"></a>验证各语言用户代码保护 | GEN-02/07；改名/切换/重生成/保存/恢复均不覆盖手写逻辑；跨仓追踪：[GEN-02.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-04)、[GEN-07.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-04)、[GEN-07.10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-10) | [OUT-05.02](#out-05-02) |

### OUT-06

**交付：三目标共同样例与独立证据矩阵。状态：🟡 `partial`。** 主归属：LvglEditor 生成验证；各目标设备集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| OUT-06.01 | ✅ done-local | <a id="out-06-01"></a>建立三目标基础样例和包审计 | GEN-09；两控件事件样例、九ZIP路径/长度/SHA256已验；跨仓追踪：[GEN-09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09) | [OUT-02.02](#out-02-02)、[OUT-03.01](#out-03-01)、[OUT-04.02](#out-04-02) |
| OUT-06.02 | ⬜ planned | <a id="out-06-02"></a>消费扩展共同控件与资源语料| 容器、导航、数值、图/字体、定时器和变量事件覆盖；跨仓追踪：[GEN-09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09) | [OUT-06.01](#out-06-01)、[R2-06](#r2-06)、[R3-01.03](#r3-01-03)、[R3-02.04](#r3-02-04)、[R3-03.01](#r3-03-01) |
| OUT-06.03 | ⬜ planned | <a id="out-06-03"></a>对照三目标编译及脚本运行矩阵| 视觉/生成/编译/runtime分栏，缺能力不能写空成功；跨仓追踪：[GEN-09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09) | [OUT-06.02](#out-06-02)、[OUT-02.03](#out-02-03)、[OUT-03.03](#out-03-03)、[OUT-04.04](#out-04-04) |
| OUT-06.04 | ⬜ planned | <a id="out-06-04"></a>记录三目标独立设备矩阵 | 固定设备、版本和输入输出轨迹，分别关闭各目标；跨仓追踪：[GEN-09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09) | [OUT-06.03](#out-06-03)、[OUT-02.06](#out-02-06)、[OUT-03.04](#out-03-04)、[OUT-04.05](#out-04-05) |

## BIZ · 设备、OEM 和定制业务

已有依据与边界：[业务与交付](knowledge/business-and-oem.md)、[开源与商业边界](knowledge/open-source-boundaries.md)。仅 BIZ-01 为已完成规划，没有订单、套件或商业发行通过声明。

### BIZ-01

**交付：双客户群与收入/交付模型。状态：📘 `done-doc`。** 主归属：产品。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| BIZ-01.01 | 📘 done-doc | <a id="biz-01-01"></a>确认两类客户群 | 开发者/小团队及设备厂商的需求路径已登记 | 无 |
| BIZ-01.02 | 📘 done-doc | <a id="biz-01-02"></a>区分收入与交付模型 | 自售、OEM、定制、Pro各自规划；价格订单尚无证明 | [BIZ-01.01](#biz-01-01) |

### BIZ-02

**交付：单板单屏开发套件。状态：⬜ `planned`。** 主归属：硬件/交付。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| BIZ-02.01 | ⬜ planned | <a id="biz-02-01"></a>定义单板单屏套件范围 | 固定硬件、固件、接线及支持边界，不写工业整机保证 | [INT-01](#int-01)、[INT-03](#int-03) |
| BIZ-02.02 | ⬜ planned | <a id="biz-02-02"></a>交付可复现示例和恢复工具 | 新用户按说明生成、下载、回读并恢复设备 | [BIZ-02.01](#biz-02-01)、[INT-04](#int-04) |
| BIZ-02.03 | ⬜ planned | <a id="biz-02-03"></a>核算成本并形成试点供货资料 | 物料/装配/支持成本有实数，定价另行确认 | [BIZ-02.02](#biz-02-02) |

### BIZ-03

**交付：标准工业 HMI 小批量。状态：⬜ `planned`。** 主归属：硬件/质量。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| BIZ-03.01 | ⬜ planned | <a id="biz-03-01"></a>冻结工业整机SKU和可采购BOM | 24V/IO/隔离/外壳/温度范围及供应修订明确 | [BIZ-02](#biz-02)、[INT-06](#int-06) |
| BIZ-03.02 | ⬜ planned | <a id="biz-03-02"></a>建立小批生产与测试流程 | 烧录/序列号/电测/老化/复测有单位设备回执 | [BIZ-03.01](#biz-03-01) |
| BIZ-03.03 | ⬜ planned | <a id="biz-03-03"></a>定义质保、供货与恢复支持 | 维修、库存、停产替代、升级和售后范围可执行 | [BIZ-03.02](#biz-03-02) |

### BIZ-04

**交付：第三方 OEM 三路径。状态：⬜ `planned`。** 主归属：合作伙伴/集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| BIZ-04.01 | ⬜ planned | <a id="biz-04-01"></a>定义采购贴牌路径 | 品牌、外观、固件、认证和支持责任独立列明 | [GOV-04](#gov-04)、[INT-03](#int-03) |
| BIZ-04.02 | ⬜ planned | <a id="biz-04-02"></a>定义第三方自研兼容路径 | 公开API/profile与语料可完成独立设备适配 | [BIZ-04.01](#biz-04-01)、[OUT-06](#out-06) |
| BIZ-04.03 | ⬜ planned | <a id="biz-04-03"></a>定义量产设计授权路径 | 硬件资料授权、版本/生产测试/费用分开管理 | [BIZ-04.02](#biz-04-02)、[GOV-05](#gov-05) |
| BIZ-04.04 | ⬜ planned | <a id="biz-04-04"></a>验证具名OEM设备与品牌范围 | 兼容、授权及认证各有合同/实测，不互相替代 | [BIZ-04.03](#biz-04-03) |

### BIZ-05

**交付：范围/权属/验收/维护模板。状态：⬜ `planned`。** 主归属：定制交付。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| BIZ-05.01 | ⬜ planned | <a id="biz-05-01"></a>建立定制范围与报价模板 | 需求、排除项、里程碑、变更和维护责任清楚 | [GOV-05](#gov-05) |
| BIZ-05.02 | ⬜ planned | <a id="biz-05-02"></a>建立成果与权属清单 | 平台/通用改进/客户专属/第三方逐项归属 | [BIZ-05.01](#biz-05-01)、[GOV-04](#gov-04) |
| BIZ-05.03 | ⬜ planned | <a id="biz-05-03"></a>建立验收及维护交接模板 | 固定环境、语料、恢复与支持证据，买断另约 | [BIZ-05.02](#biz-05-02) |

### BIZ-06

**交付：开发者及 OEM 小规模试点。状态：⬜ `planned`。** 主归属：产品/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| BIZ-06.01 | ⬜ planned | <a id="biz-06-01"></a>准备开发者和OEM试点任务 | 统一首次成功/重复使用任务和数据记录规则 | [BIZ-02](#biz-02) |
| BIZ-06.02 | ⬜ planned | <a id="biz-06-02"></a>记录真实试用与支持成本 | 成功率、重复使用、工时和问题均有真实记录 | [BIZ-06.01](#biz-06-01) |
| BIZ-06.03 | ⬜ planned | <a id="biz-06-03"></a>验证付费意愿与交付成本 | 访谈/试单有来源；假设数量与实际订单分开 | [BIZ-06.02](#biz-06-02) |

### BIZ-07

**交付：Pro 首个效率功能与收费试验。状态：⬜ `planned`。** 主归属：产品/商业工具。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| BIZ-07.01 | ⬜ planned | <a id="biz-07-01"></a>从试点确定首个效率痛点 | 调试/分析/批量交付按真实耗时和价值选择 | [BIZ-06](#biz-06) |
| BIZ-07.02 | ⬜ planned | <a id="biz-07-02"></a>实现独立Pro效率功能 | 社区基本链路可用，已交付设备独立运行 | [BIZ-07.01](#biz-07-01)、[GOV-04](#gov-04)、[GOV-05](#gov-05) |
| BIZ-07.03 | ⬜ planned | <a id="biz-07-03"></a>执行收费及升级维护试验 | 收费、支持与续升级收益有数据，定价另验 | [BIZ-07.02](#biz-07-02) |

## E0 · 需求、依赖和共同合同

已有依据与边界：[设备规划验证](verification-device-planning-2026-10-10.md)、[硬件候选](design/hardware-selection.md)、[IoTEmbedded 源码基线](analysis/iotembedded-baseline.md)。原价格只作为历史成本研究；本次不重新报价。

### E0-01

**交付：需求决策、跨项目职责、产品主线。状态：📘 `done-doc`。** 主归属：HmiStudio 架构。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| E0-01.01 | 📘 done-doc | <a id="e0-01-01"></a>登记需求与产品主线 | 布局BASIC、包更新、持续事件、工业采集和优先级已记录 | 无 |
| E0-01.02 | 📘 done-doc | <a id="e0-01-02"></a>划定三个仓库职责 | 编辑器生成、通用框架、HMI runtime各有主归属 | [E0-01.01](#e0-01-01) |
| E0-01.03 | 📘 done-doc | <a id="e0-01-03"></a>区分建议、确认和待定参数 | 硬件候选及性能预算不能写作最终采购/验收 | [E0-01.02](#e0-01-02) |

### E0-02

**交付：IoTEmbedded Git 子模块。状态：✅ `done-local`。** 主归属：HmiStudio 集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| E0-02.01 | ✅ done-local | <a id="e0-02-01"></a>固定IoTEmbedded子模块 | gitlink与HEAD为e09e21f；原接入验证已保存 | 无 |
| E0-02.02 | ✅ done-local | <a id="e0-02-02"></a>验证通用源码基线与归属 | 原能力分析逐项列源码和缺口，未复制驱动或烧录 | [E0-02.01](#e0-02-01) |

### E0-03

**交付：联网硬件候选、成本模型与资源测量计划。状态：📘 `done-doc`。** 主归属：板卡集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| E0-03.01 | 📘 done-doc | <a id="e0-03-01"></a>整理硬件候选与来源 | P4/H7/S3候选依据已落文档，尚未冻结首板 | 无 |
| E0-03.02 | 📘 done-doc | <a id="e0-03-02"></a>建立成本及工业配置模型 | 原价格来源及配置拆分已存；本次不重新报价 | [E0-03.01](#e0-03-01) |
| E0-03.03 | 📘 done-doc | <a id="e0-03-03"></a>制定资源与性能测量计划 | 显示/内存/IO/并发及真实板卡分别安排测量 | [E0-03.01](#e0-03-01) |

### E0-04

**交付：包版本、HMI BASIC API、目标能力/逻辑 IO、错误和资源归属合同。状态：⬜ `planned`。** 主归属：HmiStudio runtime，IoTEmbedded 会签。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| E0-04.01 | ⬜ planned | <a id="e0-04-01"></a>冻结版本与拒绝矩阵 | 编辑schema/包/runtime/API/profile独立版本和兼容规则 | [E0-01](#e0-01)、[OUT-01.01](#out-01-01) |
| E0-04.02 | ⬜ planned | <a id="e0-04-02"></a>冻结HMI BASIC调用与错误合同 | 函数签名、参数/返回、句柄、错误码和线程归属固定 | [E0-04.01](#e0-04-01) |
| E0-04.03 | ⬜ planned | <a id="e0-04-03"></a>冻结设计包manifest和资源合同 | 路径/摘要/字节数/代际/限额/启动失败行为明确 | [E0-04.01](#e0-04-01)、[OUT-04.02](#out-04-02) |
| E0-04.04 | ⬜ planned | <a id="e0-04-04"></a>冻结逻辑IO、值和质量合同 | 类型/单位/端序/时间戳/期望与实际反馈定义一致 | [E0-04.02](#e0-04-02) |
| E0-04.05 | ⬜ planned | <a id="e0-04-05"></a>建立C#/C固定向量及跨仓会签 | 同输入同拒绝结果，LvglEditor/IoTEmbedded/HMI确认接口 | [E0-04.02](#e0-04-02)、[E0-04.03](#e0-04-03)、[E0-04.04](#e0-04-04) |

### E0-05

**交付：单板资源预算、IO/分区/显示/依赖版本冻结。状态：⬜ `planned`。** 主归属：板卡集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| E0-05.01 | ⬜ planned | <a id="e0-05-01"></a>确定单板、屏与触控组合 | 准确SKU/修订/分辨率/接口，候选与最终选择分开 | [E0-03](#e0-03) |
| E0-05.02 | ⬜ planned | <a id="e0-05-02"></a>冻结依赖和工具链版本 | MCU/RTOS/LVGL/编译器/BSP固定，GNU ABI不得换MSVC | [E0-05.01](#e0-05-01)、[E0-04.01](#e0-04-01) |
| E0-05.03 | ⬜ planned | <a id="e0-05-03"></a>冻结引脚、IO和存储分区 | 冲突/电气/擦写/固件与包分区形成board profile | [E0-05.02](#e0-05-02)、[E0-04.04](#e0-04-04) |
| E0-05.04 | ⬜ planned | <a id="e0-05-04"></a>确定首个部署媒介与操作范围 | USB/串口/网络择一；设备身份、权限与取消合同明确 | [E0-05.03](#e0-05-03) |
| E0-05.05 | ⬜ planned | <a id="e0-05-05"></a>测量并冻结单板资源上限 | 实际RAM/Flash/堆栈/缓存与阈值，候选规格不作实测 | [E0-05.03](#e0-05-03)、[E0-04.03](#e0-04-03) |

## IEB · IoTEmbedded 通用能力

已有依据与边界：[IoTEmbedded 源码基线](analysis/iotembedded-baseline.md)、[设备分工](knowledge/designer-and-targets.md)。全部为待实施交付，不能因上游有相似模块就写完成。

### IEB-01

**交付：外部产品入口、模块/feature 选择、应用和任务组合钩子。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-01.01 | ⬜ planned | <a id="ieb-01-01"></a>提供外部产品组合入口 | HMI应用不携带原设备业务，入口无父仓格式依赖 | [E0-04](#e0-04) |
| IEB-01.02 | ⬜ planned | <a id="ieb-01-02"></a>实现模块及feature选择 | 裁剪清单与链接结果一致，BSP仅编译一次 | [IEB-01.01](#ieb-01-01) |
| IEB-01.03 | ⬜ planned | <a id="ieb-01-03"></a>提供应用及任务生命周期钩子 | 启动/停止/错误退出及任务归属可测 | [IEB-01.02](#ieb-01-02) |
| IEB-01.04 | ⬜ planned | <a id="ieb-01-04"></a>回归原F1/L4示例 | 原示例构建和启动合同不退化，有子仓回执 | [IEB-01.03](#ieb-01-03) |

### IEB-02

**交付：显示区域传输与同步/异步完成合同。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-02.01 | ⬜ planned | <a id="ieb-02-01"></a>定义显示区域与像素合同 | RGB565、stride、裁剪、旋转和边界固定向量 | [E0-04](#e0-04)、[E0-05](#e0-05) |
| IEB-02.02 | ⬜ planned | <a id="ieb-02-02"></a>实现同步与异步传输完成 | 缓冲生命周期、完成回调、超时和失败明确 | [IEB-02.01](#ieb-02-01)、[IEB-08](#ieb-08) |
| IEB-02.03 | ⬜ planned | <a id="ieb-02-03"></a>验证DMA与缓存一致性 | 对齐/缓存/双缓冲/失败回收在固定板卡验收 | [IEB-02.02](#ieb-02-02) |

### IEB-03

**交付：触控/按键/编码器采集与事件。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-03.01 | ⬜ planned | <a id="ieb-03-01"></a>实现触控采集与校准 | 原始坐标/旋转/校准/边界与采样频率可核对 | [E0-05](#e0-05)、[IEB-08](#ieb-08) |
| IEB-03.02 | ⬜ planned | <a id="ieb-03-02"></a>实现按键和编码器采集 | 消抖、计数、按下释放及中断采集合同通过 | [IEB-03.01](#ieb-03-01) |
| IEB-03.03 | ⬜ planned | <a id="ieb-03-03"></a>验证失联与事件排队 | 丢释放/溢出/断开恢复不留下卡住状态，不含页面动作 | [IEB-03.02](#ieb-03-02) |

### IEB-04

**交付：具名 GPIO/ADC/PWM/UART/RS485/计数资源服务。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-04.01 | ⬜ planned | <a id="ieb-04-01"></a>提供具名资源注册与冲突检查 | GPIO/ADC/PWM/UART/计数通道与引脚互斥可拒绝 | [E0-05](#e0-05)、[IEB-08](#ieb-08) |
| IEB-04.02 | ⬜ planned | <a id="ieb-04-02"></a>实现GPIO读写及安全恢复值 | 方向、上电/退出/失败值和真实读回明确 | [IEB-04.01](#ieb-04-01) |
| IEB-04.03 | ⬜ planned | <a id="ieb-04-03"></a>实现ADC/PWM量程与时序 | 分辨率、单位、采样/输出频率和越界错误固定 | [IEB-04.01](#ieb-04-01) |
| IEB-04.04 | ⬜ planned | <a id="ieb-04-04"></a>实现UART/RS485收发服务 | 方向控制、缓冲、超时和总线归属可测 | [IEB-04.01](#ieb-04-01) |
| IEB-04.05 | ⬜ planned | <a id="ieb-04-05"></a>实现硬件计数与传感器接入 | 计数/溢出/固定温度源等按选定profile逐项实测 | [IEB-04.02](#ieb-04-02)、[IEB-04.03](#ieb-04-03)、[IEB-04.04](#ieb-04-04) |

### IEB-05

**交付：Flash/文件/分区流式资源存储。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-05.01 | ⬜ planned | <a id="ieb-05-01"></a>提供流式存储接口与边界校验 | 可注入主机后端验证容量/偏移/长度及擦写参数拒绝 | [E0-04.03](#e0-04-03)、[IEB-01](#ieb-01) |
| IEB-05.02 | ⬜ planned | <a id="ieb-05-02"></a>实现分区和原子元数据 | 固件/数据分开，异常写保留原有效记录 | [IEB-05.01](#ieb-05-01) |
| IEB-05.03 | ⬜ planned | <a id="ieb-05-03"></a>注入存储失败和断电场景 | 短写/越界/损坏/提交中断有恢复结果 | [IEB-05.02](#ieb-05-02) |
| IEB-05.04 | ⬜ planned | <a id="ieb-05-04"></a>回归既有EEPROM存储 | 原接口兼容；4KiB槽不被误当完整HMI包库 | [IEB-05.03](#ieb-05-03) |

### IEB-06

**交付：BASIC 扩展注册、外部脚本加载、事件调用、让出/取消/预算。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-06.01 | ⬜ planned | <a id="ieb-06-01"></a>提供BASIC扩展注册接口 | 外部函数参数/错误/能力清单有合同测试 | [E0-04](#e0-04)、[IEB-01](#ieb-01) |
| IEB-06.02 | ⬜ planned | <a id="ieb-06-02"></a>加载外部脚本并保持启动兼容 | 流式来源、编码、长度/内存拒绝和旧运行入口可测 | [IEB-06.01](#ieb-06-01)、[IEB-05.03](#ieb-05-03) |
| IEB-06.03 | ⬜ planned | <a id="ieb-06-03"></a>支持事件调用和持续会话 | 变量/界面/定时器/外设调用保存明确生命周期 | [IEB-06.02](#ieb-06-02) |
| IEB-06.04 | ⬜ planned | <a id="ieb-06-04"></a>实现执行预算、让出与取消 | 指令/时间/内存上限、死循环中止和取消有向量 | [IEB-06.03](#ieb-06-03) |
| IEB-06.05 | ⬜ planned | <a id="ieb-06-05"></a>验证重入和UI隔离 | 队列/并发调用受控，BASIC不得阻塞UI线程 | [IEB-06.04](#ieb-06-04) |

### IEB-07

**交付：平台/驱动能力和资源/任务健康报告。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-07.01 | ⬜ planned | <a id="ieb-07-01"></a>报告真实平台和驱动能力 | 版本、可用通道/资源与固件编译和实测对应 | [IEB-01](#ieb-01)、[IEB-08](#ieb-08) |
| IEB-07.02 | ⬜ planned | <a id="ieb-07-02"></a>报告堆栈与任务健康 | 堆/栈余量、执行状态和故障码可读取 | [IEB-07.01](#ieb-07-01) |
| IEB-07.03 | ⬜ planned | <a id="ieb-07-03"></a>验证缺能力及降级响应 | 未实现/占位明确返回，不由源码声明推导设备可用 | [IEB-07.02](#ieb-07-02) |

### IEB-08

**交付：最终 MCU/板卡/RTOS port。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-08.01 | ⬜ planned | <a id="ieb-08-01"></a>建立所选MCU/RTOS port | P4用ESP-IDF或H7对应BSP，按冻结首板仅推进一条 | [E0-05](#e0-05) |
| IEB-08.02 | ⬜ planned | <a id="ieb-08-02"></a>完成固定工具链最小构建 | 启动、链接/map/size及依赖版本可重复 | [IEB-08.01](#ieb-08-01) |
| IEB-08.03 | ⬜ planned | <a id="ieb-08-03"></a>运行基础板卡驱动样例 | 时钟/任务/显示/输入/存储分别记录硬件回执 | [IEB-08.02](#ieb-08-02) |

### IEB-09

**交付：通用传输与提交/恢复钩子。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-09.01 | ⬜ planned | <a id="ieb-09-01"></a>提供分块传输会话 | 长度/偏移/超时/取消/重复块/完整性可验证 | [IEB-05](#ieb-05)、[IEB-08](#ieb-08)、[E0-05.04](#e0-05-04) |
| IEB-09.02 | ⬜ planned | <a id="ieb-09-02"></a>提供原子提交与恢复钩子 | 候选数据、提交元数据及回退分开，不识别HMI格式 | [IEB-09.01](#ieb-09-01) |
| IEB-09.03 | ⬜ planned | <a id="ieb-09-03"></a>验证传输和提交故障 | 断链/坏块/重启/提交中断后可恢复上个有效数据集 | [IEB-09.02](#ieb-09-02) |

### IEB-10

**交付：Modbus RTU/TCP 与可注册串口/TCP 驱动基础。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-10.01 | ⬜ planned | <a id="ieb-10-01"></a>实现Modbus RTU基础帧 | CRC、帧间时序、地址/功能码/异常和超时向量 | [IEB-04.04](#ieb-04-04)、[IEB-08](#ieb-08) |
| IEB-10.02 | ⬜ planned | <a id="ieb-10-02"></a>实现Modbus TCP基础帧 | MBAP事务/长度/端序/连接与重连向量 | [IEB-08](#ieb-08) |
| IEB-10.03 | ⬜ planned | <a id="ieb-10-03"></a>分别验证client与server | 读写范围、并发事务、异常帧及固定设备各自回执 | [IEB-10.01](#ieb-10-01)、[IEB-10.02](#ieb-10-02) |
| IEB-10.04 | ⬜ planned | <a id="ieb-10-04"></a>开放串口/TCP驱动注册 | 扩展驱动走统一传输与取消，不反向依赖HMI | [IEB-10.03](#ieb-10-03) |

### IEB-11

**交付：通用主机 port 与可注入时钟/存储/外设服务。状态：⬜ `planned`。** 主归属：IoTEmbedded。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| IEB-11.01 | ⬜ planned | <a id="ieb-11-01"></a>构建Windows通用主机port | 同BASIC内核/所选模块，不链接STM32 HAL或换解释器 | [E0-04](#e0-04)、[IEB-01](#ieb-01) |
| IEB-11.02 | ⬜ planned | <a id="ieb-11-02"></a>注入时钟、存储与模拟外设 | 可重复时间/错误/数据输入；模拟IO明确标识 | [IEB-11.01](#ieb-11-01)、[IEB-05.03](#ieb-05-03)、[IEB-06](#ieb-06) |
| IEB-11.03 | ⬜ planned | <a id="ieb-11-03"></a>验证主机与设备内核合同一致 | 相同脚本/固定向量在主机通过，设备结果另记录 | [IEB-11.02](#ieb-11-02) |

## HMI · HmiCraft 运行时与部署

已有依据与边界：[三目标整合回执](verification-pr3-2026-10-11.md)、[设备合同](design/embedded-runtime.md)、[GEN 路线](../external/LvglEditor/ROADMAP.zh-CN.md)。HMI-01～03 的编辑/生成/打包实现归 LvglEditor，HmiCraft 会签合同并消费；HMI-04 起归本仓 firmware/runtime。

### HMI-01

**交付：VB6 式页面/控件/属性/事件/代码工作台。状态：⬜ `planned`。** 主归属：LvglEditor 工作台。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-01.01 | ⬜ planned | <a id="hmi-01-01"></a>验收Web页面控件与HmiCraft模型接入| GEN-02；页面树、控件选择与属性操作共用编辑模型；跨仓追踪：[GEN-02.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-05)、[GEN-02.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-07)、[GEN-07.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-06) | [LVE-04](#lve-04)、[R2-03](#r2-03) |
| HMI-01.02 | ⬜ planned | <a id="hmi-01-02"></a>会签事件语言及变量编辑合同| GEN-07；对象事件、用户模块与变量引用可编辑；跨仓追踪：[GEN-02.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-05)、[GEN-02.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-07)、[GEN-07.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-06) | [HMI-01.01](#hmi-01-01)、[R2-04](#r2-04)、[E0-04](#e0-04) |
| HMI-01.03 | ⬜ planned | <a id="hmi-01-03"></a>验收诊断定位与恢复旅程| 错误定位稳定ID/源行；保存/重开/切换不丢逻辑；跨仓追踪：[GEN-02.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-05)、[GEN-02.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-07)、[GEN-07.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-06) | [HMI-01.02](#hmi-01-02)、[OUT-05.03](#out-05-03) |

### HMI-02

**交付：工程→BASIC 布局创建与事件绑定生成器。状态：🟡 `partial`。** 主归属：LvglEditor BASIC 后端。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-02.01 | ✅ done-local | <a id="hmi-02-01"></a>生成基础控件布局与属性 | GEN-05；已有绝对px布局/基本样式源码合同证据；跨仓追踪：[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [OUT-04.01](#out-04-01) |
| HMI-02.02 | ✅ done-local | <a id="hmi-02-02"></a>生成基础事件及BASIC source map | 生成/用户代码分离，已有稳定ID定位与slot保护测试；跨仓追踪：[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [HMI-02.01](#hmi-02-01) |
| HMI-02.03 | ⬜ planned | <a id="hmi-02-03"></a>会签正式API并验收生成能力矩阵| GEN-05；支持项生成，未知/超预算/不支持项阻止导出；跨仓追踪：[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [HMI-02.02](#hmi-02-02)、[E0-04](#e0-04)、[HMI-01](#hmi-01) |
| HMI-02.04 | ⬜ planned | <a id="hmi-02-04"></a>用共同向量验收子仓重生成| 布局/转义/文化无关数值/改名/删除引用与用户代码保留；跨仓追踪：[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [HMI-02.03](#hmi-02-03)、[OUT-05](#out-05) |

### HMI-03

**交付：资源管线与独立设计包。状态：🟡 `partial`。** 主归属：LvglEditor 资源/打包；HmiCraft 合同会签。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-03.01 | ✅ done-local | <a id="hmi-03-01"></a>提供draft包清单和真实摘要 | GEN-06；文件归属/manifest/SHA256已有本地证据；跨仓追踪：[GEN-06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06) | [OUT-04.02](#out-04-02) |
| HMI-03.02 | ✅ done-local | <a id="hmi-03-02"></a>阻止基础BASIC不支持项导出 | 图/字体/动画/绑定/高级样式拒绝；deployable=false；跨仓追踪：[GEN-06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06) | [HMI-03.01](#hmi-03-01) |
| HMI-03.03 | ⬜ planned | <a id="hmi-03-03"></a>会签并验收图片字体转换产物| GEN-06；自有来源、固定工具/格式/颜色/字号可复现；跨仓追踪：[GEN-06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06) | [E0-04.05](#e0-04-05) |
| HMI-03.04 | ⬜ planned | <a id="hmi-03-04"></a>会签并验收动画及资源预算| GEN-06；按固定主机/设备profile转换，去重/引用/路径/尺寸/容量拒绝；跨仓追踪：[GEN-06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06) | [HMI-03.03](#hmi-03-03)、[E0-04.03](#e0-04-03) |
| HMI-03.05 | ⬜ planned | <a id="hmi-03-05"></a>会签可被runtime消费的正式包 | GEN-06；版本/索引/代际/摘要固定向量且验证失败不执行；跨仓追踪：[GEN-06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06) | [HMI-03.04](#hmi-03-04)、[HMI-02.04](#hmi-02-04) |

### HMI-04

**交付：包加载、资源句柄、启动/卸载、对象/变量生命周期。状态：⬜ `planned`。** 主归属：设备 runtime。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-04.01 | ⬜ planned | <a id="hmi-04-01"></a>实现包预检和流式加载 | 损坏/版本/能力/尺寸/摘要不符在执行前拒绝 | [IEB-05.03](#ieb-05-03)、[HMI-03.05](#hmi-03-05) |
| HMI-04.02 | ⬜ planned | <a id="hmi-04-02"></a>管理资源句柄与限额 | 创建/引用/释放有上限，旧代际句柄不可再用 | [HMI-04.01](#hmi-04-01) |
| HMI-04.03 | ⬜ planned | <a id="hmi-04-03"></a>管理对象和变量生命周期 | 启动/卸载/重载/异常退出全部回收已创建对象 | [HMI-04.02](#hmi-04-02) |
| HMI-04.04 | ⬜ planned | <a id="hmi-04-04"></a>验证失败回收及可诊断启动 | 半加载/坏资源/内存不足不留可执行半成品 | [HMI-04.03](#hmi-04-03) |

### HMI-05

**交付：BASIC HMI API 与持续事件宿主。状态：⬜ `planned`。** 主归属：设备 runtime。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-05.01 | ⬜ planned | <a id="hmi-05-01"></a>注册HMI创建及属性API | 纯C扩展、参数/句柄/错误与冻结调用向量一致 | [IEB-06](#ieb-06)、[HMI-04](#hmi-04)、[E0-04](#e0-04) |
| HMI-05.02 | ⬜ planned | <a id="hmi-05-02"></a>提供UI事件与定时器队列 | 队列上限、顺序/去重、注销与重入可验证 | [HMI-05.01](#hmi-05-01) |
| HMI-05.03 | ⬜ planned | <a id="hmi-05-03"></a>提供变量、动画及IO调用接口 | UI命令与外设工作分离；失败和回调有明确定义 | [HMI-05.02](#hmi-05-02) |
| HMI-05.04 | ⬜ planned | <a id="hmi-05-04"></a>实现持续宿主预算和取消 | 长事件/死循环/退出/重载可中止，让出UI有测量 | [HMI-05.03](#hmi-05-03) |
| HMI-05.05 | ⬜ planned | <a id="hmi-05-05"></a>验证线程归属与错误定位 | 普通LVGL只由UI任务调用，错误按稳定ID/source map报告 | [HMI-05.04](#hmi-05-04) |

### HMI-06

**交付：LVGL 原生控件封装与 port。状态：⬜ `planned`。** 主归属：设备 runtime。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-06.01 | ⬜ planned | <a id="hmi-06-01"></a>锁定LVGL配置并建立纯C封装 | 一份LVGL，句柄/错误/所有权无C#或父仓反向依赖 | [E0-04.05](#e0-04-05)、[HMI-05](#hmi-05) |
| HMI-06.02 | ⬜ planned | <a id="hmi-06-02"></a>实现首批六基础控件 | 逐控件创建/属性/事件/销毁，并对照固定布局语料 | [HMI-06.01](#hmi-06-01) |
| HMI-06.03 | ⬜ planned | <a id="hmi-06-03"></a>实现主机显示与输入适配 | HMI拥有窗口/输入桥，通用注入依赖IEB-11 | [HMI-06.02](#hmi-06-02)、[IEB-11](#ieb-11) |
| HMI-06.04 | ⬜ planned | <a id="hmi-06-04"></a>实现板卡flush和输入适配 | 完成回调、缓冲/触摸/焦点及线程归属实板验证 | [HMI-06.02](#hmi-06-02)、[IEB-02](#ieb-02)、[IEB-03](#ieb-03)、[IEB-08](#ieb-08) |
| HMI-06.05 | ⬜ planned | <a id="hmi-06-05"></a>验证BASIC创建真实LVGL对象 | 同脚本主机与单板分别留对象/资源/事件结果 | [HMI-06.03](#hmi-06-03)、[HMI-06.04](#hmi-06-04) |

### HMI-07

**交付：逻辑 IO、变量与协议绑定。状态：⬜ `planned`。** 主归属：设备 runtime。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-07.01 | ⬜ planned | <a id="hmi-07-01"></a>实现逻辑IO与变量映射 | GPIO/温度/计数/ADC/PWM按类型/单位/profile绑定 | [IEB-04](#ieb-04)、[R1-05.03](#r1-05-03)、[HMI-05](#hmi-05) |
| HMI-07.02 | ⬜ planned | <a id="hmi-07-02"></a>接入Modbus采集及质量更新 | RTU/TCP值/时间戳/超时/过期恢复按合同传递 | [HMI-07.01](#hmi-07-01)、[IEB-10](#ieb-10) |
| HMI-07.03 | ⬜ planned | <a id="hmi-07-03"></a>实现写入状态和实际反馈 | 期望/接受/完成/实际分别显示，失败不回填假成功 | [HMI-07.02](#hmi-07-02) |
| HMI-07.04 | ⬜ planned | <a id="hmi-07-04"></a>收束点动、丢释放和退出 | 失焦/断线/取消/重启按具名IO安全合同恢复 | [HMI-07.03](#hmi-07-03)、[R3-01](#r3-01) |

### HMI-08

**交付：设计包更新、能力协商、激活/回滚。状态：⬜ `planned`。** 主归属：部署工具 + runtime。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-08.01 | ⬜ planned | <a id="hmi-08-01"></a>协商固件、API和包能力 | 目标/profile/版本/限额冲突明确拒绝 | [IEB-09](#ieb-09)、[HMI-04](#hmi-04)、[HMI-07](#hmi-07) |
| HMI-08.02 | ⬜ planned | <a id="hmi-08-02"></a>实现候选包传输和摘要校验 | 资源/脚本完整后再提交，取消或坏块不激活 | [HMI-08.01](#hmi-08-01) |
| HMI-08.03 | ⬜ planned | <a id="hmi-08-03"></a>实现激活与启动确认 | 新代际一致加载，确认前保留可恢复旧包 | [HMI-08.02](#hmi-08-02) |
| HMI-08.04 | ⬜ planned | <a id="hmi-08-04"></a>实现回滚与失败恢复 | 断电/坏包/超预算/版本冲突/启动失败回到有效包 | [HMI-08.03](#hmi-08-03) |
| HMI-08.05 | ⬜ planned | <a id="hmi-08-05"></a>验证包更新不改变固件 | 更新前后固件SHA相同，包版本/设备回读有回执 | [HMI-08.04](#hmi-08-04) |

### HMI-09

**交付：同一 C runtime + LVGL 的主机预览。状态：⬜ `planned`。** 主归属：模拟器/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-09.01 | ⬜ planned | <a id="hmi-09-01"></a>建立Windows同C runtime预览入口 | 加载GEN产物，同IoTEmbedded BASIC及LVGL真实控件 | [HMI-03.05](#hmi-03-05)、[HMI-05](#hmi-05)、[HMI-06.03](#hmi-06-03)、[IEB-11](#ieb-11) |
| HMI-09.02 | ⬜ planned | <a id="hmi-09-02"></a>重放布局、输入及变量轨迹 | 固定时钟/资源/事件输入，输出可重复与source map对应 | [HMI-09.01](#hmi-09-01)、[R3-05](#r3-05) |
| HMI-09.03 | ⬜ planned | <a id="hmi-09-03"></a>验证预算取消和资源回收 | 死循环/坏包/缺资源/卸载/重载无泄漏或假成功 | [HMI-09.02](#hmi-09-02) |
| HMI-09.04 | ⬜ planned | <a id="hmi-09-04"></a>记录主机与单板一致性差异 | 相同包和轨迹逐项比对，不用C#模拟替代 | [HMI-09.03](#hmi-09-03)、[INT-03](#int-03) |

### HMI-10

**交付：OPC UA→Modbus/TCP 映射。状态：⬜ `planned`。** 主归属：网关集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-10.01 | ⬜ planned | <a id="hmi-10-01"></a>冻结OPC UA网关映射表 | 节点/类型/寄存器/端序/质量/时间戳合同一致 | [IEB-10](#ieb-10)、[HMI-07](#hmi-07) |
| HMI-10.02 | ⬜ planned | <a id="hmi-10-02"></a>接入独立网关并验证读取 | 先现成网关，无则独立.NET服务；MCU不含native UA | [HMI-10.01](#hmi-10-01) |
| HMI-10.03 | ⬜ planned | <a id="hmi-10-03"></a>验证断线、过期和重连 | 源离线传递质量/时间，不把缓存值写为新数据 | [HMI-10.02](#hmi-10-02) |
| HMI-10.04 | ⬜ planned | <a id="hmi-10-04"></a>验证反向写入及反馈 | HMI→网关→UA节点实际写回与失败结果逐层对照 | [HMI-10.03](#hmi-10-03) |

### HMI-11

**交付：设备端报警/历史/配方/权限等。状态：⬜ `planned`。** 主归属：HMI runtime。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| HMI-11.01 | ⬜ planned | <a id="hmi-11-01"></a>运行设备端报警状态机 | 共享R4语料，触发/恢复/确认/清除和容量一致 | [R4-01](#r4-01)、[HMI-05](#hmi-05)、[HMI-07](#hmi-07) |
| HMI-11.02 | ⬜ planned | <a id="hmi-11-02"></a>运行设备端历史采集 | 质量/时间/轮转/查询和断电恢复按profile裁剪 | [R4-02](#r4-02)、[HMI-11.01](#hmi-11-01) |
| HMI-11.03 | ⬜ planned | <a id="hmi-11-03"></a>运行设备端配方及传输 | 缓存/设备值分离，下载取消及部分失败保留状态 | [R4-03](#r4-03)、[R4-04](#r4-04)、[HMI-11.02](#hmi-11-02) |
| HMI-11.04 | ⬜ planned | <a id="hmi-11-04"></a>运行设备端权限控制 | 显示/触控/写入独立校验，共同拒绝语料通过 | [R3-03](#r3-03)、[HMI-11.03](#hmi-11-03) |

## INT · 单目标设备组合与验收

已有依据与边界：[设备执行层设计](design/embedded-runtime.md)、[硬件候选](design/hardware-selection.md)。全部待实板验收；具体设备操作仍须明确目标与操作范围。

### INT-01

**交付：首板准确 BOM/profile 与成本复核。状态：⬜ `planned`。** 主归属：板卡集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| INT-01.01 | ⬜ planned | <a id="int-01-01"></a>冻结首板可采购BOM及修订 | 屏/触控/网口/24V/隔离/连接器均有准确料号 | [E0-05](#e0-05) |
| INT-01.02 | ⬜ planned | <a id="int-01-02"></a>核对board profile与真实接线 | 引脚、IO通道、传感器和存储布局与硬件一致 | [INT-01.01](#int-01-01) |
| INT-01.03 | ⬜ planned | <a id="int-01-03"></a>复核成本及供货假设 | 采购/装配/测试/支持成本分项，预算与实付款分开 | [INT-01.02](#int-01-02) |

### INT-02

**交付：IoTEmbedded + 本仓 runtime + LVGL 产品固件。状态：⬜ `planned`。** 主归属：固件集成。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| INT-02.01 | ⬜ planned | <a id="int-02-01"></a>组合固定依赖产品固件 | IoTEmbedded/HMI/LVGL提交和配置完整锁定 | [IEB-01](#ieb-01)、[IEB-08](#ieb-08)、[HMI-06](#hmi-06) |
| INT-02.02 | ⬜ planned | <a id="int-02-02"></a>取得可复现构建及容量回执 | 工具链、源码/链接/map/size、资源阈值都对应固定版本 | [INT-02.01](#int-02-01)、[E0-05.05](#e0-05-05) |
| INT-02.03 | ⬜ planned | <a id="int-02-03"></a>执行具名设备首次受控启动 | 目标与操作范围明确后记录固件/板卡/启动状态 | [INT-02.02](#int-02-02)、[INT-01](#int-01) |

### INT-03

**交付：最小设备闭环。状态：⬜ `planned`。** 主归属：验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| INT-03.01 | ⬜ planned | <a id="int-03-01"></a>从真实设计入口生成并下发包 | 固定示例/工具/设备，传输与设备包摘要一致 | [INT-01](#int-01)、[INT-02](#int-02)、[HMI-08.05](#hmi-08-05)、[LVE-05](#lve-05) |
| INT-03.02 | ⬜ planned | <a id="int-03-02"></a>验证触摸和实体输入驱动UI | BASIC创建真实控件，输入→事件→显示轨迹有回执 | [INT-03.01](#int-03-01)、[HMI-06.05](#hmi-06-05) |
| INT-03.03 | ⬜ planned | <a id="int-03-03"></a>验证GPIO与一个固定传感器 | 变量质量/单位/实际读回与灯/数值一致 | [INT-03.02](#int-03-02)、[HMI-07](#hmi-07) |
| INT-03.04 | ⬜ planned | <a id="int-03-04"></a>重启并回读同一有效包 | 包代际/摘要/固件SHA与预期一致，闭环材料齐备 | [INT-03.03](#int-03-03) |

### INT-04

**交付：资源/脚本独立更新与恢复。状态：⬜ `planned`。** 主归属：验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| INT-04.01 | ⬜ planned | <a id="int-04-01"></a>验证正常资源脚本独立更新 | 固件SHA不变，设计/用户代码/资源代际一致 | [INT-03](#int-03) |
| INT-04.02 | ⬜ planned | <a id="int-04-02"></a>验证损坏及不兼容包拒绝 | 长度/摘要/旧API/超预算错误不破坏现用包 | [INT-04.01](#int-04-01) |
| INT-04.03 | ⬜ planned | <a id="int-04-03"></a>验证更新中断电和激活失败 | 固定故障点下恢复旧包或完成新包，状态可读回 | [INT-04.02](#int-04-02) |
| INT-04.04 | ⬜ planned | <a id="int-04-04"></a>验证恢复工具及升级说明 | 可重复操作、回退范围和设备身份记录齐备 | [INT-04.03](#int-04-03) |

### INT-05

**交付：并发与性能。状态：⬜ `planned`。** 主归属：验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| INT-05.01 | ⬜ planned | <a id="int-05-01"></a>冻结并发语料和性能阈值 | 动画/事件/协议负载与板卡版本先固定，再设通过阈值 | [INT-03](#int-03)、[E0-05.05](#e0-05-05) |
| INT-05.02 | ⬜ planned | <a id="int-05-02"></a>测量触控延迟、刷新率及内存 | 峰值/分布/堆栈/丢帧关联固定负载与时长 | [INT-05.01](#int-05-01) |
| INT-05.03 | ⬜ planned | <a id="int-05-03"></a>验证脚本超时和故障隔离 | 死循环/队列溢出/IO超时后UI与设备可恢复 | [INT-05.02](#int-05-02)、[HMI-09](#hmi-09) |
| INT-05.04 | ⬜ planned | <a id="int-05-04"></a>验证协议与网关并发质量 | 断线/重连/写反馈及过期质量不被并发负载破坏 | [INT-05.03](#int-05-03)、[HMI-10](#hmi-10) |

### INT-06

**交付：工业样机和后续发行门禁。状态：⬜ `planned`。** 主归属：板卡集成 + 验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| INT-06.01 | ⬜ planned | <a id="int-06-01"></a>验证24V与工业IO电气 | 供电、隔离、保护及引脚边界有实物测量 | [INT-04](#int-04)、[INT-05](#int-05) |
| INT-06.02 | ⬜ planned | <a id="int-06-02"></a>安排ESD/EMC与温度验证 | 方法、环境、样品和报告明确，认证另列 | [INT-06.01](#int-06-01) |
| INT-06.03 | ⬜ planned | <a id="int-06-03"></a>完成固定环境长稳试验 | 时长/负载/故障阈值/恢复及全部失败记录保留 | [INT-06.02](#int-06-02) |
| INT-06.04 | ⬜ planned | <a id="int-06-04"></a>完成安装升级和交付说明 | 供电/接线/固件/包/回退/维护流程可重复 | [INT-06.03](#int-06-03) |

## R0 · 匿名研究与原程序规格

已有依据与边界：[匿名研究概览](analysis/overview.md)、[帮助分析](analysis/manual-analysis.md)、[静态设备/宏合同](analysis/device-and-script-contracts.md)、[原生诊断](analysis/native-troubleshooting.md)。详细身份、摘要、样本和截图留在仓库外私有研究目录。

### R0-01

**交付：安装身份、PE 与文件清单。状态：✅ `done-local`。** 主归属：研究/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R0-01.01 | ✅ done-local | <a id="r0-01-01"></a>建立匿名安装文件清单 | 原清单记录6370文件，源安装只读，详情仅私有归档 | 无 |
| R0-01.02 | ✅ done-local | <a id="r0-01-02"></a>确认PE与模块事实 | x86/无CLR/导入模块等有原REA artifact证据 | [R0-01.01](#r0-01-01) |
| R0-01.03 | ✅ done-local | <a id="r0-01-03"></a>隔离身份与原始证据 | 仓库只留匿名结论，摘要及身份映射不写公共文档 | [R0-01.02](#r0-01-02)、[GOV-08](#gov-08) |

### R0-02

**交付：帮助功能矩阵、旅程、冲突表。状态：✅ `done-local`。** 主归属：研究/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R0-02.01 | ✅ done-local | <a id="r0-02-01"></a>提取帮助功能域和索引 | 原报告覆盖46功能域及648页/目录索引 | [R0-01](#r0-01) |
| R0-02.02 | ✅ done-local | <a id="r0-02-02"></a>建立十条使用旅程 | 功能顺序与资料出处可追溯，不冒称原UI已运行 | [R0-02.01](#r0-02-01) |
| R0-02.03 | ✅ done-local | <a id="r0-02-03"></a>记录文档矛盾和未知项 | 格式、模拟、设备和宏冲突独立列待验证 | [R0-02.02](#r0-02-02) |

### R0-03

**交付：型号/驱动/宏静态契约。状态：✅ `done-local`。** 主归属：研究/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R0-03.01 | ✅ done-local | <a id="r0-03-01"></a>整理型号和PLC配置静态能力 | 原私有映射及匿名结论覆盖72型号/139配置 | [R0-01](#r0-01) |
| R0-03.02 | ✅ done-local | <a id="r0-03-02"></a>整理宏声明与文件关联 | 34声明、扩展名关联及异常有原行号证据 | [R0-03.01](#r0-03-01) |
| R0-03.03 | ✅ done-local | <a id="r0-03-03"></a>区分声明与未知ABI/协议 | 静态DLL/字符串不得标成协议或硬件兼容 | [R0-03.02](#r0-03-02) |

### R0-04

**交付：REA 原生函数调查通路。状态：🟡 `partial`。** 主归属：研究/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R0-04.01 | ✅ done-local | <a id="r0-04-01"></a>验证小DLL直接Ghidra分析 | 原退出0仅证明引擎/JDK通路，源安装只读 | [R0-01](#r0-01) |
| R0-04.02 | 🟡 partial | <a id="r0-04-02"></a>收敛REA启动诊断 | 已保留大程序超时和DLL拒绝；桥接细节仍缺证据 | [R0-04.01](#r0-04-01) |
| R0-04.03 | ⬜ planned | <a id="r0-04-03"></a>验证最小PE应用桥接与函数Evidence | 明确小输入/超时/次数，真实函数证据可复核 | [R0-04.02](#r0-04-02) |

### R0-05

**交付：原程序最小黄金工程。状态：⬜ `planned`。** 主归属：研究/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R0-05.01 | ⬜ planned | <a id="r0-05-01"></a>用原UI创建空黄金工程 | 真实800×480工程，记录版本、步骤和私有原样本 | [R0-02](#r0-02) |
| R0-05.02 | ⬜ planned | <a id="r0-05-02"></a>用原UI创建六控件工程 | 默认值/属性/变量记录可与新实现对照 | [R0-05.01](#r0-05-01) |
| R0-05.03 | ⬜ planned | <a id="r0-05-03"></a>执行原保存重开和离线模拟 | 原文件字节/私有hash/截图齐备，自建JSON不得替代 | [R0-05.02](#r0-05-02) |

### R0-06

**交付：`.hs/.sm/.knr/.laz` 格式关系。状态：⬜ `planned`。** 主归属：研究/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R0-06.01 | ⬜ planned | <a id="r0-06-01"></a>采集五组单变化工程 | 空/单对象/绑定/图片/两画面样例原UI生成 | [R0-04.03](#r0-04-03)、[R0-05](#r0-05) |
| R0-06.02 | ⬜ planned | <a id="r0-06-02"></a>确认实际扩展名和容器关系 | 读取/写入、版本、编码与校验有差分证据 | [R0-06.01](#r0-06-01) |
| R0-06.03 | ⬜ planned | <a id="r0-06-03"></a>形成可复核格式规格 | 文档矛盾逐项收敛，未知字段/格式限制保持未知 | [R0-06.02](#r0-06-02) |

### R0-07

**交付：编辑/运行关键函数追踪。状态：⬜ `planned`。** 主归属：研究/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R0-07.01 | ⬜ planned | <a id="r0-07-01"></a>追踪打开保存与对象序列化 | 每次一个问题，地址/xref/函数证据与黄金样例一致 | [R0-04.03](#r0-04-03)、[R0-06](#r0-06) |
| R0-07.02 | ⬜ planned | <a id="r0-07-02"></a>追踪地址解析与模拟入口 | 输入、执行路径和结果有运行对照，反编译局限保留 | [R0-07.01](#r0-07-01) |
| R0-07.03 | ⬜ planned | <a id="r0-07-03"></a>追踪编译产物及依赖 | 生成文件和原目标能力有证据，未获许可产物不分发 | [R0-07.02](#r0-07-02) |

## R1 · 新工程与离线内核

已有依据与边界：[Windows 初版验证](verification-2026-10-10.md)、[自有离线样例](../samples/offline-demo.hmistudio.json)。已完成项仅为现有 C#/.hmistudio.json 合同，不证明旧格式、PLC 或设备兼容。

### R1-01

**交付：文档模型与独立 schema 1。状态：✅ `done-local`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R1-01.01 | ✅ done-local | <a id="r1-01-01"></a>建立schema1和稳定ID模型 | 屏幕/控件/变量与ID唯一性有核心合同证据 | [R0-02](#r0-02)、[R0-03](#r0-03) |
| R1-01.02 | ✅ done-local | <a id="r1-01-02"></a>校验类型、几何和颜色 | 非法值/引用拒绝；未知schema/字段不静默丢失 | [R1-01.01](#r1-01-01) |

### R1-02

**交付：受限读写与失败保留。状态：✅ `done-local`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R1-02.01 | ✅ done-local | <a id="r1-02-01"></a>实现有界JSON读写 | 源生成JSON、16MiB上限及输入拒绝已测 | [R1-01](#r1-01) |
| R1-02.02 | ✅ done-local | <a id="r1-02-02"></a>实现临时替换与失败保留 | 同目录原子替换；取消/失败保留旧字节并回收临时文件 | [R1-02.01](#r1-02-01) |

### R1-03

**交付：独立模拟状态。状态：✅ `done-local`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R1-03.01 | ✅ done-local | <a id="r1-03-01"></a>隔离工程与模拟状态 | Boolean/Number运行状态不修改工程初始值 | [R1-01](#r1-01) |
| R1-03.02 | ✅ done-local | <a id="r1-03-02"></a>验证切换、Reset和非法写拒绝 | 核心合同覆盖状态复位与类型/数值拒绝 | [R1-03.01](#r1-03-01) |

### R1-04

**交付：泵站离线示例。状态：✅ `done-local`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R1-04.01 | ✅ done-local | <a id="r1-04-01"></a>建立自有泵站离线示例 | 800×480/13对象，按钮→灯/数值由自有JSON描述 | [R1-02](#r1-02)、[R1-03](#r1-03) |
| R1-04.02 | ✅ done-local | <a id="r1-04-02"></a>验证Windows编辑模拟旅程 | 原8项桌面smoke及截图已存，平台边界明确 | [R1-04.01](#r1-04-01) |

### R1-05

**交付：正式变量、逻辑 IO 与地址模型。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R1-05.01 | ⬜ planned | <a id="r1-05-01"></a>定义正式值类型与数值转换 | 16/32位、浮点、精度/溢出/端序/单位固定向量 | [E0-04](#e0-04)、[R1-01](#r1-01) |
| R1-05.02 | ⬜ planned | <a id="r1-05-02"></a>定义逻辑通道、质量和时间戳 | 设备profile与变量读写/过期/错误模型一致 | [R1-05.01](#r1-05-01) |
| R1-05.03 | ⬜ planned | <a id="r1-05-03"></a>实现schema迁移与持久化 | 不改变旧Number含义，旧工程能显式迁移或拒绝 | [R1-05.02](#r1-05-02) |
| R1-05.04 | ⬜ planned | <a id="r1-05-04"></a>建立旧地址兼容映射合同 | LB/LW/RWI独立映射；新IO路径不等待此兼容支线 | [R1-05.03](#r1-05-03)、[R0-06](#r0-06) |

## R2 · 公共编辑工作台

已有依据与边界：[Windows 初版验证](verification-2026-10-10.md)、[统一设计器职责](knowledge/designer-and-targets.md)。R2-01/02 是已有 Avalonia 切片；R2-03 起在 LvglEditor 共用 Web UI 演进，HmiCraft 适配模型并保留旧切片回归，不另建可视化画布。

### R2-01

**交付：基础画布与属性面板。状态：✅ `done-local`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R2-01.01 | ✅ done-local | <a id="r2-01-01"></a>实现六控件画布操作 | 原Avalonia切片添加/选择/拖动/删除及首画面已验 | R1 |
| R2-01.02 | ✅ done-local | <a id="r2-01-02"></a>实现属性校验与显示适配 | 原切片属性/几何/绑定和比例适配有测试/smoke证据 | [R2-01.01](#r2-01-01) |

### R2-02

**交付：撤销/重做与未保存保护。状态：✅ `done-local`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R2-02.01 | ✅ done-local | <a id="r2-02-01"></a>实现有界撤销和重做 | 原100步上限及操作回退已有合同/smoke | [R2-01](#r2-01) |
| R2-02.02 | ✅ done-local | <a id="r2-02-02"></a>实现文件忙与未保存保护 | 保存/打开禁止编辑与切换；失败保留dirty | [R2-02.01](#r2-02-01) |
| R2-02.03 | ✅ done-local | <a id="r2-02-03"></a>收束拖动中断和失焦 | 原收尾逻辑已验；OS级捕获丢失仍在R9验收 | [R2-02.02](#r2-02-02) |

### R2-03

**交付：多画面/窗口管理。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R2-03.01 | ⬜ planned | <a id="r2-03-01"></a>验收页面创建、复制和稳定ID | GEN-02；新页面/窗口共用Web模型，无编号冲突；跨仓追踪：[GEN-02.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-05) | [R1-01](#r1-01)、[R2-02](#r2-02)、[LVE-04.01](#lve-04-01) |
| R2-03.02 | ⬜ planned | <a id="r2-03-02"></a>验收启动页和页面切换 | 页面/窗口定位与引用可持久化，重开恢复选择；跨仓追踪：[GEN-02.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-05) | [R2-03.01](#r2-03-01) |
| R2-03.03 | ⬜ planned | <a id="r2-03-03"></a>验收页面删除引用诊断 | 同名/被引用/活动页删除可拒绝或显式处理；跨仓追踪：[GEN-02.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-05) | [R2-03.02](#r2-03-02) |

### R2-04

**交付：变量表与绑定选择器。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R2-04.01 | ⬜ planned | <a id="r2-04-01"></a>验收完整变量表编辑 | 类型/初值/单位/质量可编辑，不限于前四变量；跨仓追踪：[GEN-02.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-07)、[GEN-07.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-07) | [R1-05.03](#r1-05-03)、[R2-01](#r2-01)、[LVE-04.01](#lve-04-01) |
| R2-04.02 | ⬜ planned | <a id="r2-04-02"></a>验收绑定选择与类型校验 | 控件/事件/逻辑IO选择同模型变量，非法类型拒绝；跨仓追踪：[GEN-02.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-07)、[GEN-07.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-07) | [R2-04.01](#r2-04-01) |
| R2-04.03 | ⬜ planned | <a id="r2-04-03"></a>验收引用重命名与删除报告 | 原子更新全部引用，删除前列影响；保存重开一致；跨仓追踪：[GEN-02.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-07)、[GEN-07.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-07) | [R2-04.02](#r2-04-02) |

### R2-05

**交付：多选与布局命令。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R2-05.01 | ⬜ planned | <a id="r2-05-01"></a>验收多选和缩放手柄 | 框选/增减选择/几何修改受边界与最小尺寸约束；跨仓追踪：[GEN-02.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-06) | [R2-02](#r2-02)、[R2-03](#r2-03) |
| R2-05.02 | ⬜ planned | <a id="r2-05-02"></a>验收对齐、层序和网格命令 | 每次命令形成单一撤销记录，保存后位置一致；跨仓追踪：[GEN-02.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-06) | [R2-05.01](#r2-05-01) |
| R2-05.03 | ⬜ planned | <a id="r2-05-03"></a>验收组合、锁定和剪贴板 | 稳定ID重分配/引用/层级正确，锁定对象不被误改；跨仓追踪：[GEN-02.06](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-06) | [R2-05.02](#r2-05-02) |

### R2-06

**交付：图片、字体、多语言。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R2-06.01 | ⬜ planned | <a id="r2-06-01"></a>验收自有图片导入与资源引用 | GEN-06；来源、去重/缺失/路径/尺寸诊断可复现；跨仓追踪：[GEN-02.08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-08)、[GEN-06.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-04)、[GEN-06.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-05) | [R2-03](#r2-03)、[LVE-02](#lve-02) |
| R2-06.02 | ⬜ planned | <a id="r2-06-02"></a>验收字体管理与缺字诊断 | 来源/字号/字符集/转换版本固定，缺字体不假成功；跨仓追踪：[GEN-02.08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-08)、[GEN-06.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-04)、[GEN-06.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-05) | [R2-06.01](#r2-06-01) |
| R2-06.03 | ⬜ planned | <a id="r2-06-03"></a>验收并实现工程多语言资源 | 工程文本语言范围依需求冻结；与UI英中俄切换分开；跨仓追踪：[GEN-02.08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-08)、[GEN-06.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-04)、[GEN-06.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-05) | [R2-06.02](#r2-06-02) |
| R2-06.04 | ⬜ planned | <a id="r2-06-04"></a>验收资源保存、重开和三目标输出 | 同资源引用映射GEN-06，各目标不支持项明确拒绝；跨仓追踪：[GEN-02.08](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-08)、[GEN-06.04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-04)、[GEN-06.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-06-05) | [R2-06.03](#r2-06-03) |

### R2-07

**交付：编辑会话与大型工程。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R2-07.01 | ⬜ planned | <a id="r2-07-01"></a>明确Web编辑命令与会话边界 | 撤销/dirty/选择/文件异步统一；旧切片仅兼容回归；跨仓追踪：[GEN-02.10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-10)、[GEN-09.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09-07) | [R2-03](#r2-03)、[R2-05](#r2-05) |
| R2-07.02 | ⬜ planned | <a id="r2-07-02"></a>验收大型工程性能基线 | 100/1000/10000对象语料、机器/测量方法/阈值固定；跨仓追踪：[GEN-02.10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-10)、[GEN-09.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09-07) | [R2-07.01](#r2-07-01) |
| R2-07.03 | ⬜ planned | <a id="r2-07-03"></a>验收并回归编辑旅程 | 延迟/内存前后对比，保存/撤销/引用语义不退化；跨仓追踪：[GEN-02.10](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-10)、[GEN-09.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-09-07) | [R2-07.02](#r2-07-02) |

## R3 · 控件和事件语义

已有依据与边界：[Windows 初版验证](verification-2026-10-10.md)、[统一设计器职责](knowledge/designer-and-targets.md)。新编辑能力归 LvglEditor，运行合同与设备证据分别归 HmiCraft/目标 runtime。

### R3-01

**交付：位/字按钮与输入。状态：🟡 `partial`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R3-01.01 | ✅ done-local | <a id="r3-01-01"></a>保留Boolean toggle基础语义 | 原离线按钮→Boolean→灯已有合同和Windows证据 | [R1-03](#r1-03)、[R2-01](#r2-01) |
| R3-01.02 | ⬜ planned | <a id="r3-01-02"></a>实现置位、复位与点动动作 | 按下/松开/失焦/断线/取消有安全收束语料；跨仓追踪：[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R3-01.01](#r3-01-01)、[R1-05.03](#r1-05-03)、[R2-04](#r2-04) |
| R3-01.03 | ⬜ planned | <a id="r3-01-03"></a>实现字写入、增减及限值 | 常数/步长/范围/类型转换及实际反馈明确；跨仓追踪：[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R3-01.02](#r3-01-02) |

### R3-02

**交付：数值/文本/多态。状态：🟡 `partial`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R3-02.01 | ✅ done-local | <a id="r3-02-01"></a>保留Number数值显示 | 原double原型显示已验，未宣称PLC数值兼容 | [R1-03](#r1-03)、[R2-01](#r2-01) |
| R3-02.02 | ⬜ planned | <a id="r3-02-02"></a>实现类型精度及线性转换 | Y=aX+b、舍入/越界/反向输入有固定向量；跨仓追踪：[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R3-02.01](#r3-02-01)、[R3-01.03](#r3-01-03) |
| R3-02.03 | ⬜ planned | <a id="r3-02-03"></a>实现文本、密码和编码显示 | 文本长度/ASCII或明确字符集/密码显示独立验收；跨仓追踪：[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R3-02.02](#r3-02-02) |
| R3-02.04 | ⬜ planned | <a id="r3-02-04"></a>实现多态与状态绕回 | 0～31状态、未知值/边界/切换行为有语料；跨仓追踪：[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R3-02.03](#r3-02-03) |

### R3-03

**交付：导航/窗口/权限。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R3-03.01 | ⬜ planned | <a id="r3-03-01"></a>实现切屏、弹窗与自定义键盘 | 页面/窗口生命周期及输入取消可重复；跨仓追踪：[GEN-02.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-05)、[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R2-03](#r2-03)、[R1-05.03](#r1-05-03) |
| R3-03.02 | ⬜ planned | <a id="r3-03-02"></a>实现显示和触控独立权限 | 等级/位/字条件及通知位逐项拒绝向量；跨仓追踪：[GEN-02.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-05)、[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R3-03.01](#r3-03-01) |
| R3-03.03 | ⬜ planned | <a id="r3-03-03"></a>验证权限变化及退出边界 | 运行时权限切换、失焦、锁定和禁止写入不绕过；跨仓追踪：[GEN-02.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-05)、[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R3-03.02](#r3-03-02) |

### R3-04

**交付：图形/动态可视对象。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R3-04.01 | ⬜ planned | <a id="r3-04-01"></a>实现基础几何对象族 | 线/多边形/圆弧逐对象固定渲染语料；跨仓追踪：[GEN-02.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-11)、[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-04)、[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [R2-06](#r2-06)、[R3-02](#r3-02) |
| R3-04.02 | ⬜ planned | <a id="r3-04-02"></a>实现仪表、趋势和滑动对象族 | 范围/精度/触控/更新频率按目标能力验收；跨仓追踪：[GEN-02.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-11)、[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-04)、[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [R3-04.01](#r3-04-01) |
| R3-04.03 | ⬜ planned | <a id="r3-04-03"></a>实现图片、GIF和轨迹对象族 | 帧/资源/内存/生命周期逐项受profile限制；跨仓追踪：[GEN-02.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-11)、[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-04)、[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [R3-04.02](#r3-04-02) |
| R3-04.04 | ⬜ planned | <a id="r3-04-04"></a>分别验收各族渲染与交互 | Web预览和所选目标runtime各记录支持/拒绝项；跨仓追踪：[GEN-02.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-11)、[GEN-03](../external/LvglEditor/ROADMAP.zh-CN.md#gen-03)、[GEN-04](../external/LvglEditor/ROADMAP.zh-CN.md#gen-04)、[GEN-05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-05) | [R3-04.03](#r3-04-03)、[OUT-06.03](#out-06-03) |

### R3-05

**交付：确定性运行调度。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R3-05.01 | ⬜ planned | <a id="r3-05-01"></a>引入可注入运行时钟 | 输入/变量/画面/定时器事件顺序与时间可重复；跨仓追踪：[GEN-07.09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-09)、[GEN-08.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-08-05) | [R1-05.03](#r1-05-03)、[R3-01.03](#r3-01-03) |
| R3-05.02 | ⬜ planned | <a id="r3-05-02"></a>实现暂停、单步和时钟推进 | 同输入产生固定轨迹，停止时不改变工程初值；跨仓追踪：[GEN-07.09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-09)、[GEN-08.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-08-05) | [R3-05.01](#r3-05-01) |
| R3-05.03 | ⬜ planned | <a id="r3-05-03"></a>实现质量、错误和事件日志 | 队列/溢出/异常/恢复可定位并对照设备合同；跨仓追踪：[GEN-07.09](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-09)、[GEN-08.05](../external/LvglEditor/ROADMAP.zh-CN.md#gen-08-05) | [R3-05.02](#r3-05-02) |

## R4 · 报警、历史、配方与传输

已有依据与边界：[设备执行层设计](design/embedded-runtime.md)、[统一设计器职责](knowledge/designer-and-targets.md)。编辑模型与 runtime 采用共同语料，不能由编辑端测试推导设备端完成。

### R4-01

**交付：报警规则与状态机。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R4-01.01 | ⬜ planned | <a id="r4-01-01"></a>定义报警条件与独立状态 | 触发/恢复/确认/清除、阈值/边沿/时间戳固定语料；跨仓追踪：[GEN-02.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-12)、[GEN-07.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-12) | [R3-05](#r3-05) |
| R4-01.02 | ⬜ planned | <a id="r4-01-02"></a>实现去重、显示和历史关联 | 同一报警ID状态一致，重复边沿不重复建记录；跨仓追踪：[GEN-02.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-12)、[GEN-07.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-12) | [R4-01.01](#r4-01-01) |
| R4-01.03 | ⬜ planned | <a id="r4-01-03"></a>验证重启、质量与边界状态 | 坏值/断线/过期/跨阈值/容量上限有拒绝或恢复结果；跨仓追踪：[GEN-02.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-12)、[GEN-07.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-12) | [R4-01.02](#r4-01-02) |

### R4-02

**交付：数据采集与历史。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R4-02.01 | ⬜ planned | <a id="r4-02-01"></a>实现周期和边沿采集 | 单边沿一次采样，质量差时不写假新值；跨仓追踪：[GEN-02.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-12)、[GEN-07.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-12) | [R3-05](#r3-05) |
| R4-02.02 | ⬜ planned | <a id="r4-02-02"></a>实现历史存储与轮转 | 容量/时间/断电/清理策略固定，不破坏有效记录；跨仓追踪：[GEN-02.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-12)、[GEN-07.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-12) | [R4-02.01](#r4-02-01) |
| R4-02.03 | ⬜ planned | <a id="r4-02-03"></a>实现查询和导出 | 时间范围/质量/缺失数据可核对，编码和格式明确；跨仓追踪：[GEN-02.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-12)、[GEN-07.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-12) | [R4-02.02](#r4-02-02) |

### R4-03

**交付：配方模型与缓存。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R4-03.01 | ⬜ planned | <a id="r4-03-01"></a>定义配方库、缓存和设备值 | 三个状态及类型/单位/版本分别持久化；跨仓追踪：[GEN-02.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-12)、[GEN-07.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-12) | [R1-05.03](#r1-05-03)、[R3-05](#r3-05) |
| R4-03.02 | ⬜ planned | <a id="r4-03-02"></a>实现保存、加载及编辑缓存 | 切换/取消/失败不修改其他状态，引用可校验；跨仓追踪：[GEN-02.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-12)、[GEN-07.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-12) | [R4-03.01](#r4-03-01) |
| R4-03.03 | ⬜ planned | <a id="r4-03-03"></a>实现下载及部分失败恢复 | 期望值/实际写反馈分开，回滚/取消保持可读状态；跨仓追踪：[GEN-02.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-02-12)、[GEN-07.12](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-12) | [R4-03.02](#r4-03-02) |

### R4-04

**交付：数据传输规则。状态：⬜ `planned`。** 主归属：LvglEditor 演进；HmiCraft 保留原切片合同。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R4-04.01 | ⬜ planned | <a id="r4-04-01"></a>定义地址块和传输规则 | 源/目标/长度/类型/端序/重叠与越界检查明确；跨仓追踪：[GEN-07.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-07)、[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R1-05.03](#r1-05-03)、[R3-05](#r3-05) |
| R4-04.02 | ⬜ planned | <a id="r4-04-02"></a>实现触发、进度和完成状态 | 受预算/取消/超时约束，反馈不由发出请求推导；跨仓追踪：[GEN-07.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-07)、[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R4-04.01](#r4-04-01) |
| R4-04.03 | ⬜ planned | <a id="r4-04-03"></a>验证重叠与部分失败 | 中断/重试/失败块有固定结果，设备和模拟各自记录；跨仓追踪：[GEN-07.07](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-07)、[GEN-07.11](../external/LvglEditor/ROADMAP.zh-CN.md#gen-07-11) | [R4-04.02](#r4-04-02) |

## R5 · 旧工程只读兼容

已有依据与边界：[帮助分析](analysis/manual-analysis.md)、[研究边界](knowledge/research-and-attribution.md)。本线后置，只读原样本，不写回旧工程。

### R5-01

**交付：旧容器与资源读取。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R5-01.01 | ⬜ planned | <a id="r5-01-01"></a>探测旧容器和版本 | 按真实原样例识别，不猜扩展名即确定格式 | [R0-06](#r0-06) |
| R5-01.02 | ⬜ planned | <a id="r5-01-02"></a>实现有界只读解包 | 路径/尺寸/嵌套/编码限制，独占目录且不执行宏/二进制 | [R5-01.01](#r5-01-01) |
| R5-01.03 | ⬜ planned | <a id="r5-01-03"></a>拒绝损坏与未知输入 | 坏索引/截断/未知版本可诊断，源字节不改变 | [R5-01.02](#r5-01-02) |

### R5-02

**交付：屏幕与基础对象映射。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R5-02.01 | ⬜ planned | <a id="r5-02-01"></a>映射屏幕和基础对象 | 位置/文字/颜色/层序逐对象对照黄金原样例 | [R5-01](#r5-01)、[R2-03](#r2-03) |
| R5-02.02 | ⬜ planned | <a id="r5-02-02"></a>映射变量和基础绑定 | 类型/地址/引用按固定语料检查，未知项有报告 | [R5-02.01](#r5-02-01)、[R1-05.04](#r1-05-04)、[R3-01](#r3-01) |
| R5-02.03 | ⬜ planned | <a id="r5-02-03"></a>保留不可表示对象及差异 | 原始记录只读保存，不能用空对象冒充导入成功 | [R5-02.02](#r5-02-02) |

### R5-03

**交付：复杂域映射。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R5-03.01 | ⬜ planned | <a id="r5-03-01"></a>映射报警、历史和配方 | 类型/状态/缓存规则按能力矩阵转换或拒绝 | [R5-02](#r5-02)、R4 |
| R5-03.02 | ⬜ planned | <a id="r5-03-02"></a>保留旧宏、语言和权限 | 宏只导入原文不执行，目标无法表示则明确诊断 | [R5-03.01](#r5-03-01)、[R6-01](#r6-01)、[R3-03](#r3-03) |
| R5-03.03 | ⬜ planned | <a id="r5-03-03"></a>验证复杂域差异报告 | 每条不可表示语义可追溯原记录，不能静默丢弃 | [R5-03.02](#r5-03-02) |

### R5-04

**交付：兼容报告与批量语料。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R5-04.01 | ⬜ planned | <a id="r5-04-01"></a>建立批量兼容语料 | 样例来源私有，按版本/特性/损坏场景分组 | [R5-02](#r5-02)、[R5-03](#r5-03) |
| R5-04.02 | ⬜ planned | <a id="r5-04-02"></a>生成逐工程兼容报告 | 可读/可编辑/可模拟/可导出分开列实际结果 | [R5-04.01](#r5-04-01) |
| R5-04.03 | ⬜ planned | <a id="r5-04-03"></a>验证只读与可重复转换 | 原文件hash不变，重复转换结果一致；writer继续后置 | [R5-04.02](#r5-04-02) |

## R6 · 旧 C 宏兼容

已有依据与边界：[宏静态合同](analysis/device-and-script-contracts.md)、[帮助分析](analysis/manual-analysis.md)。本线只处理旧 C 宏；BASIC/IoTEmbedded 不等待该兼容路线。

### R6-01

**交付：宏文档与导入保留。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R6-01.01 | ⬜ planned | <a id="r6-01-01"></a>只读保留C宏源码和声明 | 原文、变量/调用条件/诊断及私有来源可回查 | [R0-03](#r0-03)、[R0-06](#r0-06) |
| R6-01.02 | ⬜ planned | <a id="r6-01-02"></a>建立宏导入与引用报告 | 不执行宏，无法识别部分明确保留原记录 | [R6-01.01](#r6-01-01) |

### R6-02

**交付：语言和数值规范。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R6-02.01 | ⬜ planned | <a id="r6-02-01"></a>冻结语言子集及数值语义 | C89子集、整数宽度/溢出/移位/数组/字符串规范 | [R0-07](#r0-07)、[R6-01](#r6-01) |
| R6-02.02 | ⬜ planned | <a id="r6-02-02"></a>建立语言边界和拒绝语料 | 每宏长度/变量/数组/编码及不支持语法明确 | [R6-02.01](#r6-02-01) |
| R6-02.03 | ⬜ planned | <a id="r6-02-03"></a>实现解析并对照原证据 | AST/错误定位和已支持语法可验，不按C名称猜兼容 | [R6-02.02](#r6-02-02) |

### R6-03

**交付：执行模型。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R6-03.01 | ⬜ planned | <a id="r6-03-01"></a>建立有界宏执行宿主 | 循环/时间/内存预算、取消及错误定位明确 | [R3-05](#r3-05)、[R6-02](#r6-02) |
| R6-03.02 | ⬜ planned | <a id="r6-03-02"></a>定义事件、重入和退出行为 | 页面退出/重复触发/并发/异常路径有固定结果 | [R6-03.01](#r6-03-01) |
| R6-03.03 | ⬜ planned | <a id="r6-03-03"></a>验证宏语料与新增离线边界 | 原手册无宏离线模拟，新增能力单独验收 | [R6-03.02](#r6-03-02) |

### R6-04

**交付：库 API。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R6-04.01 | ⬜ planned | <a id="r6-04-01"></a>建立34声明的API合同清单 | 每项签名/参数/范围/证据/实现状态逐条登记 | [R6-02](#r6-02)、[R6-03](#r6-03) |
| R6-04.02 | ⬜ planned | <a id="r6-04-02"></a>实现字符串、数值和CRC API | 编码/CRC参数/缓冲上限/失败结果固定向量 | [R6-04.01](#r6-04-01) |
| R6-04.03 | ⬜ planned | <a id="r6-04-03"></a>实现绘图及剩余API并验证 | 各API按实际语料关闭，名称或导出不能证明兼容 | [R6-04.02](#r6-04-02) |

## R7 · 原设备协议兼容

已有依据与边界：[静态协议证据](analysis/device-and-script-contracts.md)、[原生调查缺口](analysis/native-troubleshooting.md)。兼容适配与 IEB-10 通用 MCU 协议分开，不复制协议栈。

### R7-01

**交付：传输/驱动接口。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R7-01.01 | ⬜ planned | <a id="r7-01-01"></a>划定传输与原驱动接口 | 串口/网络独立于协议，质量/取消/只读合同固定 | [R1-05.03](#r1-05-03)、[R3-05](#r3-05) |
| R7-01.02 | ⬜ planned | <a id="r7-01-02"></a>实现超时、断线和重连 | 模拟设备固定帧验证，不新增重复MCU协议栈 | [R7-01.01](#r7-01-01) |
| R7-01.03 | ⬜ planned | <a id="r7-01-03"></a>验证真实传输边界 | 具名接口/环境与模拟结果分开，写操作另定目标范围 | [R7-01.02](#r7-01-02) |

### R7-02

**交付：首个 Modbus 驱动。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R7-02.01 | ⬜ planned | <a id="r7-02-01"></a>收敛原Modbus静态及运行规格 | 功能码/寄存器/端序/异常对应原证据并处理冲突 | [R7-01](#r7-01)、[R0-07](#r0-07) |
| R7-02.02 | ⬜ planned | <a id="r7-02-02"></a>完成固定帧mock合同 | 正常/坏帧/超时/重连/事务限制可重复 | [R7-02.01](#r7-02-01) |
| R7-02.03 | ⬜ planned | <a id="r7-02-03"></a>完成首个具名实机回读 | 型号/固件/配置/帧与真实读值记录，mock不替代 | [R7-02.02](#r7-02-02) |

### R7-03

**交付：驱动扩展清单。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R7-03.01 | ⬜ planned | <a id="r7-03-01"></a>建立139配置状态矩阵 | observed/implemented/tested及来源严格分开 | [R7-02](#r7-02)、[R0-03](#r0-03) |
| R7-03.02 | ⬜ planned | <a id="r7-03-02"></a>按真实设备需求实现优先驱动 | 每个驱动独立语料/测试/设备门禁，不自动兼容DLL | [R7-03.01](#r7-03-01) |
| R7-03.03 | ⬜ planned | <a id="r7-03-03"></a>更新设备兼容及未测清单 | 只列有实机证据的范围，未知保留UNKNOWN | [R7-03.02](#r7-03-02) |

## R8 · 原触摸屏交付

已有依据与边界：[静态设备证据](analysis/device-and-script-contracts.md)、[研究边界](knowledge/research-and-attribution.md)。本线后置；每个原型号和操作范围独立验收。

### R8-01

**交付：型号能力与产物规范。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R8-01.01 | ⬜ planned | <a id="r8-01-01"></a>整理匿名型号与产物能力矩阵 | 72型号固件/脚本库/地址/页面上限仅按证据记录 | [R0-03](#r0-03)、[R0-07](#r0-07) |
| R8-01.02 | ⬜ planned | <a id="r8-01-02"></a>关闭缺失固件和尺寸冲突 | 逐项核对，未知配置明确禁止交付 | [R8-01.01](#r8-01-01) |
| R8-01.03 | ⬜ planned | <a id="r8-01-03"></a>形成首个原目标产物规范 | 具名目标、版本/入口/编码/校验有真实来源 | [R8-01.02](#r8-01-02) |

### R8-02

**交付：新后端/原产物兼容决策。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R8-02.01 | ⬜ planned | <a id="r8-02-01"></a>决定旧目标后端与许可方案 | 新PC runtime和原屏产物分开，旧库/编译器权属明确 | R6、[R8-01](#r8-01) |
| R8-02.02 | ⬜ planned | <a id="r8-02-02"></a>验证最小旧目标产物构建 | 固定工具链与原规格，不把桌面exe当固件 | [R8-02.01](#r8-02-01) |
| R8-02.03 | ⬜ planned | <a id="r8-02-03"></a>验证原设备可执行性边界 | 原程序/目标匹配证据齐备后才进入下装路线 | [R8-02.02](#r8-02-02) |

### R8-03

**交付：下载/读回协议。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R8-03.01 | ⬜ planned | <a id="r8-03-01"></a>冻结单一原型号传输规格 | 握手/完整帧/校验/分块/读回有记录 | R7、[R8-02](#r8-02) |
| R8-03.02 | ⬜ planned | <a id="r8-03-02"></a>实现取消及失败状态诊断 | 超时/断链/坏块后设备状态明确，不盲重试 | [R8-03.01](#r8-03-01) |
| R8-03.03 | ⬜ planned | <a id="r8-03-03"></a>执行具名设备下载与读回 | 明确设备和操作范围后比对产物/实际版本与读回 | [R8-03.02](#r8-03-02) |

### R8-04

**交付：受控设备验收。状态：⬜ `planned`。** 主归属：兼容实现/验证。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R8-04.01 | ⬜ planned | <a id="r8-04-01"></a>建立原工程等价任务集 | 布局/宏/协议输入和预期结果有固定样例 | [R8-03](#r8-03) |
| R8-04.02 | ⬜ planned | <a id="r8-04-02"></a>验证断线、断电和版本回退 | 失败及后续恢复回执分别保存 | [R8-04.01](#r8-04-01) |
| R8-04.03 | ⬜ planned | <a id="r8-04-03"></a>形成单型号验收结论 | 型号/固件/授权/未测范围齐备，不扩展到全部设备 | [R8-04.02](#r8-04-02) |

## R9 · 跨平台与发行

已有依据与边界：[Windows 初版验证](verification-2026-10-10.md)、[质量门禁](quality-gates.md)。已存 Windows 局部结果；Linux/macOS、安装和正式发布继续独立验收。

### R9-01

**交付：Windows 开发验证。状态：🟡 `partial`。** 主归属：各平台宿主/发布。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R9-01.01 | ✅ done-local | <a id="r9-01-01"></a>取得Windows开发基线验证 | 已有Release/11合同/format及8项GUI smoke；本轮回归另列 | [R2-01](#r2-01)、[R2-02](#r2-02) |
| R9-01.02 | ⬜ planned | <a id="r9-01-02"></a>验证文件选择与路径边界 | 长路径/网络盘/权限/取消/失败及未保存状态真实旅程 | [R9-01.01](#r9-01-01) |
| R9-01.03 | ⬜ planned | <a id="r9-01-03"></a>验证DPI、多屏及输入法 | 固定显示配置/中文输入/焦点/OS捕获丢失有截图和步骤 | [R9-01.02](#r9-01-02) |
| R9-01.04 | ⬜ planned | <a id="r9-01-04"></a>验证键盘和辅助功能 | 焦点顺序/快捷键/读屏/可访问标签在所选宿主测试 | [R9-01.03](#r9-01-03)、[LVE-10.02](#lve-10-02) |

### R9-02

**交付：Linux 原生桌面验证。状态：⬜ `planned`。** 主归属：各平台宿主/发布。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R9-02.01 | ⬜ planned | <a id="r9-02-01"></a>建立Linux原生宿主构建 | 固定发行版/架构/图形会话/依赖与宿主版本 | R2、R3、[LVE-10.01](#lve-10-01) |
| R9-02.02 | ⬜ planned | <a id="r9-02-02"></a>完成Linux黄金工程旅程 | 窗口/字体/输入/文件选择/保存/模拟在Linux实际执行 | [R9-02.01](#r9-02-01) |
| R9-02.03 | ⬜ planned | <a id="r9-02-03"></a>记录Linux安装和未测范围 | 资源路径/权限/DPI/恢复实际通过，Windows证据不替代 | [R9-02.02](#r9-02-02) |

### R9-03

**交付：macOS 原生桌面验证。状态：⬜ `planned`。** 主归属：各平台宿主/发布。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R9-03.01 | ⬜ planned | <a id="r9-03-01"></a>建立macOS原生宿主构建 | 明确Intel/Apple Silicon支持范围和固定系统/依赖 | R2、R3、[LVE-10.01](#lve-10-01) |
| R9-03.02 | ⬜ planned | <a id="r9-03-02"></a>完成macOS黄金工程旅程 | Retina/键盘/字体/文件访问/保存/模拟在macOS执行 | [R9-03.01](#r9-03-01) |
| R9-03.03 | ⬜ planned | <a id="r9-03-03"></a>记录macOS安装和未测范围 | 权限/资源/恢复实际通过，workflow跳过不算包验收 | [R9-03.02](#r9-03-02) |

### R9-04

**交付：安装与发布。状态：⬜ `planned`。** 主归属：各平台宿主/发布。

| ID | 状态 | 子任务 / 交付 | 验收 / 已有证据 | 前置任务 |
|---|---|---|---|---|
| R9-04.01 | ⬜ planned | <a id="r9-04-01"></a>制作各平台安装候选包 | 固定版本、依赖/许可/签名策略及兼容矩阵 | [R9-01](#r9-01)、[R9-02](#r9-02)、[R9-03](#r9-03)、[GOV-04](#gov-04) |
| R9-04.02 | ⬜ planned | <a id="r9-04-02"></a>验证安装、升级及卸载 | 用户数据/旧工程备份/回退和权限旅程通过 | [R9-04.01](#r9-04-01) |
| R9-04.03 | ⬜ planned | <a id="r9-04-03"></a>完成正式发布及回读 | 候选验收与发布范围明确后记录版本/资产/回读 | [R9-04.02](#r9-04-02)、[GOV-06.02](#gov-06-02) |
