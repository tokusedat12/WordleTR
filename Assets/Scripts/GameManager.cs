using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using GoogleMobileAds.Api;

public class GameManager : MonoBehaviour
{
    [Header("--- TEMEL BAĞLANTILAR ---")]
    public GridManager gridManager;

    [Header("--- MENÜ & ARAYÜZ ---")]
    public GameObject mainMenuPanel;
    public TextMeshProUGUI mainMenuLevelText;
    public TextMeshProUGUI notificationText;
    public GameObject actionButton;
    public TextMeshProUGUI actionButtonText;
    public GameObject homeButton;
    public GameObject keyboardPanel;

    [Header("--- AYARLAR MENÜSÜ ---")]
    public GameObject settingsPanel;
    public TextMeshProUGUI soundButtonText;
    public TextMeshProUGUI vibrationButtonText;
    private bool isSoundOn = true;
    private bool isVibrationOn = true;

    [Header("--- İSTATİSTİK EKRANI ---")]
    public GameObject statsPanel;
    public Image[] statBarImages;
    public TextMeshProUGUI[] statBarTexts;

    [Header("--- EKONOMİ & ÖZEL GÜÇLER ---")]
    public TextMeshProUGUI coinText;
    public Button undoRowButton;
    public Button hintLetterButton;
    public GameObject watchAdButton;  // YENİ: Reklam butonu referansı eklendi
    public int undoRowCost = 25;
    public int hintLetterCost = 25;
    public Color defaultCubeColor = Color.white;

    [Header("--- SES VE TİTREŞİM ---")]
    public AudioClip typeSound;
    public AudioClip errorSound;
    public AudioClip winSound;
    public AudioClip coinRewardSound;
    private AudioSource audioSource;

    [Header("--- VERİTABANI & RENKLER ---")]
    public TextAsset wordFile;
    [HideInInspector] public List<string> wordList = new List<string>();

    public Color correctColor = new Color(0.33f, 0.55f, 0.27f);
    public Color wrongPositionColor = new Color(0.71f, 0.61f, 0.23f);
    public Color wrongColor = new Color(0.23f, 0.23f, 0.24f);
    public Color defaultKeyColor = Color.white;

    private RewardedAd rewardedAd;
    private string adUnitId = "ca-app-pub-3940256099942544/5224354917";

    private int currentCoins = 0;
    private bool[] hintedColumns;
    private Dictionary<char, Image> keyboardKeyImages = new Dictionary<char, Image>();
    private Dictionary<char, int> keyboardKeyStates = new Dictionary<char, int>();

    private string secretWord;
    private int currentRow = 0;
    private int currentColumn = 0;
    private bool isAnimating = false;
    private bool isGameOver = false;
    private bool isMainMenu = true;
    private int currentLevel;
    private HashSet<string> submittedWords = new HashSet<string>();
    private Keyboard keyboard;

