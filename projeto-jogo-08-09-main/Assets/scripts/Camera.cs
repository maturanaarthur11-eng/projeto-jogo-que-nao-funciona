
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow2D : MonoBehaviour
{
    [Header("Referência do Jogador")]
    public Transform player;

    [Header("Configurações da Câmera")]
    public float smoothSpeed = 5f;
    public Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("Limites do Mapa")]
    public Collider2D mapBounds;

    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();

        if (player == null)
        {
            Debug.LogError("Player não atribuído!");
            return;
        }

        // Posiciona a câmera corretamente ao iniciar
        transform.position = GetTargetPosition();
    }

    void LateUpdate()
    {
        if (player == null)
            return;

        Vector3 targetPosition = GetTargetPosition();

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            smoothSpeed * Time.deltaTime
        );
    }

    Vector3 GetTargetPosition()
    {
        Vector3 target = player.position + offset;

        if (mapBounds != null)
        {
            Bounds bounds = mapBounds.bounds;

            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            float minX = bounds.min.x + halfWidth;
            float maxX = bounds.max.x - halfWidth;

            float minY = bounds.min.y + halfHeight;
            float maxY = bounds.max.y - halfHeight;

            target.x = minX > maxX
                ? bounds.center.x
                : Mathf.Clamp(target.x, minX, maxX);

            target.y = minY > maxY
                ? bounds.center.y
                : Mathf.Clamp(target.y, minY, maxY);
        }

        target.z = player.position.z + offset.z;

        return target;
    }
}
