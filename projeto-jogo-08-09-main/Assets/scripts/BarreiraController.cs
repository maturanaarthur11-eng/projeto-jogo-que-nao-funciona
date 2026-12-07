using System;
using System.Collections.Generic;
using UnityEngine;

public class ControladorBarreiraInimigos : MonoBehaviour
{
    public static ControladorBarreiraInimigos Instancia { get; private set; }

    [Serializable]
    public class ConfigBarreira
    {
        public string nomeBarreira = "Barreira";
        [Tooltip("GameObject da barreira invisível que será destruído")]
        public GameObject barreiraInvisivel;
        [Tooltip("Quantidade de inimigos derrotados para destruir esta barreira")]
        public int inimigosNecessarios = 4;
        [SerializeField] internal int inimigosDerrotados = 0;
        internal bool destruida = false;
    }

    [Header("Barreiras da Fase (2 barreiras de 4 inimigos)")]
    public List<ConfigBarreira> barreiras = new List<ConfigBarreira>
    {
        new ConfigBarreira { nomeBarreira = "Barreira 1", inimigosNecessarios = 4 },
        new ConfigBarreira { nomeBarreira = "Barreira 2", inimigosNecessarios = 4 }
    };

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;

        if (barreiras == null)
        {
            barreiras = new List<ConfigBarreira>();
        }

        while (barreiras.Count < 2)
        {
            int numero = barreiras.Count + 1;
            barreiras.Add(new ConfigBarreira
            {
                nomeBarreira = $"Barreira {numero}",
                inimigosNecessarios = 4
            });
        }
    }

    public void RegistrarMorteInimigo(int indiceBarreira = 0, GameObject barreiraDireta = null)
    {
        if (barreiraDireta != null)
        {
            foreach (ConfigBarreira cfg in barreiras)
            {
                if (cfg != null && cfg.barreiraInvisivel == barreiraDireta)
                {
                    RegistrarNaConfig(cfg);
                    return;
                }
            }
        }

        if (barreiras == null || barreiras.Count == 0) return;

        int indiceSeguro = Mathf.Clamp(indiceBarreira, 0, barreiras.Count - 1);
        RegistrarNaConfig(barreiras[indiceSeguro]);
    }

    private void RegistrarNaConfig(ConfigBarreira cfg)
    {
        if (cfg == null || cfg.destruida) return;

        cfg.inimigosDerrotados++;
        int necessarios = Mathf.Max(1, cfg.inimigosNecessarios);
        Debug.Log($"{cfg.nomeBarreira}: {cfg.inimigosDerrotados}/{necessarios} inimigos derrotados.");

        if (cfg.inimigosDerrotados >= necessarios)
        {
            DestruirBarreira(cfg);
        }
    }

    private void DestruirBarreira(ConfigBarreira cfg)
    {
        if (cfg == null || cfg.destruida) return;

        cfg.destruida = true;

        if (cfg.barreiraInvisivel != null)
        {
            Destroy(cfg.barreiraInvisivel);
            cfg.barreiraInvisivel = null;
            Debug.Log($"{cfg.nomeBarreira} destruída! Caminho liberado.");
        }
        else
        {
            Debug.LogWarning($"{cfg.nomeBarreira} atingiu o limite de mortes, mas 'Barreira Invisivel' está vazia no Inspector.");
        }
    }
}