    void Start()
    {
        MobileAds.Initialize(initStatus => { LoadRewardedAd(); });

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        keyboard = Keyboard.current;
        currentLevel = PlayerPrefs.GetInt("CurrentLevel", 1);
        currentCoins = PlayerPrefs.GetInt("PlayerCoins", 100);
        UpdateCoinUI();

        isSoundOn = PlayerPrefs.GetInt("SoundSetting", 1) == 1;
        isVibrationOn = PlayerPrefs.GetInt("VibrationSetting", 1) == 1;
        UpdateSettingsUI();

        if (undoRowButton != null) undoRowButton.onClick.AddListener(BuyUndoRow);
        if (hintLetterButton != null) hintLetterButton.onClick.AddListener(BuyHintRevealLetter);

        Keyboard.current.onTextInput += OnTextInput;

        hintedColumns = new bool[gridManager.columns];

        InitializeVirtualKeyboard();
        LoadWordsFromFile();
        ChooseSecretWord();

        int skipMenu = PlayerPrefs.GetInt("SkipMainMenu", 0);
        if (skipMenu == 1)
        {
            mainMenuPanel.SetActive(false); homeButton.SetActive(true); isMainMenu = false; PlayerPrefs.SetInt("SkipMainMenu", 0);
            if (undoRowButton != null) undoRowButton.gameObject.SetActive(true);
            if (hintLetterButton != null) hintLetterButton.gameObject.SetActive(true);
            if (keyboardPanel != null) keyboardPanel.SetActive(true);
            if (watchAdButton != null) watchAdButton.SetActive(true); // YENİ: Oyun başlarken reklam butonunu göster
        }
        else
        {
            mainMenuPanel.SetActive(true); homeButton.SetActive(false); mainMenuLevelText.text = "SEVİYE " + currentLevel; isMainMenu = true;
            if (undoRowButton != null) undoRowButton.gameObject.SetActive(false);
            if (hintLetterButton != null) hintLetterButton.gameObject.SetActive(false);
            if (keyboardPanel != null) keyboardPanel.SetActive(false);
            if (watchAdButton != null) watchAdButton.SetActive(false); // YENİ: Menüdeyken reklam butonunu gizle
        }

        if (notificationText != null) notificationText.text = "";
        if (actionButton != null) actionButton.SetActive(false);
        if (statsPanel != null) statsPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    void OnDestroy()
    {
        if (Keyboard.current != null) Keyboard.current.onTextInput -= OnTextInput;
        if (undoRowButton != null) undoRowButton.onClick.RemoveListener(BuyUndoRow);
        if (hintLetterButton != null) hintLetterButton.onClick.RemoveListener(BuyHintRevealLetter);
        if (rewardedAd != null) rewardedAd.Destroy();
    }

    public void LoadRewardedAd() { if (rewardedAd != null) { rewardedAd.Destroy(); rewardedAd = null; } var adRequest = new AdRequest(); RewardedAd.Load(adUnitId, adRequest, (RewardedAd ad, LoadAdError error) => { if (error != null || ad == null) { Debug.LogError("Reklam Yüklenemedi: " + error); return; } rewardedAd = ad; Debug.Log("Reklam Hazır!"); }); }
    public void ShowRewardedAd() { if (rewardedAd != null && rewardedAd.CanShowAd()) { rewardedAd.Show((Reward reward) => { currentCoins += 25; PlayerPrefs.SetInt("PlayerCoins", currentCoins); UpdateCoinUI(); PlaySound(coinRewardSound != null ? coinRewardSound : winSound); StartCoroutine(ShowNotification("TEBRİKLER! +25 COIN", 2.5f)); LoadRewardedAd(); }); } else { StartCoroutine(ShowNotification("REKLAM YÜKLENİYOR...", 2f)); LoadRewardedAd(); } }
    public void OpenSettingsPanel() { if (settingsPanel != null) settingsPanel.SetActive(true); }
    public void CloseSettingsPanel() { if (settingsPanel != null) settingsPanel.SetActive(false); }
    public void ToggleSound() { isSoundOn = !isSoundOn; PlayerPrefs.SetInt("SoundSetting", isSoundOn ? 1 : 0); PlayerPrefs.Save(); UpdateSettingsUI(); }
    public void ToggleVibration() { isVibrationOn = !isVibrationOn; PlayerPrefs.SetInt("VibrationSetting", isVibrationOn ? 1 : 0); PlayerPrefs.Save(); UpdateSettingsUI(); }
    private void UpdateSettingsUI() { if (soundButtonText != null) soundButtonText.text = isSoundOn ? "SES: AÇIK" : "SES: KAPALI"; if (vibrationButtonText != null) vibrationButtonText.text = isVibrationOn ? "TİTREŞİM: AÇIK" : "TİTREŞİM: KAPALI"; }
    private void PlaySound(AudioClip clip) { if (isSoundOn && clip != null && audioSource != null) { audioSource.PlayOneShot(clip); } }
    private void TriggerVibration() { if (isVibrationOn) { Handheld.Vibrate(); } }
    void InitializeVirtualKeyboard() { if (keyboardPanel == null) return; Button[] allKeys = keyboardPanel.GetComponentsInChildren<Button>(true); foreach (Button btn in allKeys) { TextMeshProUGUI txt = btn.GetComponentInChildren<TextMeshProUGUI>(); if (txt != null && txt.text.Trim().Length == 1) { char letter = txt.text.Trim().ToUpper()[0]; keyboardKeyImages[letter] = btn.GetComponent<Image>(); keyboardKeyStates[letter] = 0; } } }
    void UpdateKeyboardKeyColor(char letter, Color newColor, int newState) { if (keyboardKeyImages.ContainsKey(letter)) { if (newState > keyboardKeyStates[letter]) { keyboardKeyStates[letter] = newState; keyboardKeyImages[letter].color = newColor; } } }
    void RecalculateKeyboardColors() { List<char> keys = new List<char>(keyboardKeyStates.Keys); foreach (char k in keys) { keyboardKeyStates[k] = 0; keyboardKeyImages[k].color = defaultKeyColor; } for (int r = 0; r < currentRow; r++) { string word = ""; for (int c = 0; c < gridManager.columns; c++) word += gridManager.GetCube(c, r).GetLetter(); char[] secretLetters = secretWord.ToCharArray(); bool[] isLetterUsed = new bool[secretWord.Length]; Color[] rowColors = new Color[gridManager.columns]; int[] rowStates = new int[gridManager.columns]; for (int i = 0; i < gridManager.columns; i++) { rowColors[i] = wrongColor; rowStates[i] = 1; } for (int i = 0; i < gridManager.columns; i++) { if (word[i] == secretLetters[i]) { rowColors[i] = correctColor; rowStates[i] = 3; isLetterUsed[i] = true; } } for (int i = 0; i < gridManager.columns; i++) { if (word[i] == secretLetters[i]) continue; for (int j = 0; j < secretWord.Length; j++) { if (word[i] == secretLetters[j] && !isLetterUsed[j]) { rowColors[i] = wrongPositionColor; rowStates[i] = 2; isLetterUsed[j] = true; break; } } } for (int i = 0; i < gridManager.columns; i++) { UpdateKeyboardKeyColor(word[i], rowColors[i], rowStates[i]); } } }
    void OnTextInput(char c) { if (isMainMenu || isAnimating || isGameOver) return; char upper = char.ToUpper(c); if (char.IsLetter(upper) || "ÇĞİÖŞÜ".Contains(upper.ToString())) AddLetter(upper.ToString()); }
    void Update() { if (isMainMenu || isAnimating || isGameOver) return; if (keyboard == null) return; if (keyboard.backspaceKey.wasPressedThisFrame) RemoveLetter(); if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) SubmitWord(); }
    void AddLetter(string letter) { while (currentColumn < gridManager.columns && hintedColumns[currentColumn]) currentColumn++; if (currentColumn < gridManager.columns) { LetterCube currentCube = gridManager.GetCube(currentColumn, currentRow); currentCube.SetLetter(letter); currentColumn++; PlaySound(typeSound); while (currentColumn < gridManager.columns && hintedColumns[currentColumn]) currentColumn++; } }
    void RemoveLetter() { while (currentColumn > 0 && hintedColumns[currentColumn - 1]) currentColumn--; if (currentColumn > 0) { currentColumn--; LetterCube currentCube = gridManager.GetCube(currentColumn, currentRow); currentCube.ClearLetter(); PlaySound(typeSound); } }
    void SubmitWord() { if (currentColumn == gridManager.columns) { string userWord = ""; for (int i = 0; i < gridManager.columns; i++) userWord += gridManager.GetCube(i, currentRow).GetLetter().Trim().ToUpper(); if (submittedWords.Contains(userWord)) { StartCoroutine(ShowNotification("KELİME ÖNCEDEN GİRİLDİ!", 2f)); StartCoroutine(ShakeRowCoroutine()); return; } if (wordList.Contains(userWord)) { submittedWords.Add(userWord); CheckWord(userWord); } else { StartCoroutine(ShowNotification("KELİME LİSTEDE YOK!", 2f)); StartCoroutine(ShakeRowCoroutine()); } } }
    void CheckWord(string userWord) { LetterCube[] currentRowCubes = new LetterCube[gridManager.columns]; Color[] targetColors = new Color[gridManager.columns]; char[] secretLetters = secretWord.ToCharArray(); bool[] isLetterUsed = new bool[secretWord.Length]; for (int i = 0; i < gridManager.columns; i++) { currentRowCubes[i] = gridManager.GetCube(i, currentRow); targetColors[i] = wrongColor; } for (int i = 0; i < gridManager.columns; i++) { if (userWord[i] == secretLetters[i]) { targetColors[i] = correctColor; isLetterUsed[i] = true; } } for (int i = 0; i < gridManager.columns; i++) { if (userWord[i] == secretLetters[i]) continue; for (int j = 0; j < secretWord.Length; j++) { if (userWord[i] == secretLetters[j] && !isLetterUsed[j]) { targetColors[i] = wrongPositionColor; isLetterUsed[j] = true; break; } } } StartCoroutine(RevealRowCoroutine(currentRowCubes, targetColors, userWord)); }
    private IEnumerator ShakeRowCoroutine() { isAnimating = true; PlaySound(errorSound); TriggerVibration(); float duration = 0.4f; float elapsed = 0f; float magnitude = 0.15f; Vector3[] originalPositions = new Vector3[gridManager.columns]; LetterCube[] cubes = new LetterCube[gridManager.columns]; for (int i = 0; i < gridManager.columns; i++) { cubes[i] = gridManager.GetCube(i, currentRow); originalPositions[i] = cubes[i].transform.position; } while (elapsed < duration) { elapsed += Time.deltaTime; float offsetX = Mathf.Sin(elapsed * 50f) * magnitude; for (int i = 0; i < gridManager.columns; i++) cubes[i].transform.position = originalPositions[i] + new Vector3(offsetX, 0, 0); yield return null; } for (int i = 0; i < gridManager.columns; i++) cubes[i].transform.position = originalPositions[i]; isAnimating = false; }
    private IEnumerator RevealRowCoroutine(LetterCube[] cubes, Color[] colors, string userWord) { isAnimating = true; for (int i = 0; i < cubes.Length; i++) { cubes[i].AnimateFlip(colors[i]); char currentLetter = userWord[i]; int state = (colors[i] == correctColor) ? 3 : (colors[i] == wrongPositionColor) ? 2 : 1; UpdateKeyboardKeyColor(currentLetter, colors[i], state); yield return new WaitForSeconds(0.2f); } yield return new WaitForSeconds(0.3f); if (userWord == secretWord) { isGameOver = true; if (notificationText != null) notificationText.text = "TEBRİKLER!"; PlaySound(winSound); TriggerVibration(); int currentWinCount = PlayerPrefs.GetInt("Win_Row_" + currentRow, 0); PlayerPrefs.SetInt("Win_Row_" + currentRow, currentWinCount + 1); int earnedCoins = gridManager.rows - currentRow; currentCoins += earnedCoins; PlayerPrefs.SetInt("PlayerCoins", currentCoins); UpdateCoinUI(); StartCoroutine(ShowNotification("+" + earnedCoins + " COIN KAZANDIN!", 2f)); PlayerPrefs.Save(); yield return new WaitForSeconds(2.5f); GoToNextLevel(); } else if (currentRow == gridManager.rows - 1) { isGameOver = true; if (notificationText != null) notificationText.text = "HAKKIN BİTTİ!"; PlaySound(errorSound); if (actionButton != null) { actionButtonText.text = "TEKRAR DENE"; actionButton.SetActive(true); } } else { currentRow++; currentColumn = 0; isAnimating = false; for (int i = 0; i < gridManager.columns; i++) hintedColumns[i] = false; } }
    private IEnumerator ShowNotification(string message, float displayTime) { if (notificationText != null) { notificationText.text = message; yield return new WaitForSeconds(displayTime); if (!isGameOver) notificationText.text = ""; } }
    private void UpdateCoinUI() { if (coinText != null) coinText.text = currentCoins.ToString(); }
    public void BuyUndoRow() { if (isAnimating || isGameOver) { StartCoroutine(ShowNotification("ŞUAN KULLANILAMAZ!", 2f)); return; } if (currentCoins >= undoRowCost) { if (currentRow > 0) { currentCoins -= undoRowCost; PlayerPrefs.SetInt("PlayerCoins", currentCoins); UpdateCoinUI(); int rowToUndo = currentRow - 1; for (int i = 0; i < gridManager.columns; i++) { LetterCube cube = gridManager.GetCube(i, rowToUndo); cube.ClearLetter(); cube.SetColor(defaultCubeColor); hintedColumns[i] = false; } currentRow = rowToUndo; currentColumn = 0; submittedWords.Clear(); for (int r = 0; r < currentRow; r++) { string word = ""; for (int c = 0; c < gridManager.columns; c++) word += gridManager.GetCube(c, r).GetLetter(); if (word.Length == gridManager.columns) submittedWords.Add(word); } RecalculateKeyboardColors(); PlaySound(typeSound); StartCoroutine(ShowNotification("SATIR SİLİNDİ! (-" + undoRowCost + " COIN)", 2f)); } else { StartCoroutine(ShowNotification("SİLİNECEK SATIR YOK!", 2f)); } } else { StartCoroutine(ShowNotification("YETERSİZ COIN! GEREKEN: " + undoRowCost, 2f)); StartCoroutine(ShakeRowCoroutine()); } }
    public void BuyHintRevealLetter() { if (isAnimating || isGameOver) { StartCoroutine(ShowNotification("ŞUAN KULLANILAMAZ!", 2f)); return; } if (currentCoins >= hintLetterCost) { List<int> availableIndices = new List<int>(); for (int i = 0; i < gridManager.columns; i++) { LetterCube cube = gridManager.GetCube(i, currentRow); if (!hintedColumns[i] && string.IsNullOrEmpty(cube.GetLetter())) availableIndices.Add(i); } if (availableIndices.Count > 0) { currentCoins -= hintLetterCost; PlayerPrefs.SetInt("PlayerCoins", currentCoins); UpdateCoinUI(); int randomIndex = availableIndices[Random.Range(0, availableIndices.Count)]; hintedColumns[randomIndex] = true; LetterCube cube = gridManager.GetCube(randomIndex, currentRow); char secretChar = secretWord[randomIndex]; cube.SetLetter(secretChar.ToString()); cube.SetColor(correctColor); UpdateKeyboardKeyColor(secretChar, correctColor, 3); while (currentColumn < gridManager.columns && hintedColumns[currentColumn]) currentColumn++; PlaySound(winSound); StartCoroutine(ShowNotification("HARF BULUNDU! (-" + hintLetterCost + " COIN)", 2f)); } else { StartCoroutine(ShowNotification("TÜM HARFLER DOLU!", 2f)); } } else { StartCoroutine(ShowNotification("YETERSİZ COIN! GEREKEN: " + hintLetterCost, 2f)); StartCoroutine(ShakeRowCoroutine()); } }
    void LoadWordsFromFile() { if (wordFile != null) { string[] lines = wordFile.text.Split(new[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries); foreach (string line in lines) { string cleanWord = line.Trim().ToUpper(); if (cleanWord.Length == gridManager.columns) wordList.Add(cleanWord); } } }
    void ChooseSecretWord() { if (wordList.Count > 0) { string savedWord = PlayerPrefs.GetString("SavedSecretWord", ""); if (string.IsNullOrEmpty(savedWord) || !wordList.Contains(savedWord)) { int randomIndex = Random.Range(0, wordList.Count); secretWord = wordList[randomIndex]; PlayerPrefs.SetString("SavedSecretWord", secretWord); PlayerPrefs.Save(); } else { secretWord = savedWord; } Debug.Log("Gizli Kelime (Seviye " + currentLevel + "): " + secretWord); } }

    // YENİ: Menüden oyuna başlarken reklam butonunu gösteren satır eklendi
    public void StartGameFromMenu() { mainMenuPanel.SetActive(false); homeButton.SetActive(true); isMainMenu = false; if (undoRowButton != null) undoRowButton.gameObject.SetActive(true); if (hintLetterButton != null) hintLetterButton.gameObject.SetActive(true); if (keyboardPanel != null) keyboardPanel.SetActive(true); if (watchAdButton != null) watchAdButton.SetActive(true); }

    public void GoToMainMenu() { PlayerPrefs.SetInt("SkipMainMenu", 0); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    public void RestartGame() { PlayerPrefs.SetInt("SkipMainMenu", 1); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    private void GoToNextLevel() { PlayerPrefs.SetInt("CurrentLevel", currentLevel + 1); PlayerPrefs.DeleteKey("SavedSecretWord"); PlayerPrefs.SetInt("SkipMainMenu", 1); PlayerPrefs.Save(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
    public void OpenStatsPanel() { if (statsPanel != null) { statsPanel.SetActive(true); UpdateStatsUI(); } }
    public void CloseStatsPanel() { if (statsPanel != null) { statsPanel.SetActive(false); } }
    private void UpdateStatsUI() { int maxWins = 1; int[] winData = new int[gridManager.rows]; for (int i = 0; i < gridManager.rows; i++) { winData[i] = PlayerPrefs.GetInt("Win_Row_" + i, 0); if (winData[i] > maxWins) maxWins = winData[i]; } for (int i = 0; i < gridManager.rows; i++) { if (statBarTexts[i] != null) statBarTexts[i].text = winData[i].ToString(); if (statBarImages[i] != null) { if (winData[i] == 0) statBarImages[i].fillAmount = 0f; else statBarImages[i].fillAmount = (float)winData[i] / maxWins; } } }
    public void VirtualKeyPressed(string letter) { if (isMainMenu || isAnimating || isGameOver) return; AddLetter(letter.ToUpper()); }
    public void VirtualBackspacePressed() { if (isMainMenu || isAnimating || isGameOver) return; RemoveLetter(); }
    public void VirtualEnterPressed() { if (isMainMenu || isAnimating || isGameOver) return; SubmitWord(); }
}