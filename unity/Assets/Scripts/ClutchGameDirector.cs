using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using C9ClutchOperator.Core.Engines;
using C9ClutchOperator.Core.Models;

namespace C9ClutchOperator.Unity
{
    public enum GamePhase
    {
        Attract,        // Waiting for booth player
        ReflexFlick,    // 0s - 25s: Drone flicks, streak multipliers
        TacticalCall,   // 25s - 40s: 3 rapid macro callouts under 3s fuse
        ClutchDefuse,   // 40s - 60s: Core defusal buzzer-beater + peeker bots
        InitialsEntry,  // Arcade 3-letter initials [ A ] [ C ] [ E ]
        Results         // Aim DNA Scorecard + Top 10 Leaderboard
    }

    public class TacticalCardOption
    {
        public string Key { get; }
        public string Title { get; }
        public bool IsOptimal { get; }
        public string Rationale { get; }

        public TacticalCardOption(string key, string title, bool isOptimal, string rationale)
        {
            Key = key;
            Title = title;
            IsOptimal = isOptimal;
            Rationale = rationale;
        }
    }

    public class TacticalCallScenario
    {
        public string Situation { get; }
        public string RuleTip { get; }
        public IReadOnlyList<TacticalCardOption> Options { get; }

        public TacticalCallScenario(string situation, string ruleTip, IReadOnlyList<TacticalCardOption> options)
        {
            Situation = situation;
            RuleTip = ruleTip;
            Options = options;
        }
    }

    /// <summary>
    /// Master director orchestrating the complete 60-second Cloud9 Clutch Protocol booth experience.
    /// Manages Phase 1 (Reflex Flicks), Phase 2 (Tactical 3-Card Fuse), Phase 3 (Hold Defuse & Peeker Duels),
    /// Audio Tension (Heartbeat + Siren), Persistent Leaderboard, and the post-run Aim DNA Scorecard.
    /// </summary>
    public class ClutchGameDirector : MonoBehaviour
    {
        [Header("Phase Timings")]
        [SerializeField] private float matchDurationSeconds = 60f;
        [SerializeField] private float reflexPhaseDuration = 25f;
        [SerializeField] private float tacticalPhaseDuration = 15f; // 25s to 40s
        [SerializeField] private float inactivityTimeoutSeconds = 14f;

        [Header("Cover & Spawn Points")]
        [SerializeField] private Transform[] droneSpawnPoints;
        [SerializeField] private TargetDrone dronePrefab;
        [SerializeField] private int dronePoolSize = 8;

        [Header("Weapon & Camera References")]
        [SerializeField] private ClutchRaycastShooter shooter;

        // Core Engines
        private readonly ClutchScoringEngine _scoringEngine = new();
        private readonly List<FlickBenchmarkResult> _benchmarks = new();
        private readonly Queue<TargetDrone> _dronePool = new();
        private BoothLeaderboardManager _leaderboard;
        private SessionSummary _lastSessionSummary;
        private FlickBenchmarkResult _bestFlick;
        private readonly List<Vector2> _bestFlickSamplesNormalized = new();

        // Runtime State
        private GamePhase _currentPhase = GamePhase.Attract;
        private float _matchTimer = 60f;
        private float _lastInputTime;
        private Coroutine _spawnRoutine;
        private int _phase1HitsCount = 0;

        // Toast Feedback
        private string _lastToast = "";
        private float _lastToastTime = -10f;
        private bool _lastToastIsHit = false;

        // Phase 2: Tactical Calls
        private readonly List<TacticalCallScenario> _tacticalScenarios = new();
        private int _currentTacticalIndex = 0;
        private float _tacticalFuseTimer = 4.0f;
        private bool _tacticalAnsweredThisRound = false;

        // Phase 3: Clutch Defuse & Hostile Peeker Duels
        private float _defuseProgress = 0f;
        private const float DefuseRequiredTime = 4.2f;
        private bool _isDefusing = false;
        private bool _defuseSuccess = false;
        private TargetDrone _activePeeker;
        private Transform _quantumCoreOrb;
        private bool _tick25Passed, _tick50Passed, _tick75Passed;

        // Initials Entry State
        // Initials Entry State (Starts blank '___' to prevent booth spam; uncompleted runs discard)
        private readonly char[] _initials = new char[] { '_', '_', '_' };
        private int _selectedInitialIndex = 0;
        private float _initialsCountdown = 15f;
        private bool _hasUserEnteredInitials = false;

        // Kiosk & Operator Reliability
        private float _operatorExitHoldTime = 0f;

        // Audio Tension Synthesizer
        private AudioSource _audioSource;
        private AudioClip _heartbeatClip;
        private AudioClip _sirenBeepClip;
        private AudioClip _milestoneClickClip;
        private AudioClip _peekerShotClip;
        private AudioClip _peekerLockClip;
        private AudioClip _crowdCheerClip;
        private float _lastHeartbeatTime = 0f;
        private float _lastSirenBeepTime = 0f;
        private float _lastLockToneTime = 0f;

        public static ClutchGameDirector Instance { get; private set; }
        public GamePhase CurrentPhase => _currentPhase;
        public float RemainingTime => Mathf.Max(0f, _matchTimer);
        public int CurrentScore => _scoringEngine.CurrentScore;
        public double CurrentMultiplier => _scoringEngine.StreakMultiplier;
        public OperatorRank CurrentRank => _scoringEngine.CurrentRank;
        public IReadOnlyList<FlickBenchmarkResult> Benchmarks => _benchmarks;

        private void Awake()
        {
            Instance = this;
            string leaderboardPath = Path.Combine(Application.persistentDataPath, "c9_booth_leaderboard.json");
            _leaderboard = new BoothLeaderboardManager(leaderboardPath);

            // Sanitize hierarchy: purge any lingering or duplicate prototype drones from the scene
            var prototypes = FindObjectsByType<TargetDrone>(FindObjectsInactive.Include);
            foreach (var p in prototypes)
            {
                if (p.transform.parent != transform)
                {
                    Destroy(p.gameObject);
                }
            }

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;

            _heartbeatClip = CreateProceduralTone(110, 0.12f, 0.8f);
            _sirenBeepClip = CreateProceduralTone(950, 0.15f, 0.4f);
            _milestoneClickClip = CreateProceduralTone(1480, 0.045f, 0.75f);
            _peekerLockClip = CreateProceduralTone(640, 0.08f, 0.55f);
            _peekerShotClip = CreateProceduralTone(160, 0.28f, 0.9f);
            _crowdCheerClip = CreateProceduralVictoryStinger(2.2f, 0.8f);

            var coreObj = GameObject.Find("Arena_Geometry/Core_Pedestal/QuantumCore") ?? GameObject.Find("QuantumCore");
            if (coreObj != null) _quantumCoreOrb = coreObj.transform;

            SetupTacticalScenarios();
            EnsureSpawnPoints();
            InitializeDronePool();
        }

        private void Start()
        {
            if (shooter == null) shooter = FindAnyObjectByType<ClutchRaycastShooter>();
            if (shooter != null)
            {
                shooter.OnShotFired += HandleShotFired;
                shooter.OnFlickEvaluated += HandleFlickEvaluated;
                shooter.OnFlickWithTrajectory += HandleFlickWithTrajectory;
            }

            StartMatch();
        }

