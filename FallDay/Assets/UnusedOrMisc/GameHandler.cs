using BetterSceneManagement;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;


public partial class GameHandler : MonoBehaviour
{
    //Names are extremely important due to the way unity's UI toolkit builder works, for that reason be very
    // careful when changing names of anything in the bullet arrays or in the UI itself.
    [Header("Seleção de codigo")]
    public bool oldNew = true;
    public bool debugisOn = false;

    public PlayerInstance player;

    public Reward stored_reward;

    public int number_of_rooms_to_complete => level_handler.rooms_to_complete;

    public ThreeDGameHandler three_d_game_handler;

    public LevelHandler level_handler = new LevelHandler();
    public bool transition_to_new_level = false;

    public Reward[] reward_trio = new Reward[3];

    public List<Reward> possible_rewards = new List<Reward>();

    public int current_bullet_damage => ReadyBulletsDamageAggregate(readyBullets);

    public int ReadyBulletsDamageAggregate(List<string> ready_bullets)
    {
        int damage_total = 0;

        foreach(string bullet in ready_bullets)
        {
            BulletType bullet_type = bulletLookup[bullet];

            damage_total += bullet_type.Damage;
        }

        return damage_total;
    }



    #region Lists and Arrays
    //Bullet types that can show up in the grid.
    public string[] bulletList;
    //Currently available to select bullets player has not yet selected.
    public string[] selectableBullets;
    //Bullets player has selected.
    public List<string> readyBullets = new List<string>();
    public Dictionary<string, BulletType> bulletLookup;
    #endregion

    #region OtherClassesInUse
    public UIDocument uiDoc;

    public VisualElement ui;

    public VisualElement[] bulletButton;

    public Weapon currentWeapon;
    #endregion

    #region Events
    //Player related events
    public event Action<int> SucessfulShot;

    public event Action<int, Zombie> ZombieHurt;
    public event Action<int, Zombie> ZombieHealed;
    public event Action<Zombie> ChangedPreferdZombie;
    public event Action FailedShot;
    public event Action<VisualElement> BulletSelected;

    //Zombie related events
    public event Action<Zombie> ZombieSpawned;
    public event Action<Zombie> ZombieDamaged;
    public event Action<Zombie> ZombieAimChanged;


    public event Action<Zombie> zPhaseChange;
    public event Action<Zombie> ZombieKilled;

    //Objective related events
    public event Action PlayerKilledAllZombies;

    //Sound detect events
    public event Action PieceConnected;

    //Rewards
    public event Action NewRewardsGenerated;
    #endregion



    #region Variables

    

    [Header("Zombies!")]
    public int numberOfZombiesInLookup;
    public int numberOfZombiesinList;
    bool ZombieSpawnGate;
    public int zombieHP;
    private int stachedZombieID;

    public int preferenceZombie {  get; private set; }
    public int nulledPreference = -1;

    public int SelectedZombie;
    public List<Zombie> ZombieList = new List<Zombie>();
    public List<BulletType> bulletTypes = new List<BulletType>();
    public Dictionary<int, Zombie> zombieLookup;
    public float zombieSpawnTimer;

    int enemyDefeatTarget = 1;
    int zombiesSpawned = 0;

    public VisualElement lineCanvas; // Onde Iremos desenhar //
    public List<VisualElement> selectedUIButtons = new List<VisualElement>(); // Lista de botões pressionados para demarcar bottoes precionados pelo player //
    public Color lineColor = Color.white; // A cor da sua linha
    public float lineWidth = 10f;

    //referencia para teste
    private Coroutine _failedShotRoutine;
    #endregion

    #region Delegates
    public delegate void ZombieUpdateHandler(float DeltaTime);
    public static ZombieUpdateHandler OnZombieUpdate;
    
    public delegate void PlayerIsDemeged(float damage);
    public static PlayerIsDemeged PlayerTookDamage;

    public delegate void DestroyZombie(Zombie z);
    public static DestroyZombie destroyZombie;

    #endregion

    #region EnableDisable
    void OnEnable()
    {

        PlayerInstance.player_died += HandleDeath;

        ThreeDGameHandler.EncounterStarted += ActivateMinigame;
        ThreeDGameHandler.EncounterEnded += DeactivateMinigame;
        destroyZombie += _KillZombie;
        PlayerKilledAllZombies += GrantStoredReward;
        PlayerKilledAllZombies += GenerateNewRewardTrio;
        GameDisplay.RewardChosen += StoreChosenReward;
        

        PlayerKilledAllZombies += LevelCheck;
        

    }

