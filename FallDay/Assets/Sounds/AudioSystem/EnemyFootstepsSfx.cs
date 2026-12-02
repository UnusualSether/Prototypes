using UnityEngine;


public class EnemyFootstepsSfx : MonoBehaviour
{
    [SerializeField] private PathFolower pathFolower;
    [SerializeField] private string footstepId = "zombie_footstep";

    [Tooltip("Distância (unidades do mundo) entre um passo e outro.")]
    [SerializeField] private float stepDistance = 0.8f;
    [Tooltip("Tempo mínimo entre dois passos deste zumbi.")]
    [SerializeField] private float minStepInterval = 0.25f;
    [Tooltip("Volume relativo dos passos do zumbi (0 a 1), para não competir com os do jogador.")]
    [Range(0f, 1f)]
    [SerializeField] private float volumeScale = 0.6f;
    [Tooltip("Deslocamento maior que isso em um frame (teleporte, pushback) é ignorado.")]
    [SerializeField] private float maxJumpPerFrame = 2f;

    [Header("Teste / Debug")]
    [Tooltip("Toca sem posição, com volume cheio, sem depender da distância da câmera. Serve para testar se o som existe.")]
    [SerializeField] private bool playAs2D = false;
    [Tooltip("Mostra no Console quando o componente liga e a cada passo (com a distância até o ouvinte).")]
    [SerializeField] private bool debugLog = false;

    private Vector3 lastPosition;
    private float accumulated;
    private float lastStepTime = -10f;

    private void Awake()
    {
        if (pathFolower == null) pathFolower = GetComponent<PathFolower>();

        if (pathFolower == null)
            Debug.LogWarning($"[EnemyFootsteps] {name}: sem PathFolower no mesmo objeto. Arraste-o no campo Path Folower.", this);
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        accumulated = 0f;

        if (debugLog) Debug.Log($"[EnemyFootsteps] ativo em '{name}' (som '{footstepId}')", this);
    }

    private void LateUpdate()
    {
        Vector3 position = transform.position;
        Vector3 delta = position - lastPosition;
        delta.y = 0f;
        lastPosition = position;

        if (pathFolower == null || !pathFolower.IsWalking) return;

        float moved = delta.magnitude;
        if (moved <= 0f || moved > maxJumpPerFrame) return;

        accumulated += moved;

        if (accumulated >= stepDistance && Time.unscaledTime - lastStepTime >= minStepInterval)
        {
            accumulated = 0f;
            lastStepTime = Time.unscaledTime;
            PlayStep();
        }
    }

    private void PlayStep()
    {
        if (debugLog)
        {
            var listener = FindFirstObjectByType<AudioListener>();
            float distance = listener != null ? Vector3.Distance(listener.transform.position, transform.position) : -1f;
            Debug.Log($"[EnemyFootsteps] {name}: passo '{footstepId}' (distância até o ouvinte: {distance:0.0})", this);
        }

        if (playAs2D) AudioManager.Play(footstepId, volumeScale);
        else AudioManager.PlayAt(footstepId, transform.position, volumeScale);
    }

    [ContextMenu("Testar passo (com o jogo rodando)")]
    private void TestStep() => PlayStep();
}