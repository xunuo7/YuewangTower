using System.Collections.Generic;
using UnityEngine;
using YuewangTower.Input;

/// <summary>楼前广场的正式战斗。所有演出、攻击和移动使用世界时间，画境暂停时保持命中窗口。</summary>
[RequireComponent(typeof(MoYanBossHUD))]
public sealed class MoYanBossController : MonoBehaviour
{
    public const string ObjectiveId = "defeat_moyan";
    public const string PlayerHitState = "CombatHit";
    public const string PlayerDeathState = "CombatDeath";
    private const string PlayerStandingState = "Standing";
    private const string IdleState = "Idle", SwimState = "CoilingSwim", WindupState = "DiveWindup";
    private const string StrikeState = "DiveStrike", HitState = "HitRecoil", WeakState = "WeakPoint";
    private const string ClipPrefix = "MoYan_";
    private static readonly int Dissolve = Shader.PropertyToID("_Dissolve");
    private enum Stage { Dormant, Entrance, Orbit, Telegraph, Volley, Dive, Recovery, WeakPoint, Hit, Victory, Defeat, Cleared }
    private enum AttackKind { Projectile, Dive, Pool }

    [Header("MainScene 实际对象")]
    [SerializeField] private Transform actorRoot, arenaCenter, playerSpawn, exitPoint;
    [SerializeField] private Animator actorAnimator;
    [SerializeField] private BrushCombatTarget bodyTarget;
    [SerializeField] private BrushRepairTarget repairTarget;
    [SerializeField] private Material inkMaterial, ribbonMaterial, goldMaterial;
    [SerializeField] private Shader dissolveShader;
    [SerializeField] private TourWeatherTransition weather;
    [Header("气血与笔业")]
    [SerializeField, Min(1)] private int maximumHealth = 300;
    [SerializeField, Min(1)] private int slashDamage = 15, bombDamage = 25, repairDamage = 35;
    [SerializeField, Min(0)] private int repairHealing = 15;
    [SerializeField, Min(0)] private float staggerDuration = 3;
    [Header("攻击")]
    [SerializeField] private int projectileDamage = 15, diveDamage = 25, poolDamage = 10;
    [SerializeField] private float projectileSpeed = 9, poolRadius = 1.8f, poolLifetime = 3;
    [SerializeField] private float projectileWindup = .8f, diveWindup = 1.1f, poolWindup = 1;
    [SerializeField] private float diveDuration = .55f, recoveryDuration = 1.6f, weakPointDuration = 3;
    [Header("演出与场地")]
    [SerializeField] private float entranceDuration = 7, victoryDuration = 16, activationRadius = 25;
    [SerializeField] private float dissolveDuration = 5;
    [SerializeField] private float hoverHeight = 4.5f, orbitRadius = 5;

    private Stage stage;
    private AttackKind attack;
    private float remaining, elapsed, shotTimer;
    private int attackIndex, shots;
    private bool diveHit, resultReady, weakPointOffered;
    private PlayerControlChannel inputLock;
    private Vector3 diveStart, diveEnd, lockedPoint, entranceStart;
    private PlayerCameraController cameraController;
    private Camera view;
    private Animator playerAnimator;
    private MoYanCombatEffects effects;
    private MoYanBossHUD hud;
    private Transform attacksRoot;
    private LineRenderer warning;
    private ParticleSystem goldRain;
    private SkinnedMeshRenderer[] playerSkins;
    private MaterialPropertyBlock playerFlash;
    private float flashRemaining;
    private float windupLength, strikeLength, recoilLength, weakLength;
    private readonly List<Material> dissolvingMaterials = new List<Material>();
    private readonly Dictionary<Renderer, Material[]> originalMaterials = new Dictionary<Renderer, Material[]>();

