using UnityEngine;
using UnityEngine.SceneManagement; // Dipakai jika ingin pindah ke Scene Ending

public class ExitTrigger : MonoBehaviour
{
    public DayManager dayManager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // Cek apakah player kabur di Day 3 Malam
            if (dayManager != null && dayManager.currentDay == 3 && dayManager.isNight)
            {
                Debug.Log("SELAMAT! Kamu berhasil kabur dari SEKOLAH dan TAMAT!");
                
                // Masukkan logika Tamat/Ending di sini, misal:
                // SceneManager.LoadScene("EndingScene");
            }
        }
    }
}