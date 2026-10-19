using System.Collections.Generic;
using UnityEngine;

public class FloorPathGuide : MonoBehaviour
{
    [Tooltip("ID objective yang mengaktifkan jalur ini, misalnya bedroom, exit, locker-1, notebook-1, atau ciputra-note.")]
    [SerializeField] private string objectiveId;
    [Tooltip("Sprite panah lantai yang disusun sepanjang jalur.")]
    [SerializeField] private List<SpriteRenderer> arrowSprites = new List<SpriteRenderer>();
    [Tooltip("Kecepatan denyut transparansi panah.")]
    [SerializeField] private float fadeSpeed = 2f;
    [Tooltip("Alpha terendah saat jalur aktif.")]
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.2f;
    [Tooltip("Alpha tertinggi saat jalur aktif.")]
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.8f;
    [Tooltip("Tampilkan jalur sejak scene dimulai.")]
    [SerializeField] private bool showAtStart;

    private bool isTrailActive;

    public string ObjectiveId => objectiveId;

    private void Awake()
    {
        SetTrailActive(showAtStart);
    }

    private void Update()
    {
        if (!isTrailActive || arrowSprites == null || arrowSprites.Count == 0)
        {
            return;
        }

        float alpha = Mathf.Lerp(minAlpha, maxAlpha, Mathf.PingPong(Time.time * fadeSpeed, 1f));
        for (int i = 0; i < arrowSprites.Count; i++)
        {
            SpriteRenderer arrow = arrowSprites[i];
            if (arrow == null)
            {
                continue;
            }

            Color color = arrow.color;
            color.a = alpha;
            arrow.color = color;
        }
    }

    public void SetTrailActive(bool active)
    {
        isTrailActive = active;
        if (arrowSprites == null)
        {
            return;
        }

        for (int i = 0; i < arrowSprites.Count; i++)
        {
            if (arrowSprites[i] != null)
            {
                arrowSprites[i].enabled = active;
            }
        }
    }
}