    public static MoYanBossController Instance { get; private set; }
    public PlayerHealth Player { get; private set; }
    public Transform ActorRoot => actorRoot;
    public int Health { get; private set; }
    public int MaximumHealth => maximumHealth;
    public bool IsSecondPhase => Health <= maximumHealth / 2;
    public bool IsFighting => stage >= Stage.Orbit && stage <= Stage.Hit;
    public bool IsEncounterRunning => stage != Stage.Dormant && stage != Stage.Cleared;
    public bool IsCinematic => !resultReady && (stage == Stage.Entrance || stage == Stage.Victory);
    public bool ResultReady => resultReady;
    public float EnvironmentRestoration => weather.Restoration;
    public string WindowHint => stage == Stage.WeakPoint ? "金隙已现 · 按住 C，以复笔连接金色两端" :
        stage == Stage.Telegraph ? "蓄势可打断 · 按住 C 画线或画圈" :
        stage == Stage.Recovery || stage == Stage.Hit ? "墨壳松动 · 反击时机" : "墨壳闭合 · 留意地面金色预警，移动闪避";
    public string Caption => resultReady ? string.Empty : stage == Stage.Entrance ?
        "雨中旧怨，聚墨为魇。\n执笔之人，请为此地续一笔晴光。" : stage == Stage.Victory ?
        elapsed < dissolveDuration ? "旧怨归于山川，墨影渐渐消散。" :
        weather.Restoration < 1f ? "墨影散尽，山雨初歇。\n被遮蔽的晴光，重新落回越王楼。" :
        "记住苦难，也记住继续生活。\n墨雨散去，越王楼前又见晴。" : string.Empty;