    void OnDisable()
    {
        ThreeDGameHandler.EncounterStarted -= ActivateMinigame;
        ThreeDGameHandler.EncounterEnded -= DeactivateMinigame;
        destroyZombie -= _KillZombie;
        PlayerKilledAllZombies -= GrantStoredReward;
        GameDisplay.RewardChosen -= StoreChosenReward;
        PlayerKilledAllZombies -= GenerateNewRewardTrio;
        PlayerKilledAllZombies -= LevelCheck;
        ResetLists();

        PlayerInstance.player_died -= HandleDeath;

        UnPauseTime();

        player.Dispose();

        player = null;
    }   
    #endregion

    #region Internal Classes
    public class BulletType
    {
        public string name;
        public string description;
        public int Damage;
    }

    public class SpecialBullet : BulletType
    {
        public bool changes_zombie_phase = false;

        public enum EffectResolve
        {
            OneTimeUse,
            Stacking
        }

        public EffectResolve effect_type;
        public virtual void BulletEffect(PlayerInstance player_instance, List<Zombie> active_zombies)
        {

        }
    }

    public class HealingBullet : SpecialBullet
    {

        public int heal_amount;

        public override void BulletEffect(PlayerInstance player_instance, List<Zombie> active_zombies)
        {
            player_instance.GainHealth(heal_amount);
        }

        public HealingBullet()
        {
            effect_type = EffectResolve.Stacking;

            heal_amount = 1;

            Damage = 0;


        }
    }

    public class EscapeBullet : SpecialBullet
    {

        public override void BulletEffect(PlayerInstance player_instance, List<Zombie> active_zombies)
        {



            foreach (var zombie in active_zombies)
            {
                zombie.Pushback();
            }
        }

        public EscapeBullet()
        {
            effect_type = EffectResolve.OneTimeUse;

            Damage = 0;

            changes_zombie_phase = true;
        }

    }

    public class BulletTable
    {
        public List<BulletType> bulletTypes;
    }
    #endregion

    #region Player Damage Handling
    [ContextMenu("InspectorDemageCall")]
    public void InspectorDemageCall()
    {
        Debug.Log("Calling Delegate from Inspector");
        CallPlayerDamage(0);
    }
    public void CallPlayerDamage(float damage)
    {
        if (damage != 0)
        {
            damage = 1f;
        }
        Debug.Log("Calling Delegate");
        PlayerTookDamage?.Invoke(damage);
    }
    #endregion

    #region Player Death Handling
    public void HandleDeath()
    {
        BetterSceneManager.LoadScene("MainMenu", AnimationType.Death);
    }

    public void PauseTime()
    {
        Time.timeScale = 0f;
    }

    public void UnPauseTime()
    {
        Time.timeScale = 1f;
    }

    #endregion


    #region Room Rewards
    public void StoreChosenReward(Reward chosen_r)
    {
        stored_reward = chosen_r;
    }

    public void GrantStoredReward()
    {
        if (stored_reward == null)
        {
            Debug.Log("No reward to grant!");
            return;
        }


        stored_reward.GainReward(player);

        stored_reward = null;
    }



    public void GenerateNewRewardTrio()
    {
        if (possible_rewards.Count == 0)
        {
            Debug.Log("Possible rewards list is empty!");
            return;
        }

        reward_trio = RewardOptions();

        NewRewardsGenerated?.Invoke();
    }

    public Reward[] RewardOptions()
    {
        var to_return = new Reward[3];

        for (int i = 0; i < to_return.Length; i++)
        {
            var random = UnityEngine.Random.Range(0, possible_rewards.Count);

            to_return[i] = possible_rewards[random];



        }

        return to_return;



    }


    #endregion


