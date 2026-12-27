using System;
using System.Linq;
using CommandSystem;
using LabApi.Features.Wrappers;
using MapGeneration;
using ScpExpansion.Core;
using ScpExpansion.Items;
using ScpExpansion.Roles;

namespace ScpExpansion.Commands;

[CommandHandler(typeof(RemoteAdminCommandHandler))]
public sealed class ScpxCommand : ICommand
{
    private const string Usage =
        "Użycie:\nscpx list\nscpx spawn <966|999|076> [id gracza] [here]\nscpx item 427 [id gracza]\nscpx remove [id gracza]";

    public string Command => "scpx";

    public string[] Aliases => Array.Empty<string>();

    public string Description => "Zarządzanie SCP z pluginu ScpExpansion.";

    public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
    {
        if (!sender.CheckPermission(PlayerPermissions.PlayersManagement))
        {
            response = "Brak uprawnień (PlayersManagement).";
            return false;
        }

        string[] args = arguments.ToArray();
        switch (args.FirstOrDefault()?.ToLowerInvariant())
        {
            case "list":
                response = ScpManager.All.Count == 0
                    ? "Brak aktywnych SCP z pluginu."
                    : string.Join("\n", ScpManager.All.Select(s => $"{s.DisplayName}: [{s.Player.PlayerId}] {s.Player.Nickname}, HP {s.Player.Health:0}"));
                return true;
            case "spawn" when args.Length >= 2:
                return Spawn(args, sender, out response);
            case "item" when args.Length >= 2 && args[1] == "427":
                return GiveItem(args, sender, out response);
            case "remove":
                return Remove(args, sender, out response);
            default:
                response = Usage;
                return false;
        }
    }

    private static bool Spawn(string[] args, ICommandSender sender, out string response)
    {
        CustomScp? scp = args[1] switch
        {
            "966" => new Scp966(),
            "999" => new Scp999(),
            "076" or "76" => new Scp076(),
            _ => null,
        };

        if (scp == null)
        {
            response = "Dostępne SCP: 966, 999, 076.";
            return false;
        }

        if (!TryGetTarget(args, 2, sender, out Player? player, out response))
            return false;

        bool here = args.Skip(2).Any(a => a.Equals("here", StringComparison.OrdinalIgnoreCase));
        FacilityZone zone = scp is Scp999 ? FacilityZone.LightContainment : FacilityZone.HeavyContainment;

        // "here" = pozycja admina, dzięki czemu można ustawić manekina obok siebie.
        UnityEngine.Vector3? position = here ? Player.Get(sender)?.Position : SpawnPoints.Random(zone);
        ScpManager.Spawn(player!, scp, position);
        response = $"{player!.Nickname} gra teraz jako {scp.DisplayName}.";
        return true;
    }

    private static bool GiveItem(string[] args, ICommandSender sender, out string response)
    {
        if (!TryGetTarget(args, 2, sender, out Player? player, out response))
            return false;

        bool given = Scp427Item.Give(player!);
        response = given ? $"{player!.Nickname} otrzymuje SCP-427." : "Nie udało się dodać przedmiotu (pełny ekwipunek lub zła rola).";
        return given;
    }

    private static bool Remove(string[] args, ICommandSender sender, out string response)
    {
        if (!TryGetTarget(args, 1, sender, out Player? player, out response))
            return false;

        if (ScpManager.Get(player) == null)
        {
            response = "Ten gracz nie jest SCP z pluginu.";
            return false;
        }

        player!.SetRole(PlayerRoles.RoleTypeId.Spectator);
        response = "Usunięto.";
        return true;
    }

    private static bool TryGetTarget(string[] args, int index, ICommandSender sender, out Player? player, out string response)
    {
        bool hasId = args.Length > index && !args[index].Equals("here", StringComparison.OrdinalIgnoreCase);
        player = !hasId ? Player.Get(sender)
            : int.TryParse(args[index], out int id) ? Player.Get(id)
            : null;

        response = player == null ? "Nie znaleziono gracza. Podaj jego ID z Remote Admin." : string.Empty;
        return player != null;
    }
}
