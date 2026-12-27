# ScpExpansion

Plugin LabAPI do SCP: Secret Laboratory. Dodaje grywalne SCP-999, SCP-966 i SCP-076-2 oraz przedmiot SCP-427.

**Stan: 0.1.0, kod jeszcze nie był kompilowany ani uruchamiany.** Sygnatury sprawdzono ze źródłami LabAPI 1.1.7.

## Budowanie

Potrzebne: .NET SDK 8 lub nowszy i zainstalowany serwer dedykowany SCP:SL.

Windows (PowerShell):

```powershell
$env:SL_REFERENCES = "C:\sciezka\do\serwera\SCPSL_Data\Managed"
dotnet build -c Release
```

Linux:

```bash
export SL_REFERENCES=/sciezka/do/serwera/SCPSL_Data/Managed
dotnet build -c Release
```

Skopiuj `bin/Release/net48/ScpExpansion.dll` do folderu pluginów LabAPI:

- Windows: `%appdata%\SCP Secret Laboratory\LabAPI\plugins\global`
- Linux: `~/.config/SCP Secret Laboratory/LabAPI/plugins/global`

Zrestartuj serwer. Plik `config.yml` utworzy się sam w folderze `LabAPI/configs`.

## Sterowanie

Zdolność aktywna: klawisz noclip (domyślnie lewy Alt). SCP-427 otwiera się i zamyka rzutem monetą.

## Komendy Remote Admin

Wymagają uprawnienia `PlayersManagement`. Bez ID działają na Tobie.

| Komenda | Działanie |
|---|---|
| `scpx list` | aktywne SCP z pluginu |
| `scpx spawn 966 [id] [here]` | zmienia gracza w SCP (966, 999, 076); `here` stawia go obok Ciebie |
| `scpx item 427 [id]` | daje medalion |
| `scpx remove [id]` | przenosi gracza do obserwatorów |

## Lista testów

1. `scpx spawn 999 <id manekina> here`: galareta podąża za graczem i nie blokuje strzałów.
2. `scpx spawn 966`: drugi gracz widzi Cię dopiero z ok. 2,5 m, po zranieniu albo w goglach SCP-1344.
3. Alt jako 966 przy człowieku: po kolejnych falach pojawiają się wyczerpanie i spowolnienie.
4. `scpx spawn 076`: ostrze jest w ręce, szał włącza się na widok człowieka, Alt wyważa drzwi.
5. Zabij 076: wraca po 60 s przy sarkofagu, a runda nie kończy się w tym czasie.
6. `scpx item 427`: po otwarciu leczy, po 80 s łącznie zmienia gracza w SCP-427-1.
7. Zrestartuj rundę i powtórz punkt 1, żeby sprawdzić czyszczenie stanu.

## Licencja treści

Postacie pochodzą z SCP Wiki i są dostępne na licencji CC BY-SA 3.0. Przy publikacji pluginu podaj autorów (są na stronach artykułów) i zachowaj tę licencję dla treści opartych na SCP:

- https://scp-wiki.wikidot.com/scp-999
- https://scp-wiki.wikidot.com/scp-966
- https://scp-wiki.wikidot.com/scp-076
- https://scp-wiki.wikidot.com/scp-427