    #region Unity Functions
    private void Start()
    {

        player = new PlayerInstance(this);

        level_handler.InitLevelManager(this, three_d_game_handler);

        ui = uiDoc.rootVisualElement;
        
        //Fetch all bullet buttons
        var bulletDisplaysFound = ui.Query<VisualElement>().Where(e => e.name.StartsWith("BSpot"));

        bulletButton = bulletDisplaysFound.ToList().ToArray();

        foreach(var bullet in bulletButton)
        {
            if (oldNew)
                //Seleção entre o codigo novo e o codigo antigo
                bullet.RegisterCallback<PointerEnterEvent>(SelectedBullet);
            else 
            {
                bullet.RegisterCallback<PointerEnterEvent>(SelectedBulletB);
            }
        }

        //Add the bullets
        bulletTypes = new List<BulletType>()
        {

            new BulletType()
            {
                name = "goodBullet",
                description = "A good bullet.",
                Damage = 10
            },

            new BulletType()
            {
               name = "shitBullet",
               description = "A bad bullet.",
               Damage = 5
            },

            new BulletType()
            {
                name = "epicBullet",
                description = "An epic bullet!",
                Damage = 20
            },

            new EscapeBullet()
            {
                name = "escapeBullet",
                description = "A bullet made for running away.",


            },

            new HealingBullet()
            {
                name = "healingBullet",
                description = "A bullet made for healing",

            }
        };

        bulletLookup = new Dictionary<string, BulletType>();

        foreach (var bullet in bulletTypes)
        {
            bulletLookup.Add(bullet.name, bullet);
            //Debug.Log($"Added{bullet.name} to bulletLookup.");
        }

        zombieLookup = new Dictionary<int, Zombie>();

        //Sync display and game handler bulletArrays

        //Print Used weapon

        //Debug.Log($"You're currently using the {currentWeapon.name}");
        lineCanvas = ui.Query<VisualElement>("HudDisplayArea").First();
        if (lineCanvas != null)
        {
            lineCanvas.generateVisualContent += OnDrawLines;
        }
        // The level scenes start in the Encounter state, so the starting room's tutorial encounter never goes
        // through ActivateMinigame. Initialize it properly so the Tutorial asset's zombie count, spawn timer and
        // SetParameters() are used (previously only currentEncounter was set, so enemyDefeatTarget stayed at its
        // default of 1 and a QueuedEncounterData tutorial would crash on an empty queue).
        if (tutorial != null)
        {
            InitializeEncounter(tutorial);
        }
        
    }

    public void Update()
    {
        HandleBulletSelect();

        RestockBullet();

        Reload();
        
        OnZombieUpdate?.Invoke(Time.deltaTime);

        if (ZombieSpawnGate == false)
        {
            if (!CanISpawnEnemies())
            {
                return;
            }

            if (ZombieList.Count == 4)
            {
                return;
            }
            else
            {
                StartCoroutine(ZombieSpawner());    //<== Why Spawn the Zombie in update? If max is 4 spawn 4 and reset the code when dead. And hide when not in action. _RLH107
            }
        }
    }
    #endregion

    #region Zombie Handling
    IEnumerator ZombieSpawner()
    {
        ZombieSpawnGate = true;
        yield return new WaitForSeconds(zombieSpawnTimer);
        

        int nextZombieID;

        //Give them a brand new Id which is just the last zombies ID plus 1;
        if (ZombieList.Count == 0)
        {
            nextZombieID = 0;
            stachedZombieID = nextZombieID;
        }

        if (ZombieList.Count > 0)
        {
            nextZombieID = ZombieList.Last().id + 1;
            stachedZombieID = nextZombieID;
        }

        ZombieList.Add(new Zombie(currentEncounter.ReturnTheEnemyType())
        {
            id = stachedZombieID,

            phase = Zombie.ZombiePhase.Far,

            handler = this,
        }
        );

        var effects_to_add = player.trinket_manager.AllTrinketManagerZombieEffects();

        
        

        var newZombie = ZombieList.Last();

        newZombie.handler = this;

        if (effects_to_add != null)
        {
            AddAllEffectsToZombie(newZombie, effects_to_add);
        }
        

        OnZombieUpdate += newZombie.UpdatePhase;
        zombieLookup.Add(newZombie.id, newZombie);
        
        //Debug.Log("Grahh....");
        ZombieSpawned?.Invoke(newZombie);

        //Check to make sure list and dictionary line up
        numberOfZombiesInLookup = zombieLookup.Count;
        numberOfZombiesinList = ZombieList.Count;

        //Debug.Log($"Spawned zombie with id {newZombie.id} and {newZombie.hp} hp! There are now {ZombieList.Count} zombies in the list and {zombieLookup.Count} zombies in the lookup!");
        ZombieSpawnGate = false;
        zombiesSpawned++;
    }

