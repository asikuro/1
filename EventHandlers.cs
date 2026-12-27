using System.Linq;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp096Events;
using LabApi.Events.Arguments.Scp173Events;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using PlayerRoles;
using PlayerStatsSystem;
using ScpExpansion.Items;
using ScpExpansion.Roles;
using ScpExpansion.Systems;

namespace ScpExpansion.Core;

public static class EventHandlers
{
    public static void Register()
    {
        ServerEvents.WaitingForPlayers += OnWaitingForPlayers;
        ServerEvents.RoundStarted += ScpManager.OnRoundStarted;
        ServerEvents.RoundEndingConditionsCheck += OnRoundEndCheck;
        ServerEvents.RoundEnding += OnRoundEnding;

        PlayerEvents.ChangedRole += OnChangedRole;
        PlayerEvents.Left += OnLeft;
        PlayerEvents.Hurting += OnHurting;
        PlayerEvents.TogglingNoclip += OnTogglingNoclip;
        PlayerEvents.ValidatedVisibility += OnValidatedVisibility;
        PlayerEvents.SearchingPickup += OnSearchingPickup;
        PlayerEvents.DroppingItem += OnDroppingItem;
        PlayerEvents.InteractingScp330 += OnInteractingScp330;
        PlayerEvents.InteractingDoor += OnInteractingDoor;
        PlayerEvents.Cuffing += OnCuffing;
        PlayerEvents.Escaping += OnEscaping;
        PlayerEvents.EnteringPocketDimension += OnEnteringPocketDimension;
        PlayerEvents.Scp1509Resurrecting += OnScp1509Resurrecting;
        PlayerEvents.UsedItem += OnUsedItem;
        PlayerEvents.FlippingCoin += OnFlippingCoin;
        PlayerEvents.ChangedItem += OnChangedItem;

        Scp096Events.AddingTarget += OnScp096AddingTarget;
        Scp173Events.AddingObserver += OnScp173AddingObserver;
    }

    public static void Unregister()
    {
        ServerEvents.WaitingForPlayers -= OnWaitingForPlayers;
        ServerEvents.RoundStarted -= ScpManager.OnRoundStarted;
        ServerEvents.RoundEndingConditionsCheck -= OnRoundEndCheck;
        ServerEvents.RoundEnding -= OnRoundEnding;

        PlayerEvents.ChangedRole -= OnChangedRole;
        PlayerEvents.Left -= OnLeft;
        PlayerEvents.Hurting -= OnHurting;
        PlayerEvents.TogglingNoclip -= OnTogglingNoclip;
        PlayerEvents.ValidatedVisibility -= OnValidatedVisibility;
        PlayerEvents.SearchingPickup -= OnSearchingPickup;
        PlayerEvents.DroppingItem -= OnDroppingItem;
        PlayerEvents.InteractingScp330 -= OnInteractingScp330;
        PlayerEvents.InteractingDoor -= OnInteractingDoor;
        PlayerEvents.Cuffing -= OnCuffing;
        PlayerEvents.Escaping -= OnEscaping;
        PlayerEvents.EnteringPocketDimension -= OnEnteringPocketDimension;
        PlayerEvents.Scp1509Resurrecting -= OnScp1509Resurrecting;
        PlayerEvents.UsedItem -= OnUsedItem;
        PlayerEvents.FlippingCoin -= OnFlippingCoin;
        PlayerEvents.ChangedItem -= OnChangedItem;

        Scp096Events.AddingTarget -= OnScp096AddingTarget;
        Scp173Events.AddingObserver -= OnScp173AddingObserver;
    }

    private static void OnWaitingForPlayers()
    {
        ScpManager.ResetRound();
        ScpManager.Start();
    }

    // SCP-076-2 bazuje na roli Tutorial, której gra nie liczy do warunkow końca rundy.
    private static void OnRoundEndCheck(RoundEndingConditionsCheckEventArgs ev)
    {
        if (ev.CanEnd && (IsAbleAlive() || ScpManager.HasPendingRevive) && AreScpEnemiesAlive())
            ev.CanEnd = false;
    }

    private static void OnRoundEnding(RoundEndingEventArgs ev)
    {
        if (ev.LeadingTeam == RoundSummary.LeadingTeam.Draw && IsAbleAlive() && !AreScpEnemiesAlive())
            ev.LeadingTeam = RoundSummary.LeadingTeam.Anomalies;
    }

    private static bool IsAbleAlive() => ScpManager.All.Any(scp => scp is Scp076);

    private static bool AreScpEnemiesAlive() =>
        Player.ReadyList.Any(p => p.Team is Team.FoundationForces or Team.Scientists or Team.ClassD);

    private static void OnChangedRole(PlayerChangedRoleEventArgs ev)
    {
        if (ev.Player == null || ScpManager.IsSpawning(ev.Player))
            return;

        ScpManager.Remove(ev.Player, ev.ChangeReason == RoleChangeReason.Died);

        if (ev.ChangeReason != RoleChangeReason.Escaped)
        {
            FatigueSystem.Clear(ev.Player);
            Scp427Item.ClearPlayer(ev.Player);
        }
    }

