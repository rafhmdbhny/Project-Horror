using UnityEngine;

public class QuizTrigger : MonoBehaviour
{
    public MathQuizManager quizManager;
    private bool isUsed = false;
    private bool isPlayerInRange = false; // Menandai apakah player sedang mendekati notebook
    private Collider2D col;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    private void Update()
    {
        // Cek jika pemain berada di dekat notebook, notebook belum selesai, dan pemain menekan tombol 'E'
        if (isPlayerInRange && !isUsed && Input.GetKeyDown(KeyCode.E))
        {
            if (DayManager.Instance != null && !DayManager.Instance.CanStartNotebook(this))
            {
                if (DayManager.Instance.IsFinalNight)
                {
                    Debug.Log("Cari kunci pintu keluar di salah satu loker malam ini.", this);
                }
                else if (!DayManager.Instance.CanStartMissions)
                {
                    Debug.Log("Bicara dengan Legendary Cat dulu sebelum memulai misi fase ini.", this);
                }
                else
                {
                    Debug.Log("Selesaikan notebook di ruangan sebelumnya terlebih dahulu.", this);
                }
                return;
            }

            if (quizManager != null)
            {
                quizManager.ShowQuizForTrigger(this);
            }
        }
    }

    // Dipanggil saat pemain menyelesaikan soal notebook ini
    public void DisableTrigger()
    {
        isUsed = true;
        isPlayerInRange = false;
        if (col != null) col.enabled = false;
        gameObject.SetActive(false); // Sembunyikan notebook
        if (DayManager.Instance != null) DayManager.Instance.RefreshRoomEntryBarriers();
    }

    // Dipanggil oleh DayManager saat masuk hari baru
    public void ResetTrigger()
    {
        isUsed = false;
        isPlayerInRange = false;
        if (col != null) col.enabled = true;
        gameObject.SetActive(true); // Munculkan kembali notebook
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true; // Player masuk area notebook
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false; // Player menjauh dari notebook
        }
    }
}