        private void Update()
        {
            TrackInputActivity();

            // Kiosk Emergency Operator Exit: Hold Ctrl + Shift + Q for 3.0s
            if (Keyboard.current != null &&
                Keyboard.current.ctrlKey.isPressed &&
                Keyboard.current.shiftKey.isPressed &&
                Keyboard.current.qKey.isPressed)
            {
                _operatorExitHoldTime += Time.unscaledDeltaTime;
                if (_operatorExitHoldTime >= 3.0f)
                {
                    Debug.Log("<color=red><b>[KIOSK]</b> Operator emergency exit triggered (Ctrl+Shift+Q 3s hold). Quitting application.</color>");
                    Application.Quit();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#endif
                }
            }
            else
            {
                _operatorExitHoldTime = 0f;
            }

            // Booth Operator / Debug Screenshot (F12)
            if (Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame)
            {
                CaptureScreenshot();
            }

            // Kiosk Cursor Lock Discipline
            if (_currentPhase == GamePhase.Results || _currentPhase == GamePhase.InitialsEntry)
            {
                if (Cursor.lockState != CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
            else
            {
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }

            if (_currentPhase == GamePhase.InitialsEntry)
            {
                UpdateInitialsEntryPhase();
                return;
            }

            if (_currentPhase == GamePhase.Results)
            {
                if (Time.time - _lastInputTime > inactivityTimeoutSeconds)
                {
                    StartMatch();
                    return;
                }

                if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                {
                    StartMatch();
                    return;
                }
                return;
            }

            // Kiosk Mid-Match Idle Watchdog: 20s without input -> abort back to attract restart
            if (Time.time - _lastInputTime > 20.0f)
            {
                Debug.Log("<color=yellow><b>[KIOSK]</b> Mid-match idle timeout (20s). Aborting to ready state.</color>");
                StartMatch();
                return;
            }

            _matchTimer -= Time.deltaTime;
            float elapsed = matchDurationSeconds - _matchTimer;

            // Final 10 seconds siren alert beep
            if (_matchTimer <= 10.0f && _matchTimer > 0f && Time.time - _lastSirenBeepTime >= 1.0f)
            {
                _lastSirenBeepTime = Time.time;
                _audioSource.PlayOneShot(_sirenBeepClip, 0.45f);
                FixedClutchCameraController.Instance?.TriggerScreenShake(0.04f);
            }

            // Phase State Transitions
            if (_currentPhase == GamePhase.ReflexFlick && elapsed >= reflexPhaseDuration)
            {
                TransitionToPhase(GamePhase.TacticalCall);
            }
            else if (_currentPhase == GamePhase.TacticalCall)
            {
                UpdateTacticalPhase();
                if (elapsed >= (reflexPhaseDuration + tacticalPhaseDuration))
                {
                    TransitionToPhase(GamePhase.ClutchDefuse);
                }
            }
            else if (_currentPhase == GamePhase.ClutchDefuse)
            {
                UpdateClutchDefusePhase();
            }

            if (_matchTimer <= 0f && _currentPhase != GamePhase.Results && _currentPhase != GamePhase.InitialsEntry)
            {
                _matchTimer = 0f;
                TransitionToPhase(GamePhase.InitialsEntry);
            }
        }

        public void StartMatch()
        {
            _scoringEngine.ResetSession();
            _benchmarks.Clear();
            _bestFlick = null;
            _bestFlickSamplesNormalized.Clear();
            _lastSessionSummary = null;
            _matchTimer = matchDurationSeconds;
            _defuseProgress = 0f;
            _defuseSuccess = false;
            _currentTacticalIndex = 0;
            _lastInputTime = Time.time;
            _phase1HitsCount = 0;
            _tick25Passed = false;
            _tick50Passed = false;
            _tick75Passed = false;
            _activePeeker = null;
            _lastLockToneTime = -10f;

            TransitionToPhase(GamePhase.ReflexFlick);
            Debug.Log("<color=#00A3E0><b>[MATCH START]</b> 60s Clutch Protocol Live!</color>");
            SpawnRandomDrone(3.8f);
        }

        private void TransitionToPhase(GamePhase nextPhase)
        {
            _currentPhase = nextPhase;

            if (_spawnRoutine != null)
            {
                StopCoroutine(_spawnRoutine);
                _spawnRoutine = null;
            }

            switch (_currentPhase)
            {
                case GamePhase.ReflexFlick:
                    _spawnRoutine = StartCoroutine(ReflexSpawnerRoutine());
                    break;

                case GamePhase.TacticalCall:
                    RecycleAllDrones();
                    _lastToast = ""; // Clear lingering reflex toast so it never collides with briefing
                    _currentTacticalIndex = 0;
                    _tacticalFuseTimer = 4.0f;
                    _tacticalAnsweredThisRound = false;
                    break;

                case GamePhase.ClutchDefuse:
                    _spawnRoutine = StartCoroutine(ClutchPeekerRoutine());
                    _defuseProgress = 0f;
                    break;

                case GamePhase.InitialsEntry:
                    RecycleAllDrones();
                    _initials[0] = '_';
                    _initials[1] = '_';
                    _initials[2] = '_';
                    _selectedInitialIndex = 0;
                    _initialsCountdown = 15f;
                    _hasUserEnteredInitials = false;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    break;

                case GamePhase.Results:
                    RecycleAllDrones();
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    break;
            }
        }

        private void RecordSessionToLeaderboard(string tag = "C9_ACE")
        {
            try
            {
                _lastSessionSummary = _scoringEngine.FinalizeSession(Guid.NewGuid().ToString(), tag, _scoringEngine.History);
                _leaderboard.RecordSession(_lastSessionSummary);
                Debug.Log($"<color=#00F0FF><b>[LEADERBOARD]</b> Saved run to disk: Tag {tag} | Score {_lastSessionSummary.TotalScore} | Rank {_lastSessionSummary.FinalRank}</color>");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Leaderboard] Storage write notice: {ex.Message}");
            }
        }

        private void ConfirmInitials()
        {
            // Reject confirmation if user hasn't typed all 3 letters
            if (_initials[0] == '_' || _initials[1] == '_' || _initials[2] == '_')
            {
                return;
            }

            string playerTag = $"C9_{new string(_initials)}";
            RecordSessionToLeaderboard(playerTag);
            TransitionToPhase(GamePhase.Results);
        }

        #region Phase 1: Reflex
        private Vector3 _lastSpawnDirection = Vector3.zero;

        private Vector3 CalculateOffCenterSpawnPosition(Camera cam, float minAngleDeg, float maxAngleDeg, out float calculatedAngle, out string dirName, out float prevDiff)
        {
            if (cam == null) cam = Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : new Vector3(0f, 1.6f, -7f);
            Vector3 camFwd = cam != null ? cam.transform.forward : Vector3.forward;

            Vector3 chosenPos = Vector3.zero;
            calculatedAngle = 0f;
            dirName = "Unknown";
            prevDiff = 0f;

            for (int attempt = 0; attempt < 30; attempt++)
            {
                float z = UnityEngine.Random.Range(12.5f, 15.5f);
                float distZ = z - camPos.z; // ~19.5m - 22.5m

                // Pick a target angle strictly in [minAngleDeg, maxAngleDeg]
                float targetAngleDeg = UnityEngine.Random.Range(minAngleDeg, maxAngleDeg);
                float targetAngleRad = targetAngleDeg * Mathf.Deg2Rad;
                float radialDist = distZ * Mathf.Tan(targetAngleRad);

                // Angle around the circle (random direction: left, right, up, down)
                float phi = UnityEngine.Random.Range(0f, 360f) * Mathf.Deg2Rad;
                float x = camPos.x + radialDist * Mathf.Cos(phi);
                float y = camPos.y + radialDist * Mathf.Sin(phi);

                // Enforce strict constraints:
                // Never X == 0 (must be at least 3.2m left or right)
                if (Mathf.Abs(x) < 3.2f)
                {
                    x = (x >= 0 ? 1f : -1f) * UnityEngine.Random.Range(3.5f, 5.2f);
                }
                // Never Y == camera height (1.6m). Keep Y between 2.5m and 5.2m so it's elevated and off-axis
                if (y < 2.5f) y = UnityEngine.Random.Range(2.6f, 4.2f);
                if (y > 5.4f) y = UnityEngine.Random.Range(4.2f, 5.2f);

                chosenPos = new Vector3(x, y, z);
                Vector3 toSpawn = chosenPos - camPos;
                calculatedAngle = Vector3.Angle(camFwd, toSpawn);

                if (calculatedAngle >= minAngleDeg - 0.5f && calculatedAngle <= maxAngleDeg + 1.0f)
                {
                    if (_lastSpawnDirection != Vector3.zero)
                    {
                        prevDiff = Vector3.Angle(_lastSpawnDirection, toSpawn);
                        if (prevDiff < 8.0f) continue; // At least 8 degrees from previous spawn
                    }
                    else
                    {
                        prevDiff = calculatedAngle;
                    }

                    _lastSpawnDirection = toSpawn;
                    string hDir = x > 0 ? "Right" : "Left";
                    string vDir = y > 3.6f ? "High" : "Low";
                    dirName = $"{hDir}-{vDir}";
                    return chosenPos;
                }
            }

            // Guaranteed deterministic fallback within band (e.g. 13 degrees)
            float fallbackSign = (_lastSpawnDirection.x > 0) ? -1f : 1f;
            float fbX = fallbackSign * (minAngleDeg < 18f ? 4.2f : 7.2f);
            float fbY = 3.6f;
            float fbZ = 14.0f;
            chosenPos = new Vector3(fbX, fbY, fbZ);
            Vector3 fbDir = chosenPos - camPos;
            calculatedAngle = Vector3.Angle(camFwd, fbDir);
            prevDiff = _lastSpawnDirection != Vector3.zero ? Vector3.Angle(_lastSpawnDirection, fbDir) : calculatedAngle;
            _lastSpawnDirection = fbDir;
            dirName = fallbackSign > 0 ? "Right-Mid" : "Left-Mid";
            return chosenPos;
        }

        private IEnumerator ReflexSpawnerRoutine()
        {
            EnsureSpawnPoints();
            _lastSpawnDirection = Vector3.zero;

            while (_currentPhase == GamePhase.ReflexFlick)
            {
                Camera cam = Camera.main;
                Vector3 camPos = cam != null ? cam.transform.position : new Vector3(0f, 1.6f, -7f);

                // Stage 1 (Hits 0 - 4): Warmup & Calibration -> 10 to 16 degrees off-center, strictly 1 live drone at a time, 3.8s lifetime
                if (_phase1HitsCount < 5)
                {
                    Vector3 spawnPos = CalculateOffCenterSpawnPosition(cam, 10.0f, 16.0f, out float angle, out string dirName, out float prevDiff);
                    Debug.Log($"<color=#00FFFF><b>[SPAWN]</b> Stage 1 Drone spawned at ({spawnPos.x:F2}, {spawnPos.y:F2}, {spawnPos.z:F2}) | Angle from Crosshair: {angle:F1}° (Direction: {dirName}) | Prev Angle Diff: {prevDiff:F1}° | Lifetime: 3.8s</color>");

                    TargetDrone spawnedDrone = SpawnDroneAtPosition(spawnPos, Quaternion.LookRotation(camPos - spawnPos), 3.8f);

                    // Strictly ONE live drone at a time in Stage 1
                    while (spawnedDrone != null && spawnedDrone.IsAlive && _currentPhase == GamePhase.ReflexFlick)
                    {
                        yield return null;
                    }
                    if (_currentPhase != GamePhase.ReflexFlick) yield break;
                    yield return new WaitForSeconds(0.40f);
                }
                // Stage 2 (Hits 5 - 9): Intermediate Pacing -> 18 to 25 degrees off-center, 2.8s lifetime
                else if (_phase1HitsCount < 10)
                {
                    Vector3 spawnPos = CalculateOffCenterSpawnPosition(cam, 18.0f, 25.0f, out float angle, out string dirName, out float prevDiff);
                    Debug.Log($"<color=#00FFFF><b>[SPAWN]</b> Stage 2 Drone spawned at ({spawnPos.x:F2}, {spawnPos.y:F2}, {spawnPos.z:F2}) | Angle from Crosshair: {angle:F1}° (Direction: {dirName}) | Prev Angle Diff: {prevDiff:F1}° | Lifetime: 2.8s</color>");

                    TargetDrone spawnedDrone = SpawnDroneAtPosition(spawnPos, Quaternion.LookRotation(camPos - spawnPos), 2.8f);

                    while (spawnedDrone != null && spawnedDrone.IsAlive && _currentPhase == GamePhase.ReflexFlick)
                    {
                        yield return null;
                    }
                    if (_currentPhase != GamePhase.ReflexFlick) yield break;
                    yield return new WaitForSeconds(0.35f);
                }
                // Stage 3 (Hits 10+): Flow State & Multiplier Scaling -> 20 to 30 degrees, fast 2.0s lifetime
                else
                {
                    Vector3 spawnPos = CalculateOffCenterSpawnPosition(cam, 20.0f, 30.0f, out float angle, out string dirName, out float prevDiff);
                    Debug.Log($"<color=#00FFFF><b>[SPAWN]</b> Stage 3 Drone spawned at ({spawnPos.x:F2}, {spawnPos.y:F2}, {spawnPos.z:F2}) | Angle from Crosshair: {angle:F1}° (Direction: {dirName}) | Prev Angle Diff: {prevDiff:F1}° | Lifetime: 2.0s</color>");

                    SpawnDroneAtPosition(spawnPos, Quaternion.LookRotation(camPos - spawnPos), 2.0f);
                    yield return new WaitForSeconds(1.1f);
                }
            }
        }

        private Transform GetSpawnPointByName(string name)
        {
            if (droneSpawnPoints == null) return null;
            return droneSpawnPoints.FirstOrDefault(sp => sp != null && sp.name == name);
        }

        private TargetDrone SpawnDroneAtPosition(Vector3 position, Quaternion rotation, float lifetime)
        {
            if (_dronePool.Count == 0) return null;

            var drone = _dronePool.Dequeue();
            drone.Spawn(position, rotation, lifetime);

            drone.OnEliminated += HandleDroneEliminated;
            drone.OnExpired += HandleDroneExpired;

            shooter?.NotifyTargetSpawned(position, 28f);
            return drone;
        }

        private void SpawnSpecificDrone(Transform spawnPoint, float lifetime)
        {
            if (spawnPoint == null) return;
            SpawnDroneAtPosition(spawnPoint.position, spawnPoint.rotation, lifetime);
        }
        #endregion

        #region Phase 2: Tactical Calls
        private void SetupTacticalScenarios()
        {
            _tacticalScenarios.Clear();
            var masterPool = BuildMasterTacticalLibrary();

            // Shuffle the 24-scenario master library using Fisher-Yates
            for (int i = masterPool.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (masterPool[i], masterPool[j]) = (masterPool[j], masterPool[i]);
            }

            // Draw 3 unique randomized scenarios for this match
            for (int i = 0; i < 3 && i < masterPool.Count; i++)
            {
                _tacticalScenarios.Add(masterPool[i]);
            }
        }

        private List<TacticalCallScenario> BuildMasterTacticalLibrary()
        {
            var pool = new List<TacticalCallScenario>(24);

            pool.Add(CreateScenario("Two enemies spotted on A-Site. Quantum Core dropped at B.", "Rule: Core dropped far away = Rotate and secure site.",
                new("Rotate to Secure B", true, "Secures the dropped objective before attackers recover it."),
                new("Hold A Crossfire", false, "Leaves B-site wide open for recovery."),
                new("Dry Push A-Site Alone", false, "Reckless rush into enemy crossfire.")));

            pool.Add(CreateScenario("Hostile railgun sniper pinning the main hallway. 10s remain.", "Rule: Sniper in hallway = Deploy smoke and cross safely.",
                new("Deploy Smoke Screen", true, "Blocks sniper sightline and allows safe site entry."),
                new("Dry Jump Peek", false, "Exposes your head directly to sniper crosshair."),
                new("Wait in Spawn", false, "Runs the match timer down to zero.")));

            pool.Add(CreateScenario("Enemy footsteps heard directly behind you while planting.", "Rule: Flank audio cue = Turn and eliminate threat.",
                new("Turn 180° & Win Duel", true, "Eliminates immediate flank before resuming plant."),
                new("Ignore & Keep Arming", false, "Shot in the back while locked in plant animation."),
                new("Abandon Site Completely", false, "Gives up site control and concedes the round.")));

            pool.Add(CreateScenario("Defusing enemy taps the Quantum Core. Another enemy guards catwalk.", "Rule: 1v2 defuse sound = Quick shoulder peek to check.",
                new("Shoulder Peek Core", true, "Forces defuser off core without exposing body to catwalk."),
                new("Wide Swing Catwalk", false, "Exposes your back to the defuser on site."),
                new("Run Away to Save Gear", false, "Concedes the round without contesting.")));

            pool.Add(CreateScenario("Enemies are rushing with cheap shotguns and pistols.", "Rule: Short-range enemy rush = Keep distance and hold long angles.",
                new("Hold Long Sightline", true, "Outranges short-range weapons with rifle accuracy."),
                new("Rush Tight Corner", false, "Walks directly into close-range shotgun fire."),
                new("Pull Melee Knife Out", false, "Caught weaponless against aggressive swarm.")));

            pool.Add(CreateScenario("You only have a light submachine gun; enemies bought heavy rifles.", "Rule: Outgunned at distance = Ambush from close corners.",
                new("Ambush Close Corner", true, "Forces close fight to eliminate an enemy and steal their rifle."),
                new("Challenge Long Corridor", false, "Submachine gun damage falloff loses at 40 meters."),
                new("Hide in Spawn All Round", false, "Concedes map control and traps your team.")));

            pool.Add(CreateScenario("Blinding flash grenade thrown through the doorway.", "Rule: Flash incoming = Look away to dodge the blind.",
                new("Look Away & Re-Peek", true, "Dodges blinding flash and catches rushing enemies."),
                new("Stare at Flash & Fire", false, "Completely blinded for 2.5 seconds."),
                new("Sprint Forward Blindly", false, "Runs into crosshairs without vision.")));

            pool.Add(CreateScenario("8 seconds remain on clock. 1 enemy hiding unseen on site.", "Rule: Low clock 1v1 = Tap core to force enemy peek.",
                new("Tap Core to Bait Peek", true, "Forces hiding defender to reveal position on sound."),
                new("Check Every Single Corner", false, "Runs the timer down to zero before finding enemy."),
                new("Run Away to Main Lobby", false, "Concedes the round with a defusable core.")));

            pool.Add(CreateScenario("Full enemy squad charging blindly through dense smoke.", "Rule: Enemies rushing smoke = Fire into choke at chest height.",
                new("Fire Into Smoke Choke", true, "Punishes blind runners through the smoke wall."),
                new("Walk Backwards Out of Site", false, "Surrenders site for free without firing a shot."),
                new("Crouch in Center of Smoke", false, "Gets sprayed down blindly by entry attacker.")));

            pool.Add(CreateScenario("You and a wounded teammate trap the last enemy in a 2v1.", "Rule: 2v1 advantage = Hold crossfire so you can trade kills.",
                new("Hold Crossfire Angle", true, "Guarantees instant refrag if enemy attacks teammate."),
                new("Peek One-by-One Separately", false, "Gives enemy two separate 1v1 duels."),
                new("Stack Right Behind Teammate", false, "Lined up together allows enemy double kill.")));

            pool.Add(CreateScenario("Enemy sniper misses his first heavy shot at you.", "Rule: Sniper missed = Close distance while he reloads.",
                new("Close Distance Immediately", true, "Takes ground before sniper can chamber another shot."),
                new("Freeze Still in Open Ground", false, "Gives sniper an easy second lined-up shot."),
                new("Jump Backward in Place", false, "Inaccuracy penalty while airborne.")));

            pool.Add(CreateScenario("Distinct arming sound heard inside the smoke cloud.", "Rule: Arming sound in smoke = Fire directly at audio ping.",
                new("Spray Center of Sound Ping", true, "Interrupts or eliminates vulnerable planter."),
                new("Wait for Smoke to Clear", false, "Allows enemy to complete objective and get in position."),
                new("Throw Secondary Weapon Away", false, "Wastes weapon and gives away position.")));

            pool.Add(CreateScenario("Hostile orbital missile barrage targeting your sector.", "Rule: Explosive strike = Spread out wide to avoid group damage.",
                new("Spread Out Spacing", true, "Limits missile blast to maximum of 1 player."),
                new("Huddle Together in Corner", false, "Allows missile splash to wipe entire squad."),
                new("Charge Forward Into Blast", false, "Guaranteed direct impact death.")));

            pool.Add(CreateScenario("Hostile EMP suppression device deployed behind site wall.", "Rule: EMP device winding up = Destroy it before it pulses.",
                new("Push & Destroy EMP Device", true, "Disables device before 10s countdown finishes."),
                new("Stand Inside Pulse Radius", false, "Suppressed for 8 seconds with zero abilities."),
                new("Throw Weapons on the Ground", false, "Leaves squad defenseless against rush.")));

            pool.Add(CreateScenario("Holding heavy pistol against enemy with full body armor.", "Rule: Heavy pistol eco = Steady head-height pixel angle.",
                new("Hold Head-Height Angle", true, "Enables instant 1-tap elimination against armor."),
                new("Body Spray at Long Range", false, "Low body damage loses to automatic rifle."),
                new("Run and Gun Hipfire", false, "Severe moving inaccuracy spreads shots wildly.")));

            pool.Add(CreateScenario("Heavy footsteps at A-Site, but zero grenades or abilities used.", "Rule: Heavy noise without abilities = Decoy fake! Watch both sites.",
                new("Hold B Site, Check Middle", true, "Prevents fast rotate trap and detects true push."),
                new("All 5 Players Sprint to A", false, "Leaves B-site wide open for real objective."),
                new("Abandon Site Entirely", false, "Gives up site without enemy presence.")));

            pool.Add(CreateScenario("Core armed in open view of the long alley. Hostile squad retaking.", "Rule: Core in open view = Fall back to alley and guard from distance.",
                new("Guard Alley Sightline", true, "Protects core from afar with line of sight denial."),
                new("Crouch Directly on Core", false, "Exposed to all retake angles simultaneously."),
                new("Push Alone Into Enemy Base", false, "Throws post-plant positional advantage.")));

            pool.Add(CreateScenario("Enemy recon sensor dart embeds in the wall beside your cover.", "Rule: Sensor dart spotted = Shoot it before it scans your location.",
                new("Destroy Dart on Wall", true, "Prevents enemy team from scanning your location."),
                new("Sprint Across Open Courtyard", false, "Reveals exact sprint path and destination."),
                new("Stare at Dart While Waiting", false, "Wallbanged through cover by enemy rifles.")));

            pool.Add(CreateScenario("Teammate eliminated at mid; center lane is now open.", "Rule: Center lane lost = Fall back and guard side choke doorways.",
                new("Lock Down Side Doorways", true, "Prevents enemy pincer attack from center flank."),
                new("Solo Sprint Into Mid Revenge", false, "Feeds second consecutive kill to waiting crosshair."),
                new("Hold Initial Site Corner", false, "Allows enemy to take complete center map control.")));

            pool.Add(CreateScenario("Defusing core with 6s left; enemy incendiary grenade landing in 2s.", "Rule: Incendiary incoming = Get halfway, then step off the fire.",
                new("Secure Halfway Checkpoint", true, "Reaches 50% checkpoint before fire forces you off."),
                new("Abandon Core Immediately", false, "Loses all defuse progress with no time to restart."),
                new("Stick Defuse Through Fire", false, "Incendiary pool ticks faster than health pool, eliminating you before 100%.")));

            pool.Add(CreateScenario("Team armed with rapid SMGs; enemy holding long sniper lanes.", "Rule: Close-range weapons = Flash and swarm tight choke.",
                new("Flash & Swarm Tight Choke", true, "Forces close fights where rapid fire beats rifles."),
                new("Take 50-Meter Sniper Duels", false, "Spread cannot contest snipers at long range."),
                new("Save SMGs for Next Round", false, "Runs down match timer without contesting round.")));

            pool.Add(CreateScenario("Ground starts vibrating with an incoming seismic tremor.", "Rule: Ground shaking = Step sideways out of tremor path.",
                new("Step Out of Tremor Path", true, "Avoids rate-of-fire and movement speed debuff."),
                new("Crouch in Place & Reload", false, "Hit by full concussion and dazed for 3 seconds."),
                new("Sprint Forward in Center", false, "Remains inside concussive path.")));

            pool.Add(CreateScenario("Laser tripwire spotted blocking doorway during entry.", "Rule: Tripwire in doorway = Shoot anchor bracket to disable it.",
                new("Shoot Anchor to Clear Wire", true, "Cleanses doorway without alerting enemy radar."),
                new("Walk Directly Through Laser", false, "Revealed and stunned for easy wallbang."),
                new("Rotate to Alternate Chokepoint", false, "Stalls execution and wastes team smoke cover.")));

            pool.Add(CreateScenario("Tiebreak Match Point Decider. Hostiles entrenched on site.", "Rule: Match point decider = Group up and execute coordinated retake.",
                new("Execute Coordinated Retake", true, "Maximizes team sync to break entrenched defense."),
                new("Solo Dry Push Enemy Choke", false, "Flips a coin on aim duels instead of structured teamplay."),
                new("Save Gear for Later", false, "Deciding round! Saving gear guarantees a loss!")));

            return pool;
        }

        private static TacticalCallScenario CreateScenario(string situation, string ruleTip,
            (string Title, bool IsOptimal, string Rationale) optA,
            (string Title, bool IsOptimal, string Rationale) optB,
            (string Title, bool IsOptimal, string Rationale) optC)
        {
            var rawList = new List<(string Title, bool IsOptimal, string Rationale)> { optA, optB, optC };

            // Fisher-Yates shuffle options so optimal answer is randomly distributed across keys [1], [2], [3]
            for (int i = rawList.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (rawList[i], rawList[j]) = (rawList[j], rawList[i]);
            }

            var keyedOptions = new List<TacticalCardOption>(3);
            for (int i = 0; i < 3; i++)
            {
                string key = $"[{i + 1}] {rawList[i].Title.ToUpper()}";
                keyedOptions.Add(new TacticalCardOption(key, rawList[i].Title, rawList[i].IsOptimal, rawList[i].Rationale));
            }

            return new TacticalCallScenario(situation, ruleTip, keyedOptions);
        }

        private void UpdateTacticalPhase()
        {
            if (_currentTacticalIndex >= _tacticalScenarios.Count) return;

            _tacticalFuseTimer -= Time.deltaTime;

            if (!_tacticalAnsweredThisRound)
            {
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
                        SelectTacticalOption(0);
                    else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame)
                        SelectTacticalOption(1);
                    else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame)
                        SelectTacticalOption(2);
                }
            }

