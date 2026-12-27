using LabApi.Events.Arguments.PlayerEvents;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;

namespace ScpExpansion.Roles;

/// <summary>To, w co zmienia się gracz po zbyt długim używaniu SCP-427.</summary>
public sealed class Scp427Flesh : CustomScp
{
    private static Scp427Config Cfg => Plugin.Cfg.Scp427;

    public override string DisplayName => "SCP-427-1";

    public override string Intro => "Medalion zmienił cię w bezkształtną masę.\nGrasz teraz po stronie SCP.";

    public override RoleTypeId BaseRole => RoleTypeId.Scp0492;

    public override float MaxHealth => Cfg.FleshHealth;

    public override bool IsScpSide => true;

    public override bool KeepPosition => true;

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        if (damage != null)
            damage.Damage = Cfg.FleshDamage;
    }
}
