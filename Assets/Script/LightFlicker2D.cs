using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class LightFlicker2D : MonoBehaviour
{
    private Light2D targetLight;
    private float baseIntensity;

    private void Awake()
    {
        targetLight = GetComponent<Light2D>();
        if (targetLight == null)
        {
            Debug.LogError("LightFlicker2D requires a Light2D component.", this);
            enabled = false;
            return;
        }

        baseIntensity = targetLight.intensity;
    }

    private void OnEnable()
    {
        if (Application.isPlaying && targetLight != null)
        {
            StartCoroutine(FlickerRoutine());
        }
    }

    private IEnumerator FlickerRoutine()
    {
        while (enabled)
        {
            yield return new WaitForSeconds(Random.Range(8f, 15f));
            int pulseCount = Random.Range(1, 3);
            for (int pulse = 0; pulse < pulseCount; pulse++)
            {
                targetLight.intensity = baseIntensity * Random.Range(0.8f, 0.92f);
                yield return new WaitForSeconds(Random.Range(0.045f, 0.09f));
                targetLight.intensity = baseIntensity;
                if (pulse + 1 < pulseCount)
                {
                    yield return new WaitForSeconds(0.06f);
                }
            }
        }
    }

    private void OnDisable()
    {
        if (targetLight != null)
        {
            targetLight.intensity = baseIntensity;
        }
    }
}
