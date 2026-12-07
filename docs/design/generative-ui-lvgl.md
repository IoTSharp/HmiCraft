# 生成式 UI 与 LVGL C 设备设计

更新：2026-12-07，Asia/Shanghai。活动路线以 [ADR 0004](../adr/0004-generative-ui-lvgl.md) 为准。

## 目标

HmiCraft 的活动产品路径是自然语言生成工业 HMI。开发者描述屏幕尺寸、设备能力、数据点、报警和交互约束，宿主端生成结构化 UI，随后产出可审计的 C/LVGL 文件或设计包。设备端只负责确定性渲染、输入、变量绑定和受限事件执行。

OpenUI 的可复用事实是组件库约束、组件合同生成提示、流式结构化输出、增量解析、渐进预览和按 statement 合并编辑。OpenUI 的 Web renderer、MCP query、mutation provider、React/Vue/Svelte runtime 和 telemetry 机制不进入 MCU 运行时。

## 端到端流程

```mermaid
sequenceDiagram
    participant User as 开发者
    participant Host as HmiCraft 宿主
    participant Model as 模型 provider
    participant Compiler as HmiCraft 生成器
    participant Device as LVGL C 设备

    User->>Host: 自然语言需求与设备选择
    Host->>Compiler: profile、组件库、预算、当前 snapshot
    Compiler->>Model: 受限提示与输出合同
    Model-->>Host: 流式 UI statement / patch
    Host->>Compiler: 增量解析与事务候选
    Compiler-->>Host: IR、预览、诊断和结构 diff
    User->>Host: Apply 或自然语言修改
    Host->>Compiler: 完整 snapshot
    Compiler-->>Host: C、资源、manifest、source map
    Host->>Device: 校验后的包或固件集成产物
    Device-->>Host: 能力、激活、运行和回滚结果
```

模型输出在宿主中被当作不可信输入。生成器在每个流块和最终 snapshot 上执行大小、时间、取消、语法、ID、引用、能力和预算检查。

## 组件目录

组件目录同时服务 prompt 编译、解析器、预览器和 C lowering。每个组件记录以下合同。

| 字段 | 内容 |
|---|---|
| `name` | 稳定的语义组件名，例如 `temperatureCard` |
| `native` | LVGL 原生控件集合，例如 `lv_obj`、`lv_label`、`lv_bar` |
| `props` | 类型、默认值、长度和数值范围 |
| `layout` | 允许的 stack、grid、flow 或 bounded-absolute 约束 |
| `events` | 受支持的输入和变量事件 |
| `actions` | `setText`、`setValue`、`show`、`hide`、`navigate` 等白名单动作 |
| `resources` | 已登记图片、字体和图标的 ID 与预算 |
| `profile` | 所需 LVGL/API 能力和最低版本 |

首版目录只注册 `screen`、`panel`、`label`、`button`、`bar`、`switch` 和 `image`。图表、动画、自由 SVG、视频、任意键盘和复杂表格等候选项等组件合同和内存数据确认后再加入。

## `hmicraft.genui/1` 中间表示

IR 与模型语言独立。未来可以接入 OpenUI Lang 兼容 adapter 或结构化 patch，当前 host slice 使用受限的 `Kind id key=value` 输入。IR 节点只保存目标无关的语义和有限约束，确定性 lowering 负责生成具体像素矩形。

```json
{
  "schema": "hmicraft.genui/1",
  "profile": "hmi-lvgl-c/1",
  "display": { "width": 480, "height": 272, "rotation": 0, "colorFormat": "RGB565" },
  "pages": [
    {
      "id": "main",
      "layout": { "type": "grid", "columns": 12, "gap": 8 },
      "children": [
        {
          "id": "temperature-panel",
          "component": "panel",
          "layout": { "column": 1, "row": 1, "columnSpan": 6, "rowSpan": 2 },
          "children": [
            {
              "id": "temperature-value",
              "component": "label",
              "props": { "text": { "bind": "temperature", "format": "%.1f °C" } },
              "style": ["surface", "status-normal"]
            }
          ]
        }
      ]
    }
  ],
  "bindings": [{ "id": "temperature", "type": "float", "quality": "required" }],
  "resources": [],
  "budgets": { "maxNodes": 64, "maxEvents": 32, "maxOutputBytes": 65536 },
  "provenance": { "requestHash": "sha256:...", "model": "provider/model", "streamHash": "sha256:..." }
}
```

持久化格式拒绝未知字段、未来版本、重复 ID、悬空绑定、非法颜色、越界文本、未登记资源和超过 profile 的深度或节点数。模型不能直接写 `x`、`y`、`w`、`h` 以绕过布局约束，只有 bounded-absolute 布局策略明确允许时才生成整数像素结果。

## 流式语言和 patch

HmiCraft 的首个 host slice 采用逐行 `Kind id key=value` statement。它保留 OpenUI Lang 的组件目录、流式增量和稳定 statement 思路，暂时不宣称兼容 OpenUI Lang 的完整 `identifier = Expression` 语法。首版示例可以表示为：

```text
Screen main width=480 height=272 bg=#101927
Tag temperature type=number value=42.5
Tag alarm type=bool value=0
Panel overview screen=main x=16 y=16 w=448 h=220 fill=#1C2A3C
Label title screen=main parent=overview x=32 y=30 w=250 h=28 text="泵站监视"
Bar temperatureBar screen=main parent=overview x=32 y=84 w=320 h=20 bind=temperature fill=#38D9A9
Button reset screen=main x=32 y=150 w=120 h=44 text="复位" bind=alarm action=toggle
```

