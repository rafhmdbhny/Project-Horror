using TMPro;
using UnityEngine;

public class NoteInteract : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject promptE;
    [SerializeField] private GameObject notePanel;
    [SerializeField] private TextMeshProUGUI noteText;

    [Header("Note Content")]
    [TextArea(4, 10)]
    [SerializeField] private string noteContent;

    private bool isPlayerInRange;

    private void Start()
    {
        if (promptE != null) promptE.SetActive(false);
        if (notePanel != null) notePanel.SetActive(false);
    }

    private void Update()
    {
        if (isPlayerInRange && Input.GetKeyDown(KeyCode.E))
        {
            ToggleNote();
        }
    }

    private void ToggleNote()
    {
        if (notePanel == null)
        {
            Debug.LogError("NotePanel belum di-assign pada NoteInteract.", this);
            return;
        }

        bool isOpening = !notePanel.activeSelf;
        notePanel.SetActive(isOpening);

        if (isOpening)
        {
            if (noteText != null) noteText.text = noteContent;
            if (promptE != null) promptE.SetActive(false);
        }
        else if (promptE != null)
        {
            promptE.SetActive(true);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            if (promptE != null && (notePanel == null || !notePanel.activeSelf))
            {
                promptE.SetActive(true);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            if (promptE != null) promptE.SetActive(false);
            if (notePanel != null) notePanel.SetActive(false);
        }
    }
}
