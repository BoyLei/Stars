<!-- code-review-graph MCP tools - Knowledge Graph Usage -->
## Knowledge Graph Integration

**IMPORTANT:** This project has an auto-indexed knowledge graph (`.codegraph/`). **Use graph tools BEFORE grep/file-scan** for structural queries. They're cheaper, faster, and provide context that file reading cannot.

### When to Use Graph Tools FIRST

| Task | Use Instead Of | Graph Tool |
|------|---|---|
| Finding functions/classes by name | grep | `semantic_search_nodes("SkillPhaseRunner")` |
| Tracing all callers of a function | grep + manual analysis | `query_graph` pattern="callers_of" |
| Understanding impact of a change | reading all dependent files | `get_impact_radius("AppMain.InitServices")` |
| Finding which code paths call a function | manual code review | `get_affected_flows("NetworkManager.OnServerMessage")` |
| Checking test coverage | none (manual) | `query_graph` pattern="tests_for" |
| Understanding architecture | reading many files | `get_architecture_overview` |
| Finding unused code | grep + manual pruning | `query_graph` pattern="uncalled" |
| Tracing data flow | grep + manual | `query_graph` pattern="data_flow" for propagation |

### Key MCP Tools

| Tool | Use For | Typical Query |
|------|---------|---|
| `semantic_search_nodes` | Find symbols by name/keyword | `"Find all Manager classes"` |
| `query_graph` | Complex pattern matching (Cypher) | `MATCH (f:Function) WHERE f.cyclomatic > 5` |
| `get_impact_radius` | Blast radius of a change | Changing `AppMain.InitServices()` signature |
| `get_affected_flows` | Which execution paths call a function | Debug a UI manager message flow |
| `get_architecture_overview` | High-level structure + clusters | Understand cross-module dependencies |
| `get_review_context` | Token-efficient code snippets | Review a PR without full file reads |

### Practical Cypher Patterns for Stars

```cypher
-- Find all NetworkManager message handlers
MATCH (nm:Class {name:"NetworkManager"}) -[:HAS_METHOD]-> (handler:Function)
WHERE handler.name CONTAINS "On"
RETURN handler.qualified_name

-- Trace AppMain initialization chain (callers of Init methods)
MATCH (init:Function {name:"Init*"}) <-[:CALLS]- (parent)
RETURN parent.qualified_name, init.name

-- Find high-complexity functions in game logic (refactor candidates)
MATCH (f:Function {file_pattern:".*StarGame.*"})
WHERE f.cyclomatic > 8 OR f.cognitive > 10
RETURN f.qualified_name, f.cyclomatic, f.cognitive
ORDER BY f.cyclomatic DESC

-- Unused business modules (ModuleManager instantiation)
MATCH (m:Class {name:".*Module"})
WHERE NOT (m) <-[:NEW]- ()
RETURN m.qualified_name

-- Identify main-thread safety violations (Loom checks)
MATCH (f:Function) -[:CALLS]-> (bad:Function)
WHERE bad.name IN ["GetComponent", "AddComponent", "Instantiate"]
  AND f.is_network_handler
RETURN f.qualified_name, bad.name

-- Find cross-assembly dependencies (potential breaks)
MATCH (f:Function {assembly:"Assembly-CSharp"}) -[:CALLS]-> (framework:Function {assembly:"StarFramework"})
WHERE framework.name IN ["Init", "Register", "Setup"]
RETURN f.file, framework.qualified_name
```

---

## Code Review Workflow

When reviewing pull requests or debugging issues:

1. **Run `detect_changes`** to see risk scores and affected modules
2. **Run `get_review_context`** to fetch snippets instead of reading whole files
3. **Run `get_affected_flows`** to understand how changes propagate
4. **Run `query_graph`** to find all test coverage and callers

Example: If you're reviewing changes to `NetworkManager.cs`:
```
→ detect_changes("NetworkManager.cs") → risk-ranked list
→ get_review_context("NetworkManager.cs") → snippets with context
→ query_graph("MATCH (nm:Function {name:"NetworkManager.*"}) <-[:CALLS]-(caller)")
  → see all places that depend on these changes
```

---

## Framework vs Game Layer Constraints

**StarFramework** (pure C#, no engine refs in asmdef):
- Can be tested in standalone C# unit tests
- No direct Unity API calls
- Use graph to check `noEngineReferences: true` enforcement

**StarGame** (depends on Framework + Unity):
- Uses Unity API, Addressables, Loom dispatch
- Business logic, module registration, Lua bridge
- Check graph for `assembly: "Assembly-CSharp"` vs framework isolation

---

## Building Queries for Your Codebase

### Searching for specific patterns

**Find all message handlers:**
```
query_graph with semantic_query=["network", "handler", "message", "on_server"]
```

**Find resource loads:**
```
query_graph with pattern="CALLS" filtering for functions named "*Load*" or "*Get*"
```

**Trace initialization:**
```
query_graph: start from AppMain.Init, follow CALLS edges 3 hops deep
```

**Identify UI lifecycle:**
```
semantic_search_nodes for "UIManager", "UIPage", "OnShow", "OnHide", "OnClose"
```

**Data validation/flow into game state:**
```
query_graph with pattern="data_flow" from NetworkManager callbacks to GameManager state
```

---

## Common Query Pitfalls

- **Using grep instead of graph for symbols:** Much slower; graph already indexed
- **Forgetting to use `include_tests: true`:** Tests might show you call patterns or dependencies
- **Too-broad Cypher queries:** Add `LIMIT` or `ORDER BY` to avoid truncation
- **Searching assembly-specific constraints:** Use `{assembly:"Assembly-CSharp"}` vs `{assembly:"StarFramework"}`

---

## When Files Are Too Large

Use graph tools instead:
- `semantic_search_nodes(qualified_name)` to find a function in a 1000-line file
- `query_graph("MATCH (f:Function {file:"AppMain.cs"}) RETURN f.name")` to list all functions
- `get_review_context` with specific method names instead of reading the whole file

The graph auto-updates when you save files, so queries are always fresh.
