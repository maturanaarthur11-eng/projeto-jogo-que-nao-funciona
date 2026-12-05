
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class PlayerConfiner2D : MonoBehaviour
{
    [Header("Limites do Mapa")]
    public Collider2D mapBounds;

    private Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();

        if (mapBounds == null)
        {
            Debug.LogError("Nenhum Polygon Collider 2D foi atribuído!");
        }
    }

    void LateUpdate()
    {
        if (mapBounds == null)
            return;

        Bounds bounds = mapBounds.bounds;

        // Tamanho da câmera
        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        // Limites permitidos para o centro da câmera
        float minX = bounds.min.x + halfWidth;
        float maxX = bounds.max.x - halfWidth;

        float minY = bounds.min.y + halfHeight;
        float maxY = bounds.max.y - halfHeight;

        Vector3 position = transform.position;

        // Impede a câmera de ultrapassar o mapa
        position.x = minX > maxX
            ? bounds.center.x
            : Mathf.Clamp(position.x, minX, maxX);

        position.y = minY > maxY
            ? bounds.center.y
            : Mathf.Clamp(position.y, minY, maxY);

        transform.position = position;
    }
}
