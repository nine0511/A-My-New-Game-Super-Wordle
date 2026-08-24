using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-1)]
public class Board : MonoBehaviour
{
    private const int BaseGuessDamage = 2;
    private const int MaxSupportedWordLength = 10;

    [Header("Level Settings")]
    public int wordLength = 5;
    public string firstLevelSceneName;
    public string nextLevelSceneName;

    [Header("Legacy Debug Settings")]
    [SerializeField, HideInInspector]
    private int startingConsecutiveWins;

    [Header("Tiles")]
    public Tile.State emptyState;
    public Tile.State occupiedState;
    public Tile.State correctState;
    public Tile.State wrongSpotState;
    public Tile.State incorrectState;

    [Header("UI")]
    public GameObject tryAgainButton;
    public GameObject newWordButton;
    public GameObject invalidWordText;
    public TextMeshProUGUI incorrectLettersText;
    public GameObject itemSelectionPanel;
    public Button[] itemButtons;

    [Header("Keyboard")]
    public Key[] keys;

    private static readonly KeyCode[] SupportedKeys =
    {
        KeyCode.A, KeyCode.B, KeyCode.C, KeyCode.D, KeyCode.E, KeyCode.F,
        KeyCode.G, KeyCode.H, KeyCode.I, KeyCode.J, KeyCode.K, KeyCode.L,
        KeyCode.M, KeyCode.N, KeyCode.O, KeyCode.P, KeyCode.Q, KeyCode.R,
        KeyCode.S, KeyCode.T, KeyCode.U, KeyCode.V, KeyCode.W, KeyCode.X,
        KeyCode.Y, KeyCode.Z,
    };

    private static readonly string[] Separators = { "\r\n", "\r", "\n" };

    private readonly Dictionary<char, Image> keyboardKeys = new Dictionary<char, Image>();
    private Row[] rows;
    private int rowIndex;
    private int columnIndex;
    private HashSet<string> validWords;
    private string[] solutions;
    private string answer;
    private bool isVictorious;
    private bool isGameOver;
    private int currentRowLimit;
    private TextMeshProUGUI runHudText;

    private RunState Run => RunSession.Current;

    private void Awake()
    {
        // The old template stores one board per scene. The run state now decides the
        // active length, while those scene/prefab assets continue to provide the UI.
        RunSession.EnsureStarted();
        wordLength = Run.WordLength;
        rows = GetComponentsInChildren<Row>(true);
    }

    private void Start()
    {
        // Key and Row cache their child components in Awake. Building this lookup
        // in Start keeps the template's execution order deterministic.
        foreach (Key key in keys)
        {
            if (key == null)
            {
                continue;
            }

            char letter = key.GetLetter();
            keyboardKeys[letter] = key.Background;
        }

        EnsureRuntimeUi();
        SetRoundButtons(false);

        if (itemSelectionPanel != null)
        {
            itemSelectionPanel.SetActive(false);
        }

        currentRowLimit = rows.Length;
        ApplyWordLengthToBoard();
        LoadData();
        StartRound();
    }

    private void StartRound()
    {
        ClearBoard();
        SetRandomWord();
        isVictorious = false;
        isGameOver = false;
        enabled = true;

        if (invalidWordText != null)
        {
            invalidWordText.SetActive(false);
        }

        UpdateHud();
        UpdateStatus(wordLength == 1
            ? "Type A and press Enter. Every run begins with one letter."
            : "Find the word. Wrong guesses cost HP, so build around your relics.");
    }

    private void LoadData()
    {
        TextAsset answerFile = Resources.Load<TextAsset>($"amngsw_answers_{wordLength}");
        TextAsset guessFile = Resources.Load<TextAsset>($"amngsw_valid_{wordLength}");

        // Reuse the template's official dictionaries for its original 5-10 letter scenes.
        if (answerFile == null)
        {
            answerFile = Resources.Load<TextAsset>($"official_wordle_common_{wordLength}");
        }

        if (guessFile == null)
        {
            guessFile = Resources.Load<TextAsset>($"official_wordle_all_{wordLength}");
        }

        if (answerFile == null || guessFile == null)
        {
            Debug.LogError($"No dictionaries were found for {wordLength}-letter words.");
            solutions = new[] { new string('a', wordLength) };
            validWords = new HashSet<string>(solutions);
            return;
        }

        solutions = ParseWords(answerFile.text).ToArray();
        validWords = new HashSet<string>(ParseWords(guessFile.text));
        validWords.UnionWith(solutions);

        if (solutions.Length == 0)
        {
            Debug.LogError($"The {wordLength}-letter answer dictionary is empty.");
            solutions = new[] { new string('a', wordLength) };
            validWords.UnionWith(solutions);
        }
    }

