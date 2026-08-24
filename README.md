# A My New Game Super Wordle

A roguelite Wordle run that begins with `A`. Each cleared stage adds one letter,
and each relic rewards a different style of guess: Greens, Yellows, Grays, speed,
vowels, consonants, or duplicates.

## Play

Open the project with Unity `6000.0.58f2` and play `Assets/Scenes/Level5.unity`.
The existing Level5 board is reused for stages 1-5; the original Level6-Level10
scenes provide the larger boards. Keyboard and on-screen input are both supported.

Wrong valid guesses normally cost 2 HP. Clearing a stage opens a three-relic choice,
then advances the answer length. `Reset Word` retries the current stage without
restoring HP, while `Retry Run` starts again from A.

## Content and extension

- Low-length dictionaries: `Assets/Resources/amngsw_answers_*.txt` and
  `amngsw_valid_*.txt`
- Relic data: `Assets/Resources/amngsw_relics.json`
- Pure Wordle rules: `Assets/Scripts/WordEvaluator.cs`
- Run/relic integration: `Assets/Scripts/RunSession.cs`,
  `Assets/Scripts/RelicSystem.cs`, and the existing `Board.cs`

Most new relics only require a JSON definition using an existing condition/effect.
Special mechanics can add one reusable condition or effect to `RelicSystem`.

## Tests

Run EditMode tests through Unity Test Runner, or in batch mode:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.0.58f2\Editor\Unity.exe' `
  -batchmode -projectPath . -runTests -testPlatform EditMode `
  -testResults TestResults.xml
```
