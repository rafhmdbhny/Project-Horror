using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class NPCTalk : MonoBehaviour
{
    [Header("System References")]
    [SerializeField] private DayManager dayManager;

    [Header("Dialogue Data (3 Hari)")]
    [SerializeField] private NpcDialogue[] dayDialogues;

    [Header("UI References")]
    [SerializeField] private GameObject dialoguePanel; 
    [SerializeField] private TextMeshProUGUI dialogueText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Image portraitImage;
    [SerializeField] private GameObject promptE; 

    [Header("Button Controls")]
    [SerializeField] private GameObject nextButton; // Slot Baru untuk Tombol Next
    [SerializeField] private GameObject closeButton;

    [Header("Audio & Effects")]
    [SerializeField] private AudioSource audioSource;

    private int currentLineIndex = 0;
    private bool isDialogueActive = false;
    private bool isPlayerInRange = false;
    private bool isTyping = false;
    private Coroutine typingCoroutine;

    private void Start()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (promptE != null) promptE.SetActive(false);
        if (closeButton != null) closeButton.SetActive(false);
        if (nextButton != null) nextButton.SetActive(false);
    }

    private void Update()
    {
        // Tombol E tetap bisa ditekan sebagai alternatif keyboard
        if (isPlayerInRange && Input.GetKeyDown(KeyCode.E))
        {
            if (!isDialogueActive)
            {
                StartDialogue();
            }
            else
            {
                OnNextButtonClicked(); 
            }
        }
    }

    // FUNGSI BARU UNTUK DIPANGGIL OLEH TOMBOL NEXT (DI KLIK)
    public void OnNextButtonClicked()
    {
        if (!isDialogueActive) return;

        if (isTyping)
        {
            CompleteTextInstantly();
        }
        else
        {
            NextLine();
        }
    }

    public void StartDialogue()
    {
        if (dayManager == null) return;
        if (dayDialogues == null || dayDialogues.Length == 0) return;

        int dayIndex = dayManager.currentDay - 1;

        if (dayIndex < 0 || dayIndex >= dayDialogues.Length || dayDialogues[dayIndex] == null) return;

        NpcDialogue currentDialogue = dayDialogues[dayIndex];
        if (currentDialogue.lines == null || currentDialogue.lines.Length == 0) return;

        isDialogueActive = true;
        currentLineIndex = 0;

        dialoguePanel.SetActive(true);
        if (promptE != null) promptE.SetActive(false);

        if (nameText != null) nameText.text = currentDialogue.npcName;
        if (portraitImage != null && currentDialogue.npcPortrait != null) 
            portraitImage.sprite = currentDialogue.npcPortrait;

        ShowCurrentLine(currentDialogue);
    }

    public void NextLine()
    {
        if (!isDialogueActive) return;

        int dayIndex = dayManager.currentDay - 1;
        NpcDialogue currentDialogue = dayDialogues[dayIndex];

        currentLineIndex++; 

        if (currentLineIndex < currentDialogue.lines.Length)
        {
            ShowCurrentLine(currentDialogue);
        }
        else
        {
            EndDialogue(); 
        }
    }

    private void ShowCurrentLine(NpcDialogue dialogue)
    {
        if (closeButton != null) closeButton.SetActive(false);
        if (nextButton != null) nextButton.SetActive(true); // Next muncul saat mulai ngetik

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeSentence(dialogue.lines[currentLineIndex].text, dialogue));
    }

    private IEnumerator TypeSentence(string sentence, NpcDialogue dialogue)
    {
        isTyping = true;
        if (dialogueText != null) dialogueText.text = "";

        if (audioSource != null && dialogue.voiceSound != null)
        {
            audioSource.clip = dialogue.voiceSound;
            audioSource.pitch = dialogue.voicePitch;
        }

        foreach (char letter in sentence.ToCharArray())
        {
            dialogueText.text += letter;
            
            if (audioSource != null && dialogue.voiceSound != null && letter != ' ')
            {
                if (!audioSource.isPlaying)
                {
                    audioSource.Play();
                }
            }

            yield return new WaitForSeconds(dialogue.typingSpeed);
        }

        isTyping = false;
        CheckIfLastLine(dialogue);
    }

    private void CompleteTextInstantly()
    {
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        
        int dayIndex = dayManager.currentDay - 1;
        NpcDialogue currentDialogue = dayDialogues[dayIndex];
        
        if (dialogueText != null) dialogueText.text = currentDialogue.lines[currentLineIndex].text;
        
        isTyping = false;
        CheckIfLastLine(currentDialogue);
    }

    private void CheckIfLastLine(NpcDialogue dialogue)
    {
        if (currentLineIndex == dialogue.lines.Length - 1)
        {
            // Baris terakhir: Next hilang, X muncul
            if (closeButton != null) closeButton.SetActive(true);
            if (nextButton != null) nextButton.SetActive(false);
        }
        else
        {
            if (closeButton != null) closeButton.SetActive(false);
            if (nextButton != null) nextButton.SetActive(true);
        }
    }

    public void EndDialogue()
    {
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);

        isDialogueActive = false;
        isTyping = false;
        currentLineIndex = 0;

        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        if (closeButton != null) closeButton.SetActive(false); 
        if (nextButton != null) nextButton.SetActive(false); 
        if (promptE != null && isPlayerInRange) promptE.SetActive(true);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            if (promptE != null && !isDialogueActive) promptE.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            EndDialogue();
        }
    }
}