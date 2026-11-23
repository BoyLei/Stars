# AGENTS.md — Star (七王书) / Stars Client

**Repo Root:** `Stars_Project/StarsProject_Client/trunk/Stars/`  
**Unity:** `2022.3.42f1c1` | **Language:** C#/XLua | **Renderer:** URP 12.1.9 | **Asset System:** Addressables 1.22.2

## Architecture Overview

### 3-Layer Structure
```
Assets/Scripts/StarFramework/  [Framework Layer]
  ├── Module/Framework/        ModuleManager, Module, BusinessModule, ServiceModule
  ├── Network/                 NetworkManager, SocketBase, SocketItem, Protocol codec
  ├── UI/Framework/            UIManager, UIPage, UIWindow, UIWidget
  ├── Storage/Time/Utils/      Persistence, Time, Utilities
  └── (No engine refs: pure C# logic)

Assets/Scripts/StarGame/       [Game Logic Layer - depends on Framework]
  ├── AppMain.cs              Entry point (Prepare → InitServices → InitBusiness)
  ├── Service/                ResourceManager, LuaManager, BattleManager, ScenesManager, RenderManager
  ├── Module/                  80+ business modules (Login/Bag/Task/Guild/Guild/Social/Shop/...)
  ├── Game/                    Entity/Player/Skill/Buff/Passive/World
  ├── LocalCache/              Local state, PreLoading, RemoteConfig
  └── UI/                      Concrete UI screens (Login, Inventory, Tasks, etc.)

Assets/Editor/                 Build pipeline (BuildProcess.cs, BuildPack.cs)
  ├── Build process (Android/iOS/Standalone)
  ├── Addressables refresh & build
  ├── Protocol generation
  └── Config update (Excel → JSON/Protobuf)

Assets/DevTools/               Development tools (ProjectScanTool)
Assets/GTTools/                QA tools (ProjectScanTool, scene validation)
Assets/Res/                    Runtime content (Addressables groups)
```

### Core Manager Initialization Order (AppMain.cs)
**DO NOT change without understanding cross-dependencies:**
1. AppMain.Prepare (render config, quality settings)
2. ModuleDef & Loom setup
3. NetworkManager (must be before business modules)
4. ResourceManager (must be before UI/Lua)
5. UIManager
6. LuaManager
7. GameManager, BattleManager, ScenesManager, RenderManager
8. ModuleManager (loads all business modules)
9. Login & scene flow

---

## Critical Constraints

1. **No full-tree scans.** List minimal file subset before reading. Only search `Assets/Scripts/` subdirectories.
2. **Forbidden dirs:** `Library/` `Temp/` `Logs/` `Obj/` `Build/` `UserSettings/` `node_modules/` `.codegraph/` `.codex/` `.git/`
3. **Main thread boundary:** Network callbacks, async resource callbacks must NOT directly call Unity APIs. Use Loom for thread-safe dispatch.
4. **Public type edits trigger large-scale recompilation.** Most code is in `Assembly-CSharp` (no asmdef); avoid breaking changes to shared types.
5. **Initialization order is critical.** Services have interdependencies (ResourceManager → LuaManager → GameManager). Check AppMain before adding new services.
6. **Long commands (>30s):** Don't poll. Provide the command and ask user to run it manually.
7. **Privilege escalation:** If a command needs network, global install, or writes outside workspace, explain the reason first; don't retry silently.
8. **File size rule:** >500 lines → read only signatures + core methods. Use graph tools to trace dependencies instead of full-file reads.

---

## Before Modifying Code

| Priority | File | Purpose |
|----------|------|---------|
| 1 | [AppMain.cs](Assets/Scripts/StarGame/AppMain.cs) | Initialization order, Manager startup sequence |
| 2 | [ModuleManager.cs](Assets/Scripts/StarFramework/Module/Framework/ModuleManager.cs) | Module lifecycle, C#/Lua bridge |
| 3 | [NetworkManager.cs](Assets/Scripts/StarFramework/Network/NetworkManager.cs) | Connection, message dispatch, main thread marshaling |
| 4 | [UIManager.cs](Assets/Scripts/StarFramework/UI/Framework/UIManager.cs) | UI page/window lifecycle |
| 5 | [ResourceManagerExtend.cs](Assets/Scripts/StarGame/Service/ResourceManager/ResourceManagerExtend.cs) | Addressables, resource cache, Lua asset lookup |
| 6 | [LuaManager.cs](Assets/Scripts/StarGame/Service/LuaManager/LuaManager.cs) | XLua VM, module loading, periodic updates |

---

## Knowledge Graph Usage

**This project has a knowledge graph in `.codegraph/` (auto-indexed).** Use graph tools FIRST:

- **Tracing calls:** `semantic_search_nodes` or `query_graph` instead of Grep
- **Impact analysis:** `get_impact_radius` for blast radius of a change
- **Code structure:** `get_architecture_overview` for high-level dependencies
- **Finding tests:** `query_graph` with `pattern="tests_for"`

**Example Cypher queries for common tasks:**

