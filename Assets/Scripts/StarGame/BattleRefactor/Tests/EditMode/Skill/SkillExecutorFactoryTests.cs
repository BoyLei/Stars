using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace StarGame.BattleRefactor.Skill.Tests
{
    /// <summary>
    /// SkillExecutorFactory 单元测试（验证动态注册和创建）
    /// </summary>
    public sealed class SkillExecutorFactoryTests
    {
        [SetUp]
        public void Setup()
        {
            // 确保工厂已初始化
            SkillExecutorFactory.Initialize();
        }

        // ── 测试：初始化和扫描 ──────────────────────────

        [Test]
        public void Initialize_ShouldScanCustomSkillAttribute()
        {
            // Arrange & Act
            SkillExecutorFactory.Initialize();  // 重复初始化应该是幂等的

            // Assert
            var count = SkillExecutorFactory.GetRegisteredSkillCount();
            Assert.Greater(count, 0, "Should have registered at least some custom skills");

            Debug.Log($"Registered custom skills: {count}");
        }

        [Test]
        public void GetRegisteredSkillIds_ShouldReturnNonEmpty()
        {
            // Act
            var skillIds = SkillExecutorFactory.GetRegisteredSkillIds().ToList();

            // Assert
            Assert.Greater(skillIds.Count, 0, "Should have registered skill IDs");
            Assert.Contains(101, skillIds, "Should have registered YasuoQ (101)");
            Assert.Contains(102, skillIds, "Should have registered AkaliE (102)");
            Assert.Contains(103, skillIds, "Should have registered RengarE (103)");
        }

        // ── 测试：创建特殊技能执行器 ────────────────────

        [Test]
        public void CreateExecutor_WithCustomSkillId_ShouldReturnCustomExecutor()
        {
            // Act
            var executor = SkillExecutorFactory.CreateExecutor(101);  // YasuoQ

            // Assert
            Assert.IsNotNull(executor);
            Assert.IsInstanceOf<YasuoQExecutor>(executor);
        }

        [Test]
        public void CreateExecutor_WithDifferentCustomSkills_ShouldReturnDifferentTypes()
        {
            // Act
            var executor1 = SkillExecutorFactory.CreateExecutor(101);  // YasuoQ
            var executor2 = SkillExecutorFactory.CreateExecutor(102);  // AkaliE
            var executor3 = SkillExecutorFactory.CreateExecutor(103);  // RengarE

            // Assert
            Assert.IsInstanceOf<YasuoQExecutor>(executor1);
            Assert.IsInstanceOf<AkaliEExecutor>(executor2);
            Assert.IsInstanceOf<RengarEExecutor>(executor3);
        }

        [Test]
        public void CreateExecutor_WithUnknownSkillId_ShouldReturnNullOrGenericExecutor()
        {
            // Act
            var executor = SkillExecutorFactory.CreateExecutor(99999);

            // Assert
            Assert.IsNotNull(executor, "Should return a non-null executor (even if it's NullSkillExecutor)");
            Assert.That(executor, Is.InstanceOf<GenericSkillExecutor>().Or.InstanceOf<NullSkillExecutor>());
        }

        // ── 测试：动态注册 ──────────────────────────────

        [Test]
        public void RegisterCustomSkill_WithNewType_ShouldSucceed()
        {
            // Arrange
            var skillId = 9001;
            var executorType = typeof(MockCustomSkillExecutor);

            // Act
            SkillExecutorFactory.RegisterCustomSkill(skillId, executorType);
            var executor = SkillExecutorFactory.CreateExecutor(skillId);

            // Assert
            Assert.IsNotNull(executor);
            Assert.IsInstanceOf<MockCustomSkillExecutor>(executor);
        }

        [Test]
        public void RegisterCustomSkill_WithInvalidType_ShouldThrowException()
        {
            // Arrange
            var skillId = 9002;
            var invalidType = typeof(string);  // ← 不实现 ISkillExecutor

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
            {
                SkillExecutorFactory.RegisterCustomSkill(skillId, invalidType);
            });
        }

        [Test]
        public void UnregisterCustomSkill_ShouldRemove()
        {
            // Arrange
            var skillId = 9003;
            var executorType = typeof(MockCustomSkillExecutor);
            SkillExecutorFactory.RegisterCustomSkill(skillId, executorType);

            // Act
            var removed = SkillExecutorFactory.UnregisterCustomSkill(skillId);

            // Assert
            Assert.IsTrue(removed);
            var executor = SkillExecutorFactory.CreateExecutor(skillId);
            Assert.IsInstanceOf<NullSkillExecutor>(executor,
                "After unregistering, should return NullSkillExecutor");
        }

        [Test]
        public void UnregisterCustomSkill_WithNonexistentId_ShouldReturnFalse()
        {
            // Act
            var removed = SkillExecutorFactory.UnregisterCustomSkill(99998);

            // Assert
            Assert.IsFalse(removed);
        }

        // ── 测试：执行器创建的独立性 ────────────────────

        [Test]
        public void CreateExecutor_ShouldReturnNewInstanceEachTime()
        {
            // Act
            var executor1 = SkillExecutorFactory.CreateExecutor(101);
            var executor2 = SkillExecutorFactory.CreateExecutor(101);

            // Assert
            Assert.AreNotSame(executor1, executor2,
                "Should create new instance each time");
        }

        // ── 测试辅助：Mock 执行器 ───────────────────────

        private sealed class MockCustomSkillExecutor : ISkillExecutor
        {
            public void Execute(SkillContext context)
            {
                // Mock implementation
            }
        }
    }

    /// <summary>
    /// SkillExecutorFactory 集成测试（验证工作流）
    /// </summary>
    public sealed class SkillExecutorFactoryIntegrationTests
    {
        [SetUp]
        public void Setup()
        {
            SkillExecutorFactory.Initialize();
        }

        [Test]
        public void FullWorkflow_CreateAndExecuteCustomSkill()
        {
            // Arrange
            var skillId = 101;  // YasuoQ
            var context = new SkillContext
            {
                CasterId = 1001,
                TargetId = 2001,
                SkillId = skillId,
                CasterPosition = UnityEngine.Vector3.zero,
                TargetPosition = new UnityEngine.Vector3(5, 0, 0)
            };

            // Act
            var executor = SkillExecutorFactory.CreateExecutor(skillId);
            Assert.DoesNotThrow(() => executor.Execute(context));

            // Assert
            Assert.Pass("Executor created and executed successfully");
        }

        [Test]
        public void FullWorkflow_DynamicRegistrationAndExecution()
        {
            // Arrange
            var skillId = 9004;
            var executorType = typeof(TestCustomExecutor);
            var context = new SkillContext { SkillId = skillId };

            // Act
            SkillExecutorFactory.RegisterCustomSkill(skillId, executorType);
            var executor = SkillExecutorFactory.CreateExecutor(skillId);

            // Assert
            Assert.IsInstanceOf<TestCustomExecutor>(executor);
            Assert.DoesNotThrow(() => executor.Execute(context));
        }

        private sealed class TestCustomExecutor : ISkillExecutor
        {
            public void Execute(SkillContext context)
            {
                // Test implementation
                Assert.IsNotNull(context);
            }
        }
    }
}
