using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// A Unity Editor window to sort words from a text file into separate files based on their length.
/// </summary>
public class WordSorterEditor : EditorWindow
{
    private TextAsset inputFile;

    // Adds a new, separate menu item to open this editor window.
    [MenuItem("Tools/Word Sorter by Length")]
    public static void ShowWindow()
    {
        // Get existing open window or if none, make a new one.
        GetWindow<WordSorterEditor>("Word Sorter");
    }

    /// <summary>
    /// Renders the editor window GUI.
    /// </summary>
    private void OnGUI()
    {
        GUILayout.Label("Word Sorter by Length", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Select a text file to sort its words into separate files based on character count. " +
            "A new folder will be created to store the output files (e.g., words_3.txt, words_5.txt).", 
            MessageType.Info);

        // Field to assign the input text file
        inputFile = (TextAsset)EditorGUILayout.ObjectField("Input Text File", inputFile, typeof(TextAsset), false);

        // Disable the button if no file is selected
        GUI.enabled = inputFile != null;

        if (GUILayout.Button("Sort Words by Length", GUILayout.Height(40)))
        {
            ProcessAndSortFile();
        }
        
        // Re-enable GUI for other controls
        GUI.enabled = true;
    }

    /// <summary>
    /// Reads the input file, sorts words by length, and writes them to separate output files.
    /// </summary>
    private void ProcessAndSortFile()
    {
        if (inputFile == null)
        {
            EditorUtility.DisplayDialog("Error", "Please select an input text file.", "OK");
            return;
        }

        // ----------------------------------------------------------------
        // Word Extraction and Grouping Logic
        // ----------------------------------------------------------------
        
        string content = inputFile.text;

        // 1. Sanitize the text: replace any non-alphanumeric characters (except whitespace) with a space.
        // This helps to properly separate words like "hello-world" into "hello" and "world".
        string sanitizedContent = Regex.Replace(content, @"[^a-zA-Z0-9\s]", " ");

        // 2. Split the content into individual words.
        // This splits by any whitespace (space, tab, newline) and removes any empty entries.
        string[] words = sanitizedContent.Split(new char[0], System.StringSplitOptions.RemoveEmptyEntries);

        if (words.Length == 0)
        {
            EditorUtility.DisplayDialog("Warning", "No valid words were found in the selected file.", "OK");
            return;
        }

        // 3. Group words by their length.
        // The Dictionary key is the word length (int), and the value is a list of words of that length.
        var wordGroups = new Dictionary<int, List<string>>();

        foreach (string word in words)
        {
            int length = word.Length;
            if (!wordGroups.ContainsKey(length))
            {
                wordGroups[length] = new List<string>();
            }
            wordGroups[length].Add(word.ToLower()); // Convert to lowercase to treat "Word" and "word" as the same.
        }

        // ----------------------------------------------------------------
        // File Saving Logic
        // ----------------------------------------------------------------

        // Get the path of the original file to create a new sub-directory for the output.
        string inputPath = AssetDatabase.GetAssetPath(inputFile);
        string directory = Path.GetDirectoryName(inputPath);
        string baseFileName = Path.GetFileNameWithoutExtension(inputPath);
        
        // Create a dedicated output directory for the sorted files.
        string outputDirectory = Path.Combine(directory, $"{baseFileName}_sorted_by_length");
        if (!Directory.Exists(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        int filesCreated = 0;
        try
        {
            // Iterate through each group of words (grouped by length).
            foreach (var group in wordGroups.OrderBy(g => g.Key)) // Order by length (3-letter, 4-letter, etc.)
            {
                int length = group.Key;
                List<string> wordList = group.Value;

                // Remove duplicates and sort the words alphabetically.
                List<string> distinctSortedWords = wordList.Distinct().OrderBy(w => w).ToList();
                
                // Define the output file path for this group.
                string outputFileName = $"words_{length}_letters.txt";
                string outputPath = Path.Combine(outputDirectory, outputFileName);
                
                // Write all words to the corresponding file, each on a new line.
                File.WriteAllLines(outputPath, distinctSortedWords);
                filesCreated++;
            }

            // Refresh the Asset Database to show the new folder and files.
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Success", 
                $"{filesCreated} files were successfully created in the folder:\n{outputDirectory}", 
                "OK");

            // Highlight the newly created folder in the project view.
            Object newFolder = AssetDatabase.LoadAssetAtPath<Object>(outputDirectory);
            if (newFolder != null)
            {
                EditorGUIUtility.PingObject(newFolder);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to write files: {e.Message}");
            EditorUtility.DisplayDialog("Error", $"Failed to write files. Check the console for details.\nError: {e.Message}", "OK");
        }
    }
}