```cypher
-- Find all callers of a network handler
MATCH (f:Function {name:"OnServerEffect"}) <-[:CALLS]- (caller)
RETURN caller.qualified_name

-- Find all Manager instantiations
MATCH (m:Class {name:".*Manager"})
RETURN m.qualified_name, m.file

-- Trace data flow from NetworkManager to game state
MATCH p=(net:Function {name:"OnServerMessage"}) -[:DATA_FLOW*1..3]-> (state:Variable)
RETURN p

-- Unguarded recursion or high cyclomatic complexity
MATCH (f:Function)
WHERE f.unguarded_recursion OR f.cyclomatic > 10
RETURN f.qualified_name, f.cyclomatic

-- Find all tests related to a module
MATCH (f:Function) -[:TESTED_BY]- (test:Function {is_test: true})
RETURN test.qualified_name
```

---

## Build & Test Workflow

### Build Commands (Unity Editor Menu: `Build/`)

- **Build Android/iOS/Win:** `BuildPack.BuildAddresable()` → `BuildPack.Build()`
- **Addressables Refresh:** `BuildRes.FreshAssetGroup()` (rebuilds groups from `AssestConfig`)
- **Protocol Generation:** Menu → Auto-generates C# from `.proto`
- **Config Update:** Excel → JSON/Protobuf (custom tools)

### Running Tests

- **EditorMode tests:** `Assets/Scripts/StarGame/BattleRefactor/Tests/EditMode/`
  - NUnit framework, run via Test Runner
  - SkillPhaseRunnerTests.cs has 18 test cases (all green as of last check)

### Common Build Issues

- **Protobuf out of date?** Regenerate via Build menu → Protocol option
- **Addressables fail?** Check `Assets/DevTools/AssestEditor/AssetsConfig.asset` — ensure groups are defined
- **Lua errors?** Check `LuaScripts/` folder exists in Addressables and TextAsset is loaded via ResourceManager

---

## BattleRefactor (In Progress)

### Current Status
- ✅ **Core assembly (no engine refs):** `SkillPhaseRunner`, frame-driven execution, dual-track model
- ✅ **18 NUnit tests:** All passing
- 🔄 **Next phase:** `PlayerActionState`, `SkillScheduler` implementation, `DamageFormula` extraction

### Key Files
- **Interfaces:** [ISkillRunner.cs](Assets/Scripts/StarGame/BattleRefactor/Core/Skill/Interfaces/), [ISkillScheduler.cs](Assets/Scripts/StarGame/BattleRefactor/Core/Skill/Interfaces/)
- **Implementation:** [SkillPhaseRunner.cs](Assets/Scripts/StarGame/BattleRefactor/Core/Skill/SkillPhaseRunner.cs)
- **Tests:** [SkillPhaseRunnerTests.cs](Assets/Scripts/StarGame/BattleRefactor/Tests/EditMode/Skill/)

### Design Notes
- **Dual-track model:** Client-track (immediate effect) + Server-track (wait for confirmation)
- **Frame timing:** Uses `Tick(deltaTime)` with LogicFrameRate=30f; no absolute frame dependency
- **InputGate:** Supports combo/2nd input with timeout fallback
- For details, see [BattleRefactor_progress.md](/memories/repo/BattleRefactor_progress.md)

---

## Common Pitfalls & Solutions

| Issue | Root Cause | Solution |
|-------|-----------|----------|
| "Public type changed → massive recompile" | No asmdef for common types | Use interfaces (IXxx in Framework) or move to service |
| "NetworkManager message never fires" | Wrong subscription order or main thread dispatch | Check Loom setup in AppMain; messages must queue before subscriptions |
| "Lua module not found" | ResourceManager path mismatch | Verify `LuaScripts/...` in Addressables and check ResourceFormalManager lookup |
| "UI doesn't appear" | UIManager not initialized before module | Check AppMain init order; UIManager must start before business modules |
| "Shader compilation fails" | URP version mismatch or custom Renderer Feature | Verify URP 12.1.9; check `Assets/Res/Shaders/` and custom features in `Assets/Scripts/StarGame/Service/RenderManager/` |
| "Addressables build incomplete" | Missing group refresh or stale cache | Run `BuildRes.ClearAddressablesGroup()` then `FreshAssetGroup()` from menu |

---

## File Navigation Guide

When modifying code, navigate step-by-step:

```
Goal: Add new business module (e.g., NPC system)

1. Level 1: Read PROJECT_OVERVIEW.md (architecture) + AppMain.cs (dependencies)
   → Determine: Is NPC independent or depends on other services?
   
2. Level 2: Read ModuleManager.cs (module lifecycle)
   → Determine: Create C# module, Lua module, or both? Register where?
   
3. Level 3: Examine existing module (e.g., Assets/Scripts/StarGame/Module/Login/)
   → Copy pattern, adapt for NPC
   
4. Update: AppMain.cs → add Module.NPC to InitBusiness()
   Update: Docs/diagrams/ if available
```

---

## Quick Start

1. Open `Stars.sln` in Rider/Visual Studio or open project in Unity 2022.3.42f1c1
2. Wait for script import (may take 2-5 min on first open)
3. Open `Assets/Res/Map/Prepare.unity` and run Play
4. For builds: Unity → Build menu → select platform → choose build options

