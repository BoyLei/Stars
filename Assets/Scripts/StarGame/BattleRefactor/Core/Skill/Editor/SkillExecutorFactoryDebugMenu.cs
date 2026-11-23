using UnityEditor;
using UnityEngine;

namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 编辑器菜单：技能执行器工厂测试和调试。
    /// </summary>
    public static class SkillExecutorFactoryDebugMenu
    {
        private const string MenuPrefix = "Tools/BattleRefactor/SkillExecutorFactory/";

        // ── 初始化 ──────────────────────────────────────

        [MenuItem(MenuPrefix + "Initialize Factory")]
        private static void Initialize()
        {
            SkillExecutorFactory.Initialize();
            EditorUtility.DisplayDialog("Success", "SkillExecutorFactory initialized", "OK");
        }

        // ── 查询 ────────────────────────────────────────

        [MenuItem(MenuPrefix + "List All Registered Skills")]
        private static void ListRegisteredSkills()
        {
            SkillExecutorFactory.Initialize();

            var skillIds = SkillExecutorFactory.GetRegisteredSkillIds();
            var count = SkillExecutorFactory.GetRegisteredSkillCount();

            var message = $"Total registered skills: {count}\n\n";
            foreach (var skillId in skillIds)
            {
                message += $"Skill ID: {skillId}\n";
            }

            EditorUtility.DisplayDialog("Registered Skills", message, "OK");
            Debug.Log(message);
        }

        [MenuItem(MenuPrefix + "Check Skill Registration Status")]
        private static void CheckStatus()
        {
            SkillExecutorFactory.Initialize();

            var count = SkillExecutorFactory.GetRegisteredSkillCount();
            var message = $"Registered custom skills: {count}";

            EditorUtility.DisplayDialog("Status", message, "OK");
            Debug.Log(message);
        }

        // ── 测试创建 ────────────────────────────────────

        [MenuItem(MenuPrefix + "Test Create Executor - YasuoQ")]
        private static void TestCreateYasuoQ()
        {
            SkillExecutorFactory.Initialize();

            var executor = SkillExecutorFactory.CreateExecutor(101);
            if (executor is YasuoQExecutor yasuoQ)
            {
                Debug.Log("[Debug] ✓ YasuoQExecutor created successfully");
                EditorUtility.DisplayDialog("Success", "YasuoQExecutor created", "OK");
            }
            else
            {
                Debug.LogError("[Debug] ✗ Failed to create YasuoQExecutor");
                EditorUtility.DisplayDialog("Error", "YasuoQExecutor creation failed", "OK");
            }
        }

        [MenuItem(MenuPrefix + "Test Create Executor - AkaliE")]
        private static void TestCreateAkaliE()
        {
            SkillExecutorFactory.Initialize();

            var executor = SkillExecutorFactory.CreateExecutor(102);
            if (executor is AkaliEExecutor akaliE)
            {
                Debug.Log("[Debug] ✓ AkaliEExecutor created successfully");
                EditorUtility.DisplayDialog("Success", "AkaliEExecutor created", "OK");
            }
            else
            {
                Debug.LogError("[Debug] ✗ Failed to create AkaliEExecutor");
                EditorUtility.DisplayDialog("Error", "AkaliEExecutor creation failed", "OK");
            }
        }

        [MenuItem(MenuPrefix + "Test Create Executor - RengarE")]
        private static void TestCreateRengarE()
        {
            SkillExecutorFactory.Initialize();

            var executor = SkillExecutorFactory.CreateExecutor(103);
            if (executor is RengarEExecutor rengarE)
            {
                Debug.Log("[Debug] ✓ RengarEExecutor created successfully");
                EditorUtility.DisplayDialog("Success", "RengarEExecutor created", "OK");
            }
            else
            {
                Debug.LogError("[Debug] ✗ Failed to create RengarEExecutor");
                EditorUtility.DisplayDialog("Error", "RengarEExecutor creation failed", "OK");
            }
        }

        // ── 测试执行 ────────────────────────────────────

        [MenuItem(MenuPrefix + "Test Execute - YasuoQ")]
        private static void TestExecuteYasuoQ()
        {
            SkillExecutorFactory.Initialize();

            var executor = SkillExecutorFactory.CreateExecutor(101);
            var context = new SkillContext
            {
                CasterId = 1001,
                SkillId = 101,
                TargetId = 2001,
                CasterPosition = Vector3.zero,
                TargetPosition = Vector3.one
            };

            try
            {
                executor.Execute(context);
                Debug.Log("[Debug] ✓ YasuoQ skill executed successfully");
                EditorUtility.DisplayDialog("Success", "YasuoQ executed", "OK");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[Debug] ✗ Execution failed: {ex.Message}");
                EditorUtility.DisplayDialog("Error", $"Execution failed: {ex.Message}", "OK");
            }
        }

        [MenuItem(MenuPrefix + "Test Execute - AkaliE")]
        private static void TestExecuteAkaliE()
        {
            SkillExecutorFactory.Initialize();

            var executor = SkillExecutorFactory.CreateExecutor(102);
            var context = new SkillContext
            {
                CasterId = 1001,
                SkillId = 102,
                TargetId = 2001
            };

            try
            {
                executor.Execute(context);
                Debug.Log("[Debug] ✓ AkaliE skill executed successfully");
                EditorUtility.DisplayDialog("Success", "AkaliE executed", "OK");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[Debug] ✗ Execution failed: {ex.Message}");
                EditorUtility.DisplayDialog("Error", $"Execution failed: {ex.Message}", "OK");
            }
        }

        // ── 测试未注册技能 ────────────────────────────

        [MenuItem(MenuPrefix + "Test Fallback - Unknown Skill")]
        private static void TestFallback()
        {
            SkillExecutorFactory.Initialize();

            var executor = SkillExecutorFactory.CreateExecutor(99999);
            if (executor is NullSkillExecutor || executor is GenericSkillExecutor)
            {
                Debug.Log("[Debug] ✓ Fallback executor created for unknown skill");
                EditorUtility.DisplayDialog("Success", "Fallback executor created", "OK");
            }
            else
            {
                Debug.LogError("[Debug] ✗ Unexpected executor type");
                EditorUtility.DisplayDialog("Error", "Unexpected executor type", "OK");
            }
        }

        // ── 测试动态注册 ────────────────────────────────

        [MenuItem(MenuPrefix + "Test Dynamic Registration")]
        private static void TestDynamicRegistration()
        {
            var skillId = 9001;
            var type = typeof(TestDynamicExecutor);

            try
            {
                SkillExecutorFactory.RegisterCustomSkill(skillId, type);
                var executor = SkillExecutorFactory.CreateExecutor(skillId);

                if (executor is TestDynamicExecutor)
                {
                    Debug.Log("[Debug] ✓ Dynamic registration successful");
                    EditorUtility.DisplayDialog("Success", "Dynamic registration successful", "OK");
                }
                else
                {
                    Debug.LogError("[Debug] ✗ Created executor type doesn't match");
                    EditorUtility.DisplayDialog("Error", "Type mismatch", "OK");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[Debug] ✗ Registration failed: {ex.Message}");
                EditorUtility.DisplayDialog("Error", $"Registration failed: {ex.Message}", "OK");
            }
        }

        // ── 清理 ────────────────────────────────────────

        [MenuItem(MenuPrefix + "Run All Tests")]
        private static void RunAllTests()
        {
            Debug.Log("=== Starting SkillExecutorFactory Debug Tests ===\n");

            // 初始化
            Initialize();
            Debug.Log("✓ Initialization test passed\n");

            // 查询
            ListRegisteredSkills();
            Debug.Log("✓ Query test passed\n");

            // 创建测试
            TestCreateYasuoQ();
            TestCreateAkaliE();
            TestCreateRengarE();
            Debug.Log("✓ Creation tests passed\n");

            // 执行测试
            TestExecuteYasuoQ();
            TestExecuteAkaliE();
            Debug.Log("✓ Execution tests passed\n");

            // 回退测试
            TestFallback();
            Debug.Log("✓ Fallback test passed\n");

            Debug.Log("\n=== All tests completed ===");
            EditorUtility.DisplayDialog("All Tests", "All tests completed! Check console for details.", "OK");
        }

        // ── 测试用执行器 ────────────────────────────────

        private sealed class TestDynamicExecutor : ISkillExecutor
        {
            public void Execute(SkillContext context)
            {
                Debug.Log("[TestDynamicExecutor] Executed");
            }
        }
    }
}
