# ADR 0004 · OpenUI-inspired 生成式 LVGL HMI

日期：2026-12-07，Asia/Shanghai

状态：已确认，作为新功能的活动路线

## 背景

HmiCraft 的目标是让设备厂商用自然语言描述工业 HMI，由 AI 生成可审计的界面，再以 C 和 LVGL 产物运行在 framebuffer 或具体显示控制器上。现有 Avalonia 切片和 `external/LvglEditor` 的拖放工作台已经证明了工程文件、控件属性和基础模拟的早期边界，但它们的交互方式和三目标生成路线不再是新产品的主设计。

OpenUI 的公开仓库把生成式 UI 分成组件库、由组件合同生成的 system prompt、模型输出的 OpenUI Lang 流、逐步解析和 renderer。`@openuidev/lang-core` 提供 framework-agnostic parser、streaming parser、JSON Schema/prompt 生成、运行时求值和增量 statement merge。仓库当前的 renderer 与查询/动作运行时面向 Web 生态，根仓库与 `lang-core` 均为 MIT。

来源：

- OpenUI README <https://github.com/thesysdev/openui/blob/main/README.md>
- OpenUI `lang-core` README <https://github.com/thesysdev/openui/blob/main/packages/lang-core/README.md>
- OpenUI Lang 规范 <https://openui.com/docs/openui-lang/specification>

## 决定

### 产品路线

HmiCraft 采用 AI-first 的生成式 HMI 工作台。自然语言请求、目标设备能力、屏幕参数和资源预算共同进入生成请求。工作台显示流式候选结果，用户使用自然语言增量修改，也可以锁定控件、变量和事件。拖动编辑器不再是新功能的主入口，旧画布只作为历史工程查看、调试和迁移依据。

活动设备目标收敛到 C/LVGL。LispBM/VESC、BASIC/IoTEmbedded 和旧工程兼容路线不作为生成式 UI 的首版设备目标。`external/LvglEditor` 保留为生成式 UI 与 Web 设计器之间的主要参考和承载工作台，继续提供组件目录、画布、预览和交互层。HmiCraft 生成器通过 `hmicraft.genui/1` IR 和设备 profile 接入，选择性复用其实现，不另造平行 Web 设计器。

这项复用有明确边界。当前子仓源码存在 React/TypeScript 画布、层级/属性/资源面板、WASM 预览入口、版本化 output profile、预算检查和 C source-map 合同。子仓路线同时记录流式生成式协议、完整 preview contract、具体 LVGL/目标编译和板卡验证仍待完成，输出回执明确 `deployable=false`。因此 LvglEditor 适合承载 Web 设计器和宿主预览，`hmicraft.genui/1`、生成式 patch、设备 runtime 与实板证据仍由 HmiCraft 活动路线单独负责。

### 生成链路

```mermaid
flowchart LR
    Request[自然语言 + 设备 profile + 预算] --> Library[LVGL 组件目录与提示编译器]
    Library --> Stream[受限 OpenUI-inspired 流]
    Stream --> IR[hmicraft.genui/1 HmiSceneIR]
    IR --> Check[Schema / 能力 / 布局 / 资源 / 事件校验]
    Check --> Lower[确定性布局与 LVGL lowering]
    Lower --> C[ui_generated.c / ui_generated.h / 资源]
    C --> Package[哈希校验的设计包]
    Package --> Runtime[C 设备 runtime]
    Runtime --> LVGL[LVGL 对象与 framebuffer]
```

AI 只生成受限声明式 UI 和有限 patch。解析后必须进入版本化 `HmiSceneIR`，再经过 profile-aware lowering 生成 C。设备端接收确定性的 C 产物或已验证的紧凑设计包，设备不运行 LLM、JavaScript、React/Vue renderer、OpenUI query provider 或任意模型代码。

### 协议和中间表示

