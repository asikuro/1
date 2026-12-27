using System.ComponentModel;

namespace ScpExpansion;

public sealed class Config
{
    [Description("Czy pokazywać graczom-SCP stały HUD z cooldownami (co sekundę nadpisuje inne hinty).")]
    public bool ShowHud { get; set; } = true;

    public Scp966Config Scp966 { get; set; } = new();

    public Scp999Config Scp999 { get; set; } = new();

    public Scp076Config Scp076 { get; set; } = new();

    public Scp427Config Scp427 { get; set; } = new();
}

public sealed class Scp966Config
{
    [Description("Szansa w % na zastąpienie jednego z SCP na starcie rundy.")]
    public int SpawnChance { get; set; } = 25;

    public int MinPlayers { get; set; } = 10;

    public float MaxHealth { get; set; } = 600f;

    [Description("Z jakiej odległości (m) człowiek widzi 966 bez gogli SCP-1344.")]
    public float RevealDistance { get; set; } = 2.5f;

    [Description("Ile sekund 966 pozostaje widoczny po otrzymaniu obrażeń / po ataku.")]
    public float RevealOnHurt { get; set; } = 3f;

    public float RevealOnAttack { get; set; } = 1.5f;

    [Description("Fala bezsenności: zasięg (m), cooldown (s), ile zmęczenia (0-100) dodaje. Ciężki pancerz zmniejsza ją o połowę.")]
    public float WaveRange { get; set; } = 12f;

    public float WaveCooldown { get; set; } = 25f;

    public float WaveFatigue { get; set; } = 35f;

    [Description("Obrażenia ciosu przy zerowym i maksymalnym zmęczeniu ofiary.")]
    public float MinDamage { get; set; } = 15f;

    public float MaxDamage { get; set; } = 50f;

    [Description("Spadek zmęczenia na sekundę.")]
    public float FatigueDecay { get; set; } = 0.6f;
}

public sealed class Scp999Config
{
    [Description("Szansa w % na zastąpienie jednej Klasy D na starcie rundy.")]
    public int SpawnChance { get; set; } = 25;

    public int MinPlayers { get; set; } = 8;

    public float MaxHealth { get; set; } = 700f;

    [Description("Skala modelu gracza ukrytego w galarecie.")]
    public float ModelScale { get; set; } = 0.45f;

    public float AuraRange { get; set; } = 2.5f;

    public float AuraHealPerSecond { get; set; } = 2f;

    public float HugRange { get; set; } = 3f;

    public float HugCooldown { get; set; } = 25f;

    public float HugHeal { get; set; } = 40f;

    public float HugShield { get; set; } = 30f;

    [Description("Jaką część obrażeń (0-1) przejmuje za ludzi w promieniu ShieldRange.")]
    public float DamageShare { get; set; } = 0.35f;

    public float ShieldRange { get; set; } = 4f;

    public float CandyHeal { get; set; } = 150f;

    [Description("Regeneracja na sekundę po 10 s bez obrażeń.")]
    public float Regeneration { get; set; } = 5f;
}

public sealed class Scp076Config
{
    [Description("Szansa w % na zastąpienie jednego z SCP na starcie rundy.")]
    public int SpawnChance { get; set; } = 15;

    public int MinPlayers { get; set; } = 15;

    public float MaxHealth { get; set; } = 1400f;

    public float BladeDamage { get; set; } = 45f;

    public float RageDamage { get; set; } = 70f;

    [Description("Premia do szybkości w %.")]
    public byte BaseSpeedBoost { get; set; } = 10;

    public byte RageSpeedBoost { get; set; } = 30;

    [Description("Redukcja obrażeń w szale (1 = 0,5%).")]
    public byte RageDamageReduction { get; set; } = 40;

    [Description("Szał włącza się sam, gdy widzi człowieka w tym zasięgu (m).")]
    public float RageTriggerRange { get; set; } = 10f;

    public float RageDuration { get; set; } = 12f;

    public float RageCooldown { get; set; } = 35f;

    public float BreachCooldown { get; set; } = 20f;

    [Description("Ile razy odradza się w sarkofagu, po ilu sekundach i z jaką częścią zdrowia.")]
    public int Revives { get; set; } = 1;

    public float ReviveDelay { get; set; } = 60f;

    public float ReviveHealth { get; set; } = 0.6f;
}

public sealed class Scp427Config
{
    [Description("Ile medalionów pojawia się w losowych szafkach LCZ/HCZ.")]
    public int Amount { get; set; } = 1;

    public float HealPerSecond { get; set; } = 4f;

    [Description("Progi łącznej ekspozycji w sekundach: odporność, wzmocnienie, ostrzeżenie, mutacja.")]
    public float ResistanceAt { get; set; } = 25f;

    public float StrengthAt { get; set; } = 45f;

    public float WarningAt { get; set; } = 60f;

    public float MutationAt { get; set; } = 80f;

    public float FleshHealth { get; set; } = 800f;

    public float FleshDamage { get; set; } = 40f;
}
