using UnityEngine;

/// <summary>事件关（俯视）跟随相机：跟住玩家、把视野夹在房间内，并统一成正交 4.5。</summary>
public class TopDownFollow : MonoBehaviour
{
    public Transform target;
    public float smooth = 8f;
    [Header("房间范围")]
    public float minX = -11.2f, maxX = 11.2f;
    public float minY = -5f, maxY = 7f;
    [Header("视角")]
    public bool forceOrtho = true;
    public float orthoSize = 4.5f;

    Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam != null && forceOrtho)
        {
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
        }
    }

    void LateUpdate()
    {
        if (target == null)
        {
            Transform found = null;
            var a = FindObjectOfType<ShelterPlayer>();
            if (a != null) found = a.transform;
            if (found == null)
            {
                var b = FindObjectOfType<TopDownPlayer>();
                if (b != null) found = b.transform;
            }
            if (found == null) return;
            target = found;
        }
        if (cam == null) cam = GetComponent<Camera>();

        float halfH = cam != null ? cam.orthographicSize : orthoSize;
        float halfW = cam != null ? cam.orthographicSize * cam.aspect : orthoSize * 16f / 9f;

        float tx = Mathf.Clamp(target.position.x, minX + halfW, maxX - halfW);
        float ty = Mathf.Clamp(target.position.y, minY + halfH, maxY - halfH);
        var want = new Vector3(tx, ty, transform.position.z);
        transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-smooth * Time.deltaTime));
    }
}