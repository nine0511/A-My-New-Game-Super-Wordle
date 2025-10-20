using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;

public class WordSpawner : MonoBehaviour
{
    [Header("生成するプレハブ")]
    public GameObject wordColumnPrefab;

    [Header("設定")]
    public float spawnInterval = 3f; // 何秒ごとに生成するか
    public int wordLength = 5; // 読み込むファイル

    private List<string> wordList;
    private RectTransform canvasRect;

    void Start()
    {
        canvasRect = GetComponentInParent<Canvas>().GetComponent<RectTransform>();
        LoadWordList();
        StartCoroutine(SpawnLoop());
    }

    void LoadWordList()
    {
        string fileName = $"official_wordle_all_{wordLength}";
        TextAsset textAsset = Resources.Load<TextAsset>(fileName);
        if (textAsset != null)
        {
            wordList = textAsset.text.Split('\n').Where(word => !string.IsNullOrWhiteSpace(word)).ToList();
        }
        else
        {
            Debug.LogError($"'{fileName}' がResourcesフォルダに見つかりません！");
            wordList = new List<string> { "ERROR" };
        }
    }

    System.Collections.IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            GameObject newColumn = Instantiate(wordColumnPrefab, transform);

            float spawnPosX = (canvasRect.rect.width / 2) + 100;

            // ▼▼▼ この行を変更しました ▼▼▼
            float spawnPosY = 0f; // Y座標を中央(0)に固定
            // ▲▲▲▲▲▲▲▲▲▲▲▲▲▲▲

            newColumn.GetComponent<RectTransform>().anchoredPosition = new Vector2(spawnPosX, spawnPosY);

            TextMeshProUGUI[] textFields = newColumn.GetComponentsInChildren<TextMeshProUGUI>();
            foreach (var textField in textFields)
            {
                if (wordList.Count > 0)
                {
                    string randomWord = wordList[Random.Range(0, wordList.Count)];
                    textField.text = randomWord.Trim();
                }
            }
        }
    }
}