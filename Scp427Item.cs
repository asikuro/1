using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using LabApi.Features.Wrappers;
using MapGeneration;
using ScpExpansion.Core;
using ScpExpansion.Roles;
using ScpExpansion.Systems;
using UnityEngine;
using Logger = LabApi.Features.Console.Logger;
using Random = UnityEngine.Random;

namespace ScpExpansion.Items;

/// <summary>Medalion oparty na monecie: rzut monetą otwiera go i zamyka.</summary>
public static class Scp427Item
{
    public const string Description =
        "<color=#9fe8ff><b>SCP-427</b></color>\nRzuć monetą, aby otworzyć lub zamknąć medalion.\nLeczy, dopóki jest otwarty. Nie przesadzaj.";

    private static readonly HashSet<ushort> Serials = new();
    private static readonly Dictionary<Player, float> Exposure = new();
    private static readonly Dictionary<Player, OpenLocket> Open = new();

    private static Scp427Config Cfg => Plugin.Cfg.Scp427;

    public static bool Is(Item? item) => item != null && item.Type == ItemType.Coin && Serials.Contains(item.Serial);

    public static bool Give(Player player)
    {
        if (player.IsInventoryFull || player.AddItem(ItemType.Coin) is not { } item)
            return false;

        Serials.Add(item.Serial);
        player.SendHint(Description, 5f);
        return true;
    }

    public static void SpawnInLockers(int amount)
    {
        List<LockerChamber> chambers = Locker.List
            .Where(locker => locker is StandardLocker or WallCabinet
                && locker.Room?.Zone is FacilityZone.LightContainment or FacilityZone.HeavyContainment)
            .SelectMany(locker => locker.Chambers)
            .Where(chamber => !chamber.IsOpen)
            .ToList();

        for (int i = 0; i < amount; i++)
        {
            if (chambers.Count == 0)
            {
                Logger.Warn("Brak wolnych szafek dla SCP-427.");
                return;
            }

            int index = Random.Range(0, chambers.Count);
            LockerChamber chamber = chambers[index];
            chambers.RemoveAt(index);

            Pickup pickup = chamber.AddItem(ItemType.Coin);
            Serials.Add(pickup.Serial);
            Logger.Info($"SCP-427 umieszczono w: {chamber.Locker.Room?.Zone}, pozycja {chamber.Locker.Position}");
        }
    }

    public static void Toggle(Player player, ushort serial)
    {
        if (Open.ContainsKey(player))
        {
            Close(player);
            player.SendHint("SCP-427: zamknięty", 2f);
            return;
        }

        LightSourceToy light = LightSourceToy.Create(player.Position);
        light.Color = new Color(0.6f, 0.9f, 1f);
        light.Range = 4f;
        light.Intensity = 2f;
        light.MovementSmoothing = 60;
        Open[player] = new OpenLocket(serial, light);
        player.SendHint("<color=#9fe8ff>SCP-427: otwarty</color>", 2f);
    }

    public static void OnFrame()
    {
        foreach (Player player in Open.Keys.ToArray())
        {
            OpenLocket locket = Open[player];
            if (player.IsDestroyed || !player.IsAlive || player.CurrentItem?.Serial != locket.Serial)
                Close(player);
            else if (!locket.Light.IsDestroyed)
                locket.Light.Position = player.Position + (Vector3.up * 0.3f);
        }
    }

    public static void OnSecond()
    {
        foreach (Player player in Open.Keys.ToArray())
        {
            float exposure = GetExposure(player) + 1f;
            Exposure[player] = exposure;

            if (exposure >= Cfg.MutationAt)
            {
                Mutate(player);
                continue;
            }

            ApplyBenefits(player, exposure);
            player.SendHint(Hud(exposure), 1.3f);
        }
    }

    /// <summary>Ekspozycja sumuje się przez całe życie i zeruje dopiero po zmianie roli.</summary>
    public static void ClearPlayer(Player player)
    {
        Close(player);
        Exposure.Remove(player);
    }

    public static void Reset()
    {
        foreach (Player player in Open.Keys.ToArray())
            Close(player);

        Serials.Clear();
        Exposure.Clear();
    }

    private static float GetExposure(Player player) => Exposure.TryGetValue(player, out float value) ? value : 0f;

    private static void ApplyBenefits(Player player, float exposure)
    {
        if (player.Health < player.MaxHealth)
            player.Heal(Cfg.HealPerSecond);

        player.DisableEffect<Poisoned>();
        player.DisableEffect<Bleeding>();
        player.DisableEffect<Hemorrhage>();
        player.DisableEffect<Burned>();
        FatigueSystem.Reduce(player, 2f);

        if (exposure >= Cfg.StrengthAt)
        {
            player.ApplyEffect<DamageReduction>(40, 10f);
            player.ApplyEffect<MovementBoost>(10, 10f);
        }
        else if (exposure >= Cfg.ResistanceAt)
        {
            player.ApplyEffect<DamageReduction>(20, 10f);
        }
    }

    private static string Hud(float exposure)
    {
        if (exposure >= Cfg.WarningAt)
            return "<color=#ff3030><b>Twoja skóra zaczyna się przelewać. ZAMKNIJ MEDALION!</b></color>";

        string state = exposure >= Cfg.StrengthAt ? "Czujesz nadludzką siłę"
            : exposure >= Cfg.ResistanceAt ? "Twoje ciało twardnieje"
            : "Rany się zasklepiają";
        return $"<color=#9fe8ff>SCP-427: {state} ({exposure:0} s)</color>";
    }

    private static void Mutate(Player player)
    {
        Vector3 position = player.Position;
        ClearPlayer(player);
        player.DropEverything();
        ScpManager.Spawn(player, new Scp427Flesh(), position);
    }

    private static void Close(Player player)
    {
        if (!Open.TryGetValue(player, out OpenLocket locket))
            return;

        Open.Remove(player);
        if (!locket.Light.IsDestroyed)
            locket.Light.Destroy();
    }

    private sealed class OpenLocket(ushort serial, LightSourceToy light)
    {
        public ushort Serial { get; } = serial;

        public LightSourceToy Light { get; } = light;
    }
}
