using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text.RegularExpressions;
using System.Text;

/// <summary>
/// A Unity Editor window to clean text files by removing Japanese characters, symbols, and spaces/tabs, but preserving newlines.
/// </summary>
public class TextCleanerEditor : EditorWindow
{
    private TextAsset inputFile;

    // Adds a menu item to open this editor window.
    [MenuItem("Tools/Text File Cleaner")]
    public static void ShowWindow()
    {
        // Get existing open window or if none, make a new one.
        GetWindow<TextCleanerEditor>("Text Cleaner");
    }

    /// <summary>
    /// Renders the editor window GUI.
    /// </summary>
    private void OnGUI()
    {
        GUILayout.Label("Text File Cleaner", EditorStyles.boldLabel);
        // Updated help text to clarify that newlines are preserved.
        EditorGUILayout.HelpBox("Select a text file to remove all Japanese characters, symbols, spaces, and tabs. Newlines will be preserved. A new file with the '_cleaned' suffix will be created.", MessageType.Info);

        // Field to assign the input text file
        inputFile = (TextAsset)EditorGUILayout.ObjectField("Input Text File", inputFile, typeof(TextAsset), false);

        // Disable the button if no file is selected
        GUI.enabled = inputFile != null;

        if (GUILayout.Button("Process File", GUILayout.Height(40)))
        {
            ProcessFile();
        }
        
        // Re-enable GUI for other controls
        GUI.enabled = true;
    }

    /// <summary>
    /// Processes the selected text file.
    /// </summary>
    private void ProcessFile()
    {
        if (inputFile == null)
        {
            EditorUtility.DisplayDialog("Error", "Please select an input text file.", "OK");
            return;
        }

        string originalContent = inputFile.text;

        // ----------------------------------------------------------------
        // Cleaning Logic
        // ----------------------------------------------------------------
        
        // 1. Define a regular expression to match unwanted characters.
        //    [^a-zA-Z0-9\r\n] means "match any character that is NOT:
        //    - a-z (lowercase English letters)
        //    - A-Z (uppercase English letters)
        //    - 0-9 (numbers)
        //    - \r (carriage return)
        //    - \n (line feed / newline)
        //    This pattern removes symbols, Japanese characters, spaces, and tabs, but explicitly preserves newlines.
        string removalPattern = @"[^a-zA-Z0-9\r\n]";
        string cleanedContent = Regex.Replace(originalContent, removalPattern, "");

        // 2. Remove any lines that have become completely empty after the cleaning process.
        //    This prevents the output file from having blank lines where Japanese text used to be.
        string[] lines = cleanedContent.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        string finalContent = string.Join("\n", lines);


        // ----------------------------------------------------------------
        // File Saving Logic
        // ----------------------------------------------------------------
        
        // Get the path of the original file to save the new file in the same directory.
        string inputPath = AssetDatabase.GetAssetPath(inputFile);
        string directory = Path.GetDirectoryName(inputPath);
        string baseFileName = Path.GetFileNameWithoutExtension(inputPath);
        string newFileName = $"{baseFileName}_cleaned.txt";
        string outputPath = Path.Combine(directory, newFileName);

        try
        {
            // Write the cleaned content to the new file.
            File.WriteAllText(outputPath, finalContent);

            // Refresh the Asset Database to make the new file visible in the Project window.
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Success", $"Successfully created cleaned file at:\n{outputPath}", "OK");
            
            // Highlight the newly created file in the project view.
            Object newFile = AssetDatabase.LoadAssetAtPath<Object>(outputPath);
            if (newFile != null)
            {
                EditorGUIUtility.PingObject(newFile);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to write file: {e.Message}");
            EditorUtility.DisplayDialog("Error", $"Failed to write file. Check the console for details.\nError: {e.Message}", "OK");
        }
    }
}