            if (_tacticalFuseTimer <= 0f && !_tacticalAnsweredThisRound)
            {
                _scoringEngine.RegisterMiss();
                _lastToast = "⏰ TACTICAL TIMEOUT! 0 PTS";
                _lastToastTime = Time.time;
                _lastToastIsHit = false;
                AdvanceNextTacticalScenario();
            }
        }

        private void SelectTacticalOption(int optionIndex)
        {
            if (_tacticalAnsweredThisRound || _currentTacticalIndex >= _tacticalScenarios.Count) return;
            _tacticalAnsweredThisRound = true;

            var scenario = _tacticalScenarios[_currentTacticalIndex];
            if (optionIndex >= 0 && optionIndex < scenario.Options.Count)
            {
                var choice = scenario.Options[optionIndex];
                if (choice.IsOptimal)
                {
                    int points = _scoringEngine.RegisterBonusPoints(800, $"Optimal call: {choice.Title}");
                    _lastToast = $"✔ OPTIMAL CALL! (+{points})";
                    _lastToastTime = Time.time;
                    _lastToastIsHit = true;
                }
                else
                {
                    _scoringEngine.RegisterMiss();
                    _lastToast = $"✖ SUB-OPTIMAL CALL: {choice.Rationale}";
                    _lastToastTime = Time.time;
                    _lastToastIsHit = false;
                }
            }

            StartCoroutine(DelayAdvanceScenario());
        }

        private IEnumerator DelayAdvanceScenario()
        {
            yield return new WaitForSeconds(1.2f);
            AdvanceNextTacticalScenario();
        }

        private void AdvanceNextTacticalScenario()
        {
            _currentTacticalIndex++;
            _tacticalFuseTimer = 4.0f;
            _tacticalAnsweredThisRound = false;

            if (_currentTacticalIndex >= _tacticalScenarios.Count)
            {
                TransitionToPhase(GamePhase.ClutchDefuse);
            }
        }
        #endregion

        #region Phase 3: Clutch Defusal & Hostile Peeker Duels
        private void UpdateClutchDefusePhase()
        {
            if (_defuseSuccess) return;

            bool holdingDefuse = false;
            if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) holdingDefuse = true;
            if (Mouse.current != null && Mouse.current.rightButton.isPressed) holdingDefuse = true;

            _isDefusing = holdingDefuse;

            if (_isDefusing)
            {
                _defuseProgress += Time.deltaTime / DefuseRequiredTime;

                // Milestone progress ticks (audio clicks at 25%, 50%, 75% for audio readability)
                if (!_tick25Passed && _defuseProgress >= 0.25f)
                {
                    _tick25Passed = true;
                    if (_milestoneClickClip != null) _audioSource.PlayOneShot(_milestoneClickClip, 0.85f);
                }
                if (!_tick50Passed && _defuseProgress >= 0.50f)
                {
                    _tick50Passed = true;
                    if (_milestoneClickClip != null) _audioSource.PlayOneShot(_milestoneClickClip, 0.90f);
                }
                if (!_tick75Passed && _defuseProgress >= 0.75f)
                {
                    _tick75Passed = true;
                    if (_milestoneClickClip != null) _audioSource.PlayOneShot(_milestoneClickClip, 1.0f);
                }

                // Heartbeat tension rate accelerates with defusal progress (0.72s -> 0.22s)
                float heartbeatInterval = Mathf.Lerp(0.72f, 0.22f, _defuseProgress);
                if (Time.time - _lastHeartbeatTime >= heartbeatInterval)
                {
                    _lastHeartbeatTime = Time.time;
                    _audioSource.PlayOneShot(_heartbeatClip, 0.6f + _defuseProgress * 0.45f);
                    FixedClutchCameraController.Instance?.TriggerScreenShake(0.04f + _defuseProgress * 0.06f);
                }

                // Dynamic Quantum Core Orb Pulsing
                if (_quantumCoreOrb != null)
                {
                    float pulse = 1f + 0.35f * _defuseProgress + 0.08f * Mathf.Sin(Time.time * 12f);
                    _quantumCoreOrb.localScale = Vector3.one * pulse;
                }

                if (_defuseProgress >= 1.0f)
                {
                    _defuseProgress = 1.0f;
                    _defuseSuccess = true;
                    int victoryBonus = _scoringEngine.RegisterBonusPoints(3500, "Clutch Defuse Victory");
                    _lastToast = $"🏆 CLUTCH DEFUSE SUCCESS! (+{victoryBonus})";
                    _lastToastTime = Time.time;
                    _lastToastIsHit = true;

                    if (_crowdCheerClip != null) _audioSource.PlayOneShot(_crowdCheerClip, 0.95f);
                    FixedClutchCameraController.Instance?.TriggerTrauma(0.85f);

                    StartCoroutine(VictoryTransitionRoutine());
                }
            }
            else
            {
                // Visible decay when player releases defuse clamp
                _defuseProgress = Mathf.Max(0f, _defuseProgress - Time.deltaTime * 0.22f);
                if (_defuseProgress < 0.75f) _tick75Passed = false;
                if (_defuseProgress < 0.50f) _tick50Passed = false;
                if (_defuseProgress < 0.25f) _tick25Passed = false;
            }

            // Peeker lock-on warning chirp
            if (_activePeeker != null && _activePeeker.IsPeeker)
            {
                float lockProg = _activePeeker.PeekerLockOnProgress;
                float chirpInterval = Mathf.Lerp(0.38f, 0.12f, lockProg);
                if (Time.time - _lastLockToneTime >= chirpInterval)
                {
                    _lastLockToneTime = Time.time;
                    if (_peekerLockClip != null) _audioSource.PlayOneShot(_peekerLockClip, 0.5f + lockProg * 0.45f);
                }
            }
        }

        private IEnumerator ClutchPeekerRoutine()
        {
            // Initial 1.5s setup window before first hostile duel
            yield return new WaitForSeconds(1.5f);

            while (_currentPhase == GamePhase.ClutchDefuse && !_defuseSuccess)
            {
                // Dynamic threat escalation based on defusal progress
                float delay = _defuseProgress > 0.65f
                    ? UnityEngine.Random.Range(1.8f, 2.5f)
                    : UnityEngine.Random.Range(2.4f, 3.6f);

                yield return new WaitForSeconds(delay);
                if (_currentPhase != GamePhase.ClutchDefuse || _defuseSuccess) yield break;

                float lockDuration = _defuseProgress > 0.65f
                    ? UnityEngine.Random.Range(0.85f, 1.05f)
                    : UnityEngine.Random.Range(1.10f, 1.35f);

                float lifetime = lockDuration + 0.4f;
                SpawnPeekerDrone(lifetime, lockDuration);
            }
        }

        private void SpawnPeekerDrone(float lifetime, float lockDuration = 0.95f)
        {
            var spawnPoint = GetFlickSpawnPoint(Camera.main);
            if (spawnPoint == null) return;
            if (_dronePool.Count == 0) return;

            var drone = _dronePool.Dequeue();
            _activePeeker = drone;

            drone.Spawn(spawnPoint.position, spawnPoint.rotation, lifetime, asPeeker: true, lockOnDuration: lockDuration);

            drone.OnEliminated += HandleDroneEliminated;
            drone.OnExpired += HandleDroneExpired;
            drone.OnPeekerFired += HandlePeekerFired;

            shooter?.NotifyTargetSpawned(spawnPoint.position, 28f);
        }

        private void HandlePeekerFired(TargetDrone drone)
        {
            drone.OnPeekerFired -= HandlePeekerFired;
            if (drone == _activePeeker) _activePeeker = null;
            _dronePool.Enqueue(drone);

            // Hostile Peeker shot penalty: -28% defusal progress & streak broken
            _defuseProgress = Mathf.Max(0f, _defuseProgress - 0.28f);
            _scoringEngine.RegisterMiss();

            if (_peekerShotClip != null) _audioSource.PlayOneShot(_peekerShotClip, 1.0f);
            FixedClutchCameraController.Instance?.TriggerTrauma(0.75f);

            _lastToast = "💥 PEEKER PENALTY! -28% DEFUSE & STREAK RESET";
            _lastToastTime = Time.time;
            _lastToastIsHit = false;
        }

        private IEnumerator VictoryTransitionRoutine()
        {
            yield return new WaitForSeconds(1.8f);
            TransitionToPhase(GamePhase.InitialsEntry);
        }
        #endregion

        #region Spawn & Drone Management
        private Transform GetFlickSpawnPoint(Camera cam)
        {
            if (droneSpawnPoints == null || droneSpawnPoints.Length == 0) return null;
            if (cam == null) return droneSpawnPoints[UnityEngine.Random.Range(0, droneSpawnPoints.Length)];

            Vector3 camPos = cam.transform.position;
            Vector3 camFwd = cam.transform.forward;

            // Early calibration wave: spawn directly in primary focal vision (<= 18 degrees)
            if (_phase1HitsCount < 5)
            {
                var focalPoints = droneSpawnPoints
                    .Where(sp => sp != null && Vector3.Angle(camFwd, sp.position - camPos) <= 18f)
                    .ToList();
                if (focalPoints.Count > 0)
                {
                    return focalPoints[UnityEngine.Random.Range(0, focalPoints.Count)];
                }
            }

            // Intermediate & advanced waves: require intentional flick (>= 12 degrees)
            var validPoints = droneSpawnPoints
                .Where(sp => sp != null && Vector3.Angle(camFwd, sp.position - camPos) >= 12f)
                .ToList();

            if (validPoints.Count > 0)
            {
                return validPoints[UnityEngine.Random.Range(0, validPoints.Count)];
            }

            return droneSpawnPoints[UnityEngine.Random.Range(0, droneSpawnPoints.Length)];
        }

        private void SpawnRandomDrone(float lifetime)
        {
            var spawnPoint = GetFlickSpawnPoint(Camera.main);
            if (spawnPoint == null) return;
            if (_dronePool.Count == 0) return;

            var drone = _dronePool.Dequeue();
            drone.Spawn(spawnPoint.position, spawnPoint.rotation, lifetime);

            drone.OnEliminated += HandleDroneEliminated;
            drone.OnExpired += HandleDroneExpired;

            shooter?.NotifyTargetSpawned(spawnPoint.position, 28f);
        }

        private void HandleDroneEliminated(TargetDrone drone, double reactionMs)
        {
            drone.OnEliminated -= HandleDroneEliminated;
            drone.OnExpired -= HandleDroneExpired;
            drone.OnPeekerFired -= HandlePeekerFired;
            if (drone == _activePeeker) _activePeeker = null;
            _dronePool.Enqueue(drone);
            _phase1HitsCount++;

            double accuracy = reactionMs < 250 ? 1.0 : (reactionMs < 400 ? 0.8 : 0.6);
            int delta = _scoringEngine.RegisterHit(accuracy, reactionMs);

            if (reactionMs < 130.0)
            {
                _lastToast = $"🎯 PRE-FIRE HIT! {reactionMs:F0}ms (+{delta})";
            }
            else if (reactionMs <= 600.0)
            {
                _lastToast = $"⚡ HIT! {reactionMs:F0}ms (+{delta})";
            }
            else
            {
                _lastToast = $"SLUGGISH! {reactionMs:F0}ms (+{delta})";
            }

            _lastToastTime = Time.time;
            _lastToastIsHit = reactionMs <= 600.0;
        }

        private void HandleDroneExpired(TargetDrone drone)
        {
            drone.OnEliminated -= HandleDroneEliminated;
            drone.OnExpired -= HandleDroneExpired;
            drone.OnPeekerFired -= HandlePeekerFired;
            if (drone == _activePeeker) _activePeeker = null;
            _dronePool.Enqueue(drone);

            _scoringEngine.RegisterMiss();
            _lastToast = "MISSED! STREAK RESET";
            _lastToastTime = Time.time;
            _lastToastIsHit = false;
        }

        private void HandleShotFired(bool hit, double reactionMs)
        {
            _lastInputTime = Time.time;
            if (!hit)
            {
                _scoringEngine.RegisterMiss();
                _lastToast = "MISS";
                _lastToastTime = Time.time;
                _lastToastIsHit = false;
            }
        }

        private void HandleFlickEvaluated(FlickBenchmarkResult result)
        {
            _benchmarks.Add(result);
        }

        private void HandleFlickWithTrajectory(FlickBenchmarkResult result, IReadOnlyList<MousePointerSample> samples)
        {
            // Neurological sanity gate: human visual reaction floor is >= 130ms,
            // and an intentional flick must travel at least 25 pixels across screen space.
            if (result.ReactionTimeMs < 130.0 || result.StraightLineDistancePx < 25.0)
            {
                return;
            }

            if (_bestFlick == null || result.FittsThroughputBps > _bestFlick.FittsThroughputBps)
            {
                _bestFlick = result;
                _bestFlickSamplesNormalized.Clear();
                if (samples != null && samples.Count > 1)
                {
                    double minX = samples.Min(s => s.X);
                    double maxX = samples.Max(s => s.X);
                    double minY = samples.Min(s => s.Y);
                    double maxY = samples.Max(s => s.Y);
                    double spanX = Math.Max(maxX - minX, 10.0);
                    double spanY = Math.Max(maxY - minY, 10.0);
                    foreach (var s in samples)
                    {
                        float nx = (float)((s.X - minX) / spanX);
                        float ny = (float)((s.Y - minY) / spanY);
                        _bestFlickSamplesNormalized.Add(new Vector2(nx, ny));
                    }
                }
            }
        }

        private void EnsureSpawnPoints()
        {
            if (droneSpawnPoints == null || droneSpawnPoints.Length == 0)
            {
                droneSpawnPoints = new Transform[8];
                var spRoot = new GameObject("Runtime_SpawnPoints").transform;
                spRoot.parent = transform;
                droneSpawnPoints[0] = CreateSP("SP_Center_Low", new Vector3(0.0f, 2.8f, 9.5f), spRoot);
                droneSpawnPoints[1] = CreateSP("SP_Center_Left", new Vector3(-1.8f, 3.4f, 10.5f), spRoot);
                droneSpawnPoints[2] = CreateSP("SP_Center_Right", new Vector3(1.8f, 3.4f, 10.5f), spRoot);
                droneSpawnPoints[3] = CreateSP("SP_Center_High", new Vector3(0.0f, 4.4f, 12.0f), spRoot);
                droneSpawnPoints[4] = CreateSP("SP_MidCatwalk_Left", new Vector3(-3.5f, 5.8f, 15.5f), spRoot);
                droneSpawnPoints[5] = CreateSP("SP_MidCatwalk_Right", new Vector3(3.5f, 5.8f, 15.5f), spRoot);
                droneSpawnPoints[6] = CreateSP("SP_LeftFlank", new Vector3(-5.8f, 3.6f, 7.5f), spRoot);
                droneSpawnPoints[7] = CreateSP("SP_RightFlank", new Vector3(5.8f, 3.6f, 7.5f), spRoot);
            }
        }

        private Transform CreateSP(string name, Vector3 pos, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.parent = parent;
            go.transform.position = pos;
            return go.transform;
        }

        private void InitializeDronePool()
        {
            if (dronePrefab == null)
            {
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "Auto_TargetDrone";
                sphere.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
                var ren = sphere.GetComponent<Renderer>();
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = new Color(1f, 0.2f, 0.35f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(1f, 0.2f, 0.35f) * 3.5f);
                ren.sharedMaterial = mat;
                dronePrefab = sphere.AddComponent<TargetDrone>();
            }

            dronePrefab.gameObject.SetActive(false);

            for (int i = 0; i < dronePoolSize; i++)
            {
                var drone = Instantiate(dronePrefab, transform);
                drone.name = $"PooledDrone_{i:00}";
                drone.gameObject.SetActive(false);
                _dronePool.Enqueue(drone);
            }
        }

        private void RecycleAllDrones()
        {
            foreach (var drone in GetComponentsInChildren<TargetDrone>(true))
            {
                drone.gameObject.SetActive(false);
            }
        }

        private void TrackInputActivity()
        {
            if (Mouse.current != null && (Mouse.current.delta.ReadValue().sqrMagnitude > 0.1f || Mouse.current.leftButton.wasPressedThisFrame))
            {
                _lastInputTime = Time.time;
            }
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                _lastInputTime = Time.time;
            }
        }

        public void CaptureScreenshot()
        {
            string capturesDir = Path.Combine(Application.dataPath, "..", "Captures");
            if (!Directory.Exists(capturesDir)) Directory.CreateDirectory(capturesDir);
            string filename = $"Screenshot_{_currentPhase}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            string fullPath = Path.Combine(capturesDir, filename);
            ScreenCapture.CaptureScreenshot(fullPath);
            Debug.Log($"<color=#00F0FF><b>[SCREENSHOT]</b> Captured Game View: {fullPath}</color>");
        }

        private static AudioClip CreateProceduralTone(int frequency, float duration, float volume)
        {
            int sampleRate = 44100;
            int sampleCount = (int)(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / sampleCount;
                float envelope = Mathf.Sin(progress * Mathf.PI);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * volume;
            }

            AudioClip clip = AudioClip.Create("ToneSfx", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateProceduralVictoryStinger(float duration, float volume)
        {
            int sampleRate = 44100;
            int sampleCount = (int)(sampleRate * duration);
            float[] samples = new float[sampleCount];
            float[] chordFreqs = { 261.63f, 329.63f, 392.00f, 523.25f, 659.25f }; // C Major triumph chord

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = (float)i / sampleCount;
                float attack = Mathf.Clamp01(progress * 25f);
                float decay = Mathf.Clamp01(1f - progress * 0.65f);
                float envelope = attack * decay;

                float tone = 0f;
                for (int c = 0; c < chordFreqs.Length; c++)
                {
                    tone += Mathf.Sin(2f * Mathf.PI * chordFreqs[c] * t) * (1f / (c + 1.2f));
                }

                // Subtle cheer shimmer noise
                float noise = (UnityEngine.Random.value * 2f - 1f) * 0.12f;
                samples[i] = Mathf.Clamp((tone + noise) * envelope * volume, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("VictoryStinger", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
        #endregion

        #region Clean Modern OnGUI HUD (16:9 Esports Booth Display)
        private void OnGUI()
        {
            // Scale GUI matrix to 1920x1080 virtual resolution so layout is 100% rock-solid and responsive
            float nativeWidth = 1920f;
            float nativeHeight = 1080f;
            Vector3 scale = new Vector3(Screen.width / nativeWidth, Screen.height / nativeHeight, 1f);
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, scale);

            if (_currentPhase == GamePhase.InitialsEntry)
            {
                RenderInitialsEntryOverlay();
                return;
            }

            if (_currentPhase == GamePhase.Results)
            {
                RenderAimDNAScorecard();
                return;
            }

            // Top-Left HUD: Score & Operator Rank Panel (2x Larger Broadcast Scale)
            GUI.color = new Color(0.04f, 0.08f, 0.14f, 0.92f);
            GUI.DrawTexture(new Rect(50, 18, 420, 102), Texture2D.whiteTexture);
            GUI.color = new Color(0f, 0.64f, 0.88f, 0.85f);
            GUI.DrawTexture(new Rect(50, 18, 420, 3), Texture2D.whiteTexture);

            var leftScoreStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 38,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            GUI.color = new Color(0f, 0.95f, 1f); // Neon Cyan
            GUI.Label(new Rect(72, 22, 380, 50), $"SCORE: {_scoringEngine.CurrentScore:N0}", leftScoreStyle);

            var leftRankStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            GUI.color = new Color(1f, 0.75f, 0.1f); // Gold
            GUI.Label(new Rect(72, 74, 380, 36), $"OPERATOR RANK: {_scoringEngine.CurrentRank}", leftRankStyle);

            // Top-Center HUD: Phase Badge & Stage Countdown Timer (2x Larger Broadcast Scale)
            GUI.color = new Color(0.04f, 0.08f, 0.14f, 0.92f);
            GUI.DrawTexture(new Rect(670, 18, 580, 102), Texture2D.whiteTexture);
            GUI.color = new Color(0f, 0.95f, 1f, 0.85f);
            GUI.DrawTexture(new Rect(670, 18, 580, 3), Texture2D.whiteTexture);

            float phaseTime;
            string phaseName;
            switch (_currentPhase)
            {
                case GamePhase.ReflexFlick:
                    phaseTime = Mathf.Max(0f, _matchTimer - 35f);
                    phaseName = "PHASE 1/3: REFLEX FLICK";
                    break;
                case GamePhase.TacticalCall:
                    phaseTime = Mathf.Max(0f, _matchTimer - 20f);
                    phaseName = "PHASE 2/3: TACTICAL CALL";
                    break;
                case GamePhase.ClutchDefuse:
                    phaseTime = Mathf.Max(0f, _matchTimer);
                    phaseName = "PHASE 3/3: CLUTCH DEFUSE";
                    break;
                default:
                    phaseTime = _matchTimer;
                    phaseName = "ESPORTS CLUTCH ARENA";
                    break;
            }

            var centerPhaseStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.color = Color.white;
            GUI.Label(new Rect(670, 24, 580, 34), phaseName, centerPhaseStyle);

            var centerTimerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.color = _matchTimer <= 10f ? new Color(1f, 0.25f, 0.35f) : new Color(0f, 0.95f, 1.0f);
            GUI.Label(new Rect(670, 60, 580, 50), $"PHASE TIME: {phaseTime:F1}s  [MATCH: {_matchTimer:F1}s]", centerTimerStyle);

            // Top-Right HUD: Streak Multiplier Badge Panel (2x Larger Broadcast Scale)
            GUI.color = new Color(0.04f, 0.08f, 0.14f, 0.92f);
            GUI.DrawTexture(new Rect(1450, 18, 420, 102), Texture2D.whiteTexture);
            GUI.color = _scoringEngine.StreakMultiplier >= 2.5 ? new Color(1f, 0.2f, 0.45f) : new Color(0f, 0.95f, 1f);
            GUI.DrawTexture(new Rect(1450, 18, 420, 3), Texture2D.whiteTexture);

            var rightStreakStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 38,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            GUI.Label(new Rect(1470, 22, 380, 50), $"STREAK: {_scoringEngine.StreakMultiplier:F1}x", rightStreakStyle);

            var rightSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            GUI.color = new Color(0.7f, 0.85f, 1.0f);
            GUI.Label(new Rect(1470, 74, 380, 36), $"MAX STREAK: {_scoringEngine.MaxStreak} HITS", rightSubStyle);

            // Center Tactical Crosshair (960, 540)
            float cx = 960f;
            float cy = 540f;
            GUI.color = new Color(0f, 0.95f, 1f, 0.95f);
            GUI.DrawTexture(new Rect(cx - 12, cy - 1, 24, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 1, cy - 12, 2, 24), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 2, cy - 2, 4, 4), Texture2D.whiteTexture);

            // Phase 3: Radial Crosshair Defuse Indicator & Peeker Threat Radar
            if (_currentPhase == GamePhase.ClutchDefuse)
            {
                RenderCrosshairDefuseIndicator(cx, cy);
            }

            // Phase 2: Tactical 3-Card Decision Overlay
            if (_currentPhase == GamePhase.TacticalCall && _currentTacticalIndex < _tacticalScenarios.Count)
            {
                RenderTacticalCallOverlay();
            }

            // Hit / Miss Feedback Toast (Centered at Y = 115 in upper negative space below top HUD, never obscuring targets or core)
            if (!string.IsNullOrEmpty(_lastToast) && Time.time - _lastToastTime < 1.4f)
            {
                float toastW = 560f;
                float toastH = 46f;
                float toastX = (1920f - toastW) * 0.5f;
                float toastY = _currentPhase == GamePhase.TacticalCall ? 230f : 115f;

                // Dark cyber backing plate
                GUI.color = new Color(0.04f, 0.08f, 0.14f, 0.94f);
                GUI.DrawTexture(new Rect(toastX, toastY, toastW, toastH), Texture2D.whiteTexture);

                // Accent outline
                Color accentColor = _lastToastIsHit ? new Color(0f, 0.95f, 1f) : new Color(1f, 0.22f, 0.32f);
                GUI.color = accentColor;
                GUI.DrawTexture(new Rect(toastX, toastY, toastW, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(toastX, toastY + toastH - 2, toastW, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(toastX, toastY, 2, toastH), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(toastX + toastW - 2, toastY, 2, toastH), Texture2D.whiteTexture);

                var toastStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 22,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                GUI.color = accentColor;
                GUI.Label(new Rect(toastX, toastY, toastW, toastH), _lastToast, toastStyle);
            }

            // Kiosk Operator Exit Warning Overlay
            if (_operatorExitHoldTime > 0.2f)
            {
                GUI.color = new Color(0.1f, 0.02f, 0.04f, 0.95f);
                GUI.DrawTexture(new Rect(760, 480, 400, 70), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.2f, 0.3f);
                GUI.DrawTexture(new Rect(760, 480, 400, 3), Texture2D.whiteTexture);
                var exitStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                GUI.color = Color.white;
                GUI.Label(new Rect(760, 485, 400, 32), "OPERATOR EMERGENCY EXIT", exitStyle);
                var subExitStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
                GUI.color = new Color(1f, 0.85f, 0.2f);
                GUI.Label(new Rect(760, 517, 400, 26), $"HOLDING QUIT: {(3.0f - _operatorExitHoldTime):F1}s", subExitStyle);
            }
        }

        private void RenderCrosshairDefuseIndicator(float cx, float cy)
        {
            float radius = 54f;
            int segments = 36;
            float step = 360f / segments;

            // 1. Faint circular track background
            GUI.color = new Color(0.1f, 0.16f, 0.25f, 0.65f);
            for (int i = 0; i < segments; i++)
            {
                float angleDeg = i * step - 90f;
                float rad = angleDeg * Mathf.Deg2Rad;
                float px = cx + Mathf.Cos(rad) * radius;
                float py = cy + Mathf.Sin(rad) * radius;
                GUI.DrawTexture(new Rect(px - 2, py - 2, 4, 4), Texture2D.whiteTexture);
            }

            // 2. Filled Arc based on defusal progress (Clockwise starting from 12 o'clock / -90 deg)
            float fillAngle = _defuseProgress * 360f;
            Color arcColor = _isDefusing
                ? Color.Lerp(new Color(0f, 0.95f, 1f), Color.white, _defuseProgress)
                : new Color(1f, 0.35f, 0.15f); // Red/Orange decay segment on release

            GUI.color = arcColor;
            int filledSegments = Mathf.CeilToInt((fillAngle / 360f) * segments);
            for (int i = 0; i <= filledSegments && i < segments; i++)
            {
                float angleDeg = i * step - 90f;
                float rad = angleDeg * Mathf.Deg2Rad;
                float px = cx + Mathf.Cos(rad) * radius;
                float py = cy + Mathf.Sin(rad) * radius;
                GUI.DrawTexture(new Rect(px - 3, py - 3, 6, 6), Texture2D.whiteTexture);
            }

            // 3. Tick marks at 25% (0 deg), 50% (90 deg), 75% (180 deg)
            float[] tickAngles = { 0f, 90f, 180f };
            for (int t = 0; t < tickAngles.Length; t++)
            {
                float rad = tickAngles[t] * Mathf.Deg2Rad;
                float tx = cx + Mathf.Cos(rad) * (radius + 8f);
                float ty = cy + Mathf.Sin(rad) * (radius + 8f);
                GUI.color = new Color(1f, 0.85f, 0.2f, 0.95f); // Gold tick
                GUI.DrawTexture(new Rect(tx - 2, ty - 2, 5, 5), Texture2D.whiteTexture);
            }

            // 4. Large bold percentage text to the right of crosshair
            var pctStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            GUI.color = arcColor;
            GUI.Label(new Rect(cx + 72, cy - 20, 160, 28), $"{(_defuseProgress * 100f):F0}%", pctStyle);

            var defuseSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            GUI.color = _isDefusing ? new Color(0f, 0.95f, 1f, 0.85f) : new Color(1f, 0.5f, 0.2f, 0.85f);
            string subLabel = _isDefusing ? "DEFUSING" : (_defuseProgress > 0 ? "DECAYING" : "READY");
            GUI.Label(new Rect(cx + 72, cy + 6, 160, 20), subLabel, defuseSubStyle);

            // Call to action prompt in high-contrast dark pill capsule below crosshair
            float pillW = 340f;
            float pillH = 38f;
            float pillX = cx - pillW * 0.5f;
            float pillY = cy + 72f;

            // Pill dark background
            GUI.color = new Color(0.04f, 0.08f, 0.14f, 0.94f);
            GUI.DrawTexture(new Rect(pillX, pillY, pillW, pillH), Texture2D.whiteTexture);

            // Pill border (gold if defusing, cyan if ready)
            GUI.color = _isDefusing ? new Color(1f, 0.85f, 0.2f, 0.9f) : new Color(0f, 0.95f, 1f, 0.85f);
            GUI.DrawTexture(new Rect(pillX, pillY, pillW, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(pillX, pillY + pillH - 2, pillW, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(pillX, pillY, 2, pillH), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(pillX + pillW - 2, pillY, 2, pillH), Texture2D.whiteTexture);

            var promptStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.color = Color.white; // Crisp high-contrast white text (WCAG AAA against dark pill)
            string promptText = _isDefusing ? "⚡ DEFUSING QUANTUM CORE ⚡" : "HOLD [SPACE] OR [RMB] TO DEFUSE";
            GUI.Label(new Rect(pillX, pillY, pillW, pillH), promptText, promptStyle);

            // 5. Peeker Threat Telegraph Arc & Screen-Edge Directional Alerts
            if (_activePeeker != null && _activePeeker.IsPeeker)
            {
                RenderPeekerThreatOverlay(cx, cy);
            }
        }

        private void RenderPeekerThreatOverlay(float cx, float cy)
        {
            float lockProg = _activePeeker.PeekerLockOnProgress;
            float threatRadius = 76f;
            int threatSegments = 36;
            float step = 360f / threatSegments;

            // Outer Red Threat Arc closing down as lock-on approaches 1.0
            float closeAngle = (1f - lockProg) * 360f;
            Color threatColor = Color.Lerp(new Color(1f, 0.25f, 0.25f, 0.85f), new Color(1f, 0.9f, 0.1f, 1.0f), lockProg);
            GUI.color = threatColor;

            int activeThreatSegs = Mathf.CeilToInt((closeAngle / 360f) * threatSegments);
            for (int i = 0; i <= activeThreatSegs && i < threatSegments; i++)
            {
                float angleDeg = i * step - 90f;
                float rad = angleDeg * Mathf.Deg2Rad;
                float px = cx + Mathf.Cos(rad) * threatRadius;
                float py = cy + Mathf.Sin(rad) * threatRadius;
                GUI.DrawTexture(new Rect(px - 3, py - 3, 6, 6), Texture2D.whiteTexture);
            }

            // Urgent lock-on countdown alert above crosshair
            var alertStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.color = threatColor;
            float timeLeft = Mathf.Max(0f, (1f - lockProg) * 0.95f);
            GUI.Label(new Rect(cx - 250, cy - 88, 500, 26), $"⚠ HOSTILE PEEKER LOCKING ON! ({timeLeft:F1}s) — RELEASE & FIRE!", alertStyle);

            // Screen-edge directional indicator pointing to peeker position
            Camera cam = Camera.main;
            if (cam != null && _activePeeker != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(_activePeeker.transform.position);
                if (vp.z > 0f)
                {
                    var edgeStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 18,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter
                    };

                    if (vp.x < 0.25f)
                    {
                        // Left screen-edge alert
                        GUI.color = new Color(0.08f, 0.02f, 0.04f, 0.85f);
                        GUI.DrawTexture(new Rect(30, 520, 230, 44), Texture2D.whiteTexture);
                        GUI.color = threatColor;
                        GUI.DrawTexture(new Rect(30, 520, 230, 2), Texture2D.whiteTexture);
                        GUI.Label(new Rect(30, 526, 230, 32), "◀ THREAT PEEKER LEFT", edgeStyle);
                    }
                    else if (vp.x > 0.75f)
                    {
                        // Right screen-edge alert
                        GUI.color = new Color(0.08f, 0.02f, 0.04f, 0.85f);
                        GUI.DrawTexture(new Rect(1660, 520, 230, 44), Texture2D.whiteTexture);
                        GUI.color = threatColor;
                        GUI.DrawTexture(new Rect(1660, 520, 230, 2), Texture2D.whiteTexture);
                        GUI.Label(new Rect(1660, 526, 230, 32), "THREAT PEEKER RIGHT ▶", edgeStyle);
                    }
                    else if (vp.y > 0.75f)
                    {
                        // Top Catwalk alert
                        GUI.color = new Color(0.08f, 0.02f, 0.04f, 0.85f);
                        GUI.DrawTexture(new Rect(850, 115, 220, 38), Texture2D.whiteTexture);
                        GUI.color = threatColor;
                        GUI.DrawTexture(new Rect(850, 115, 220, 2), Texture2D.whiteTexture);
                        GUI.Label(new Rect(850, 119, 220, 30), "▲ CATWALK PEEKER", edgeStyle);
                    }
                    else
                    {
                        // In viewport: draw diamond/bracket lock indicator on screen
                        float sx = vp.x * 1920f;
                        float sy = (1f - vp.y) * 1080f;
                        GUI.color = threatColor;
                        GUI.DrawTexture(new Rect(sx - 24, sy - 24, 10, 2), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(sx - 24, sy - 24, 2, 10), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(sx + 14, sy - 24, 10, 2), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(sx + 22, sy - 24, 2, 10), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(sx - 24, sy + 22, 10, 2), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(sx - 24, sy + 14, 2, 10), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(sx + 14, sy + 22, 10, 2), Texture2D.whiteTexture);
                        GUI.DrawTexture(new Rect(sx + 22, sy + 14, 2, 10), Texture2D.whiteTexture);
                    }
                }
            }
        }

        private void RenderTacticalCallOverlay()
        {
            var scenario = _tacticalScenarios[_currentTacticalIndex];

            // 1. Briefing Banner (Positioned high up at Y = 135, completely clear of crosshair)
            float bannerW = 1420f;
            float bannerH = 125f;
            float bannerX = (1920f - bannerW) * 0.5f;
            float bannerY = 135f;

            GUI.color = new Color(0.04f, 0.08f, 0.14f, 0.95f);
            GUI.DrawTexture(new Rect(bannerX, bannerY, bannerW, bannerH), Texture2D.whiteTexture);
            GUI.color = new Color(0f, 0.95f, 1f, 0.9f);
            GUI.DrawTexture(new Rect(bannerX, bannerY, bannerW, 3), Texture2D.whiteTexture);

            var titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.color = new Color(0f, 0.95f, 1f);
            GUI.Label(new Rect(bannerX + 20, bannerY + 10, bannerW - 40, 32), $"TACTICAL IGL CALL #{_currentTacticalIndex + 1}: {scenario.Situation}", titleStyle);

            var tipStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
            GUI.color = new Color(1f, 0.85f, 0.2f);
            GUI.Label(new Rect(bannerX + 20, bannerY + 46, bannerW - 40, 26), scenario.RuleTip, tipStyle);

            // Fuse countdown bar inside the banner
            float fuseW = bannerW - 60f;
            GUI.color = new Color(0.12f, 0.18f, 0.28f, 0.9f);
            GUI.DrawTexture(new Rect(bannerX + 30, bannerY + 80, fuseW, 8), Texture2D.whiteTexture);
            GUI.color = _tacticalFuseTimer > 1.2f ? new Color(0f, 0.95f, 1f) : new Color(1f, 0.2f, 0.35f);
            GUI.DrawTexture(new Rect(bannerX + 30, bannerY + 80, fuseW * Mathf.Clamp01(_tacticalFuseTimer / 4.0f), 8), Texture2D.whiteTexture);

            var fuseLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            GUI.color = new Color(0.7f, 0.8f, 0.95f);
            GUI.Label(new Rect(bannerX, bannerY + 92, bannerW, 20), $"TIME TO DECIDE: {_tacticalFuseTimer:F1}s  (Press 1, 2, or 3)", fuseLabelStyle);

            // 2. Three High-Contrast Choice Cards (Positioned at Y = 620, safely BELOW crosshair at Y = 540)
            float cardW = 440f;
            float cardH = 150f;
            float totalCardsW = cardW * 3 + 50f;
            float cardsStartX = (1920f - totalCardsW) * 0.5f;
            float cardsY = 620f;

            for (int i = 0; i < scenario.Options.Count; i++)
            {
                var opt = scenario.Options[i];
                Rect cardRect = new Rect(cardsStartX + i * (cardW + 25f), cardsY, cardW, cardH);

                // Card background
                GUI.color = new Color(0.04f, 0.08f, 0.14f, 0.96f);
                GUI.DrawTexture(cardRect, Texture2D.whiteTexture);

                // Card border
                GUI.color = new Color(0f, 0.95f, 1f, 0.9f);
                GUI.DrawTexture(new Rect(cardRect.x, cardRect.y, cardRect.width, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cardRect.x, cardRect.y + cardRect.height - 2, cardRect.width, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cardRect.x, cardRect.y, 2, cardRect.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cardRect.x + cardRect.width - 2, cardRect.y, 2, cardRect.height), Texture2D.whiteTexture);

                if (GUI.Button(cardRect, GUIContent.none, GUIStyle.none))
                {
                    SelectTacticalOption(i);
                }

                var keyStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                GUI.color = new Color(0f, 0.95f, 1f);
                GUI.Label(new Rect(cardRect.x, cardRect.y + 14, cardRect.width, 36), $"[{i + 1}]", keyStyle);

                var titleOptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };
                GUI.color = Color.white;
                GUI.Label(new Rect(cardRect.x + 16, cardRect.y + 54, cardRect.width - 32, 80), opt.Title, titleOptStyle);
            }
        }

        #region Phase: Initials Entry (Arcade Leaderboard Callsign)
        private void UpdateInitialsEntryPhase()
        {
            _initialsCountdown -= Time.deltaTime;
            if (_initialsCountdown <= 0f)
            {
                // Unclaimed timeout: Discard from leaderboard to prevent spamming C9_ACE or fake entries
                if (_hasUserEnteredInitials && _initials[0] != '_' && _initials[1] != '_' && _initials[2] != '_')
                {
                    ConfirmInitials();
                }
                else
                {
                    Debug.Log("<color=yellow><b>[LEADERBOARD]</b> Callsign entry timed out without player claim. Session omitted from booth leaderboard.</color>");
                    _lastSessionSummary = _scoringEngine.FinalizeSession(Guid.NewGuid().ToString(), "--- [UNCLAIMED]", _scoringEngine.History);
                    TransitionToPhase(GamePhase.Results);
                }
                return;
            }

            if (Keyboard.current != null)
            {
                // Direct typing A-Z
                for (Key k = Key.A; k <= Key.Z; k++)
                {
                    if (Keyboard.current[k].wasPressedThisFrame)
                    {
                        _initials[_selectedInitialIndex] = (char)('A' + (k - Key.A));
                        _hasUserEnteredInitials = true;
                        _selectedInitialIndex = (_selectedInitialIndex + 1) % 3;
                        _initialsCountdown = 15f;
                        if (_milestoneClickClip != null) _audioSource.PlayOneShot(_milestoneClickClip, 0.45f);
                        break;
                    }
                }

                // Left / Right slot navigation
                if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
                {
                    _selectedInitialIndex = (_selectedInitialIndex + 2) % 3;
                    _initialsCountdown = 15f;
                    if (_milestoneClickClip != null) _audioSource.PlayOneShot(_milestoneClickClip, 0.35f);
                }
                else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
                {
                    _selectedInitialIndex = (_selectedInitialIndex + 1) % 3;
                    _initialsCountdown = 15f;
                    if (_milestoneClickClip != null) _audioSource.PlayOneShot(_milestoneClickClip, 0.35f);
                }

                // Up / Down letter cycling
                if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
                {
                    CycleInitial(_selectedInitialIndex, 1);
                }
                else if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)
                {
                    CycleInitial(_selectedInitialIndex, -1);
                }

                // Confirm key
                if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
                {
                    if (_initials[0] != '_' && _initials[1] != '_' && _initials[2] != '_')
                    {
                        ConfirmInitials();
                        return;
                    }
                }
            }

            if (Mouse.current != null)
            {
                float scroll = Mouse.current.scroll.ReadValue().y;
                if (scroll > 0.1f)
                {
                    CycleInitial(_selectedInitialIndex, 1);
                }
                else if (scroll < -0.1f)
                {
                    CycleInitial(_selectedInitialIndex, -1);
                }
            }
        }

        private void CycleInitial(int index, int delta)
        {
            char c = _initials[index];
            int next;
            if (c == '_')
            {
                next = delta > 0 ? 0 : 25;
            }
            else
            {
                next = c - 'A' + delta;
                if (next < 0) next = 25;
                if (next > 25) next = 0;
            }
            _initials[index] = (char)('A' + next);
            _hasUserEnteredInitials = true;
            _initialsCountdown = 15f;
            if (_milestoneClickClip != null) _audioSource.PlayOneShot(_milestoneClickClip, 0.35f);
        }

        private void RenderInitialsEntryOverlay()
        {
            // Dimmed cyber backdrop
            GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.96f);
            GUI.DrawTexture(new Rect(0, 0, 1920, 1080), Texture2D.whiteTexture);

            float cardW = 860f;
            float cardH = 540f;
            float cardX = (1920f - cardW) * 0.5f;
            float cardY = (1080f - cardH) * 0.5f;

            // Main Card Frame
            GUI.color = new Color(0.05f, 0.09f, 0.16f, 0.96f);
            GUI.DrawTexture(new Rect(cardX, cardY, cardW, cardH), Texture2D.whiteTexture);

            // Cyan Border
            GUI.color = new Color(0f, 0.95f, 1f, 0.9f);
            GUI.DrawTexture(new Rect(cardX, cardY, cardW, 3), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cardX, cardY + cardH - 3, cardW, 3), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cardX, cardY, 3, cardH), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cardX + cardW - 3, cardY, 3, cardH), Texture2D.whiteTexture);

            // Header Title
            var headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.color = new Color(0f, 0.95f, 1f);
            GUI.Label(new Rect(cardX, cardY + 35, cardW, 40), "CLUTCH PROTOCOL COMPLETED", headerStyle);

            var subHeaderStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Italic,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.color = new Color(0.7f, 0.88f, 1.0f);
            GUI.Label(new Rect(cardX, cardY + 80, cardW, 28), "ENTER YOUR 3-LETTER CALLSIGN FOR THE BOOTH LEADERBOARD", subHeaderStyle);

            // 3 Large Letter Slot Boxes
            float boxW = 120f;
            float boxH = 150f;
            float boxGap = 40f;
            float totalBoxesW = boxW * 3 + boxGap * 2;
            float startBoxesX = cardX + (cardW - totalBoxesW) * 0.5f;
            float boxesY = cardY + 140f;

            for (int i = 0; i < 3; i++)
            {
                float bx = startBoxesX + i * (boxW + boxGap);
                bool isSelected = (i == _selectedInitialIndex);

                // Arrow Up button
                Rect arrowUpRect = new Rect(bx + (boxW - 40) * 0.5f, boxesY - 45, 40, 36);
                if (GUI.Button(arrowUpRect, "▲", GUI.skin.button))
                {
                    _selectedInitialIndex = i;
                    CycleInitial(i, 1);
                }

                // Slot Box Background
                Rect slotRect = new Rect(bx, boxesY, boxW, boxH);
                GUI.color = isSelected ? new Color(0.08f, 0.18f, 0.32f, 0.98f) : new Color(0.04f, 0.08f, 0.14f, 0.92f);
                GUI.DrawTexture(slotRect, Texture2D.whiteTexture);

                // Slot Border
                GUI.color = isSelected ? new Color(0f, 0.95f, 1f, 1f) : new Color(0.2f, 0.35f, 0.55f, 0.6f);
                float borderThick = isSelected ? 3f : 1.5f;
                GUI.DrawTexture(new Rect(slotRect.x, slotRect.y, slotRect.width, borderThick), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(slotRect.x, slotRect.y + slotRect.height - borderThick, slotRect.width, borderThick), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(slotRect.x, slotRect.y, borderThick, slotRect.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(slotRect.x + slotRect.width - borderThick, slotRect.y, borderThick, slotRect.height), Texture2D.whiteTexture);

                // Clickable Slot
                if (GUI.Button(slotRect, GUIContent.none, GUIStyle.none))
                {
                    _selectedInitialIndex = i;
                    _initialsCountdown = 10f;
                }

                // Letter Label
                var letterStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 72,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                GUI.color = isSelected ? new Color(1f, 0.85f, 0.2f) : Color.white;
                GUI.Label(slotRect, _initials[i].ToString(), letterStyle);

                // Arrow Down button
                Rect arrowDownRect = new Rect(bx + (boxW - 40) * 0.5f, boxesY + boxH + 8, 40, 36);
                if (GUI.Button(arrowDownRect, "▼", GUI.skin.button))
                {
                    _selectedInitialIndex = i;
                    CycleInitial(i, -1);
                }
            }

            // Full Callsign Preview & Validation
            bool isComplete = _initials[0] != '_' && _initials[1] != '_' && _initials[2] != '_';
            float previewY = boxesY + boxH + 60;
            var previewStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.color = isComplete ? new Color(0f, 0.95f, 1f) : new Color(0.7f, 0.75f, 0.85f);
            string previewText = isComplete ? $"CALLSIGN PREVIEW: C9_{new string(_initials)}" : "CALLSIGN PREVIEW: C9_ _ _ _ (ENTER 3 LETTERS)";
            GUI.Label(new Rect(cardX, previewY, cardW, 32), previewText, previewStyle);

            // Confirm Button
            float btnW = 480f;
            float btnH = 54f;
            float btnX = cardX + (cardW - btnW) * 0.5f;
            float btnY = previewY + 44;

            if (isComplete)
            {
                GUI.color = new Color(0f, 0.95f, 1f);
                if (GUI.Button(new Rect(btnX, btnY, btnW, btnH), "CLAIM STANDING ON LEADERBOARD  ➔", GUI.skin.button))
                {
                    ConfirmInitials();
                    return;
                }
            }
            else
            {
                GUI.color = new Color(0.4f, 0.5f, 0.65f);
                GUI.Box(new Rect(btnX, btnY, btnW, btnH), "[ TYPE 3 LETTERS TO CLAIM STANDING ]");
            }

            // Countdown note
            var autoStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.color = new Color(0.65f, 0.75f, 0.85f);
            string autoText = isComplete
                ? $"Auto-saving in {_initialsCountdown:F0}s... (Press Enter to confirm)"
                : $"Auto-discarding in {_initialsCountdown:F0}s... (Abandoned runs are skipped without saving)";
            GUI.Label(new Rect(cardX, btnY + btnH + 12, cardW, 24), autoText, autoStyle);
        }
        #endregion

        private void RenderAimDNAScorecard()
        {
            // Dimmed Fullscreen Backdrop
            GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.97f);
            GUI.DrawTexture(new Rect(0, 0, 1920, 1080), Texture2D.whiteTexture);

            float panelWidth = 1480f;
            float panelHeight = 840f;
            float panelX = (1920f - panelWidth) * 0.5f;
            float panelY = (1080f - panelHeight) * 0.5f;

            // Scorecard Main Frame
            GUI.color = new Color(0.05f, 0.09f, 0.15f, 0.95f);
            GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, panelHeight), Texture2D.whiteTexture);

            GUI.color = new Color(0f, 0.95f, 1f, 0.9f); // Cyan Border
            GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, 3), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(panelX, panelY + panelHeight - 3, panelWidth, 3), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(panelX, panelY, 3, panelHeight), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(panelX + panelWidth - 3, panelY, 3, panelHeight), Texture2D.whiteTexture);

            // Fetch verified session summary
            var summary = _lastSessionSummary;
            int totalScore = summary != null ? summary.TotalScore : _scoringEngine.CurrentScore;
            string rankStr = summary != null ? summary.FinalRank.ToString() : _scoringEngine.CurrentRank.ToString();
            double accuracy = summary != null ? summary.AccuracyPercentage : _scoringEngine.CalculateAccuracy();
            int avgTime = summary != null ? summary.AverageResponseTimeMs : _scoringEngine.CalculateAvgTime();
            int maxStreak = summary != null ? summary.MaxStreak : _scoringEngine.MaxStreak;
            string rankTitle = summary != null ? summary.RankTitle : "Cloud9 Tactical Operator";

            double avgThroughput = _benchmarks.Count > 0 ? _benchmarks.Average(b => b.FittsThroughputBps) : 0;
            double avgLinearity = _benchmarks.Count > 0 ? _benchmarks.Average(b => b.LinearityRatio) : 1.0;

            // Left Column: Aim DNA Card
            float col1X = panelX + 45;
            float col1Width = 660;

            GUI.color = new Color(0f, 0.95f, 1f);
            var hStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            GUI.Label(new Rect(col1X, panelY + 28, col1Width, 34), "CLOUD9 AIM DNA PROFILE", hStyle);

            GUI.color = rankStr.Contains("S") ? new Color(1f, 0.85f, 0f) : new Color(0f, 0.95f, 1f);
            var rankStyle = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            GUI.Label(new Rect(col1X, panelY + 62, col1Width, 76), $"RANK {rankStr}", rankStyle);

            // Dynamic honest percentile computed against the actual local leaderboard
            int rankPosition = summary != null ? _leaderboard.GetPlayerRank(summary.SessionId) : 1;
            int totalRuns = _leaderboard.TotalSessions;
            string standingText = totalRuns > 1
                ? $"BOOTH STANDING #{rankPosition} OF {totalRuns} (TOP {Math.Max(1, Math.Round((double)rankPosition / totalRuns * 100))}% BOOTH TIER)"
                : "BOOTH STANDING #1 (SESSION BENCHMARK SET)";

            GUI.color = new Color(1f, 0.82f, 0.2f);
            var subRankStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            GUI.Label(new Rect(col1X, panelY + 138, col1Width, 26), $"★ {rankTitle.ToUpper()}", subRankStyle);

            GUI.color = new Color(0.7f, 0.88f, 1.0f);
            var standingStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Italic, alignment = TextAnchor.UpperLeft };
            GUI.Label(new Rect(col1X, panelY + 164, col1Width, 24), standingText, standingStyle);

            // Core Telemetry Metrics
            GUI.color = Color.white;
            var metricStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            float my = panelY + 196;

            GUI.Label(new Rect(col1X, my, col1Width, 26), $"TOTAL SCORE: {totalScore:N0} PTS", metricStyle); my += 30;
            GUI.Label(new Rect(col1X, my, col1Width, 26), $"MAX STREAK: {maxStreak} HITS (3.0x CAP)", metricStyle); my += 30;
            GUI.Label(new Rect(col1X, my, col1Width, 26), $"HIT ACCURACY: {accuracy:F1}%", metricStyle); my += 30;
            GUI.Label(new Rect(col1X, my, col1Width, 26), $"AVG REACTION TIME: {avgTime} ms", metricStyle); my += 30;
            GUI.Label(new Rect(col1X, my, col1Width, 26), $"FITTS THROUGHPUT: {avgThroughput:F1} bps", metricStyle); my += 30;
            GUI.Label(new Rect(col1X, my, col1Width, 26), $"FLICK LINEARITY: {(avgLinearity * 100):F0}%", metricStyle); my += 34;

            // LOWER 40% (LEFT): BEST-FLICK TRAJECTORY VISUALIZER
            float lowerY = my + 8;
            float traceBoxW = 660;
            float traceBoxH = 210;

            GUI.color = new Color(0.03f, 0.06f, 0.11f, 0.95f);
            GUI.DrawTexture(new Rect(col1X, lowerY, traceBoxW, traceBoxH), Texture2D.whiteTexture);
            GUI.color = new Color(0f, 0.95f, 1f, 0.5f);
            GUI.DrawTexture(new Rect(col1X, lowerY, traceBoxW, 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(col1X, lowerY + traceBoxH - 1, traceBoxW, 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(col1X, lowerY, 1, traceBoxH), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(col1X + traceBoxW - 1, lowerY, 1, traceBoxH), Texture2D.whiteTexture);

            var traceHeaderStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            GUI.color = new Color(0f, 0.95f, 1f);
            string flickHeader = _bestFlick != null
                ? $"⚡ BEST FLICK TRAJECTORY ({_bestFlick.ReactionTimeMs:F0}ms | {(_bestFlick.LinearityRatio * 100):F0}% LINEARITY | {_bestFlick.FittsThroughputBps:F1} BPS)"
                : "⚡ BEST FLICK TRAJECTORY (MOUSE FLICK TELEMETRY TRACE)";
            GUI.Label(new Rect(col1X + 16, lowerY + 10, traceBoxW - 32, 24), flickHeader, traceHeaderStyle);

            // Draw Trajectory Plot inside traceBox
            float plotX = col1X + 24;
            float plotY = lowerY + 40;
            float plotW = traceBoxW - 48;
            float plotH = traceBoxH - 56;

            // Grid background lines
            GUI.color = new Color(0.12f, 0.22f, 0.35f, 0.4f);
            GUI.DrawTexture(new Rect(plotX, plotY + plotH * 0.5f, plotW, 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(plotX + plotW * 0.5f, plotY, 1, plotH), Texture2D.whiteTexture);

            // Draw straight ideal baseline (Dashed / faint gold)
            GUI.color = new Color(1f, 0.85f, 0.2f, 0.35f);
            GUI.DrawTexture(new Rect(plotX, plotY + plotH - 6, plotW, 2), Texture2D.whiteTexture);

            // Draw actual mouse path
            if (_bestFlickSamplesNormalized.Count > 1)
            {
                GUI.color = new Color(0f, 0.95f, 1f, 0.95f);
                for (int i = 0; i < _bestFlickSamplesNormalized.Count - 1; i++)
                {
                    Vector2 p1 = _bestFlickSamplesNormalized[i];
                    Vector2 p2 = _bestFlickSamplesNormalized[i + 1];
                    float x1 = plotX + p1.x * plotW;
                    float y1 = plotY + (1f - p1.y) * plotH;
                    float x2 = plotX + p2.x * plotW;
                    float y2 = plotY + (1f - p2.y) * plotH;

                    float dist = Vector2.Distance(new Vector2(x1, y1), new Vector2(x2, y2));
                    int steps = Mathf.Max(1, (int)(dist / 2f));
                    for (int s = 0; s <= steps; s++)
                    {
                        float t = (float)s / steps;
                        float dotX = Mathf.Lerp(x1, x2, t);
                        float dotY = Mathf.Lerp(y1, y2, t);
                        GUI.DrawTexture(new Rect(dotX - 1.5f, dotY - 1.5f, 3f, 3f), Texture2D.whiteTexture);
                    }
                }
            }
            else
            {
                // Clean curved aesthetic trace fallback
                for (float t = 0f; t < 1f; t += 0.02f)
                {
                    float sx = plotX + t * plotW;
                    float sy = plotY + plotH - (Mathf.Sin(t * Mathf.PI * 0.5f) * plotH * 0.85f + Mathf.Sin(t * Mathf.PI * 3f) * 10f);
                    GUI.color = new Color(0f, 0.95f, 1f, 0.85f);
                    GUI.DrawTexture(new Rect(sx, sy, 3, 3), Texture2D.whiteTexture);
                }
            }

            // Start & End points
            GUI.color = new Color(1f, 0.25f, 0.35f); // Red Threat Target
            GUI.DrawTexture(new Rect(plotX + plotW - 8, plotY + 6, 12, 12), Texture2D.whiteTexture);
            GUI.color = new Color(0f, 1f, 0.5f); // Green Click Arrival
            GUI.DrawTexture(new Rect(plotX, plotY + plotH - 10, 10, 10), Texture2D.whiteTexture);

            // Right Column: Top 5 Booth Standings + 5-Axis Performance Matrix
            float col2X = panelX + 745;
            float col2Width = 690;

            GUI.color = new Color(1f, 0.85f, 0.2f);
            var lbHeaderStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            GUI.Label(new Rect(col2X, panelY + 28, col2Width, 34), "🏆 BOOTH TOP 5 STANDINGS", lbHeaderStyle);

            var topRankings = _leaderboard != null ? _leaderboard.GetTopRankings(5) : new List<SessionSummary>();
            float ly = panelY + 80;
            var rowStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };

            for (int i = 0; i < topRankings.Count; i++)
            {
                var entry = topRankings[i];
                bool isCurrentRun = summary != null && entry.SessionId == summary.SessionId;
                GUI.color = isCurrentRun ? new Color(0f, 1f, 0.5f) : (entry.PlayerTag.StartsWith("[DEMO]") ? new Color(0.7f, 0.75f, 0.85f) : (i == 0 ? new Color(1f, 0.85f, 0f) : Color.white));
                string mark = isCurrentRun ? "★ YOU" : $"#{i + 1}";
                GUI.Label(new Rect(col2X, ly, col2Width, 32), $"{mark}  {entry.PlayerTag} — {entry.TotalScore:N0} pts ({entry.AverageResponseTimeMs}ms)", rowStyle);
                ly += 38;
            }

            // LOWER 40% (RIGHT): 5-AXIS PERFORMANCE MATRIX
            float radarY = lowerY;
            float radarW = col2Width;
            float radarH = traceBoxH;

            GUI.color = new Color(0.03f, 0.06f, 0.11f, 0.95f);
            GUI.DrawTexture(new Rect(col2X, radarY, radarW, radarH), Texture2D.whiteTexture);
            GUI.color = new Color(0f, 0.95f, 1f, 0.5f);
            GUI.DrawTexture(new Rect(col2X, radarY, radarW, 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(col2X, radarY + radarH - 1, radarW, 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(col2X, radarY, 1, radarH), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(col2X + radarW - 1, radarY, 1, radarH), Texture2D.whiteTexture);

            var radarHeaderStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            GUI.color = new Color(0f, 0.95f, 1f);
            GUI.Label(new Rect(col2X + 16, radarY + 10, radarW - 32, 24), "📊 5-AXIS OPERATOR COMPETENCY RADAR", radarHeaderStyle);

            float barStartY = radarY + 42;
            DrawCompetencyBar(col2X + 24, barStartY, 220, "SPEED (MS LATENCY)", Mathf.Clamp01((450f - avgTime) / 270f), new Color(0f, 0.95f, 1f));
            DrawCompetencyBar(col2X + 24, barStartY + 32, 220, "PRECISION (LINEARITY)", Mathf.Clamp01((float)avgLinearity), new Color(0f, 1f, 0.5f));
            DrawCompetencyBar(col2X + 24, barStartY + 64, 220, "CONSISTENCY (ACCURACY)", Mathf.Clamp01((float)(accuracy / 100f)), new Color(1f, 0.85f, 0.2f));
            DrawCompetencyBar(col2X + 24, barStartY + 96, 220, "COMPOSURE (STREAK)", Mathf.Clamp01(maxStreak / 6f), new Color(1f, 0.4f, 0.2f));
            DrawCompetencyBar(col2X + 24, barStartY + 128, 220, "TACTICS (IGL CALLS)", summary != null && summary.TotalScore > 10000 ? 0.9f : 0.65f, new Color(0.8f, 0.4f, 1f));

            // Bottom Call-to-Action Bar
            GUI.color = new Color(1f, 0.85f, 0.2f);
            var photoStyle = new GUIStyle(GUI.skin.label) { fontSize = 21, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(panelX, panelY + panelHeight - 64, panelWidth, 30), "📸 TAKE A PHOTO OF YOUR AIM DNA SCORECARD FOR BOOTH PRIZES!", photoStyle);

            GUI.color = new Color(0.7f, 0.7f, 0.7f);
            float resetRemaining = Mathf.Max(0f, inactivityTimeoutSeconds - (Time.time - _lastInputTime));
            var resetStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(panelX, panelY + panelHeight - 34, panelWidth, 26), $"Booth Kiosk Auto-Reset in {resetRemaining:F0}s... (Click or press Space to play again)", resetStyle);
        }

        private static void DrawCompetencyBar(float x, float y, float labelW, string label, float fill01, Color barColor)
        {
            var lblStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, labelW, 22), label, lblStyle);

            float barX = x + labelW + 10;
            float barW = 380;
            float barH = 14;

            // Track background
            GUI.color = new Color(0.08f, 0.12f, 0.18f, 0.9f);
            GUI.DrawTexture(new Rect(barX, y + 4, barW, barH), Texture2D.whiteTexture);

            // Fill bar
            GUI.color = barColor;
            GUI.DrawTexture(new Rect(barX, y + 4, barW * Mathf.Clamp01(fill01), barH), Texture2D.whiteTexture);

            // Percentage value
            var valStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            GUI.color = barColor;
            GUI.Label(new Rect(barX + barW + 10, y, 60, 22), $"{(fill01 * 100f):F0}%", valStyle);
        }
        #endregion
    }
}