    private void Awake()
    {
        playerFlash = new MaterialPropertyBlock();
        Instance = this;
        Health = maximumHealth;
        effects = actorAnimator.GetComponent<MoYanCombatEffects>();
        foreach (var clip in actorAnimator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == ClipPrefix + WindupState) windupLength = clip.length;
            else if (clip.name == ClipPrefix + StrikeState) strikeLength = clip.length;
            else if (clip.name == ClipPrefix + HitState) recoilLength = clip.length;
            else if (clip.name == ClipPrefix + WeakState) weakLength = clip.length;
        }
        hud = GetComponent<MoYanBossHUD>();
        actorRoot.gameObject.SetActive(false);
        bodyTarget.vulnerable = false;
        repairTarget.gameObject.SetActive(false);
        bodyTarget.onHit.AddListener(OnBodyHit);
        repairTarget.GetComponent<BrushCombatTarget>().onHit.AddListener(OnRepairHit);
        attacksRoot = new GameObject("ActiveInkAttacks").transform;
        attacksRoot.SetParent(transform, false);
        warning = new GameObject("AttackTelegraph").AddComponent<LineRenderer>();
        warning.transform.SetParent(transform, false);
        warning.sharedMaterial = goldMaterial;
        warning.startColor = warning.endColor = new Color(1, .72f, .2f, .85f);
        warning.startWidth = warning.endWidth = .1f;
        warning.enabled = false;
        StoryProgressionManager.OnProgressChanged += OnProgressChanged;
    }

    private void Start()
    {
        var rig = PlayerRigService.Active;
        Player = rig.Root.GetComponent<PlayerHealth>();
        view = rig.ViewCamera;
        cameraController = view.GetComponent<PlayerCameraController>();
        playerAnimator = rig.Root.GetComponentInChildren<Animator>();
        playerSkins = playerAnimator.GetComponentsInChildren<SkinnedMeshRenderer>();
        Player.Damaged += OnPlayerDamaged;
        Player.Died += OnPlayerDied;
        OnProgressChanged();
    }

    private void OnProgressChanged()
    {
        if (NPCGameStateManager.Instance != null && !NPCGameStateManager.Instance.IsSessionActive)
            ResetEncounter();
        if (stage != Stage.Victory)
            weather.SetClearAmount(StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.MOYAN_DEFEATED) ? 1f : 0f);
    }

    private void Update()
    {
        if (Player == null) return;
        if (IsEncounterRunning && !GameplayOverlay.IsMainSceneVisible)
        {
            ResetEncounter();
            return;
        }
        if (flashRemaining > 0 && Time.deltaTime > 0)
        {
            flashRemaining = Mathf.Max(0, flashRemaining - Time.deltaTime);
            playerFlash.SetColor("_BaseColor", Color.white * Mathf.Lerp(1, 1.8f, flashRemaining / .2f));
            foreach (var skin in playerSkins) skin.SetPropertyBlock(flashRemaining > 0 ? playerFlash : null);
        }
        if (stage == Stage.Dormant)
        {
            var story = StoryProgressionManager.Instance;
            if (story == null || !(GameFlowManager.Instance?.IsGameActive ?? false)) return;
            if (story.GetFlag(StoryFlagKeys.MOYAN_DEFEATED)) { stage = Stage.Cleared; return; }
            if (story.GetFlag(StoryFlagKeys.TOWER_STORY_COMPLETED) &&
                (TowerTeleportManager.Instance?.CurrentTowerLevel ?? 0) == 0 &&
                Vector3.Distance(Player.transform.position, arenaCenter.position) < activationRadius &&
                GameplayOverlay.CanOpen(PlayerControlSource.BossEncounter)) BeginEncounter();
            return;
        }
        if (stage == Stage.Cleared || resultReady || Time.deltaTime == 0) return;
        elapsed += Time.deltaTime;
        remaining -= Time.deltaTime;
        if (stage == Stage.Entrance)
        {
            float t = Mathf.Clamp01(elapsed / entranceDuration);
            actorRoot.position = Vector3.Lerp(entranceStart, HoverPoint, Mathf.SmoothStep(0, 1, t));
            actorRoot.rotation = Quaternion.LookRotation(Vector3.back);
            CinematicCamera(t, false);
            if (remaining <= 0) StartFighting();
            return;
        }
        if (stage == Stage.Victory)
        {
            if (actorRoot.gameObject.activeSelf && elapsed >= recoilLength && !actorAnimator.IsInTransition(0) && actorAnimator.GetCurrentAnimatorStateInfo(0).IsName(HitState))
                actorAnimator.CrossFadeInFixedTime(SwimState, .25f, 0);
            float t = Mathf.Clamp01(elapsed / victoryDuration);
            foreach (var material in dissolvingMaterials)
                material.SetFloat(Dissolve, Mathf.SmoothStep(0, 1, elapsed / dissolveDuration));
            if (elapsed >= dissolveDuration && actorRoot.gameObject.activeSelf)
            {
                actorRoot.gameObject.SetActive(false);
            }
            weather.SetClearAmount(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(dissolveDuration, victoryDuration - 3f, elapsed)));
            CinematicCamera(t, true);
            if (remaining <= 0) FinishVictory();
            return;
        }
        if (stage == Stage.Defeat)
        {
            if (remaining <= 0) resultReady = true;
            return;
        }

        switch (stage)
        {
            case Stage.Orbit:
                var target = HoverPoint + new Vector3(Mathf.Sin(elapsed * .65f), Mathf.Sin(elapsed) * .15f,
                    Mathf.Cos(elapsed * .65f) - 1) * orbitRadius;
                actorRoot.position = Vector3.MoveTowards(actorRoot.position, target, 3 * Time.deltaTime);
                FacePlayer();
                if (remaining <= 0) BeginAttack();
                break;
            case Stage.Telegraph:
                FacePlayer();
                if (remaining <= 0) ExecuteAttack();
                break;
            case Stage.Volley:
                shotTimer -= Time.deltaTime;
                if (shotTimer <= 0 && shots > 0) { SpawnProjectile(); shots--; shotTimer = .32f; }
                if (shots == 0 && shotTimer <= 0) Recover();
                break;
            case Stage.Dive:
                float t = Mathf.Clamp01(elapsed / diveDuration);
                Vector3 next = Vector3.Lerp(diveStart, diveEnd, t);
                Vector3 segment = next - actorRoot.position;
                Vector3 offset = Player.transform.position + Vector3.up - actorRoot.position;
                float along = segment.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(offset, segment) / segment.sqrMagnitude) : 0;
                if (!diveHit && Vector3.Distance(Player.transform.position + Vector3.up, actorRoot.position + segment * along) < 2)
                    diveHit = Player.ReceiveDamage(diveDamage);
                actorRoot.position = next;
                if (remaining <= 0 && IsFighting) Recover();
                break;
            case Stage.Recovery:
            case Stage.Hit:
                if (stage == Stage.Hit && elapsed >= recoilLength && !actorAnimator.IsInTransition(0) && actorAnimator.GetCurrentAnimatorStateInfo(0).IsName(HitState))
                    actorAnimator.CrossFadeInFixedTime(WeakState, .15f, 0);
                actorRoot.position = Vector3.MoveTowards(actorRoot.position, HoverPoint, 5 * Time.deltaTime);
                FacePlayer();
                if (remaining <= 0)
                {
                    if (IsSecondPhase && attackIndex % 2 == 0 && !weakPointOffered) ExposeWeakPoint();
                    else EnterOrbit();
                }
                break;
            case Stage.WeakPoint:
                if (remaining <= 0) EnterOrbit();
                break;
        }
    }

    private Vector3 HoverPoint => arenaCenter.position + new Vector3(0, hoverHeight, 5);

    public void BeginEncounter()
    {
        if (!GameplayOverlay.IsMainSceneVisible || IsEncounterRunning || StoryProgressionManager.Instance.GetFlag(StoryFlagKeys.MOYAN_DEFEATED)) return;
        ResetEncounter();
        var rig = PlayerRigService.Active;
        rig.SetPose(playerSpawn.position, playerSpawn.rotation);
        rig.ForceReset();
        playerAnimator.transform.rotation = playerSpawn.rotation;
        playerAnimator.Play(PlayerStandingState, 0, 0);
        NPCGameStateManager.Instance.CaptureCheckpoint();
        NPCGameStateManager.Instance.SaveNow();
        Health = maximumHealth;
        Player.BeginCombat();
        actorRoot.gameObject.SetActive(true);
        entranceStart = HoverPoint + new Vector3(-9, 4, 13);
        actorRoot.position = entranceStart;
        SetStage(Stage.Entrance, entranceDuration, SwimState);
        LockControls(PlayerControlChannel.Gameplay);
        cameraController.UseDialogueView();
        foreach (var renderer in playerAnimator.GetComponentsInChildren<Renderer>()) renderer.forceRenderingOff = false;
    }

    private void StartFighting()
    {
        actorRoot.position = HoverPoint;
        cameraController.RestoreGameplayView();
        LockControls(PlayerControlChannel.Interact | PlayerControlChannel.Teleport);
        EnterOrbit();
    }

    private void EnterOrbit()
    {
        repairTarget.gameObject.SetActive(false);
        SetStage(Stage.Orbit, 1.5f, SwimState);
    }

    private void BeginAttack()
    {
        weakPointOffered = false;
        attack = (AttackKind)(attackIndex++ % (IsSecondPhase ? 3 : 2));
        lockedPoint = Player.transform.position;
        lockedPoint.y = arenaCenter.position.y;
        float duration = attack == AttackKind.Dive ? diveWindup : attack == AttackKind.Pool ? poolWindup : projectileWindup;
        SetStage(Stage.Telegraph, duration, attack == AttackKind.Dive ? WindupState : IdleState);
        warning.enabled = true;
        if (attack == AttackKind.Dive)
        {
            warning.loop = false;
            warning.positionCount = 2;
            warning.SetPosition(0, new Vector3(actorRoot.position.x, arenaCenter.position.y + .1f, actorRoot.position.z));
            warning.SetPosition(1, lockedPoint + Vector3.up * .1f);
        }
        else
        {
            warning.loop = true;
            warning.positionCount = 64;
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI * 2 / 64;
                warning.SetPosition(i, lockedPoint + new Vector3(Mathf.Cos(angle), .12f, Mathf.Sin(angle)) *
                    (attack == AttackKind.Pool ? poolRadius : .7f));
            }
        }
        effects.PlayCue(MoYanCombatEffects.GatherCue);
    }

    private void ExecuteAttack()
    {
        warning.enabled = false;
        if (attack == AttackKind.Projectile)
        {
            shots = IsSecondPhase ? 3 : 1;
            shotTimer = 0;
            SetStage(Stage.Volley, 2, IdleState);
        }
        else if (attack == AttackKind.Dive)
        {
            diveStart = actorRoot.position;
            diveEnd = lockedPoint + Vector3.up * 1.3f;
            Vector3 direction = (diveEnd - diveStart).normalized;
            diveEnd += direction * 3;
            actorRoot.rotation = Quaternion.LookRotation(direction);
            diveHit = false;
            SetStage(Stage.Dive, diveDuration, StrikeState);
            effects.PlayCue(MoYanCombatEffects.DiveCue);
        }
        else
        {
            var pool = AttackVisual("InkPool", PrimitiveType.Cylinder, lockedPoint + Vector3.up * .04f,
                new Vector3(poolRadius * 2, .025f, poolRadius * 2));
            pool.AddComponent<MoYanAttack>().Initialize(this, Vector3.zero, poolDamage, poolLifetime, poolRadius);
            BrushInkEffect.Play(BrushTechnique.Bomb, pool.transform.position, poolRadius, Vector3.up);
            Recover();
        }
    }

    private GameObject AttackVisual(string name, PrimitiveType type, Vector3 point, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(attacksRoot, false);
        go.transform.position = point;
        go.transform.localScale = scale;
        var collider = go.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        go.GetComponent<Renderer>().sharedMaterial = inkMaterial;
        return go;
    }

    private void SpawnProjectile()
    {
        Vector3 direction = (lockedPoint + Vector3.up - actorRoot.position).normalized;
        var projectile = AttackVisual("InkProjectile", PrimitiveType.Sphere,
            actorRoot.position + direction * 2.5f, Vector3.one * .65f);
        var trail = projectile.AddComponent<TrailRenderer>();
        trail.sharedMaterial = ribbonMaterial;
        trail.time = .5f;
        trail.startWidth = .6f;
        trail.endWidth = 0;
        trail.startColor = new Color(.015f, .035f, .04f, .9f);
        trail.endColor = new Color(.02f, .04f, .045f, 0);
        projectile.AddComponent<MoYanAttack>().Initialize(this, direction * projectileSpeed, projectileDamage, 5, .3f);
    }

    private void Recover() => SetStage(Stage.Recovery, recoveryDuration, IdleState);

    private void ExposeWeakPoint()
    {
        weakPointOffered = true;
        SetStage(Stage.WeakPoint, weakPointDuration, WeakState);
        Vector3 towardPlayer = Player.transform.position - actorRoot.position;
        towardPlayer.y = 0;
        Vector3 gap = Vector3.Lerp(actorRoot.position, Player.transform.position, .65f);
        gap.y = Player.transform.position.y + 1.2f;
        repairTarget.transform.position = gap;
        repairTarget.transform.rotation = Quaternion.LookRotation(towardPlayer);
        repairTarget.gameObject.SetActive(true);
        repairTarget.GetComponent<BrushCombatTarget>().vulnerable = true;
        effects.PlayCue(MoYanCombatEffects.WeakPointCue);
    }

    private void SetStage(Stage next, float duration, string animation)
    {
        stage = next;
        elapsed = 0;
        remaining = duration;
        warning.enabled = false;
        bodyTarget.vulnerable = next == Stage.Telegraph || next == Stage.Recovery || next == Stage.WeakPoint || next == Stage.Hit;
        actorAnimator.speed = next == Stage.Dive ? strikeLength / duration :
            next == Stage.Telegraph && attack == AttackKind.Dive ? windupLength / duration :
            next == Stage.WeakPoint ? weakLength / duration :
            next == Stage.Hit ? recoilLength / Mathf.Min(duration, recoilLength) : 1;
        actorAnimator.CrossFadeInFixedTime(animation, .12f, 0);
    }

    private void FacePlayer()
    {
        Vector3 direction = Player.transform.position - actorRoot.position;
        direction.y = 0;
        if (direction.sqrMagnitude > .01f)
            actorRoot.rotation = Quaternion.RotateTowards(actorRoot.rotation, Quaternion.LookRotation(direction), 100 * Time.deltaTime);
    }

    private void OnBodyHit(BrushTechnique technique, Vector3 point)
    {
        if (!IsFighting) return;
        DamageBoss(technique == BrushTechnique.Slash ? slashDamage : bombDamage, .75f);
    }

    private void OnRepairHit(BrushTechnique technique, Vector3 point)
    {
        if (stage != Stage.WeakPoint) return;
        repairTarget.gameObject.SetActive(false);
        Player.Heal(repairHealing);
        DamageBoss(repairDamage, staggerDuration);
    }

    private void DamageBoss(int amount, float stagger)
    {
        Health = Mathf.Max(0, Health - amount);
        CameraShake.Shake(.18f, .18f);
        if (Health == 0) { WinBattle(); return; }
        repairTarget.gameObject.SetActive(false);
        SetStage(Stage.Hit, stagger, HitState);
        effects.PlayCue(MoYanCombatEffects.RecoilCue);
    }

    private void OnPlayerDamaged()
    {
        flashRemaining = .2f;
        hud.ShowDamage();
        playerAnimator.CrossFadeInFixedTime(PlayerHitState, .05f, 0);
        CameraShake.Shake(.26f, .24f);
    }

    private void OnPlayerDied()
    {
        BrushGameManager.Instance?.CancelDrawing();
        ClearAttacks();
        Player.EndCombat();
        repairTarget.gameObject.SetActive(false);
        SetStage(Stage.Defeat, 1.5f, IdleState);
        LockControls(PlayerControlChannel.Gameplay);
        playerAnimator.Play(PlayerDeathState, 0, 0);
        cameraController.UseDialogueView();
        view.transform.position = Player.transform.position + new Vector3(-3, 1.6f, -4);
        view.transform.LookAt(Player.transform.position + Vector3.up * .5f);
        foreach (var renderer in playerAnimator.GetComponentsInChildren<Renderer>()) renderer.forceRenderingOff = false;
        hud.ShowDamage();
    }

    private void WinBattle()
    {
        BrushGameManager.Instance?.CancelDrawing();
        ClearAttacks();
        Player.EndCombat();
        repairTarget.gameObject.SetActive(false);
        SetStage(Stage.Victory, victoryDuration, HitState);
        effects.enabled = false;
        LockControls(PlayerControlChannel.Gameplay);
        cameraController.UseDialogueView();
        foreach (var renderer in actorAnimator.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            originalMaterials.Add(renderer, renderer.sharedMaterials);
            var materials = new Material[renderer.sharedMaterials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                Material source = renderer.sharedMaterials[i];
                var material = new Material(dissolveShader);
                // 当前 MoYan.glb 使用 glTF-pbrMetallicRoughness 材质属性。
                material.SetTexture("_BaseMap", source.GetTexture("baseColorTexture"));
                material.SetColor("_BaseColor", source.GetColor("baseColorFactor"));
                materials[i] = material;
                dissolvingMaterials.Add(material);
            }
            renderer.sharedMaterials = materials;
        }
        var rainController = RainEffectController.Instance;
        if (rainController != null)
        {
            rainController.StopRain();
            rainController.StartRain(1f, dissolveDuration, cinematicCamera: view);
        }
        var rain = new GameObject("GoldenMemoryRain");
        rain.transform.SetParent(transform, false);
        rain.transform.position = actorRoot.position + Vector3.up * 3;
        goldRain = rain.AddComponent<ParticleSystem>();
        var main = goldRain.main;
        main.startLifetime = 2.5f;
        main.startSpeed = .2f;
        main.startSize = .065f;
        main.startColor = new Color(1, .79f, .32f, .8f);
        main.gravityModifier = .12f;
        main.maxParticles = 1400;
        var emission = goldRain.emission;
        emission.rateOverTime = 180;
        var shape = goldRain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(13, 3, 7);
        goldRain.GetComponent<ParticleSystemRenderer>().sharedMaterial = goldMaterial;
        StoryProgressionManager.Instance.SetFlag(StoryFlagKeys.MOYAN_DEFEATED, true);
        NPCGameStateManager.Instance.SaveNow();
    }

    private void CinematicCamera(float t, bool victory)
    {
        float reveal = victory ? Mathf.InverseLerp(dissolveDuration, victoryDuration, elapsed) : 0f;
        Vector3 offset = victory ? elapsed < dissolveDuration
            ? Vector3.Lerp(new Vector3(-11, 7, -15), new Vector3(-14, 9, -22), elapsed / dissolveDuration)
            : Vector3.Lerp(new Vector3(-14, 9, -22), new Vector3(-28, 19, -45), Mathf.SmoothStep(0, 1, reveal)) :
            Vector3.Lerp(new Vector3(11, 7, -24), new Vector3(-7, 5, -17), t);
        view.transform.position = arenaCenter.position + offset;
        view.transform.LookAt(victory ? Vector3.Lerp(actorRoot.position, arenaCenter.position + new Vector3(0, 10, 28),
            Mathf.SmoothStep(0, 1, reveal)) : actorRoot.position);
        view.fieldOfView = 52;
    }

    public void SkipCinematic()
    {
        if (stage == Stage.Entrance) StartFighting();
        else if (stage == Stage.Victory) FinishVictory();
    }

    private void FinishVictory()
    {
        actorRoot.gameObject.SetActive(false);
        RainEffectController.Instance?.StopRain();
        weather.SetClearAmount(1f);
        if (goldRain != null) goldRain.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        resultReady = true;
    }

    public void ConfirmResult()
    {
        if (!resultReady) return;
        if (stage == Stage.Defeat) { ResetEncounter(); BeginEncounter(); }
        else LeaveBattle();
    }

    public void LeaveBattle()
    {
        if (!resultReady) return;
        ResetEncounter();
        var rig = PlayerRigService.Active;
        rig.SetPose(exitPoint.position, exitPoint.rotation);
        rig.ForceReset();
        NPCGameStateManager.Instance.CaptureCheckpoint();
        NPCGameStateManager.Instance.SaveNow();
    }

    public void ReturnToMenu()
    {
        if (!resultReady) return;
        LeaveBattle();
        FindFirstObjectByType<MenuButtonManager>().ReturnToMenu();
    }

    private void LockControls(PlayerControlChannel channels)
    {
        if (inputLock == channels) return;
        PlayerControlGate.Release(PlayerControlSource.BossEncounter);
        inputLock = channels;
        if (channels != PlayerControlChannel.None) PlayerControlGate.Acquire(PlayerControlSource.BossEncounter, channels);
        CursorController.SetUIMode(channels == PlayerControlChannel.Gameplay);
    }

    private void ClearAttacks()
    {
        foreach (Transform child in attacksRoot)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
        warning.enabled = false;
    }

    private void ResetEncounter()
    {
        ClearAttacks();
        LockControls(PlayerControlChannel.None);
        Player?.EndCombat();
        actorRoot.gameObject.SetActive(false);
        effects.enabled = true;
        repairTarget.gameObject.SetActive(false);
        bodyTarget.vulnerable = false;
        foreach (var pair in originalMaterials) if (pair.Key != null) pair.Key.sharedMaterials = pair.Value;
        originalMaterials.Clear();
        foreach (var material in dissolvingMaterials) Destroy(material);
        dissolvingMaterials.Clear();
        if (goldRain != null) Destroy(goldRain.gameObject);
        if (cameraController != null && !cameraController.enabled) cameraController.RestoreGameplayView();
        if (playerAnimator != null) playerAnimator.Play(PlayerStandingState, 0, 0);
        if (playerSkins != null) foreach (var skin in playerSkins) skin.SetPropertyBlock(null);
        flashRemaining = 0;
        hud.ClearDamage();
        if (view != null) CameraShake.Stop(view);
        stage = Stage.Dormant;
        Health = maximumHealth;
        attackIndex = 0;
        resultReady = false;
    }

    private void OnDestroy()
    {
        StoryProgressionManager.OnProgressChanged -= OnProgressChanged;
        if (Player != null) { Player.Damaged -= OnPlayerDamaged; Player.Died -= OnPlayerDied; }
        LockControls(PlayerControlChannel.None);
        if (playerSkins != null) foreach (var skin in playerSkins) if (skin != null) skin.SetPropertyBlock(null);
        foreach (var material in dissolvingMaterials) Destroy(material);
        if (Instance == this) Instance = null;
    }
}
