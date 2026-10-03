using UnityEngine;
using TMPro;

public class MathQuizManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject quizPanel;
    public TextMeshProUGUI questionText;
    public TextMeshProUGUI buttonAText;
    public TextMeshProUGUI buttonBText;

    [Header("Script & Spawn References")]
    public EnemyAI enemy;
    public QuestManager questManager;
    public DayManager dayManager;
    public Transform bedSpawnPoint; // Titik spawn musuh di depan kasur

    [Header("Progress Tracking")]
    public int soalSelesaiCount = 0; // Menghitung berapa notebook selesai hari ini
    public int salahCount = 0;        // Menghitung berapa kali salah hari ini

    private int correctAnswer;
    private bool correctIsA;
    private int currentDifficulty = 1;
    private QuizTrigger currentActiveTrigger;

    private void Awake()
    {
        HideQuiz();
    }

    public void SetDifficulty(int day)
    {
        currentDifficulty = day;
    }

    public void ShowQuizForTrigger(QuizTrigger trigger)
    {
        currentActiveTrigger = trigger;
        GenerateQuestionForCurrentProgress();

        if (quizPanel != null)
        {
            quizPanel.SetActive(true);
        }
        Time.timeScale = 0f;
    }

    public void HideQuiz()
    {
        if (quizPanel != null)
        {
            quizPanel.SetActive(false);
        }
        Time.timeScale = 1f;
    }

    void GenerateQuestionForCurrentProgress()
    {
        int currentDay = (dayManager != null) ? dayManager.currentDay : 1;

        // SOAL ANOMALI HORROR (HANYA MUNCUL DI DAY 3 & NOTEBOOK KE-3)
        if (currentDay >= 3 && soalSelesaiCount == 2)
        {
            questionText.text = "[SOAL 3/3]\n? ? ?  x  ? ? ?  =  ?";

            correctIsA = Random.value > 0.5f;
            if (correctIsA)
            {
                buttonAText.text = "A: ? ? ?";
                buttonBText.text = "B: 6 6 6";
            }
            else
            {
                buttonAText.text = "A: 6 6 6";
                buttonBText.text = "B: ? ? ?";
            }
            return;
        }

        // SOAL NORMAL (Untuk Day 1, Day 2, dan Day 3 Notebook 1 & 2)
        int a = Random.Range(1, 10);
        int b = Random.Range(1, 10);
        correctAnswer = a * b;

        questionText.text = $"[SOAL {soalSelesaiCount + 1}/3]\nWHAT IS {a} x {b} ?";

        int wrongAnswer = correctAnswer + Random.Range(1, 5);

        correctIsA = Random.value > 0.5f;
        if (correctIsA)
        {
            buttonAText.text = "A: " + correctAnswer;
            buttonBText.text = "B: " + wrongAnswer;
        }
        else
        {
            buttonAText.text = "A: " + wrongAnswer;
            buttonBText.text = "B: " + correctAnswer;
        }
    }

    public void OnButtonA() => CheckAnswer(correctIsA);
    public void OnButtonB() => CheckAnswer(!correctIsA);

    void CheckAnswer(bool isCorrect)
    {
        bool triggerJumpscare = false;
        int currentDay = (dayManager != null) ? dayManager.currentDay : 1;

        // 1. CEK BENAR ATAU SALAH
        if (isCorrect)
        {
            Debug.Log("Jawaban benar!");
        }
        else
        {
            salahCount++;
            Debug.Log($"Jawaban salah! Total salah hari ini: {salahCount}");

            // Syarat Musuh Mengejar: Harus Day 3 & 3x Salah
            if (currentDay >= 3 && salahCount >= 3)
            {
                triggerJumpscare = true;
            }
        }

        // 2. NOTEBOOK DIHITUNG SELESAI
        soalSelesaiCount++;

        if (currentActiveTrigger != null)
        {
            currentActiveTrigger.DisableTrigger();
        }

        HideQuiz();

        // 3. JIKA SYARAT JUMPSCARE DAY 3 TERPENUHI
        if (triggerJumpscare)
        {
            Debug.Log("KONDISI TERPENUHI: Day 3 & 3x Salah! Musuh spawn di depan kasur!");
            if (enemy != null)
            {
                if (bedSpawnPoint != null)
                {
                    enemy.transform.position = bedSpawnPoint.position;
                }

                enemy.gameObject.SetActive(true);
                enemy.StartChase();
            }
        }

        // 4. CEK APAKAH 3 NOTEBOOK SUDAH DIKERJAKAN
        if (soalSelesaiCount >= 3)
        {
            if (questManager != null) questManager.CompleteQuest();

            // Jika Musuh TIDAK mengejar (misal jawab benar semua di Day 3)
            if (!triggerJumpscare)
            {
                Debug.Log("Semua Notebook selesai! Kamu aman dan boleh tidur.");
                if (enemy != null) enemy.StopChase();
                if (dayManager != null) dayManager.SetCanSleep(true);
            }
            else
            {
                // Jika Musuh Mengejar, player TIDAK boleh tidur!
                Debug.Log("Semua Notebook selesai, TAPI musuh mengejarmu! Tidak bisa tidur!");
                if (dayManager != null) dayManager.SetCanSleep(false);
            }
        }
    }

    public void ResetQuizForNewDay()
    {
        soalSelesaiCount = 0;
        salahCount = 0; // Reset hitungan salah setiap berganti hari
    }
}