兼容解析器只实现 HmiCraft 组件目录内的表达式。Query、Mutation、任意函数调用和动态数据源保留为诊断，不送入设备包。增量修改使用 statement 名称或组件 ID 合并，合并前校验父子引用和重复定义。流的 `incomplete`、`unresolved`、`orphaned` 和 `errors` 状态直接显示在宿主诊断中。

允许的 patch 类型如下。

| Patch | 作用 | 约束 |
|---|---|---|
| `createPage` | 新增页面 | 页面 ID 唯一，页面数在 profile 内 |
| `createComponent` | 新增组件 | 组件已注册，父节点存在 |
| `setLayout` | 改变语义布局 | 类型和范围由组件合同决定 |
| `setStyleToken` | 应用主题 token | token 来自 profile 主题表 |
| `bindValue` | 绑定变量 | 变量类型和质量要求匹配 |
| `addEvent` | 增加白名单事件 | 动作、参数和预算均通过校验 |
| `setText` | 改变静态文本 | 长度、编码和多语言预算通过 |
| `replaceResource` | 替换已登记资源引用 | 不接受路径或内嵌未登记数据 |
| `removeComponent` | 删除组件 | 引用和事件先完成诊断 |

## LVGL lowering 和 C 产物

lowering 是纯函数式的确定性阶段。它根据 `hmi-lvgl-c/1` 的屏幕参数、字体度量、主题 token 和布局约束计算整数矩形，再生成 LVGL 对象创建、属性初始化、事件注册和绑定表。

目标生成目录至少包含以下文件。当前 host slice 已生成 C/H 文本和 host manifest/hash，设备资源、source map 和可部署包仍待实现。

| 文件 | 责任 |
|---|---|
| `ui_generated.c` | 页面、对象树、属性和白名单事件初始化 |
| `ui_generated.h` | 稳定控件 ID、绑定句柄和生命周期入口 |
| `ui_resources.c/.h` | 已转换图片、字体和资源索引 |
| `manifest.json` | schema、profile、LVGL/API 版本、预算和哈希 |
| `source_map.json` | statement、IR 节点与生成 C 行号的关联 |

生成文件拥有 `generated` 标记。用户 C 文件单独存放，生成器不得重写其中的函数体。新控件若需要 LVGL 原生 API，先更新 profile 和固件能力，再允许生成器使用。

## 设备端 C runtime

设备运行时由 `firmware/` 维护，具体目录在有 LVGL 版本和板卡 profile 后创建。运行时需要以下边界。

- `hmi_package_verify` 在加载前验证 schema、profile、LVGL/API 版本、长度和 SHA-256。
- `hmi_scene_loader` 只接受已经 lowering 的控件和资源索引，不解析模型文本或任意脚本。
- `hmi_binding` 把设备变量和质量状态转换为固定类型事件，过期值不能伪装成新值。
- `hmi_event_queue` 具备容量、时间预算、取消、重入和错误回收语义。
- LVGL 对象创建和更新只在 UI 任务执行，外设采集和通信任务通过有界消息传递。
- 包激活采用新旧代际指针和回滚记录，失败时保留上一份可运行包。

## 验收证据

每个生成式 UI 版本分别记录以下证据。

| 层级 | 证据 | 结论边界 |
|---|---|---|
| 协议 | 解析、流式、合并、取消和 malformed fixtures | 只证明 host parser 行为 |
| IR | schema、能力、布局、资源和预算合同 | 只证明生成输入可审计 |
| C | 固定工具链编译、链接 map、静态内存预算 | 只证明目标源码/包构建 |
| 主机预览 | 同一 C runtime 与输入轨迹 | 只证明 host adapter 行为 |
| 设备 | 具名板卡、屏幕、LVGL 版本和触摸回执 | 只证明该 profile 与实机组合 |
| 恢复 | 损坏包、断电、旧版本和回滚记录 | 只证明恢复门禁 |

OpenUI README 中的 token benchmark 只能说明其仓库自测的语言比较，不能推导 HmiCraft 的 MCU 速度、RAM 或 FPS。HmiCraft 的性能和工业能力必须来自固定 profile、工具链和实际板卡证据。

## 迁移边界

`external/LvglEditor` 的 Web 画布、组件目录、预览和交互层作为生成式 UI 的主要参考与承载面。新生成器通过 `hmicraft.genui/1` IR 和设备 profile 接入它，不把旧工程格式当作设备包，也不把拖动坐标当作 AI 生成的首选中间表示。Avalonia 画布、`.hmistudio.json` 和旧三目标输出文档继续作为回归与迁移资料，LvglEditor 的改动按独立验证和固定 gitlink 管理。

当前证据支持的复用范围是 Web 设计器和 host preview。LvglEditor 已有 React/TypeScript 画布、层级/属性/资源面板、WASM 预览入口、严格 profile/预算校验和 C source-map 合同。它尚未提供 HmiCraft 的流式模型协议、独立 HmiSceneIR、纯 C package verifier、真实目标编译或板卡验收。接入工作必须沿这些边界拆分，不能由 Web 画布推导出设备兼容。
