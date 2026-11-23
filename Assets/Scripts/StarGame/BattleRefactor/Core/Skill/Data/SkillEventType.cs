namespace StarGame.BattleRefactor.Skill
{
    /// <summary>
    /// 帧事件类型 — 对应 Timeline 导出节点类型。
    /// Runner 只负责在正确帧触发事件；具体逻辑由外部 System 处理。
    /// </summary>
    public enum SkillEventType
    {
        PlayAnim = 1,  // 播放动画
        TriggerHit = 2,  // 触发命中检测 → 路由到 DamageSystem
        SpawnProjectile = 3,  // 生成弹道     → 路由到 ProjectileSystem
        PlayVfx = 4,  // 播放特效（纯表现，不影响逻辑）
        ApplyBuff = 5,  // 施加 Buff    → 路由到 BuffSystem
        MoveStep = 6,  // 位移步进
        PlaySound = 7,  // 播放音效
    }
}