    public void AddAllEffectsToZombie(Zombie zombie, List<ZombieEffect> effects)
    {
        foreach (var effect in effects)
        {
            zombie.GainEffect(effect);
        }
    }
    public void InvokePhaseChange(Zombie zombie)
    {
        zPhaseChange?.Invoke(zombie);
    }
    private bool CanISpawnEnemies()
    {
        if (!uiDoc.gameObject.activeSelf)
        {
            return false;
        }

        if (zombiesSpawned >= enemyDefeatTarget)
        {
            return false;
        }


        return true;
    }

    private bool HasPlayerCompletedTheEncounter()
    {
        if (zombiesSpawned >= enemyDefeatTarget && zombieLookup.Count == 0)
        {
            return true;
        }

        return false;
    }
    public void ApplyDamage(int damage)
    {
        ApplyDamage(damage, zombieToAimAt());
    }

    public void ApplyDamage(int damage, Zombie zombieToDamage)
    {
        //zombieToDamage = zombieLookup[SelectedZombie];
        if (zombieToDamage == null)
        {
            Debug.Log("Tried to damage invalid zombie, try again!");
            ApplyDamage(damage, zombieToAimAt());
            return;
        }


        int zombie_to_damage_org_hp = zombieToDamage.hp;


        int damage_to_display = damage;

        var zombieDeathCheck = zombieToDamage.hp - damage;
        if (zombieDeathCheck <= 0)
        {
            _KillZombie(zombieToDamage);
        }
        else
        {
            zombieToDamage.TakeDamage(damage, out int filtered);

            damage_to_display = filtered;

        }

        if (zombieToDamage.hp > zombie_to_damage_org_hp)
        {
            ZombieHealed?.Invoke(damage_to_display, zombieToDamage);
        }

        if (zombieToDamage.hp < zombie_to_damage_org_hp)
        {
            ZombieHurt?.Invoke(damage_to_display, zombieToDamage);
        }
    }
    public void _KillZombie(int id)
    {
        _KillZombie(zombieLookup[id]);
    } 
    public void _KillZombie(Zombie zombieToKill) //<= same as zombie damege ,just skipping a step
    {
        //Debug.Log($"killed zombie ID {zombieToKill.id} removing them from selectable zombies.");
        if (zombieToKill != null)
        {
            ZombieList.Remove(zombieToKill);
            zombieLookup.Remove(zombieToKill.id);
            OnZombieUpdate -= zombieToKill.UpdatePhase;

            //Update the dictionary with the new zombie ids
            int a = 0;
            zombieLookup.Clear();
            foreach (var zombie in ZombieList)
            {
                zombie.id = a;
                zombieLookup.Add(zombie.id, zombie);
                a++;
            }
            //Debug:  Check to make sure list and dictionary line up
            numberOfZombiesInLookup = zombieLookup.Count();
            numberOfZombiesinList = ZombieList.Count();

            preferenceZombie = nulledPreference;

            ZombieKilled?.Invoke(zombieToKill);

            if (HasPlayerCompletedTheEncounter())
            {
                PlayerKilledAllZombies?.Invoke();
            }
        }
        else// stupid else 
        {
            //zombieToKill.hp = 0;

            // Debug.Log($"Zombie with id {zombieToKill.id} took fatal damage and now has {zombieToKill.hp} hp.");
            //ZombieKilled?.Invoke(zombieToKill);
            //SelectedZombie = ZombieList.First().id;
        }
    }
    public void ChangePrefrenceZombie(int newPreference)
    {
        // Look the zombie up by id (not by list index) and ignore ids that no longer exist,
        // instead of throwing ArgumentOutOfRange / picking the wrong zombie.
        if (!zombieLookup.TryGetValue(newPreference, out Zombie preferredZombie))
        {
            if (debugisOn) Debug.LogWarning($"Tried to prefer zombie id {newPreference} but it no longer exists. Ignoring.");
            return;
        }

        preferenceZombie = newPreference;
        ChangedPreferdZombie?.Invoke(preferredZombie);
        zombieToAimAt(); // call this to update the aim target after changing preference
    }

