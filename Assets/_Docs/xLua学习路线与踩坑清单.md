# xLua 学习路线与踩坑清单

> 文档版本：v1.0
> 关联文档：《xLua热更新接入方案（完整企业流程版）》
> 更新日期：2026-08-13

---

## 一、最小验证工程步骤清单（独立踩坑工程，不进主项目）

> 目标：在一个空 Unity 工程里把 xLua 全链路走通，再回本项目。每步 ✅ 才算过。

### 0. 准备
- [ ] 新建空 Unity 2022.3 工程（选 `3D (URP)` 模板即可）
- [ ] 下载官方最新 tag **v2.1.16** 源码：`https://github.com/Tencent/xLua/archive/refs/tags/v2.1.16.zip`（或 `git clone` 后 `checkout v2.1.16`），把里面 `Assets/` 内容拷进工程 `Assets/`（README 徽章写的 v2.1.15 是陈旧信息，实际最新为 v2.1.16）
- [ ] 删除 `Assets/XLua/Examples/`（生产环境不保留）

### 1. HelloWorld
- [ ] 挂一个空 MonoBehaviour，`Start()` 里跑 `new LuaEnv().DoString("CS.UnityEngine.Debug.Log('hello')")`
- [ ] 确认 Console 输出 hello、无报错、记得 `Dispose()`

### 2. C# 调 Lua
- [ ] 声明 `[XLua.CSharpCallLua] delegate double LuaMax(double, double);`
- [ ] `luaEnv.Global.GetInPath<LuaMax>("math.max")` 调用，验证返回值

### 3. Lua 调 C#
- [ ] 给一个自建类打 `[LuaCallCSharp]`，在 Lua 里 `CS.命名空间.类.方法()`
- [ ] 对比"不生成代码（反射）"与 `XLua/Generate Code` 后（生成适配代码）的差异

### 4. 文件加载 require / CustomLoader
- [ ] 放一个 `test.lua.txt`，用 `luaEnv.DoString("require 'test'")`
- [ ] 再写一个 `CustomLoader`，从 `Application.persistentDataPath` 读文件——这是热更加载的核心

### 5. 切 IL2CPP + 生成代码
- [ ] `Player Settings → Scripting Backend → IL2CPP`
- [ ] `XLua/Generate Code`，确认 `Assets/XLua/Gen/` 生成成功、编译通过

### 6. Hotfix 全链路（最易踩坑，务必走通）
- [ ] 目标类打 `[Hotfix]`（用你自定义的类，别用 Unity 内置类）
- [ ] 打开 `HOTFIX_ENABLE` 宏
- [ ] `XLua/Hotfix Inject In Editor` 注入
- [ ] 写补丁 Lua：`xlua.hotfix(CS.Xxx, 'Method', function(self, ...) ... end)`
- [ ] 出 IL2CPP 包（哪怕 Windows Standalone）跑通，验证补丁生效
- [ ] 特别注意：注入后别再触发编译（会覆盖注入结果）

### 7. 剪裁（Stripping）测试
- [ ] 关掉生成代码、开 Managed Code Stripping，故意调用一个"C# 没显式引用"的方法，复现 `attempt to call a nil value`
- [ ] 加 `link.xml` 或 `[ReflectionUse]` 解决，理解原理

### 8. 归档踩坑记录
- [ ] 把每个报错 + 解法写进一个 `踩坑记录.md`，这就是回主项目后的护身符

---

## 二、xLua 官方文档章节索引（都在 `Assets/XLua/Doc/`）

| 文档 | 用途 | 重点章节 |
|------|------|---------|
| `XLua教程.md` | **必看**，入门主线 | Lua 调 C#、C# 调 Lua、delegate、协程 |
| `configure.md` | 配置 `LuaCallCSharp`/`CSharpCallLua`/`Hotfix`/`BlackList` | ExampleConfig 说明、动态配置 |
| `hotfix.md` | **必看**，热补丁操作 | HOTFIX_ENABLE、打 `[Hotfix]`、注入、`xlua.hotfix`、`util.hotfix_ex` |
| `faq.md` | 90% 问题答案都在这里 | Unity 2018+ 兼容、IL2CPP 剪裁、注入报错、`GetInstance` 等 |
| `features.md` | 能力清单 | 平台/版本支持表、三类互访技术 |
| `XLua_API.md` | API 参考 | LuaEnv、LuaTable、LuaFunction 接口 |
| `custom_generate.md` | 生成引擎二次开发（进阶，可后看） | — |

---

## 三、学习链接清单（已逐一验证有效）

### Lua 语言
- Lua 官网：`https://www.lua.org/`
- Lua 5.3 手册（权威）：`https://www.lua.org/manual/5.3/`
- 《Programming in Lua》第一版免费在线阅读：`https://www.lua.org/pil/contents.html`
- LuaJIT：`https://luajit.org/`

### xLua
- 仓库：`https://github.com/Tencent/xLua`
- 下载（Releases）：`https://github.com/Tencent/xLua/releases`
- 官方文档目录：`https://github.com/Tencent/xLua/tree/master/Assets/XLua/Doc`
- 官方示例：`https://github.com/Tencent/xLua/tree/master/Assets/XLua/Examples`
- 热补丁 FAQ 引用的 issue #850：`https://github.com/Tencent/xLua/issues/850`

### Unity（本项目 2022.3，注意右上角切版本）
- 手册总入口：`https://docs.unity3d.com/Manual/index.html`
- 脚本 API：`https://docs.unity3d.com/ScriptReference/index.html`
- IL2CPP 后端：`https://docs.unity3d.com/Manual/IL2CPP.html`
- Addressables（关于页）：`https://docs.unity3d.com/Manual/com.unity.addressables.html`
- Addressables 包文档（1.21，匹配 2022.3）：`https://docs.unity3d.com/Packages/com.unity.addressables@1.21/manual/index.html`
- 特殊文件夹（Resources/StreamingAssets/Editor 规则）：`https://docs.unity3d.com/Manual/SpecialFolders.html`
- `Application.persistentDataPath`（热更可写目录）：`https://docs.unity3d.com/ScriptReference/Application-persistentDataPath.html`
- 托管代码剪裁（Stripping）：`https://docs.unity3d.com/Manual/ManagedCodeStripping.html`

### C# / .NET
- C# 官方文档（反射、特性、委托、泛型都在此，可搜）：`https://learn.microsoft.com/dotnet/csharp/`

### 本地 CDN / 出包工具（无需链接，直接命令）
- 模拟 CDN：`python -m http.server 8000` 或 `npx http-server`
- 出包自动化：Unity 批处理 `-batchmode -executeMethod`（配合 xLua 官方示例 `13_BuildFromCLI`）

---

## 四、建议学习顺序

```
先按清单「一」打通最小工程（重点 6、7 两坑）
  → 对照「二」精读官方文档
  → 回主项目落地《xLua热更新接入方案》Phase 1–4
```
