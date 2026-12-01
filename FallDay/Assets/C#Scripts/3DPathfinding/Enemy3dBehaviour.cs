using System.Collections;
using UnityEngine;
// This script is attached to the 3D zombie prefab and handles its behavior in the game world
// It receives information about the zombie and the player
// can destroy itself when the zombie is killed
// Controls the pathFinding of the 3D zombie in the game world
// 

public class Enemy3dBehaviour : MonoBehaviour 
{
    public PathFolower pathFolower; // Reference to the PathFolower component attached to the 3D zombie prefab
    public EightWayAnimationCTLR eightWayAnimationCTLR; // Reference to the EightWayAnimationCTLR component attached to the 3D zombie prefab

    private Zombie zombie; // Zombie reference to subscride to the damege && death Event and ID refrence
    private GameHandler gameHandler;
    private GameObject player; // Reference to the player object // target
    private bool activationGate = false; // Activation gate to prevent null reference errors when the zombie is not yet properly initialized
    [HideInInspector]
    public bool whileControl;
    ///////////////////////////////////
    [Header("Debugging")]
    private bool debug = true; /**/
    ///////////////////////////////////

    public enum ZombieState
    {
        Approaching,
        Attacking
    }

    public ZombieState state = ZombieState.Approaching;

    public float minimum_attack_distance = 2f;

    public void Zombie3SetUP(Zombie zombie, GameHandler gameHandler, GameObject player, Grid_Generator gridGen, PathFolower PathFollowerComponent) // Needs to be called by the initial spawner to pass the zombie and player references to this script
    {
        Vector3 t = this.transform.position; //StartPos
        Vector3 a = player.transform.position; //EndPos

        this.zombie = zombie;
        zombie.zombie_3d_space = this;
        this.gameHandler = gameHandler;
        this.player = player;
        whileControl = true;
        if (pathFolower == null) pathFolower = GetComponent<PathFolower>(); //in case the pathFolower is not set in the inspector, it will try to get it from the same gameObject

        pathFolower.pathFolowerSetUp(gridGen, player.transform.position, 1, afterWalk);
        this.gameHandler.ZombieHurt += ThisZombieTakesDamage;
        activationGate = true;
    }
    void OnDisable()
    {
        this.gameHandler.ZombieHurt -= ThisZombieTakesDamage;
    }
    public void startWalk() // This method is called by the 3DzombieGenerator when the zombie is spawned and is ready to start moving towards the player
    {
        // Stop first: stopping after canWalk() would kill the attack coroutine if the zombie spawned already at the end of its path.
        StopAllCoroutines();

        if (activationGate)
        {
            RemakePath();
        }
    }

    [Header("Pushback (Escape Bullet)")]
    [Tooltip("How far (world units) the zombie is pushed away from the player. Stops early at an obstacle or the grid edge.")]
    public float pushback_distance = 2f;
    public float pushback_stun_duration = 2f;

    // Pushes the zombie straight away from the player along the dominant axis (x or z), cell by cell on the
    // pathfinding grid. It stops before the first unwalkable cell or the grid edge, so the zombie always lands
    // on a walkable cell it can path back from.
    // (Previously it added position.x/2 or position.z/2, which depends on where the zombie is relative to the
    // WORLD ORIGIN: the direction and distance were arbitrary and could put the zombie inside walls or off the grid.)
    public void Pushback3DSpace()
    {
        StopAllCoroutines();
        pathFolower.StopWalk();

        Grid_ grid = pathFolower.grid;

        if (grid != null)
        {
            Vector3 away_from_player = transform.position - player.transform.position;

            int step_x = 0;
            int step_z = 0;

            if (Mathf.Abs(away_from_player.x) >= Mathf.Abs(away_from_player.z))
            {
                step_x = away_from_player.x >= 0 ? 1 : -1;
            }
            else
            {
                step_z = away_from_player.z >= 0 ? 1 : -1;
            }

            float cell_size = grid.CellWorldPosition(1, 0, 0).x - grid.CellWorldPosition(0, 0, 0).x;
            float half_cell = cell_size * 0.5f;

            // Zombies stand on cell corners (CellWorldPosition), so offset by half a cell to round to the nearest one.
            grid.GetXYZ(transform.position + new Vector3(half_cell, 0, half_cell), out int cell_x, out _, out int cell_z);
            grid.returnWidthLenghHeight(out int width, out _, out int length);

            cell_x = Mathf.Clamp(cell_x, 0, width - 1);
            cell_z = Mathf.Clamp(cell_z, 0, length - 1);

            int cells_to_push = Mathf.Max(0, Mathf.RoundToInt(pushback_distance / cell_size));

            for (int i = 0; i < cells_to_push; i++)
            {
                int next_x = cell_x + step_x;
                int next_z = cell_z + step_z;

                if (next_x < 0 || next_z < 0 || next_x >= width || next_z >= length)
                {
                    break;
                }

                if (!grid.ReturnCell(next_x, 0, next_z).walkable)
                {
                    break;
                }

                cell_x = next_x;
                cell_z = next_z;
            }

            transform.position = grid.CellWorldPosition(cell_x, 0, cell_z);
        }
        else
        {
            Debug.LogWarning($"{gameObject.name} Enemy3DBehaviour : Pushback3DSpace has no grid, zombie was only stunned.");
        }

        if (debug) Debug.Log($"{gameObject.name} Enemy3DBehaviour : Pushed back to {transform.position}");
        StartCoroutine(Stun(pushback_stun_duration));
    }


