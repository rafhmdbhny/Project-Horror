using UnityEngine;

public class CiputraCameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform ciputraTarget;

    [Header("Camera Settings")]
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    void Start()
    {
        // Otomatis nyari GameObject bernama "Ciputra" di Hierarchy kalau slotnya kosong
        if (ciputraTarget == null)
        {
            GameObject ciputraObj = GameObject.Find("Ciputra");
            if (ciputraObj != null)
            {
                ciputraTarget = ciputraObj.transform;
            }
        }
    }

    void LateUpdate()
    {
        if (ciputraTarget == null) return;

        // Hitung posisi pergerakan kamera menuju Ciputra
        Vector3 desiredPosition = ciputraTarget.position + offset;
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        
        transform.position = smoothedPosition;
    }
}