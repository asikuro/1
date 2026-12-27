using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using ScpExpansion.Systems;
using UnityEngine;

namespace ScpExpansion.Roles;

/// <summary>Niewidzialny łowca, który najpierw pozbawia ofiarę snu, a potem ją dobija.</summary>
public sealed class Scp966 : CustomScp
{
    private float _waveReadyAt;
    private float _visibleUntil;

    private static Scp966Config Cfg => Plugin.Cfg.Scp966;

    public override string DisplayName => "SCP-966";

    public override string Intro => "Ludzie cię nie widzą, dopóki nie podejdziesz lub nie zaatakujesz.\n[ALT] fala bezsenności. Zmęczone ofiary dostają większe obrażenia.";

    public override RoleTypeId BaseRole => RoleTypeId.Scp0492;

    public override float MaxHealth => Cfg.MaxHealth;

    public override bool IsScpSide => true;

    public override void OnSpawned()
    {
        if (Player.TryGetEffect("SilentWalk", out StatusEffectBase? silentWalk))
            Player.EnableEffect(silentWalk, 10);
    }

    public bool IsVisibleTo(Player observer)
    {
        if (Time.time < _visibleUntil || !ScpManager.IsHumanTarget(observer))
            return true;

        // W artykule 966 widać tylko w podczerwieni; w grze tę rolę pełnią gogle SCP-1344.
        return observer.IsWithin(Player, Cfg.RevealDistance) || observer.HasEffect<Scp1344>();
    }

    public override void OnAbility()
    {
        if (Time.time < _waveReadyAt)
            return;

        Player[] targets = Player.ReadyList
            .Where(p => ScpManager.IsHumanTarget(p) && p.IsWithin(Player, Cfg.WaveRange))
            .ToArray();

        if (targets.Length == 0)
        {
            Notify("Nikogo nie ma w zasięgu fali.");
            return;
        }

        _waveReadyAt = Time.time + Cfg.WaveCooldown;
        foreach (Player target in targets)
        {
            bool shielded = target.Items.Any(item => item.Type == ItemType.ArmorHeavy);
            FatigueSystem.Add(target, shielded ? Cfg.WaveFatigue * 0.5f : Cfg.WaveFatigue);
        }

        Notify($"<color=#c9a0ff>Fala trafiła. Ofiary: {targets.Length}</color>");
    }

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        Reveal(Cfg.RevealOnAttack);
        if (damage == null)
            return;

        damage.Damage = Mathf.Lerp(Cfg.MinDamage, Cfg.MaxDamage, FatigueSystem.Get(ev.Player) / 100f);
    }

    public override void OnHurting(PlayerHurtingEventArgs ev, StandardDamageHandler? damage) => Reveal(Cfg.RevealOnHurt);

    protected override string GetHud()
    {
        string visibility = Time.time < _visibleUntil ? "<color=#ff5050>WIDOCZNY</color>" : "<color=#7dff7d>UKRYTY</color>";
        return $"{visibility}   {Cooldown("Fala bezsennosci", _waveReadyAt)}";
    }

    private void Reveal(float duration) => _visibleUntil = Mathf.Max(_visibleUntil, Time.time + duration);
}
