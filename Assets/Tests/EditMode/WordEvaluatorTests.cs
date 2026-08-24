using System;
using NUnit.Framework;

public class WordEvaluatorTests
{
    [Test]
    public void Evaluate_AllowsEachAnswerLetterToBeConsumedOnlyOnce()
    {
        GuessResult result = WordEvaluator.Evaluate("allee", "apple");

        Assert.That(result.Marks, Is.EqualTo(new[]
        {
            LetterMark.Green,
            LetterMark.Yellow,
            LetterMark.Gray,
            LetterMark.Gray,
            LetterMark.Green,
        }));
    }

    [Test]
    public void Evaluate_HandlesRepeatedLettersInHelloAndLevel()
    {
        GuessResult result = WordEvaluator.Evaluate("hello", "level");

        Assert.That(result.Marks, Is.EqualTo(new[]
        {
            LetterMark.Gray,
            LetterMark.Green,
            LetterMark.Yellow,
            LetterMark.Yellow,
            LetterMark.Gray,
        }));
    }

    [Test]
    public void Evaluate_HandlesRepeatedGreensInSpeed()
    {
        GuessResult result = WordEvaluator.Evaluate("speed", "creep");

        Assert.That(result.Marks, Is.EqualTo(new[]
        {
            LetterMark.Gray,
            LetterMark.Yellow,
            LetterMark.Green,
            LetterMark.Green,
            LetterMark.Gray,
        }));
    }

    [Test]
    public void Evaluate_DoesNotAwardExtraYellowForApple()
    {
        GuessResult result = WordEvaluator.Evaluate("apple", "ample");

        Assert.That(result.Marks, Is.EqualTo(new[]
        {
            LetterMark.Green,
            LetterMark.Gray,
            LetterMark.Green,
            LetterMark.Green,
            LetterMark.Green,
        }));
    }

    [Test]
    public void Evaluate_MarksAnExactAnswerAsCorrect()
    {
        GuessResult result = WordEvaluator.Evaluate("a", "A");

        Assert.That(result.IsCorrect, Is.True);
        Assert.That(result.GreenCount, Is.EqualTo(1));
    }

    [Test]
    public void Evaluate_RejectsDifferentLengths()
    {
        Assert.Throws<ArgumentException>(() => WordEvaluator.Evaluate("apple", "levelled"));
    }
}
