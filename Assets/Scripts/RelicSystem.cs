using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum RelicTrigger
{
    GuessEvaluated,
    StageCleared,
}

[Serializable]
public sealed class RelicDefinition
{
    public string id;
    public string displayName;
    public string description;
    public bool starter;
    public string trigger;
    public string condition;
    public int threshold;
    public string effect;
    public int magnitude;
    public bool oncePerStage;
}

[Serializable]
public sealed class RelicDefinitionCollection
{
    public RelicDefinition[] relics;
}

public sealed class RelicContext
{
    private RelicContext()
    {
    }

    public GuessResult Result { get; private set; }
    public int GuessNumber { get; private set; }
    public int NewGrayCount { get; private set; }
    public int NewVowelCount { get; private set; }
    public int NewConsonantCount { get; private set; }
    public int PendingDamage { get; set; }
    public int PendingHealing { get; set; }

    public static RelicContext ForGuess(
        GuessResult result,
        int guessNumber,
        GuessDiscovery discovery,
        int pendingDamage)
    {
        return new RelicContext
        {
            Result = result,
            GuessNumber = guessNumber,
            NewGrayCount = discovery.NewGrayCount,
            NewVowelCount = discovery.NewVowelCount,
            NewConsonantCount = discovery.NewConsonantCount,
            PendingDamage = pendingDamage,
        };
    }

    public static RelicContext ForStageClear(int guessNumber)
    {
        return new RelicContext { GuessNumber = guessNumber };
    }
}

public static class RelicCatalog
{
    private static IReadOnlyList<RelicDefinition> all;

    public static IReadOnlyList<RelicDefinition> All
    {
        get
        {
            if (all == null)
            {
                TextAsset asset = Resources.Load<TextAsset>("amngsw_relics");
                if (asset == null)
                {
                    Debug.LogError("Missing Resources/amngsw_relics.json");
                    all = Array.Empty<RelicDefinition>();
                }
                else
                {
                    RelicDefinitionCollection collection =
                        JsonUtility.FromJson<RelicDefinitionCollection>(asset.text);
                    all = collection?.relics ?? Array.Empty<RelicDefinition>();
                }
            }

            return all;
        }
    }

    public static RelicDefinition Find(string id)
    {
        return All.FirstOrDefault(relic => relic.id == id);
    }
}

/// <summary>
/// Generic condition/effect runner. Ordinary relics are added in JSON without
/// editing Board or adding hasRelic branches to the game loop.
/// </summary>
public static class RelicSystem
{
    public static List<string> Process(
        RelicTrigger trigger,
        RelicContext context,
        RunState run,
        IEnumerable<RelicDefinition> definitions)
    {
        List<string> activations = new List<string>();

        foreach (RelicDefinition relic in definitions)
        {
            if (!run.OwnsRelic(relic.id) || !MatchesTrigger(relic, trigger))
            {
                continue;
            }

            if (relic.oncePerStage && run.WasRelicTriggeredThisStage(relic.id))
            {
                continue;
            }

            if (!MatchesCondition(relic, context))
            {
                continue;
            }

            ApplyEffect(relic, context);
            if (relic.oncePerStage)
            {
                run.MarkRelicTriggered(relic.id);
            }

            activations.Add($"[{relic.displayName}]");
        }

        return activations;
    }

    private static bool MatchesTrigger(RelicDefinition relic, RelicTrigger trigger)
    {
        return string.Equals(relic.trigger, trigger.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool MatchesCondition(RelicDefinition relic, RelicContext context)
    {
        int threshold = Math.Max(1, relic.threshold);
        return relic.condition switch
        {
            "FirstGuess" => context.GuessNumber == 1 && context.Result != null && !context.Result.IsCorrect,
            "GreenAtLeast" => context.Result != null && context.Result.GreenCount >= threshold,
            "YellowAtLeastNoGreen" => context.Result != null &&
                                      context.Result.YellowCount >= threshold &&
                                      context.Result.GreenCount == 0,
            "NewGrayAtLeast" => context.NewGrayCount >= threshold,
            "GuessAtMost" => context.GuessNumber <= threshold,
            "IncorrectGuess" => context.Result != null && !context.Result.IsCorrect,
            "NewVowelAtLeast" => context.NewVowelCount >= threshold,
            "NewConsonantAtLeast" => context.NewConsonantCount >= threshold,
            "DuplicateAtLeast" => context.Result != null && context.Result.DuplicateCount >= threshold,
            "ExactGreen" => context.Result != null && context.Result.GreenCount == threshold,
            _ => false,
        };
    }

    private static void ApplyEffect(RelicDefinition relic, RelicContext context)
    {
        int magnitude = Math.Max(0, relic.magnitude);
        switch (relic.effect)
        {
            case "Heal":
                context.PendingHealing += magnitude;
                break;
            case "ReduceDamage":
                context.PendingDamage = Math.Max(0, context.PendingDamage - magnitude);
                break;
            default:
                Debug.LogWarning($"Unknown relic effect '{relic.effect}' on {relic.id}.");
                break;
        }
    }
}
