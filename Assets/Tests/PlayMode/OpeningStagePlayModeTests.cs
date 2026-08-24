using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class OpeningStagePlayModeTests
{
    [UnityTest]
    public IEnumerator Level5Scene_StartsAtA_AndOpensRelicRewardAfterClear()
    {
        RunSession.StartNewRun();
        SceneManager.LoadScene("Level5");
        yield return null;
        yield return null;

        Board board = Object.FindFirstObjectByType<Board>();
        Assert.That(board, Is.Not.Null);
        Assert.That(board.wordLength, Is.EqualTo(1));

        Row[] rows = board.GetComponentsInChildren<Row>();
        Assert.That(rows, Is.Not.Empty);
        foreach (Row row in rows)
        {
            int activeTiles = 0;
            foreach (Tile tile in row.tiles)
            {
                if (tile.gameObject.activeSelf)
                {
                    activeTiles++;
                }
            }

            Assert.That(activeTiles, Is.EqualTo(1));
        }

        board.TypeLetter("A");
        board.SubmitWord();
        yield return null;

        Assert.That(RunSession.Current.GuessCount, Is.EqualTo(1));
        Assert.That(board.enabled, Is.False);

        yield return new WaitForSecondsRealtime(1.1f);

        Assert.That(board.itemSelectionPanel, Is.Not.Null);
        Assert.That(board.itemSelectionPanel.activeSelf, Is.True);
        Assert.That(board.itemButtons.Length, Is.GreaterThanOrEqualTo(3));
    }
}