    public IEnumerator Stun(float stun_dur)
    {
        yield return new WaitForSeconds(stun_dur);


        state = ZombieState.Approaching;

        RemakePath();


    }

    public float path_retry_delay = 0.5f;

    public void RemakePath()
    {
        pathFolower.FindPath();

        if (pathFolower.canWalk())
        {
            return;
        }

        // No walk started and the end wasn't reached (no path / empty path / too far from path start).
        // Previously the zombie just stood there forever; retry instead so it recovers once a path exists.
        if (debug) Debug.LogWarning($"{gameObject.name} Enemy3DBehaviour : Could not start a path, retrying in {path_retry_delay}s.");
        StartCoroutine(RetryPath(path_retry_delay));
    }

    private IEnumerator RetryPath(float delay)
    {
        yield return new WaitForSeconds(delay);

        RemakePath();
    }
    
    public void afterWalk()// To Add functions and other events justt in case
    {
        if (state == ZombieState.Approaching)
        {
            if (debug) Debug.Log("Afer Walk Called");
            StartAttackPhase();
        }

    }

    public void StartAttackPhase()
    {
        state = ZombieState.Attacking;

        CallAttack();
    }

    public void CallAttack()
    {
        if (state == ZombieState.Attacking)
        {
            StartCoroutine(DamegePlayerCorutine());
        }
    }

    // Flat (x/z) distance to the player, ignoring height.
    // (Previously it compared the signed x and z differences with &&, so it returned true whenever EITHER
    // difference was <= minimum_attack_distance, including any negative one: a zombie on the far side of the
    // player, or level with it on one axis but far away on the other, counted as "in range".)
    public bool IsPlayerInAttackRange()
    {
        Vector3 diff = player.transform.position - this.transform.position;
        diff.y = 0f;

        return diff.magnitude <= minimum_attack_distance;
    }

    private IEnumerator DamegePlayerCorutine()
    {

        while(state == ZombieState.Attacking)
        {
            if (debug) Debug.Log($"{gameObject.name} Enemy3DBehaviour : DamegePlayerCorutine started attack coroutine whileLoop.");
            yield return new WaitForSeconds(zombie.enemyData.DamegeTimer);

            if (IsPlayerInAttackRange())
            {
                eightWayAnimationCTLR.Attack();
                zombie.DealDamage();
            }
            else
            {
                // Out of reach: go back to chasing the player's current position instead of idling in the attack state.
                if (debug) Debug.Log($"{gameObject.name} Enemy3DBehaviour : Player out of attack range, approaching again.");
                state = ZombieState.Approaching;
                pathFolower.setNewTarget(player.transform.position);
                RemakePath();
                yield break;
            }
        }
    }
    public void ThisZombieTakesDamage( int damage, Zombie zombie)
    {
        if (debug) Debug.Log($"{gameObject.name} Enemy3DBehaviour : ThisZombieTakesDamage called.");
        if (this.zombie == zombie)
        {
            if (debug) Debug.Log($"{gameObject.name} Enemy3DBehaviour : ThisZombieTakesDamage called for this zombie.");
            StopAllCoroutines();
            pathFolower.StopWalk();
            StartCoroutine(Stun(1.5f));
            eightWayAnimationCTLR.Damaged();
        }
    }


    public void callerDestroy(Zombie zombie)
    {
        if (activationGate && this.zombie == zombie)
        {
            Destroy(this.gameObject);
        }
    }
}