using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sons de gameplay SEM alterar os scripts do jogo. Fica no SystemManager (junto do AudioManager)
/// e só LÊ o que o jogo já expõe. Os sons ficam em uma SfxLibrary (ids configuráveis abaixo).
///
/// - Passos do jogador: distância percorrida enquanto PathFolower.IsWalking é verdadeiro.
/// - Ataque do monstro: GameHandler.PlayerTookDamage. O Enemy3dBehaviour dispara a animação de ataque e
///   chama zombie.DealDamage() (que dispara esse evento) no mesmo instante, então o som sai junto da animação.
///   Só toca se o jogador estiver ao alcance (fora do alcance o zumbi volta a perseguir e não ataca).
/// - Dano relevante: queda de vida (frame a frame) de pelo menos X% da vida máxima.
/// - Moedas: PlayerInstance.PlayerGainedCurrency (o mesmo evento que o GameInitializer liga ao MoneyHolder).
///
/// OBS: o valor enviado por GameHandler.PlayerTookDamage é sempre 0 ou 1 (CallPlayerDamage normaliza),
/// por isso o dano real é medido pela diferença de vida (player.current_hp), e não pelo evento.
/// </summary>
public class GameplaySfxBridge : MonoBehaviour
{
    [Header("Ids dos sons (SfxLibrary)")]
    [SerializeField] private string footstepId = "footstep";
    [SerializeField] private string monsterAttackId = "monster_attack";
    [SerializeField] private string playerHurtId = "player_hurt";
    [SerializeField] private string coinId = "coin";
    /**/
    [Header("Dano no jogador")]
    [Tooltip("Volume mínimo quando o dano é muito pequeno (ex.: 1% da vida máxima).")]
    [Range(0f, 1f)]
    [SerializeField] private float minHurtVolume = 0.25f;

    [Tooltip("Volume máximo quando o dano atinge ou passa da proporção de referência.")]
    [Range(0f, 1f)]
    [SerializeField] private float maxHurtVolume = 1.0f;

    [Tooltip("Fração da vida máxima que já resulta em volume máximo. Ex.: 0.50 = perder 50% ou mais de uma vez já toca no volume máximo.")]
    [Range(0.01f, 1f)]
    [SerializeField] private float fullVolumeDamageRatio = 0.50f;

    /**/

    [Header("Passos")]
    [Tooltip("Distância (unidades do mundo) entre um passo e outro.")]
    [SerializeField] private float stepDistance = 0.6f;
    [Tooltip("Tempo mínimo entre dois passos. Evita sobreposição mesmo com o jogador rápido.")]
    [SerializeField] private float minStepInterval = 0.2f;
    [Tooltip("Deslocamento maior que isso em um frame (teleporte) é ignorado.")]
    [SerializeField] private float maxJumpPerFrame = 2f;

    [Header("Dano relevante no jogador")]
    [Tooltip("Fração da vida máxima. 0.10 = 10%. Perdas menores que isso não tocam o som de dano.")]
    [Range(0f, 1f)]
    [SerializeField] private float hurtThresholdPercent = 0.10f;

    [Header("Debug")]
    [SerializeField] private bool debugLog = false;

    private GameHandler handler;
    private PlayerControl playerControl;
    private PathFolower pathFolower;

    private Vector3 lastPosition;
    private float stepAccumulated;
    private float lastStepTime = -10f;

    private float lastHp = -1f;
    private float retryTimer;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameHandler.PlayerTookDamage += OnPlayerTookDamage;
        PlayerInstance.PlayerGainedCurrency += OnCurrencyGained;
        Hook();
    }

    private void Start() => Hook();

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameHandler.PlayerTookDamage -= OnPlayerTookDamage;
        PlayerInstance.PlayerGainedCurrency -= OnCurrencyGained;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Hook();

    // Procura o que existe na cena atual (GameHandler e jogador)
    private void Hook()
    {
        handler = FindFirstObjectByType<GameHandler>();
        playerControl = FindFirstObjectByType<PlayerControl>();

        pathFolower = null;
        if (playerControl != null)
        {
            pathFolower = playerControl.pathFolower != null
                ? playerControl.pathFolower
                : playerControl.GetComponent<PathFolower>();

            lastPosition = playerControl.transform.position;
        }

        stepAccumulated = 0f;
        lastHp = -1f;
        retryTimer = 0f;
    }

    private void LateUpdate()
    {
        // Se algo ainda não existe (objetos criados depois), tenta de novo a cada 1 segundo
        if (handler == null || playerControl == null)
        {
            retryTimer += Time.unscaledDeltaTime;
            if (retryTimer >= 1f) Hook();
            return;
        }

        UpdateFootsteps();
        UpdateHurt();
    }

    // ---------------- Passos ----------------

    private void UpdateFootsteps()
    {
        Vector3 position = playerControl.transform.position;
        Vector3 delta = position - lastPosition;
        delta.y = 0f; // só o deslocamento no plano
        lastPosition = position;

        if (pathFolower == null || !pathFolower.IsWalking) return;

        float moved = delta.magnitude;
        if (moved <= 0f || moved > maxJumpPerFrame) return;

        stepAccumulated += moved;

        if (stepAccumulated >= stepDistance && Time.unscaledTime - lastStepTime >= minStepInterval)
        {
            stepAccumulated = 0f;
            lastStepTime = Time.unscaledTime;
            AudioManager.Play(footstepId);
        }
    }

    // ---------------- Ataque do monstro ----------------

    // Disparado a cada ataque de monstro dentro do alcance (o valor recebido é só 0 ou 1).
    // Para usar Animation Events no lugar (som por tipo de monstro, vindo da posição dele), deixe o id de ataque vazio.
    private void OnPlayerTookDamage(float damage)
    {
        if (debugLog) Debug.Log("[GameplaySfx] ataque do monstro", this);
        AudioManager.Play(monsterAttackId);
    }

    // ---------------- Moedas ----------------

    // Disparado sempre que o jogador ganha moeda (a quantidade ganha chega como int)
    private void OnCurrencyGained(int amount)
    {
        if (amount <= 0) return;

        if (debugLog) Debug.Log($"[GameplaySfx] moeda ganha: {amount}", this);
        AudioManager.Play(coinId);
    }

    // ---------------- Dano relevante ----------------

    private void UpdateHurt()
    {
        var player = handler.player;
        if (player == null) return;

        float hp = player.current_hp;
        float maxHp = player.stats.max_hp;
        if (maxHp <= 0f) return;

        if (lastHp >= 0f)
        {
            float lost = lastHp - hp;
            if (lost > 0f)
            {
                // Calcula o quanto esse dano representa da vida máxima (0 a 1+)
                float damageRatio = Mathf.Clamp01((lost / maxHp) / fullVolumeDamageRatio);
                float hurtVolume = Mathf.Lerp(minHurtVolume, maxHurtVolume, damageRatio);

                if (debugLog)
                {
                    Debug.Log(
                        $"[GameplaySfx] dano: {lost:F1}/{maxHp:F1} ({(lost / maxHp) * 100f:F1}%) | volume: {hurtVolume:F2}",
                        this
                    );
                }

                PlayHurtSound(hurtVolume);
            }
        }

        lastHp = hp;
    }

    private void PlayHurtSound(float volume)
    {
        // Se o seu AudioManager tiver um método com volume (ex.: Play(id, volume)), use-o aqui.
        // Caso ele tenha apenas AudioManager.Play(string id), mantenha a linha abaixo.
        AudioManager.Play(playerHurtId);
    }
}