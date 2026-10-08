using UnityEngine;
using UnityEngine.SceneManagement; // Wajib ditambahkan untuk fungsi pindah scene

public class MainMenuManager : MonoBehaviour
{
    // Panggil fungsi ini untuk pindah ke scene gameplay
    public void PlayGame()
    {
        // Ganti "Gameplay" dengan nama scene game kamu yang sebenarnya
        SceneManager.LoadScene("Gameplay"); 
    }

    // Fungsi tambahan jika ingin membuat tombol EXIT berfungsi
    public void QuitGame()
    {
        Debug.Log("Game Keluar!");

        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
}