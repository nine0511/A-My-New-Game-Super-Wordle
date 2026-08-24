using System;
using System.Collections.Generic;
using System.Linq;

public enum LetterMark
{
    Gray,
    Yellow,
    Green,
}

public sealed class GuessResult
{
    public GuessResult(string guess, string answer, LetterMark[] marks)
    {
        Guess = guess;
        Answer = answer;
        Marks = marks;
    }

    public string Guess { get; }
    public string Answer { get; }
    public LetterMark[] Marks { get; }
    public bool IsCorrect => Marks.All(mark => mark == LetterMark.Green);
    public int GreenCount => Marks.Count(mark => mark == LetterMark.Green);
    public int YellowCount => Marks.Count(mark => mark == LetterMark.Yellow);
    public int GrayCount => Marks.Count(mark => mark == LetterMark.Gray);
    public int DuplicateCount => Guess.Length - new HashSet<char>(Guess).Count;
}

/// <summary>
/// Pure Wordle evaluation. It deliberately knows nothing about UI, HP, stages, or relics.
/// Greens consume answer positions first; yellows can only consume the remaining positions.
/// </summary>
public static class WordEvaluator
{
    public static GuessResult Evaluate(string guess, string answer)
    {
        if (guess == null)
        {
            throw new ArgumentNullException(nameof(guess));
        }

        if (answer == null)
        {
            throw new ArgumentNullException(nameof(answer));
        }

        guess = guess.Trim().ToLowerInvariant();
        answer = answer.Trim().ToLowerInvariant();

        if (guess.Length == 0 || guess.Length != answer.Length)
        {
            throw new ArgumentException("Guess and answer must be non-empty and have equal lengths.");
        }

        LetterMark[] marks = Enumerable.Repeat(LetterMark.Gray, guess.Length).ToArray();
        bool[] consumedAnswerPositions = new bool[answer.Length];

        for (int i = 0; i < guess.Length; i++)
        {
            if (guess[i] != answer[i])
            {
                continue;
            }

            marks[i] = LetterMark.Green;
            consumedAnswerPositions[i] = true;
        }

        for (int guessIndex = 0; guessIndex < guess.Length; guessIndex++)
        {
            if (marks[guessIndex] == LetterMark.Green)
            {
                continue;
            }

            for (int answerIndex = 0; answerIndex < answer.Length; answerIndex++)
            {
                if (consumedAnswerPositions[answerIndex] || guess[guessIndex] != answer[answerIndex])
                {
                    continue;
                }

                marks[guessIndex] = LetterMark.Yellow;
                consumedAnswerPositions[answerIndex] = true;
                break;
            }
        }

        return new GuessResult(guess, answer, marks);
    }
}