    private IEnumerable<string> ParseWords(string text)
    {
        return text
            .Split(Separators, System.StringSplitOptions.RemoveEmptyEntries)
            .Select(value => value.Trim().ToLowerInvariant())
            .Where(value => value.Length == wordLength && value.All(char.IsLetter));
    }

    private void SetRandomWord()
    {
        answer = wordLength == 1
            ? "a"
            : solutions[Random.Range(0, solutions.Length)];
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return))
        {
            SubmitWord();
        }
        else if (Input.GetKeyDown(KeyCode.Backspace))
        {
            EraseLetter();
        }
        else
        {
            foreach (KeyCode keyCode in SupportedKeys)
            {
                if (!Input.GetKeyDown(keyCode))
                {
                    continue;
                }

                TypeLetter(keyCode.ToString());
                break;
            }
        }
    }

    public void TypeLetter(string letter)
    {
        if (!enabled || string.IsNullOrEmpty(letter) || columnIndex >= wordLength)
        {
            return;
        }

        Row currentRow = rows[rowIndex];
        currentRow.tiles[columnIndex].SetLetter(char.ToLowerInvariant(letter[0]));
        currentRow.tiles[columnIndex].SetState(occupiedState);
        columnIndex++;
    }

    public void EraseLetter()
    {
        if (!enabled || columnIndex <= 0)
        {
            return;
        }

        columnIndex--;
        Row currentRow = rows[rowIndex];
        currentRow.tiles[columnIndex].SetLetter('\0');
        currentRow.tiles[columnIndex].SetState(emptyState);

        if (invalidWordText != null)
        {
            invalidWordText.SetActive(false);
        }
    }

    public void SubmitWord()
    {
        if (!enabled || columnIndex != wordLength)
        {
            return;
        }

        SubmitRow(rows[rowIndex]);
    }

    private void SubmitRow(Row row)
    {
        string submittedWord = string.Concat(row.tiles.Take(wordLength).Select(tile => tile.letter));
        if (!validWords.Contains(submittedWord))
        {
            if (invalidWordText != null)
            {
                invalidWordText.SetActive(true);
            }

            UpdateStatus($"{submittedWord.ToUpperInvariant()} is not in this stage's dictionary.");
            return;
        }

        if (invalidWordText != null)
        {
            invalidWordText.SetActive(false);
        }

        GuessResult result = WordEvaluator.Evaluate(submittedWord, answer);
        ApplyResult(row, result);

        Run.GuessCount++;
        GuessDiscovery discovery = Run.RegisterGuess(submittedWord, result);
        RelicContext guessContext = RelicContext.ForGuess(
            result,
            Run.GuessCount,
            discovery,
            result.IsCorrect ? 0 : BaseGuessDamage);

        List<string> activations = RelicSystem.Process(
            RelicTrigger.GuessEvaluated,
            guessContext,
            Run,
            RelicCatalog.All);

        if (guessContext.PendingDamage > 0)
        {
            Run.TakeDamage(guessContext.PendingDamage);
        }

        if (guessContext.PendingHealing > 0)
        {
            Run.Heal(guessContext.PendingHealing);
        }

        UpdateHud();

        if (result.IsCorrect)
        {
            CompleteStage(activations);
            return;
        }

        if (Run.Hp <= 0)
        {
            EndRun();
            return;
        }

        rowIndex++;
        columnIndex = 0;

        if (rowIndex >= currentRowLimit)
        {
            enabled = false;
            SetRoundButtons(true);
            UpdateStatus($"Out of guesses. The answer was {answer.ToUpperInvariant()}. " +
                         "Reset Word keeps this run and its current HP.");
            return;
        }

        string activationText = activations.Count > 0 ? $"  {string.Join("  ", activations)}" : string.Empty;
        UpdateStatus($"-{guessContext.PendingDamage} HP.{activationText}");
    }

    private void ApplyResult(Row row, GuessResult result)
    {
        for (int i = 0; i < wordLength; i++)
        {
            Tile.State state = result.Marks[i] switch
            {
                LetterMark.Green => correctState,
                LetterMark.Yellow => wrongSpotState,
                _ => incorrectState,
            };

            Tile tile = row.tiles[i];
            tile.SetState(state);
            UpdateKeyboardColor(tile.letter, state);
        }
    }

    private void CompleteStage(List<string> guessActivations)
    {
        isVictorious = true;
        enabled = false;

        RelicContext clearContext = RelicContext.ForStageClear(Run.GuessCount);
        List<string> clearActivations = RelicSystem.Process(
            RelicTrigger.StageCleared,
            clearContext,
            Run,
            RelicCatalog.All);

        if (clearContext.PendingHealing > 0)
        {
            Run.Heal(clearContext.PendingHealing);
        }

        guessActivations.AddRange(clearActivations);
        UpdateHud();

        if (Run.WordLength >= MaxSupportedWordLength)
        {
            StartCoroutine(ShowRunComplete());
            return;
        }

        string relicText = guessActivations.Count > 0
            ? $"\n{string.Join("  ", guessActivations)}"
            : string.Empty;
        UpdateStatus($"Stage clear in {Run.GuessCount} guess(es)!{relicText}");
        StartCoroutine(ShowRewardsAfterDelay());
    }

    private IEnumerator ShowRewardsAfterDelay()
    {
        if (Run.Stage == 1)
        {
            UpdateStatus("A  →  A WORD  →  A My New Game Super Wordle");
        }

        yield return new WaitForSeconds(1f);
        ShowRelicSelection();
    }

    private void ShowRelicSelection()
    {
        EnsureRewardUi();
        List<RelicDefinition> choices = RelicCatalog.All
            .Where(relic => !relic.starter && !Run.OwnsRelic(relic.id))
            .OrderBy(_ => Random.value)
            .Take(itemButtons.Length)
            .ToList();

        itemSelectionPanel.SetActive(true);
        UpdateStatus("Choose one relic. Your build changes which guesses are valuable.");

        for (int i = 0; i < itemButtons.Length; i++)
        {
            Button button = itemButtons[i];
            if (button == null)
            {
                continue;
            }

            if (i >= choices.Count)
            {
                button.gameObject.SetActive(false);
                continue;
            }

            RelicDefinition choice = choices[i];
            button.gameObject.SetActive(true);
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.text = $"<b>{choice.displayName}</b>\n<size=65%>{choice.description}</size>";
            label.enableAutoSizing = true;
            label.fontSizeMin = 11;
            label.fontSizeMax = 24;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => OnRelicSelected(choice));
        }
    }

    private void OnRelicSelected(RelicDefinition relic)
    {
        Run.AddRelic(relic.id);
        itemSelectionPanel.SetActive(false);
        UpdateStatus($"Acquired {relic.displayName}. Preparing the next stage...");
        StartCoroutine(LoadNextStage());
    }

    private IEnumerator LoadNextStage()
    {
        yield return new WaitForSeconds(0.75f);
        Run.AdvanceStage();
        int sceneLength = Mathf.Clamp(Run.WordLength, 5, MaxSupportedWordLength);
        SceneManager.LoadScene($"Level{sceneLength}");
    }

    private IEnumerator ShowRunComplete()
    {
        UpdateStatus("RUN COMPLETE! You grew A into a 10-letter Wordle build.");
        yield return new WaitForSeconds(1f);
        isVictorious = false;
        isGameOver = true;
        SetRoundButtons(true, false);
        SetButtonLabel(tryAgainButton, "New Run");
    }

    private void EndRun()
    {
        isGameOver = true;
        enabled = false;
        SetRoundButtons(true, false);
        SetButtonLabel(tryAgainButton, "Retry Run");
        UpdateStatus($"GAME OVER — the answer was {answer.ToUpperInvariant()}. Start again from A.");
    }

    public void NewGame()
    {
        if (isGameOver)
        {
            TryAgain();
            return;
        }

        Run.RetryPuzzle();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void TryAgain()
    {
        RunSession.StartNewRun();
        SceneManager.LoadScene("Level5");
    }

    private void UpdateKeyboardColor(char letter, Tile.State state)
    {
        if (!keyboardKeys.TryGetValue(letter, out Image keyImage))
        {
            return;
        }

        if (keyImage.color == correctState.fillColor)
        {
            return;
        }

        if (keyImage.color == wrongSpotState.fillColor && state == incorrectState)
        {
            return;
        }

        keyImage.color = state.fillColor;
    }

    private void ApplyWordLengthToBoard()
    {
        foreach (Row row in rows)
        {
            for (int i = 0; i < row.tiles.Length; i++)
            {
                row.tiles[i].gameObject.SetActive(i < wordLength);
            }
        }
    }

    private void ClearBoard()
    {
        foreach (Row row in rows)
        {
            row.gameObject.SetActive(true);
            foreach (Tile tile in row.tiles)
            {
                tile.SetLetter('\0');
                tile.SetState(emptyState);
            }
        }

        rowIndex = 0;
        columnIndex = 0;
    }

    private void UpdateHud()
    {
        if (runHudText == null)
        {
            return;
        }

        string relics = string.Join(", ", Run.OwnedRelicIds
            .Select(RelicCatalog.Find)
            .Where(relic => relic != null)
            .Select(relic => relic.displayName));

        string unit = wordLength == 1 ? "Letter" : "Letters";
        runHudText.text = $"<b>A My New Game Super Wordle</b>\n" +
                          $"Stage {Run.Stage}  •  {wordLength} {unit}  •  HP {Run.Hp}/{Run.MaxHp}\n" +
                          $"<size=70%>Relics: {relics}</size>";
    }

    private void UpdateStatus(string message)
    {
        if (incorrectLettersText == null)
        {
            return;
        }

        incorrectLettersText.enableAutoSizing = true;
        incorrectLettersText.fontSizeMin = 12;
        incorrectLettersText.fontSizeMax = 24;
        incorrectLettersText.text = message;

        RectTransform rect = incorrectLettersText.rectTransform;
        rect.sizeDelta = new Vector2(520f, 70f);
        rect.anchoredPosition = new Vector2(0f, -165f);
    }

    private void EnsureRuntimeUi()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            return;
        }

        GameObject hud = new GameObject("AMNGSW Run HUD", typeof(RectTransform), typeof(CanvasRenderer));
        hud.transform.SetParent(canvas.transform, false);
        runHudText = hud.AddComponent<TextMeshProUGUI>();
        if (incorrectLettersText != null)
        {
            runHudText.font = incorrectLettersText.font;
        }

        runHudText.color = Color.white;
        runHudText.alignment = TextAlignmentOptions.Center;
        runHudText.fontSize = 25f;
        runHudText.raycastTarget = false;

        RectTransform rect = runHudText.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -16f);
        rect.sizeDelta = new Vector2(0f, 105f);
        hud.transform.SetAsLastSibling();
    }

    private void EnsureRewardUi()
    {
        if (itemSelectionPanel != null && itemButtons != null && itemButtons.Length >= 3)
        {
            return;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        itemSelectionPanel = new GameObject(
            "Relic Selection Panel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(VerticalLayoutGroup));
        itemSelectionPanel.transform.SetParent(canvas.transform, false);

        Image background = itemSelectionPanel.GetComponent<Image>();
        background.color = new Color(0.04f, 0.05f, 0.08f, 0.98f);

        RectTransform panelRect = itemSelectionPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(680f, 380f);

        VerticalLayoutGroup layout = itemSelectionPanel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(40, 40, 35, 35);
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = true;

        itemButtons = new Button[3];
        for (int i = 0; i < itemButtons.Length; i++)
        {
            GameObject buttonObject = new GameObject(
                $"Relic Choice {i + 1}",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            buttonObject.transform.SetParent(itemSelectionPanel.transform, false);
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.18f, 0.2f, 0.25f, 1f);
            itemButtons[i] = buttonObject.GetComponent<Button>();

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
            labelObject.transform.SetParent(buttonObject.transform, false);
            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            if (incorrectLettersText != null)
            {
                label.font = incorrectLettersText.font;
            }

            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(12f, 8f);
            labelRect.offsetMax = new Vector2(-12f, -8f);
        }

        itemSelectionPanel.transform.SetAsLastSibling();
    }

    private void SetRoundButtons(bool showTryAgain, bool showNewWord = true)
    {
        if (tryAgainButton != null)
        {
            tryAgainButton.SetActive(showTryAgain);
        }

        if (newWordButton != null)
        {
            newWordButton.SetActive(showTryAgain && showNewWord);
        }
    }

    private static void SetButtonLabel(GameObject buttonObject, string label)
    {
        if (buttonObject == null)
        {
            return;
        }

        TextMeshProUGUI text = buttonObject.GetComponentInChildren<TextMeshProUGUI>();
        if (text != null)
        {
            text.text = label;
        }
    }

    private void OnDisable()
    {
        if (!isVictorious && !isGameOver && gameObject.activeInHierarchy)
        {
            SetRoundButtons(true);
        }
    }
}