    public Zombie zombieToAimAt()
    {
        if (ZombieList.Count == 0)
        {
            if(debugisOn) Debug.LogWarning("Tried to find a zombie to aim at but there are no zombies! Returning null.");
            ZombieAimChanged?.Invoke(null);
            return null;
        }
        if (preferenceZombie != nulledPreference)
        {
            // TryGetValue: the indexer threw KeyNotFoundException for a stale id, so the fallback below never ran.
            if (!zombieLookup.TryGetValue(preferenceZombie, out Zombie foundZombie) || foundZombie == null)
            {
                Debug.Log("Preference zombie did not return a valid zombie! Auto aiming fail safe activating...");
                preferenceZombie = nulledPreference;
                ZombieAimChanged?.Invoke(ZombieList.First());
                return ZombieList.First();
            }
            ZombieAimChanged?.Invoke(foundZombie);
            return foundZombie;
        }
        ZombieAimChanged?.Invoke(ZombieList.First());
        return ZombieList.First();
    }

    #endregion

    #region Bullet Handling
    public void HandleBulletSelect() // <= This is the function that handles the touch input for shooting. It checks if there is a touch on the screen and if the touch phase is ended, it calls the HandleShot() function.
    {
        if (Input.touchCount > 0)
        {
             var currentTouch = Input.GetTouch(0);
            //Debug.Log($"There's a finger on the screen! ID : {currentTouch.fingerId}");

              if (currentTouch.phase == TouchPhase.Ended)
              {
                HandleShot();
              }
        }
    }
    #region HandleShotCode
    /* 
    public void HandleShot()
    {
        //Debug.Log("Shoot!");

        if (readyBullets.Distinct().Count() <= 1 && readyBullets.Count > 2)
        {
            //Debug.Log("Shot Went through!");

            string bulletTypeUsed;
            int numberUsed;

            //Find the number of bullets used
            numberUsed = readyBullets.Count();

            //Debug.Log($"Used {numberUsed} number of bullets");

            //Grab the name of bullet used in the successful shot
            bulletTypeUsed = readyBullets.First();

            //Declare it's actual type as stored in BulletTypes.
            BulletType realBulletType = bulletLookup[bulletTypeUsed];

            //Debug.Log($"I shot{realBulletType.name}");

            
            HandleDamage(realBulletType,numberUsed);
            ClearUsedBullets();

            readyBullets.Clear();
            selectedUIButtons.Clear();
            lineCanvas.MarkDirtyRepaint();  // Apaga a linha da tela
        }

        //If selected bullets don't match, no damage goes through
        if (readyBullets.Distinct().Count() != 0 && readyBullets.Count > 2)
        {
            //Debug.Log("Shot Failed!");

            //Find all bullets previously tagged with used and remove them from the class list.
            foreach (var bullet in bulletButton)
            {
                if (bullet.ClassListContains("used"))
                { 
                    bullet.RemoveFromClassList("used");
                }

            }

            //Clear the ready bullets list
            readyBullets.Clear();
            selectedUIButtons.Clear();
            lineCanvas.MarkDirtyRepaint();  // Apaga a linha da tela
        }

        //Cancel the shot altogether if there arent enough bullets.
        if (readyBullets.Count() < 3)
        {
            //Debug.Log("Not Enough bullets selected!");

            //Find all bullets previously tagged with used and remove them from the class list.

            foreach (var bullet in bulletButton)
            {
                if (bullet.ClassListContains("used"))
                {
                    bullet.RemoveFromClassList("used");
                }
            }

            //Clear the ready bullets list
            readyBullets.Clear();
            selectedUIButtons.Clear();
            lineCanvas.MarkDirtyRepaint();  // Apaga a linha da tela

            FailedShot?.Invoke();
        }
    }
    */
    #endregion
    #region New HandleShotCode
    public void HandleShot()
    {

        if (readyBullets.Count == 0)
        {
            return;
        }

        if(debugisOn) Debug.Log("Shoot!");

        
        if (readyBullets.Distinct().Count() <= 1 && readyBullets.Count > 2)
        {
            string bulletTypeUsed = readyBullets.First();
            int numberUsed = readyBullets.Count();
            BulletType realBulletType = bulletLookup[bulletTypeUsed];

            if (realBulletType is SpecialBullet special)
            {
                HandleSpecialBullet(special, numberUsed);

            }

            if (realBulletType is not SpecialBullet)
            {
                HandleDamage(realBulletType, numberUsed);
            }


            ClearUsedBullets();
            

            readyBullets.Clear();
            selectedUIButtons.Clear();
            lineCanvas.MarkDirtyRepaint();
            return;
        }

        
        if (readyBullets.Count > 0)
        {
            if(debugisOn) Debug.Log("Falha no tiro!");

            if (_failedShotRoutine != null) StopCoroutine(_failedShotRoutine);
            _failedShotRoutine = StartCoroutine(FailedShotFeedback());

            
            FailedShot?.Invoke();
            return;
        }


        if(debugisOn) Debug.Log("Nenhuma bala selecionada!");
        FailedShot?.Invoke();
    }

