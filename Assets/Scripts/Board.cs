using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1)]
public class Board : MonoBehaviour
{
    [Header("Level Settings")]
    public int wordLength = 5;
    public string firstLevelSceneName;
    public string nextLevelSceneName;

    [Header("Debug Settings")]
    [SerializeField]
    [Tooltip("デバッグ用: このシーン開始時の連続正解数を設定します。")]
    private int startingConsecutiveWins = 0;

    private static int consecutiveWins = 0;
    private static bool effectRevealFirstLetter = false;

    private Row[] rows;
    private int rowIndex;
    private int columnIndex;
    private string[] solutions;
    private string[] validWords;
    private string word;
    private bool isVictorious;
    private int currentRowLimit;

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
    public Key[] keys; // Inspectorから全キーを登録するための配列
    private Dictionary<char, Image> keyboardKeys; // 文字とキーのImageを紐付けて管理

    private class Item
    {
        public string name;
        public string description;
    }

    private List<Item> allItems = new List<Item>();
    private static readonly KeyCode[] SUPPORTED_KEYS = new KeyCode[] {
        KeyCode.A, KeyCode.B, KeyCode.C, KeyCode.D, KeyCode.E, KeyCode.F,
        KeyCode.G, KeyCode.H, KeyCode.I, KeyCode.J, KeyCode.K, KeyCode.L,
        KeyCode.M, KeyCode.N, KeyCode.O, KeyCode.P, KeyCode.Q, KeyCode.R,
        KeyCode.S, KeyCode.T, KeyCode.U, KeyCode.V, KeyCode.W, KeyCode.X,
        KeyCode.Y, KeyCode.Z,
    };
    private static readonly string[] SEPARATOR = new string[] { "\r\n", "\r", "\n" };
    private HashSet<char> incorectLetters = new HashSet<char>();

    private void Awake()
    {
        consecutiveWins = startingConsecutiveWins;
        rows = GetComponentsInChildren<Row>();
        InitializeItems();

        // キーボードの情報を初期化
        keyboardKeys = new Dictionary<char, Image>();
        foreach (Key key in keys)
        {
            keyboardKeys.Add(key.GetLetter(), key.Background);
        }
    }

    private void Start()
    {
        if (itemSelectionPanel != null) {
            itemSelectionPanel.SetActive(false);
        }
        
        int rowReduction = consecutiveWins;
        currentRowLimit = rows.Length - rowReduction;
        currentRowLimit = Mathf.Max(1, currentRowLimit);

        UpdateBoardVisibility();
        LoadData();
        StartRound();
    }
    
    private void InitializeItems()
    {
        allItems = new List<Item>
        {
            new Item { name = "Extra Row", description = "Get one extra row for the next level." },
            new Item { name = "Hint Card", description = "Reveals the first letter of the next word." },
            new Item { name = "Retry Token", description = "Allows you to retry once after failing." },
            new Item { name = "Score Doubler", description = "Doubles your score for the next level." },
            new Item { name = "Shorter Word", description = "The next word will be one letter shorter." }
        };
    }

    private void StartRound()
    {
        ClearBoard();
        SetRandomWord();
        isVictorious = false;
        
        ApplyItemEffects();

        enabled = true;
    }
    
    private void ApplyItemEffects()
    {
        if (effectRevealFirstLetter)
        {
            rows[0].tiles[0].SetLetter(word[0]);
            rows[0].tiles[0].SetState(occupiedState);
            columnIndex = 1;
            effectRevealFirstLetter = false;
        }
    }

    private void LoadData()
    {
        TextAsset textFile = Resources.Load($"official_wordle_common_{wordLength}") as TextAsset;
        solutions = textFile.text.Split(SEPARATOR, System.StringSplitOptions.None);

        textFile = Resources.Load($"official_wordle_all_{wordLength}") as TextAsset;
        validWords = textFile.text.Split(SEPARATOR, System.StringSplitOptions.None);
    }
    
    public void NewGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void TryAgain()
    {
        consecutiveWins = 0;
        SceneManager.LoadScene(firstLevelSceneName);
    }

    private void SetRandomWord()
    {
        word = solutions[Random.Range(0, solutions.Length)].ToLower().Trim();
    }

    private void Update()
    {
        // 物理キーボードからの入力を処理
        if (Input.GetKeyDown(KeyCode.Return)) {
            SubmitWord();
        } else if (Input.GetKeyDown(KeyCode.Backspace)) {
            EraseLetter();
        } else {
            foreach (KeyCode keyCode in SUPPORTED_KEYS) {
                if (Input.GetKeyDown(keyCode)) {
                    TypeLetter(keyCode.ToString());
                    break;
                }
            }
        }
    }

    public void TypeLetter(string letter)
    {
        if (!enabled || columnIndex >= wordLength) return;
        Row currentRow = rows[rowIndex];
        currentRow.tiles[columnIndex].SetLetter(char.ToLower(letter[0]));
        currentRow.tiles[columnIndex].SetState(occupiedState);
        columnIndex++;
    }

