using System;
using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using MapGeneration;
using MEC;
using PlayerRoles;
using ScpExpansion.Items;
using ScpExpansion.Roles;
using ScpExpansion.Systems;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;
using Random = UnityEngine.Random;

namespace ScpExpansion.Core;

/// <summary>Trzyma aktywne SCP, tworzy je i napędza ich pętlę.</summary>
public static class ScpManager
{
    private static readonly Dictionary<Player, CustomScp> Active = new();
    private static readonly HashSet<Player> Spawning = new();
    private static readonly HashSet<Player> PendingRevives = new();
    private static readonly List<CoroutineHandle> RoundCoroutines = new();
    private static CoroutineHandle _loop;

    public static IReadOnlyCollection<CustomScp> All => Active.Values;

    public static bool HasPendingRevive => PendingRevives.Count > 0;

    /// <summary>Bezpieczne do wielokrotnego wywołania: restart rundy może zabić pętlę MEC.</summary>
    public static void Start()
    {
        Timing.KillCoroutines(_loop);
        _loop = Timing.RunCoroutine(Loop());
    }

    public static void Stop()
    {
        Timing.KillCoroutines(_loop);
        foreach (Player player in Active.Keys.ToArray())
            Remove(player, false);
        ResetRound();
    }

    /// <summary>Czyści stan między rundami. Obiekty na mapie usuwa samo przeładowanie sceny.</summary>
    public static void ResetRound()
    {
        foreach (CoroutineHandle handle in RoundCoroutines)
            Timing.KillCoroutines(handle);

        RoundCoroutines.Clear();
        PendingRevives.Clear();
        Spawning.Clear();
        Active.Clear();
        FatigueSystem.Reset();
        Scp427Item.Reset();
    }

    public static CustomScp? Get(Player? player) =>
        player != null && Active.TryGetValue(player, out CustomScp scp) ? scp : null;

    public static bool IsScpSide(Player player) => player.IsSCP || Get(player)?.IsScpSide == true;

    /// <summary>Prawdziwy człowiek: nie SCP, nie tutorial i nie nasza rola.</summary>
    public static bool IsHumanTarget(Player player) =>
        player.IsHuman && !player.IsTutorial && Get(player) == null;

    public static bool IsSpawning(Player player) => Spawning.Contains(player);

    public static void Spawn(Player player, CustomScp scp, Vector3? position = null)
    {
        Remove(player, false);
        Vector3 target = position ?? player.Position;

        scp.Player = player;
        Spawning.Add(player);
        try
        {
            player.SetRole(
                scp.BaseRole,
                RoleChangeReason.RemoteAdmin,
                scp.KeepPosition ? RoleSpawnFlags.None : RoleSpawnFlags.UseSpawnpoint);
        }
        finally
        {
            Spawning.Remove(player);
        }

        if (player.Role != scp.BaseRole)
        {
            Logger.Warn($"Zmiana roli gracza {player.Nickname} na {scp.DisplayName} została zablokowana.");
            scp.OnRemoved(false);
            return;
        }

        FatigueSystem.Clear(player);
        Scp427Item.ClearPlayer(player);
        Active[player] = scp;
        player.Position = target;

        // Gra kończy inicjalizować rolę chwilę po SetRole, więc statystyki ustawiamy z opóźnieniem.
        RunLater(0.3f, () => FinishSpawn(player, scp, target));
    }

    public static void Remove(Player player, bool died)
    {
        if (!Active.TryGetValue(player, out CustomScp scp))
            return;

        Active.Remove(player);
        try
        {
            if (!player.IsDestroyed)
            {
                player.CustomInfo = string.Empty;
                player.InfoArea |= PlayerInfoArea.Role;
                player.Scale = Vector3.one;
            }
        }
        catch (Exception ex)
        {
            Logger.Error(ex);
        }

        scp.OnRemoved(died);
    }

    public static void RunLater(float delay, Action action)
    {
        RoundCoroutines.Add(Timing.CallDelayed(delay, () =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
            }
        }));
    }

    public static void ScheduleRevive(Player player, float delay, Func<CustomScp> create, Vector3 position, Action onCancelled)
    {
        PendingRevives.Add(player);
        RunLater(delay, () =>
        {
            PendingRevives.Remove(player);
            bool canRevive = !player.IsDestroyed && player.Role == RoleTypeId.Spectator
                && Round.IsRoundInProgress && !Warhead.IsDetonated;

            if (!canRevive)
            {
                onCancelled();
                return;
            }

            Spawn(player, create(), position);
        });
    }

    public static void CancelRevive(Player player) => PendingRevives.Remove(player);

    public static void OnRoundStarted()
    {
        RunLater(2f, () =>
        {
            Scp427Item.SpawnInLockers(Plugin.Cfg.Scp427.Amount);

            Config cfg = Plugin.Cfg;
            int players = Player.ReadyList.Count();
            if (players >= cfg.Scp966.MinPlayers && Roll(cfg.Scp966.SpawnChance))
                Replace(p => p.IsSCP && p.Role != RoleTypeId.Scp079, new Scp966(), FacilityZone.HeavyContainment);
            if (players >= cfg.Scp076.MinPlayers && Roll(cfg.Scp076.SpawnChance))
                Replace(p => p.IsSCP && p.Role != RoleTypeId.Scp079, new Scp076(), FacilityZone.HeavyContainment);
            if (players >= cfg.Scp999.MinPlayers && Roll(cfg.Scp999.SpawnChance))
                Replace(p => p.Role == RoleTypeId.ClassD, new Scp999(), FacilityZone.LightContainment);
        });
    }

    private static bool Roll(int chance) => Random.Range(0, 100) < chance;

    private static void Replace(Func<Player, bool> filter, CustomScp scp, FacilityZone zone)
    {
        Player[] candidates = Player.ReadyList.Where(p => Get(p) == null && filter(p)).ToArray();
        if (candidates.Length == 0)
            return;

        Player chosen = candidates[Random.Range(0, candidates.Length)];
        Spawn(chosen, scp, SpawnPoints.Random(zone) ?? chosen.Position);
    }

    private static void FinishSpawn(Player player, CustomScp scp, Vector3 position)
    {
        if (player.IsDestroyed || Get(player) != scp || player.Role != scp.BaseRole)
            return;

        player.ClearInventory();
        player.Position = position;
        player.MaxHealth = scp.MaxHealth;
        player.Health = scp.StartHealth;
        player.CustomInfo = scp.DisplayName;
        player.InfoArea &= ~PlayerInfoArea.Role;

        scp.OnSpawned();
        scp.IsReady = true;
        player.SendBroadcast($"<size=35><b>{scp.DisplayName}</b>\n{scp.Intro}</size>", 10, shouldClearPrevious: true);
    }

    private static IEnumerator<float> Loop()
    {
        int frame = 0;
        while (true)
        {
            yield return Timing.WaitForSeconds(0.1f);
            frame = (frame + 1) % 10;
            Step(frame == 0);
        }
    }

    private static void Step(bool fullSecond)
    {
        foreach (CustomScp scp in Active.Values.ToArray())
        {
            if (!scp.IsReady || Get(scp.Player) != scp)
                continue;

            Guard(scp.OnFrame);
            if (!fullSecond)
                continue;

            Guard(scp.OnSecond);
            if (Get(scp.Player) == scp)
                Guard(scp.RefreshHud);
        }

        Guard(Scp427Item.OnFrame);
        if (fullSecond)
        {
            Guard(FatigueSystem.OnSecond);
            Guard(Scp427Item.OnSecond);
        }
    }

    private static void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Logger.Error(ex);
        }
    }
}
