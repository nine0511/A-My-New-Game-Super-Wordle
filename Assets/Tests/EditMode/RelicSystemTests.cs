using NUnit.Framework;

public class RelicSystemTests
{
    [Test]
    public void Process_ReducesFirstGuessDamageWithoutBoardSpecificBranching()
    {
        RunState run = new RunState(15);
        run.AddRelic("the_beginning");
        RelicDefinition relic = CreateRelic(
            "the_beginning",
            "FirstGuess",
            "ReduceDamage",
            2,
            true);
        RelicContext context = RelicContext.ForGuess(
            WordEvaluator.Evaluate("cat", "dog"),
            1,
            new GuessDiscovery(),
            2);

        RelicSystem.Process(
            RelicTrigger.GuessEvaluated,
            context,
            run,
            new[] { relic });

        Assert.That(context.PendingDamage, Is.Zero);
        Assert.That(run.WasRelicTriggeredThisStage(relic.id), Is.True);
    }

    [Test]
    public void Process_TriggersWasteNotFromNewGrayDiscovery()
    {
        RunState run = new RunState(15);
        run.AddRelic("waste_not");
        RelicDefinition relic = CreateRelic(
            "waste_not",
            "NewGrayAtLeast",
            "Heal",
            2,
            true,
            3);
        RelicContext context = RelicContext.ForGuess(
            WordEvaluator.Evaluate("crane", "silly"),
            2,
            new GuessDiscovery { NewGrayCount = 3 },
            2);

        RelicSystem.Process(
            RelicTrigger.GuessEvaluated,
            context,
            run,
            new[] { relic });

        Assert.That(context.PendingHealing, Is.EqualTo(2));
    }

    [Test]
    public void AdvanceStage_ResetsOncePerStageRelicActivation()
    {
        RunState run = new RunState(15);
        run.MarkRelicTriggered("perfect_fit");

        run.AdvanceStage();

        Assert.That(run.Stage, Is.EqualTo(2));
        Assert.That(run.WordLength, Is.EqualTo(2));
        Assert.That(run.WasRelicTriggeredThisStage("perfect_fit"), Is.False);
    }

    private static RelicDefinition CreateRelic(
        string id,
        string condition,
        string effect,
        int magnitude,
        bool oncePerStage,
        int threshold = 1)
    {
        return new RelicDefinition
        {
            id = id,
            displayName = id,
            trigger = RelicTrigger.GuessEvaluated.ToString(),
            condition = condition,
            effect = effect,
            magnitude = magnitude,
            oncePerStage = oncePerStage,
            threshold = threshold,
        };
    }
}
