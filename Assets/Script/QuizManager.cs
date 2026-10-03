using UnityEngine;
using TMPro;
using System.Collections;

public class QuestManager : MonoBehaviour
{
    public int totalQuests = 3;
    public int currentDay = 1;
    public int maxDay = 3;
    private int completedQuests = 0;

    public TextMeshProUGUI questCounterText;
    public TextMeshProUGUI dayText;
    public QuizTrigger[] notebooks;
    public MathQuizManager quizManager;

    [Header("Final Night Sequence")]
    public CanvasGroup fadePanel;
    public Transform enemyBedSpawnPoint; // titik di depan kasur
    public GameObject enemyObject; // GameObject Enemy (buat dipindah posisinya)
    public EnemyAI enemyAI;
    public float sleepDuration = 2f;
    public float fadeDuration = 1f;

    void Start()
    {
        UpdateDayUI();
    }

    public void CompleteQuest()
    {
        completedQuests++;
        UpdateQuestUI();

        if (completedQuests >= totalQuests)
        {
            NextDay();
        }
    }

    void NextDay()
    {
        if (currentDay >= maxDay)
        {
            // Ini quest terakhir di hari terakhir -> mulai sequence akhir
            StartCoroutine(FinalNightSequence());
            return;
        }

        currentDay++;
        completedQuests = 0;
        Debug.Log("Lanjut ke Hari " + currentDay);
        UpdateDayUI();
        UpdateQuestUI();
        ResetNotebooks();

        if (quizManager != null)
            quizManager.SetDifficulty(currentDay);
    }

    IEnumerator FinalNightSequence()
    {
        Debug.Log("Malam terakhir dimulai...");

        // Fade ke hitam (efek tidur)
        yield return StartCoroutine(Fade(0f, 1f, fadeDuration));

        // Pindahkan Enemy ke depan kasur selagi layar hitam
        if (enemyObject != null && enemyBedSpawnPoint != null)
            enemyObject.transform.position = enemyBedSpawnPoint.position;

        yield return new WaitForSeconds(sleepDuration);

        // Fade balik terang
        yield return StartCoroutine(Fade(1f, 0f, fadeDuration));

        // Enemy mulai ngejar TERUS-TERUSAN
        if (enemyAI != null)
            enemyAI.StartChase();

        Debug.Log("Enemy mulai mengejar! Lari ke Exit!");
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            if (fadePanel != null)
                fadePanel.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        if (fadePanel != null)
            fadePanel.alpha = to;
    }

    void ResetNotebooks()
    {
        foreach (var nb in notebooks)
        {
            if (nb != null) nb.ResetTrigger();
        }
    }

    void UpdateQuestUI()
    {
        if (questCounterText != null)
            questCounterText.text = completedQuests + "/" + totalQuests;
    }

    void UpdateDayUI()
    {
        if (dayText != null)
            dayText.text = "DAY " + currentDay;
    }
}