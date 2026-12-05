using UnityEngine;

public class CameraBeatEmUp : MonoBehaviour
{
    [Header("Alvo")]
    [Tooltip("Arraste o objeto do Player para cá")]
    public Transform alvo;

    [Header("Configurações de Movimento")]
    [Tooltip("Suavidade ao seguir o jogador (menor = mais rápido)")]
    public float suavidade = 0.15f;
    
    [Tooltip("Deslocamento da câmera em relação ao player (ex: X = 2 deixa o player mais à esquerda)")]
    public Vector2 offset = new Vector2(2f, 0f);

    [Header("Limites do Cenário (Eixo X)")]
    [Tooltip("Posição X mínima onde a câmera para no início da fase")]
    public float limiteEsquerdo = 0f;
    
    [Tooltip("Posição X máxima onde a câmera para no final da fase")]
    public float limiteDireito = 50f;

    [Header("Trava de Combate (Estilo Beat 'em Up)")]
    [Tooltip("Marque para travar a câmera durante ondas de inimigos")]
    public bool cameraTravada = false;

    private float posYFixa;
    private float posZFixa;
    private Vector3 velocidadeAtual = Vector3.zero;

    void Start()
    {
        // Mantém a altura (Y) e a profundidade (Z) originais da câmera na cena
        // Assim a câmera não sobe nem desce quando o personagem anda para cima/baixo no corredor
        posYFixa = transform.position.y;
        posZFixa = transform.position.z;
    }

    void LateUpdate()
    {
        // Se não houver player atribuído ou se a câmera estiver travada numa luta, não move
        if (alvo == null || cameraTravada) return;

        // Calcula o X desejado aplicando o offset e respeitando os limites do cenário
        float alvoX = alvo.position.x + offset.x;
        float xLimitado = Mathf.Clamp(alvoX, limiteEsquerdo, limiteDireito);

        // Mantém o Y fixo para o cenário não ficar balançando no eixo de profundidade
        Vector3 posicaoDestino = new Vector3(xLimitado, posYFixa + offset.y, posZFixa);

        // Move a câmera suavemente até o destino
        transform.position = Vector3.SmoothDamp(transform.position, posicaoDestino, ref velocidadeAtual, suavidade);
    }

    // Desenha linhas vermelhas na aba Scene para ajudar a visualizar os limites
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(new Vector3(limiteEsquerdo, -10f, 0f), new Vector3(limiteEsquerdo, 10f, 0f));
        Gizmos.DrawLine(new Vector3(limiteDireito, -10f, 0f), new Vector3(limiteDireito, 10f, 0f));
    }
}