HmiCraft 定义自己的 `hmicraft.genui/1`。协议借鉴 OpenUI Lang 1.0 的逐行 statement、组件目录和增量合并思想。首个 host slice 使用更容易做有界校验的 `Kind id key=value` 语法，OpenUI Lang 兼容 adapter 和结构化 patch 在后续任务中实现。首版不直接依赖 OpenUI Web runtime。

允许的操作固定为 `createPage`、`createComponent`、`setLayout`、`setStyleToken`、`bindValue`、`addEvent`、`replaceResource`、`removeComponent` 和 `setText`。操作必须引用稳定 ID。未知组件、未知字段、任意文件路径、任意 C/LVGL 代码、任意脚本、网络 query、设备写入调用和内嵌未登记资源均拒绝。

`HmiSceneIR` 包含页面、稳定组件 ID、语义角色、整数布局约束、样式 token、变量绑定、白名单动作、资源 ID、设备 profile、预算和来源映射。语义角色在宿主端展开为 profile 允许的 `lv_obj`、`lv_label`、`lv_btn`、`lv_bar`、`lv_switch` 等原生控件。布局解析失败时保留当前工程并报告诊断。

### 事务、来源和回滚

流式结果可以预览，只有完整且无 schema、引用、能力、预算和资源错误的 snapshot 才能 Apply 或导出。每次 Apply 以一个事务提交，失败时不改变当前工程。

每个 snapshot 保存请求哈希、模型和 provider 标识、协议版本、IR 版本、profile 版本、patch 序列、artifact 哈希和 source map。source map 关联请求片段、patch、IR 节点和生成 C 的行号。生成目录与用户代码目录分开，重新生成不能覆盖用户事件逻辑。设备包使用哈希校验和上一版本回滚信息。

### 首版设备合同

首版冻结一个 `hmi-lvgl-c/1` profile，至少包含 LVGL 主版本、屏幕宽高、旋转、颜色格式、draw buffer/framebuffer 预算、flush/input ABI、可用控件、文本/图片/字体预算、最大页面数、最大节点深度、最大 patch 数和事件执行预算。没有对应 profile 的结果不能导出。

## 首个垂直切片

首版目标是“文本生成单页监视和报警面板”。当前 host slice 已覆盖 `screen`、`panel`、`label`、`button`、`bar`、`switch` 和一个资源 ID 的校验，输出确定性的 `ui_generated.c`、`ui_generated.h` 以及 host-side manifest/hash。资源文件、设备包、`source_map.json`、页面导航和更完整的动作集合仍属于后续目标。

首版验收按以下顺序关闭：

1. 使用固定 profile 从自然语言请求生成完整流。
2. 对流执行有界解析、增量合并和错误诊断。
3. 将完整流转换为 `HmiSceneIR` 并通过能力、布局、资源和事件预算。
4. 生成 C 文件，在 host LVGL 模拟器或 framebuffer 目标上编译。
5. 对同一输入比较 IR、C 输出和资源哈希，确认重生成结果稳定。
6. 在具名开发板上验证触摸、变量更新、报警状态和失败包回滚。

浏览器预览、C 编译、设备运行和实板验收分别记录 PASS、FAIL、UNKNOWN 或 NOT_RUN。任一局部结果不能替代其他门禁。

## 影响

新的实现应进入 `firmware/` 的纯 C runtime、独立的 host 生成器目录和新的测试语料。父仓负责 profile、生成请求、provider 凭据边界、包消费和设备验收。OpenUI 依赖是否直接采用，必须先完成 MIT、依赖、离线构建和 telemetry 检查。当前决定是先实现兼容语法和 HmiCraft parser，避免把 Web 运行时和其网络能力带入设备产品。

旧 `HmiStudio` 工程格式、Avalonia 桌面、`external/LvglEditor` 及 D32～D40 的三目标路线继续保留为历史记录。它们不代表生成式 UI 的活动 API，也不能作为 LVGL 设备兼容证明。