    private static void OnLeft(PlayerLeftEventArgs ev)
    {
        if (ev.Player == null)
            return;

        ScpManager.Remove(ev.Player, false);
        ScpManager.CancelRevive(ev.Player);
        FatigueSystem.Clear(ev.Player);
        Scp427Item.ClearPlayer(ev.Player);
    }

    private static void OnHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Player == null)
            return;

        StandardDamageHandler? damage = ev.DamageHandler as StandardDamageHandler;
        CustomScp? victim = ScpManager.Get(ev.Player);

        if (ev.Attacker != null && ev.Attacker != ev.Player)
        {
            CustomScp? attacker = ScpManager.Get(ev.Attacker);
            bool involvesCustom = attacker != null || victim != null;
            if (involvesCustom && ScpManager.IsScpSide(ev.Attacker) && ScpManager.IsScpSide(ev.Player))
            {
                ev.IsAllowed = false;
                return;
            }

            attacker?.OnAttacking(ev, damage);
            if (!ev.IsAllowed)
                return;
        }

        victim?.OnHurting(ev, damage);
        if (ev.IsAllowed)
            Scp999.TryShareDamage(ev, damage);
    }

    private static void OnTogglingNoclip(PlayerTogglingNoclipEventArgs ev)
    {
        CustomScp? scp = ScpManager.Get(ev.Player);
        if (scp == null)
            return;

        ev.IsAllowed = false;
        if (scp.IsReady)
            scp.OnAbility();
    }

    // Wywoływane bardzo często (każdy obserwator x każdy cel), więc najpierw tanie warunki.
    private static void OnValidatedVisibility(PlayerValidatedVisibilityEventArgs ev)
    {
        if (ev.IsVisible && ScpManager.Get(ev.Target) is Scp966 scp && !scp.IsVisibleTo(ev.Player))
            ev.IsVisible = false;
    }

    private static void OnSearchingPickup(PlayerSearchingPickupEventArgs ev)
    {
        CustomScp? scp = ScpManager.Get(ev.Player);
        if (scp == null)
            return;

        ev.IsAllowed = false;
        if (scp is Scp999 slime && ev.Pickup.Type == ItemType.SCP330)
            slime.EatCandy(ev.Pickup);
    }

    private static void OnDroppingItem(PlayerDroppingItemEventArgs ev)
    {
        if (ScpManager.Get(ev.Player) != null)
            ev.IsAllowed = false;
    }

    private static void OnInteractingScp330(PlayerInteractingScp330EventArgs ev)
    {
        if (ScpManager.Get(ev.Player) != null)
            ev.IsAllowed = false;
    }

    // SCP oparte na roli Tutorial nie mają kart, więc bez tego utknęłyby w swojej strefie.
    private static void OnInteractingDoor(PlayerInteractingDoorEventArgs ev)
    {
        if (ev.Door is CheckpointDoor { IsLocked: false } && ScpManager.Get(ev.Player) != null)
            ev.CanOpen = true;
    }

    private static void OnCuffing(PlayerCuffingEventArgs ev)
    {
        if (ScpManager.Get(ev.Target) != null || ScpManager.Get(ev.Player) != null)
            ev.IsAllowed = false;
    }

    private static void OnEscaping(PlayerEscapingEventArgs ev)
    {
        if (ScpManager.Get(ev.Player) != null)
            ev.IsAllowed = false;
    }

    private static void OnEnteringPocketDimension(PlayerEnteringPocketDimensionEventArgs ev)
    {
        if (ScpManager.Get(ev.Player)?.IsScpSide == true)
            ev.IsAllowed = false;
    }

    private static void OnScp1509Resurrecting(PlayerScp1509ResurrectingEventArgs ev)
    {
        if (ScpManager.Get(ev.Player) != null)
            ev.IsAllowed = false;
    }

    private static void OnScp096AddingTarget(Scp096AddingTargetEventArgs ev)
    {
        if (ScpManager.Get(ev.Target)?.IsScpSide == true)
            ev.IsAllowed = false;
    }

    private static void OnScp173AddingObserver(Scp173AddingObserverEventArgs ev)
    {
        if (ScpManager.Get(ev.Target)?.IsScpSide == true)
            ev.IsAllowed = false;
    }

    private static void OnUsedItem(PlayerUsedItemEventArgs ev)
    {
        switch (ev.UsableItem.Type)
        {
            case ItemType.Adrenaline:
                FatigueSystem.Reduce(ev.Player, 40f);
                break;
            case ItemType.SCP500:
                FatigueSystem.Clear(ev.Player);
                break;
        }
    }

    private static void OnFlippingCoin(PlayerFlippingCoinEventArgs ev)
    {
        if (!Scp427Item.Is(ev.CoinItem))
            return;

        ev.IsAllowed = false;
        Scp427Item.Toggle(ev.Player, ev.CoinItem.Serial);
    }

    private static void OnChangedItem(PlayerChangedItemEventArgs ev)
    {
        if (Scp427Item.Is(ev.NewItem))
            ev.Player.SendHint(Scp427Item.Description, 5f);
    }
}