    public void HandleSpecialBullet(SpecialBullet bullet_to_resolve,int number_used)
    {
        switch (bullet_to_resolve.effect_type)
        {
            case SpecialBullet.EffectResolve.OneTimeUse:

                bullet_to_resolve.BulletEffect(player, ZombieList);

                if (bullet_to_resolve.changes_zombie_phase == true)
                {
                    foreach (var zombie in ZombieList)
                    {
                        InvokePhaseChange(zombie);  
                    }
                }

                break;

            case SpecialBullet.EffectResolve.Stacking:

                for( int i = 0; i < number_used; i++)
                {
                    bullet_to_resolve.BulletEffect(player, ZombieList);
                }

                break;


        }
        


        
    }

    public void CancelFailFeedback()
    {
        if (_failedShotRoutine != null)
        {
            StopCoroutine(_failedShotRoutine);
            _failedShotRoutine = null;
            lineColor = Color.white;

            readyBullets.Clear();
            selectedUIButtons.Clear();

            foreach (var bullet in bulletButton)
            {
                if (bullet.ClassListContains("used"))
                {
                    bullet.RemoveFromClassList("used");
                }
            }

            
            lineCanvas?.MarkDirtyRepaint();
        }
    }

    #endregion

    public void ClearUsedBullets() // Removes Used Bullets from the selectableBullets array and removes the "used" class from the UI buttons.
    {
        int currentBulletIndex = 0;

        foreach (var bullet in bulletButton)
        {
            if (bullet.ClassListContains("used"))
            {
                selectableBullets[currentBulletIndex] = null;
                bullet.RemoveFromClassList("used");
            }

            currentBulletIndex++;

            
            if (currentBulletIndex >= selectableBullets.Length)
            {
                currentBulletIndex = 0;
                if(debugisOn) Debug.Log("Checar todas as balas.");
                break; 
            }
        }

        selectedUIButtons.Clear();
        lineCanvas?.MarkDirtyRepaint();  
    }
    // AI Change:
    public void RestockBullet()
    {
        if (!BulletsNeedStock())
            return;

        List<int> emptyIndices = new List<int>();
        for (int i = 0; i < selectableBullets.Length; i++)
        {
            if (string.IsNullOrEmpty(selectableBullets[i]))
                emptyIndices.Add(i);
        }

        int maxAttempts = 100;
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            foreach (int idx in emptyIndices)
            {
                int randomBulletIndex = UnityEngine.Random.Range(0, bulletList.Length);
                selectableBullets[idx] = bulletList[randomBulletIndex];
            }

            if (!InvalidBoard(selectableBullets))
                return;
        }

