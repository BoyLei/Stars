<!-- Quick Reference for Stars Client AI Agents -->

## Quick Reference for Copilot

This is the **Stars** (七王书) mobile game client project in Unity 2022.3.42f1c1. Before working:

1. **Read AGENTS.md first** — architecture, constraints, critical files, BattleRefactor status
2. **Use CLAUDE.md for graph queries** — knowledge graph examples and patterns
3. **Check AppMain.cs** — if touching initialization, managers, or services
4. **Never scan full directories** — list files first, search only `Assets/Scripts/` subsets

---

## Tool Guidance

### Knowledge Graph (ALWAYS first)
- Use `semantic_search_nodes` / `query_graph` instead of grep for code discovery
- Examples: finding Manager classes, tracing handlers, impact analysis
- See Cypher patterns in CLAUDE.md

### Mermaid Diagrams
When the user asks to create, edit, or visualize a diagram, follow the
instructions in `.github/instructions/mermaid.instructions.md`.

---

## Key Files by Task

| Task | Start Here |
|------|---|
| Adding new Manager/Service | [AppMain.cs](Assets/Scripts/StarGame/AppMain.cs) → check InitServices() order |
| UI feature/page | [UIManager.cs](Assets/Scripts/StarFramework/UI/Framework/UIManager.cs) → pattern: create UIPage subclass |
| Network message handling | [NetworkManager.cs](Assets/Scripts/StarFramework/Network/NetworkManager.cs) → subscription flow |
| Business module (Login/Bag/Quest) | [ModuleManager.cs](Assets/Scripts/StarFramework/Module/Framework/ModuleManager.cs) → C#/Lua bridge |
| Battle/Skill system | [BattleRefactor/](Assets/Scripts/StarGame/BattleRefactor/) → see SkillPhaseRunner + tests |
| Resource/Asset loading | [ResourceManagerExtend.cs](Assets/Scripts/StarGame/Service/ResourceManager/ResourceManagerExtend.cs) + Addressables config |
| Lua scripting/binding | [LuaManager.cs](Assets/Scripts/StarGame/Service/LuaManager/LuaManager.cs) |
| Building/packaging | [BuildPack.cs](Assets/Editor/Build/BuildPack.cs) / Build menu items |

---

## Common Pitfalls

| Problem | Cause | Fix |
|---------|-------|-----|
| Changes don't compile | No asmdef; public type touched → recompile all | Use interfaces; move to service |
| UI/Network events don't fire | Wrong init order or subscription timing | Check AppMain order; Loom before business modules |
| Addressables fail build | Stale groups or missing refresh | `BuildRes.ClearAddressablesGroup()` + `FreshAssetGroup()` |
| "Main thread only" crashes | Background thread → direct Unity API | Use Loom; check NetworkManager dispatch |
| Lua module missing | Path mismatch or TextAsset not in Addressables | Verify `LuaScripts/...` in groups; check ResourceFormalManager |

---

## Project Quick Facts

- **No asmdef for core gameplay** → Assembly-CSharp monolith; public changes cost recompile
- **Manager dependencies are hard-coded in AppMain** → always read it before adding services
- **Dual-track skill execution** → Client effects immediate, Server effects wait for callback
- **XLua bridge via ModuleManager** → C# modules can load Lua code; check ResourceManager for asset lookup
- **Addressables is critical** → build won't work without proper group refresh
- **Main thread marshaling via Loom** → network/async must use Loom to touch Unity API