    public void EraseLetter()
    {
        if (!enabled || columnIndex <= 0) return;
        columnIndex--;
        Row currentRow = rows[rowIndex];
        currentRow.tiles[columnIndex].SetLetter('\0');
        currentRow.tiles[columnIndex].SetState(emptyState);
        invalidWordText.SetActive(false);
    }

    public void SubmitWord()
    {
        if (!enabled || columnIndex != wordLength) return;
        SubmitRow(rows[rowIndex]);
    }
    
    private void SubmitRow(Row row)
    {
        string submittedWord = "";
        int loopLength = Mathf.Min(row.tiles.Length, wordLength);
        for(int i = 0; i < loopLength; i++) {
            submittedWord += row.tiles[i].letter;
        }

        if (submittedWord.Length != wordLength || !IsValidWord(submittedWord)) {
            invalidWordText.SetActive(true);
            return;
        }

        string remaining = word;

        for (int i = 0; i < wordLength; i++) {
            Tile tile = row.tiles[i];
            if (tile.letter == word[i]) {
                tile.SetState(correctState);
                UpdateKeyboardColor(tile.letter, correctState);
                remaining = remaining.Remove(i, 1).Insert(i, " ");
            } else if (!word.Contains(tile.letter)) {
                tile.SetState(incorrectState);
                UpdateKeyboardColor(tile.letter, incorrectState);
            }
        }

        for (int i = 0; i < wordLength; i++) {
            Tile tile = row.tiles[i];
            if (tile.state != correctState && tile.state != incorrectState) {
                if (remaining.Contains(tile.letter)) {
                    tile.SetState(wrongSpotState);
                    UpdateKeyboardColor(tile.letter, wrongSpotState);
                    int index = remaining.IndexOf(tile.letter);
                    remaining = remaining.Remove(index, 1).Insert(index, " ");
                } else {
                    tile.SetState(incorrectState);
                    UpdateKeyboardColor(tile.letter, incorrectState);
                }
            }
        }
        
        if (HasWon(row)) {
            isVictorious = true;
            enabled = false;
            consecutiveWins++;

            if (consecutiveWins >= 3) {
                ShowItemSelection();
            } else {
                StartCoroutine(LoadNewRound());
            }
            return;
        }

        rowIndex++;
        if (rowIndex >= currentRowLimit) {
            enabled = false;
            consecutiveWins = 0;
        }
        columnIndex = 0;
    }
    
    private void UpdateKeyboardColor(char letter, Tile.State state)
    {
        if (keyboardKeys.TryGetValue(letter, out Image keyImage))
        {
            if (keyImage.color == correctState.fillColor) return;
            if (keyImage.color == wrongSpotState.fillColor && state == incorrectState) return;
            keyImage.color = state.fillColor;
        }
    }

    private void ShowItemSelection()
    {
        itemSelectionPanel.SetActive(true);
        var selectedItems = allItems.OrderBy(x => Random.value).Take(itemButtons.Length).ToList();

        for (int i = 0; i < itemButtons.Length; i++) {
            if (i < selectedItems.Count) {
                Item currentItem = selectedItems[i];
                itemButtons[i].gameObject.SetActive(true);
                itemButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = currentItem.name;
                itemButtons[i].onClick.RemoveAllListeners();
                itemButtons[i].onClick.AddListener(() => OnItemSelected(currentItem));
            } else {
                itemButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private void OnItemSelected(Item selectedItem)
    {
        Debug.Log($"Item selected: \"{selectedItem.name}\"");
        
        if (selectedItem.name == "Hint Card") {
            effectRevealFirstLetter = true;
        }
        
        itemSelectionPanel.SetActive(false);
        StartCoroutine(LoadNextLevel(nextLevelSceneName));
    }

    private IEnumerator LoadNewRound()
    {
        yield return new WaitForSeconds(2f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private IEnumerator LoadNextLevel(string sceneName)
    {
        yield return new WaitForSeconds(2f);
        consecutiveWins = 0;
        SceneManager.LoadScene(sceneName);
    }

    private bool HasWon(Row row)
    {
        for (int i = 0; i < wordLength; i++) {
            if (i >= row.tiles.Length || row.tiles[i].state != correctState) return false;
        }
        return true;
    }

    private void UpdateBoardVisibility()
    {
        for (int i = 0; i < rows.Length; i++) {
            rows[i].gameObject.SetActive(i < currentRowLimit);
        }
    }

    private bool IsValidWord(string word)
    {
        foreach (var validWord in validWords) {
            if (string.Equals(word, validWord.Trim(), System.StringComparison.OrdinalIgnoreCase)) {
                return true;
            }
        }
        return false;
    }

    private void ClearBoard()
    {
        foreach (var row in rows) {
            foreach (var tile in row.tiles) {
                tile.SetLetter('\0');
                tile.SetState(emptyState);
            }
        }
        rowIndex = 0;
        columnIndex = 0;
    }

    private void OnEnable()
    {
        tryAgainButton.SetActive(false);
        newWordButton.SetActive(false);
    }

    private void OnDisable()
    {
        if (isVictorious) return;
        tryAgainButton.SetActive(true);
        newWordButton.SetActive(true);
    }
}