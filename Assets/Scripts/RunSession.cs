using System;
using System.Collections.Generic;
using System.Linq;

public sealed class GuessDiscovery
{
    public int NewGrayCount;
    public int NewVowelCount;
    public int NewConsonantCount;
}

[Serializable]
public sealed class RunState
{
    private static readonly HashSet<char> Vowels = new HashSet<char> { 'a', 'e', 'i', 'o', 'u' };
    private readonly HashSet<string> triggeredRelicsThisStage = new HashSet<string>();
    private readonly HashSet<char> seenLettersThisStage = new HashSet<char>();
    private readonly List<string> ownedRelicIds = new List<string>();

    public RunState(int maxHp)
    {
        MaxHp = maxHp;
        Hp = maxHp;
        Stage = 1;
        WordLength = 1;
    }

    public int Stage { get; private set; }
    public int WordLength { get; private set; }
    public int MaxHp { get; }
    public int Hp { get; private set; }
    public int GuessCount { get; set; }
    public IReadOnlyList<string> OwnedRelicIds => ownedRelicIds;

    public bool OwnsRelic(string id) => ownedRelicIds.Contains(id);

    public void AddRelic(string id)
    {
        if (!string.IsNullOrEmpty(id) && !ownedRelicIds.Contains(id))
        {
            ownedRelicIds.Add(id);
        }
    }

    public void TakeDamage(int amount)
    {
        Hp = Math.Max(0, Hp - Math.Max(0, amount));
    }

    public void Heal(int amount)
    {
        Hp = Math.Min(MaxHp, Hp + Math.Max(0, amount));
    }

    public bool WasRelicTriggeredThisStage(string relicId)
    {
        return triggeredRelicsThisStage.Contains(relicId);
    }

    public void MarkRelicTriggered(string relicId)
    {
        triggeredRelicsThisStage.Add(relicId);
    }

    public GuessDiscovery RegisterGuess(string guess, GuessResult result)
    {
        GuessDiscovery discovery = new GuessDiscovery();
        HashSet<char> countedVowels = new HashSet<char>();
        HashSet<char> countedConsonants = new HashSet<char>();
        HashSet<char> countedGrays = new HashSet<char>();

        for (int i = 0; i < guess.Length; i++)
        {
            char letter = char.ToLowerInvariant(guess[i]);
            bool isNew = !seenLettersThisStage.Contains(letter);
            if (isNew && Vowels.Contains(letter) && countedVowels.Add(letter))
            {
                discovery.NewVowelCount++;
            }
            else if (isNew && char.IsLetter(letter) && countedConsonants.Add(letter))
            {
                discovery.NewConsonantCount++;
            }

            if (isNew && result.Marks[i] == LetterMark.Gray && countedGrays.Add(letter))
            {
                discovery.NewGrayCount++;
            }
        }

        foreach (char letter in guess.ToLowerInvariant().Where(char.IsLetter))
        {
            seenLettersThisStage.Add(letter);
        }

        return discovery;
    }

    public void AdvanceStage()
    {
        Stage++;
        WordLength++;
        GuessCount = 0;
        triggeredRelicsThisStage.Clear();
        seenLettersThisStage.Clear();
    }

    public void RetryPuzzle()
    {
        GuessCount = 0;
        seenLettersThisStage.Clear();
    }
}

public static class RunSession
{
    private const int InitialHp = 15;

    public static RunState Current { get; private set; }

    public static void EnsureStarted()
    {
        if (Current == null)
        {
            StartNewRun();
        }
    }

    public static void StartNewRun()
    {
        Current = new RunState(InitialHp);
        foreach (RelicDefinition relic in RelicCatalog.All.Where(relic => relic.starter))
        {
            Current.AddRelic(relic.id);
        }
    }
}
