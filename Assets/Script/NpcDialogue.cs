using System;
using UnityEngine;

[Serializable]
public class NpcDialogueLine
{
    [TextArea]
    public string text;
    public bool autoProgress = true;
}

[CreateAssetMenu(fileName = "NPC Dialogue", menuName = "Dialogue/NPC Dialogue")]
public class NpcDialogue : ScriptableObject
{
    public string npcName;
    public Sprite npcPortrait;
    public float typingSpeed = 0.05f;
    public AudioClip voiceSound;
    public float voicePitch = 1f;
    public NpcDialogueLine[] lines;
}
