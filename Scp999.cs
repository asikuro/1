using System.Linq;
using CustomPlayerEffects;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Core;
using ScpExpansion.Systems;
using UnityEngine;
using PrimitiveFlags = AdminToys.PrimitiveFlags;

namespace ScpExpansion.Roles;

/// <summary>Przyjazna galareta: leczy, uspokaja i osłania ludzi. Nie zadaje obrażeń.</summary>
public sealed class Scp999 : CustomScp
{
    private static readonly Color SlimeColor = new(1f, 0.45f, 0.05f, 0.8f);

    private PrimitiveObjectToy? _body;
    private PrimitiveObjectToy? _puddle;
    private float _hugReadyAt;
    private float _lastHurt;

    private static Scp999Config Cfg => Plugin.Cfg.Scp999;

    public override string DisplayName => "SCP-999";

    public override string Intro => "Leczysz ludzi, stojąc obok nich, i przejmujesz część ich obrażeń.\n[ALT] przytul człowieka albo rozłaskocz SCP. Cukierki cię leczą.";

    public override RoleTypeId BaseRole => RoleTypeId.Tutorial;

    public override float MaxHealth => Cfg.MaxHealth;

    public override bool IsScpSide => false;

    public static void TryShareDamage(PlayerHurtingEventArgs ev, StandardDamageHandler? damage)
    {
        // Damage <= 0 oznacza natychmiastowe zabójstwo, którego nie da się podzielić.
        if (damage == null || damage.Damage <= 0f || ev.Attacker == null || !ScpManager.IsHumanTarget(ev.Player))
            return;

        // Przy wyłączonym friendly fire gra i tak wyzeruje te obrażenia później.
        if (ev.Attacker == ev.Player || ev.Attacker.Faction == ev.Player.Faction)
            return;

        CustomScp? slime = ScpManager.All.FirstOrDefault(scp =>
            scp is Scp999 && scp.IsReady && scp.Player.IsWithin(ev.Player, Cfg.ShieldRange));
        if (slime == null)
            return;

        float shared = damage.Damage * Mathf.Clamp01(Cfg.DamageShare);
        damage.Damage -= shared;
        slime.Player.Damage(shared, "Osłonił człowieka własnym ciałem");
    }

    public override void OnSpawned()
    {
        Player.Scale = Vector3.one * Cfg.ModelScale;

        // Bryły nie są podpięte pod gracza, bo odziedziczyłyby jego skalę.
        _body = CreateBlob(new Vector3(1.6f, 1f, 1.6f));
        _puddle = CreateBlob(new Vector3(2f, 0.25f, 2f));
        OnFrame();
    }

    public override void OnRemoved(bool died)
    {
        DestroyBlob(_body);
        DestroyBlob(_puddle);
        _body = null;
        _puddle = null;
    }

    public override void OnFrame()
    {
        float wobble = Mathf.Sin(Time.time * 4f) * 0.05f;
        if (_body is { IsDestroyed: false })
        {
            _body.Position = Player.Position;
            _body.Scale = new Vector3(1.6f - wobble, 1f + wobble, 1.6f - wobble);
        }

        if (_puddle is { IsDestroyed: false })
            _puddle.Position = Player.Position + (Vector3.down * 0.35f);
    }

    public override void OnSecond()
    {
        if (Time.time - _lastHurt > 10f && Player.Health < Player.MaxHealth)
            Player.Heal(Cfg.Regeneration);

        foreach (Player human in Player.ReadyList.Where(p => ScpManager.IsHumanTarget(p) && p.IsWithin(Player, Cfg.AuraRange)).ToArray())
        {
            if (human.Health < human.MaxHealth)
                human.Heal(Cfg.AuraHealPerSecond);
            FatigueSystem.Reduce(human, 3f);
        }
    }

    public override void OnAbility()
    {
        if (Time.time < _hugReadyAt)
            return;

        Player? target = Player.ReadyList
            .Where(p => p != Player && p.IsAlive && p.IsWithin(Player, Cfg.HugRange))
            .OrderBy(p => (p.Position - Player.Position).sqrMagnitude)
            .FirstOrDefault();

        if (target == null)
        {
            Notify("Nie ma kogo przytulić.");
            return;
        }

        _hugReadyAt = Time.time + Cfg.HugCooldown;
        if (ScpManager.IsScpSide(target))
        {
            target.ApplyEffect<Slowness>(25, 4f);
            target.SendHint("<color=#ff9a3c>SCP-999 cię łaskocze. Nie możesz przestać się śmiać!</color>", 4f);
            Notify($"Łaskoczesz: {target.DisplayName}");
            return;
        }

        target.Heal(Cfg.HugHeal);
        target.CreateAhpProcess(Cfg.HugShield, 75f, 1.2f, 0.7f, 0f, false);
        target.ApplyEffect<MovementBoost>(10, 8f);
        FatigueSystem.Reduce(target, 50f);
        target.SendHint("<color=#ff9a3c>SCP-999 cię przytula. Od razu ci lepiej.</color>", 4f);
        Notify($"Przytulasz: {target.DisplayName}");
    }

    public override void OnAttacking(PlayerHurtingEventArgs ev, StandardDamageHandler? damage) => ev.IsAllowed = false;

    public override void OnHurting(PlayerHurtingEventArgs ev, StandardDamageHandler? damage) => _lastHurt = Time.time;

    public void EatCandy(Pickup candy)
    {
        candy.Destroy();
        Player.Heal(Cfg.CandyHeal);
        Notify("<color=#ff9a3c>Pyszne!</color>");
    }

    protected override string GetHud() => Cooldown("Przytulenie", _hugReadyAt);

    private static void DestroyBlob(PrimitiveObjectToy? toy)
    {
        if (toy is { IsDestroyed: false })
            toy.Destroy();
    }

    private PrimitiveObjectToy CreateBlob(Vector3 scale)
    {
        PrimitiveObjectToy toy = PrimitiveObjectToy.Create(Player.Position, Quaternion.identity, scale, null, false);
        toy.Type = PrimitiveType.Sphere;
        toy.Color = SlimeColor;
        toy.Flags = PrimitiveFlags.Visible; // bez kolizji: nie blokuje ruchu ani strzałów
        toy.MovementSmoothing = 60;
        toy.SyncInterval = 0.05f;
        toy.Spawn();
        return toy;
    }
}