        // Fallback garantido: se 100 tentativas não gerarem trio, força 3 balas iguais conectadas
        ForceValidMatch(emptyIndices);
    }

    private void ForceValidMatch(List<int> emptyIndices)
    {
        string chosenBullet = bulletList[UnityEngine.Random.Range(0, bulletList.Length)];

        foreach (int startIdx in emptyIndices)
        {
            List<int> cluster = new List<int> { startIdx };
            foreach (int n in FetchNeighbours(startIdx))
            {
                if (emptyIndices.Contains(n) && !cluster.Contains(n))
                    cluster.Add(n);

                if (cluster.Count == 3)
                    break;
            }

            if (cluster.Count >= 3)
            {
                foreach (int idx in cluster)
                    selectableBullets[idx] = chosenBullet;
                return;
            }
        }
    }
    /// / End Of AI Change

    public bool BulletsNeedStock()
    {

        var list = selectableBullets.ToList();
        foreach (var item in list)
        {
            if (string.IsNullOrEmpty(item))
            {
                return true;
            }
        }

        return false;
    }

    #region Softlock prevention

    private bool InvalidBoard(string[] futureBoard)
    {
        bool[] visited = new bool[futureBoard.Length];

        for (int i = 0; i < futureBoard.Length; i++)
        {
            if (visited[i] || string.IsNullOrEmpty(futureBoard[i]))
                continue;

            List<int> group = new List<int>();
            Queue<int> queue = new Queue<int>();
            queue.Enqueue(i);
            visited[i] = true;

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                group.Add(current);

                foreach (int neighbor in FetchNeighbours(current))
                {
                    if (!visited[neighbor] && futureBoard[neighbor] == futureBoard[i])
                    {
                        visited[neighbor] = true;
                        queue.Enqueue(neighbor);
                    }
                }
            }

            if (group.Count >= 3)
                return false;
        }

        return true;

    }

    public int[] FetchNeighbours(int index)
    {

        //Need to fix, because these calculations on account for x and y and doesnt detect diagonal neighbours.

        List<int> neighbours = new List<int>();
        int cols = 6;
        int rows = 6;

        int row = index / cols;
        int col = index % cols;

        int[] dr = { -1, -1, -1, 0, 0, 1, 1, 1};
        int[] dc = { -1, 0, 1, -1, 1, -1, 0, 1};

        for (int d = 0; d < 8; d++)
        {
            int newRow = row + dr[d];
            int newCol = col + dc[d];

            if (newRow >= 0 && newRow < rows && newCol >= 0 && newCol < cols) 
            {
                neighbours.Add(newRow * cols + newCol);
            }
                
        }

        return neighbours.ToArray();


    }

    #endregion

    public void HandleDamage(BulletType bulletType, int numberUsed)
    {
        var targetZombie = zombieToAimAt();
        if (targetZombie == null)
        {
            if(debugisOn) Debug.Log("Tried to handle damage but there are no zombies! Cancelling damage.");
            return;
        }
        int rawDamage= bulletType.Damage * numberUsed;

        var totalDamage = currentWeapon.WeaponEffect(numberUsed, rawDamage, targetZombie);

        //Debug.Log($"Did {totalDamage} damage with {numberUsed} {bulletType.name}s!");

        SucessfulShot?.Invoke(totalDamage);
        ApplyDamage(totalDamage, targetZombie);
    }

    public void SelectedBullet(PointerEnterEvent ev)
    {
        CancelFailFeedback();
        var selectedElement = (VisualElement)ev.currentTarget;

        if (selectedElement.ClassListContains("used"))
        {
            return;
        }
        int targButtonIdenity = -1;

        for (int i = 0; i < bulletButton.Length; i++)
        {
            if (selectedElement.name == bulletButton[i].name)
            {
                targButtonIdenity = i;
                break;
            }
        }

        if (selectedUIButtons.Count > 0)
        {
            var lastSelectedElement = selectedUIButtons.Last();

            int lastButtonIdentify = -1;
            for (int i = 0; i < bulletButton.Length; i++)
            {
                if (lastSelectedElement.name == bulletButton[i].name)
                {
                    lastButtonIdentify = i;
                    break;
                }

            }
            int[] vizinhosPermitidos = FetchNeighbours(lastButtonIdentify);

            if (!vizinhosPermitidos.Contains(targButtonIdenity))
            {
                return;
            }
        }
        selectedElement.AddToClassList("used");
        BulletSelected(selectedElement);

        readyBullets.Add(selectableBullets[targButtonIdenity]);
        selectedUIButtons.Add(selectedElement);

        lineCanvas?.MarkDirtyRepaint();

        PieceConnected?.Invoke();
    }

    public void SelectedBulletB(PointerEnterEvent ev)
    {
        CancelFailFeedback();
        var selectedElement = (VisualElement)ev.currentTarget;

        if (selectedElement.ClassListContains("used") == false)
        {
            selectedElement.AddToClassList("used");
            BulletSelected(selectedElement);
            int targButtonIdenity;

            for (int i = 0; i < bulletButton.Length; i++)
            {
                if (selectedElement.name == bulletButton[i].name)
                {
                    targButtonIdenity = i;
                    readyBullets.Add(selectableBullets[targButtonIdenity]);

                    // NOVIDADE AQUI:   /////////////////////////////////////////////////////////////////
                    selectedUIButtons.Add(selectedElement);
                    lineCanvas?.MarkDirtyRepaint();

                    PieceConnected?.Invoke();
                }
            }
        }
        else
        {
            if(debugisOn) Debug.Log("This bullet has already been selected!");
        }
    }

    public void Reload()
    {
        bool reloadGate = false;

        if (Input.GetKey(KeyCode.R) && reloadGate == false)
        {
            reloadGate = true;

            for (int i = 0; i < selectableBullets.Length; i++)
            {
                selectableBullets[i] = null;
            }

            reloadGate = false;
        }
    }

    /// <summary>
    /// // NewFunction Draw In the UI //////////////////////////////////////////////////////////////////////////////////////////////
    /// </summary>

    public void OnDrawLines(MeshGenerationContext context)
    {
        // Se tivermos menos de 2 botões selecionados, não tem como traçar uma linha
        if (selectedUIButtons.Count < 2) return;
        var painter2D = context.painter2D;

        painter2D.lineWidth = lineWidth;
        painter2D.strokeColor = lineColor;
        painter2D.lineJoin = LineJoin.Round; // Deixa as quinas da linha arredondadas
        painter2D.lineCap = LineCap.Round; // Deixa a ponta da linha arredondada

        painter2D.BeginPath();

        for (int i = 0; i < selectedUIButtons.Count; i++)
        {
            var button = selectedUIButtons[i];

            // Pega o centro exato do botão e converte para as coordenadas do Canvas de linha
            Vector2 buttonCenterInWorld = button.worldBound.center;
            Vector2 localPos = lineCanvas.WorldToLocal(buttonCenterInWorld);

            if(i == 0)
            {
                // Move o "pincel" para o primeiro botão
                painter2D.MoveTo(localPos);
            }
            else
            {
                // Traça a linha até os próximos botões
                painter2D.LineTo(localPos);
            }
        }

        // Pinta a linha de fato
        painter2D.Stroke();
    }
    private IEnumerator FailedShotFeedback()
    {
        lineColor = Color.red;
        lineCanvas.MarkDirtyRepaint();

        yield return new WaitForSeconds(0.8f); // ajuste o tempo como quiser

        lineColor = Color.white;
        readyBullets.Clear();
        selectedUIButtons.Clear();
        foreach (var bullet in bulletButton)
            bullet.RemoveFromClassList("used");
        lineCanvas.MarkDirtyRepaint();
    }
    #endregion

    #region Debug & Active Inactive Minigame
    [ContextMenu("Debug Buttons")]
    public void DebugFunction()
    {
        if(debugisOn) Debug.Log(ZombieList.Count()+ " This is the number of zombies in zombie list");
        
        foreach (var zombie in ZombieList)
        {
            if(debugisOn) Debug.Log($"This is the indivual zombie id {zombie.id}");
        }
    }
    public void ActivateMinigame()
    {
        ui.visible = true;
        CreateNewEncounter();
        //Debug.Log("I should activate now!");
    }
    public void DeactivateMinigame()
    {
        ui.visible = false;
        //Debug.Log("I should deactivate now!");
    }



    #endregion


    #region Encounter Initialization and Application

    [SerializeField]
    private List<EncounterData> possibleEncounters;


    private EncounterData currentEncounter;

    [SerializeField]
    private EncounterData tutorial;
    private void CreateNewEncounter()
    {

        if (debugisOn) Debug.Log("Creating a new encounter...");
        EncounterData newEncounterData;
        
        if (possibleEncounters.Count == 0)
        {
            if(debugisOn) Debug.Log("Error, possible encounters list is empty so the creation of a new encounter is impossible.");
            return;
        }

        int randomIndex = UnityEngine.Random.Range(0, possibleEncounters.Count);

        newEncounterData = possibleEncounters[randomIndex];

        if (debugisOn) Debug.Log($"I picked the encounter:{newEncounterData.name}");

        InitializeEncounter(newEncounterData);
    }
    public void InitializeEncounter(EncounterData data)
    {
        data.SetParameters();
       
        var thisEncounter = new Encounter(data);


        enemyDefeatTarget = thisEncounter.numberOfZombies;
        zombieSpawnTimer = thisEncounter.zombieTimer;

        zombiesSpawned = 0;

        currentEncounter = data;

    }
    #endregion


    #region Level Handling


    public void LevelCheck()
    {
        level_handler.RoomCleared(out bool level_cleared);

        if (level_cleared)
        {

            level_handler.LoadLevel(level_handler.current_level.next_level);
            

        }
    }

    #endregion


    private void ResetLists()
    {
        foreach (var zombie in ZombieList)
        {
            OnZombieUpdate -= zombie.UpdatePhase;
        }
        zombieLookup.Clear();
        ZombieList.Clear();
    }
}
