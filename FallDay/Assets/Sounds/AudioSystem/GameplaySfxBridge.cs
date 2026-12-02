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
/// - Morte do jogador: PlayerInstance.player_died (o mesmo evento que o GameHandler usa em HandleDeath).
/// - Morte do zumbi: GameHandler.ZombieKilled, tocando na posição do zumbi.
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
    [SerializeField] private string playerDeathId = "player_death";
    [SerializeField] private string zombieDeathId = "zombie_death";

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
        PlayerInstance.player_died += OnPlayerDied;
        Hook();
    }

    private void Start() => Hook();

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameHandler.PlayerTookDamage -= OnPlayerTookDamage;
        PlayerInstance.PlayerGainedCurrency -= OnCurrencyGained;
        PlayerInstance.player_died -= OnPlayerDied;
        UnhookHandler();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Hook();

    // Procura o que existe na cena atual (GameHandler e jogador)
    private void UnhookHandler()
    {
        if (handler != null) handler.ZombieKilled -= OnZombieKilled;
    }

    private void Hook()
    {
        UnhookHandler();

        handler = FindFirstObjectByType<GameHandler>();
        if (handler != null) handler.ZombieKilled += OnZombieKilled;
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

    // ---------------- Mortes ----------------

    private void OnPlayerDied()
    {
        if (debugLog) Debug.Log("[GameplaySfx] jogador morreu", this);
        AudioManager.Play(playerDeathId);
    }

    // Disparado uma vez por zumbi morto. Toca na posição dele, se ele ainda existir na cena
    private void OnZombieKilled(Zombie zombie)
    {
        if (debugLog) Debug.Log("[GameplaySfx] zumbi morreu", this);

        if (zombie != null && zombie.zombie_3d_space != null)
            AudioManager.PlayAt(zombieDeathId, zombie.zombie_3d_space.transform.position);
        else
            AudioManager.Play(zombieDeathId);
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
                float needed = maxHp * hurtThresholdPercent;
                if (lost >= needed)
                {
                    if (debugLog) Debug.Log($"[GameplaySfx] dano relevante: perdeu {lost} de {maxHp} (mínimo {needed})", this);
                    AudioManager.Play(playerHurtId);
                }
                else if (debugLog)
                {
                    Debug.Log($"[GameplaySfx] perda pequena ignorada: {lost} (mínimo {needed})", this);
                }
            }
        }

        lastHp = hp;
    }
}