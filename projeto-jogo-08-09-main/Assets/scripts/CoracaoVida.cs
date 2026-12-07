using UnityEngine;

public class CoracaoCura2D : MonoBehaviour
{
    [Header("Cura")]
    [Tooltip("Porcentagem da vida máxima que o coração cura (0.20 = 20%)")]
    [Range(0f, 1f)] public float porcentagemCura = 0.20f;

    [Tooltip("Se marcado, desativa o objeto em vez de destruir (use apenas para objeto único fixo na cena)")]
    public bool desativarAoColetar = false;

    private bool jaColetado = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        TentarColetar(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TentarColetar(other);
    }

    private void TentarColetar(Collider2D other)
    {
        if (jaColetado || other == null) return;

        GameObject alvoPlayer = null;
        if (other.CompareTag("Player"))
        {
            alvoPlayer = other.gameObject;
        }
        else if (other.transform.root != null && other.transform.root.CompareTag("Player"))
        {
            alvoPlayer = other.transform.root.gameObject;
        }

        if (alvoPlayer == null) return;

        PlayerMovement2D playerMov = alvoPlayer.GetComponent<PlayerMovement2D>();
        if (playerMov == null) playerMov = alvoPlayer.GetComponentInParent<PlayerMovement2D>();
        if (playerMov == null) playerMov = alvoPlayer.GetComponentInChildren<PlayerMovement2D>();

        if (playerMov != null)
        {
            jaColetado = true;
            playerMov.CurarPorcentagem(porcentagemCura);
            ConsumirCoracao();
        }
    }

    private void ConsumirCoracao()
    {
        if (desativarAoColetar)
        {
            gameObject.SetActive(false);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}