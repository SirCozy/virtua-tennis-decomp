#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VirtuaTennis.UnityPort.Rules;

namespace VirtuaTennis.UnityPort.Unity
{
    /// <summary>
    /// Boots a self-contained playable prototype when the package is present.
    /// No scene authoring or third-party assets are required for the first run.
    /// </summary>
    public static class EtennisPlayableBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreatePrototype()
        {
            if (UnityEngine.Object.FindObjectOfType<PlayableTennisMatch>() != null) return;
            var root = new GameObject("E-TENNIS PLAYABLE PROTOTYPE");
            root.AddComponent<PlayableTennisMatch>();
        }
    }

    public sealed class PlayableTennisMatch : MonoBehaviour
    {
        private const float CourtHalfWidth = 5.485f;
        private const float SinglesHalfWidth = 4.115f;
        private const float Baseline = 11.885f;
        private const float NetHeight = 0.92f;

        private Transform _generatedRoot;
        private Transform _player;
        private Transform _cpu;
        private Transform _ball;
        private Transform _playerRacket;
        private Transform _cpuRacket;
        private Vector3 _playerVelocity;
        private Vector3 _cpuVelocity;
        private float _playerTurnRate = 15f;
        private float _sprintMultiplier = 1.30f;
        private Camera _camera;
        private Material _courtMat, _lineMat, _netMat, _playerMat, _cpuMat, _ballMat, _racketMat;
        private readonly List<Material> _ownedMaterials = new List<Material>();
        private Vector3 _ballVelocity;
        private float _ballSpin;
        private float _ballTopspin;
        private float _gravity = 17.5f;
        private float _playerSpeed = 8.0f;
        private float _cpuSpeed = 5.4f;
        private float _hitCooldown;
        private float _serveTimer;
        private float _cpuServeTimer;
        private bool _playerServing = true;
        private bool _tieBreak;
        private int _cameraMode;
        private float _cpuThink;
        private int _bounces;
        private int _playerPoints;
        private int _cpuPoints;
        private int _playerGames;
        private int _cpuGames;
        private int _playerSets;
        private int _cpuSets;
        private int _rallyHits;
        private bool _ballLive;
        private bool _serving = true;
        private bool _gameOver;
        private string _status = "YOUR SERVE";
        private string _lastPoint = "";
        private GUIStyle _titleStyle, _scoreStyle, _buttonStyle, _hintStyle;
        private Vector2 _touchMove;
        private int _movementFingerId = -1;
        private Vector2 _joystickOrigin;
        private Vector2 _joystickCurrent;
        private float _dropGestureTimer;
        private int _chargingShot;
        private float _shotCharge;
        private float _chargingAimX;
        private float _mobileChargingAimX;
        private float _pendingShotAimX;
        private float _dropAimX;
        private readonly VirtuaTennis.UnityPort.Gameplay.SwingController _playerSwing = new VirtuaTennis.UnityPort.Gameplay.SwingController();
        private float _cpuSwingTimer;
        private float _movementInputX, _movementInputZ;
        private bool _lastHitterWasPlayer = true;
        private bool _isServe;
        private int _serveFaults;
        private bool _serveNetTouched;
        private bool _serveFromDeuceCourt = true;
        private bool _recoverAfterShot;
        private int _mobileChargingShot;
        private float _mobileShotCharge;
        private float _shotReadiness;
        private float _predictedContactDistance = 99f;
        private float _predictedContactTime;
        private int _pendingShotType;
        private float _pendingShotCharge;
        private float _pendingShotTimer;
        private bool _pointEnding;
        private float _pointEndElapsed;
        private float _pointAnnouncementTimer;
        private const float PointAnnouncementDuration = 3.2f;

        private void Start()
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.LandscapeLeft;
            Application.targetFrameRate = 60;
            _generatedRoot = new GameObject("E-TENNIS Generated Match Scene").transform;
            _generatedRoot.SetParent(transform, false);
            BuildMaterials();
            BuildCourt();
            BuildPlayers();
            BuildCamera();
            ResetPoint(true);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.04f);
            ReadMobileTouchInput(dt);
            if (_gameOver)
            {
                if (SafeKeyDown(KeyCode.Return)) ResetMatch();
                return;
            }

            _hitCooldown = Mathf.Max(0, _hitCooldown - dt);
            ReadMovement(dt);
            UpdateSwingAnimation(dt);
            if (_pointAnnouncementTimer > 0f) _pointAnnouncementTimer = Mathf.Max(0f, _pointAnnouncementTimer - dt);
            UpdateCpu(dt);
            UpdateBall(dt);

            if (SafeKeyDown(KeyCode.Space) && _serving && _playerServing) Serve();
            if (SafeKeyDown(KeyCode.C)) CycleCamera();
            if (_cpuServeTimer > 0f)
            {
                _cpuServeTimer -= dt;
                if (_cpuServeTimer <= 0f) CpuServe();
            }
            ReadShotInput(dt);
            ResolvePendingShot(dt);
            AdvanceAutoShotCharge(ref _chargingShot, ref _shotCharge, ref _chargingAimX, dt);
            AdvanceAutoShotCharge(ref _mobileChargingShot, ref _mobileShotCharge, ref _mobileChargingAimX, dt);
        }

        private void BuildMaterials()
        {
            _courtMat = Mat(new Color(0.08f, 0.29f, 0.24f));
            _lineMat = Mat(new Color(0.92f, 0.94f, 0.87f));
            _netMat = Mat(new Color(0.12f, 0.15f, 0.17f));
            _playerMat = Mat(new Color(0.95f, 0.63f, 0.16f));
            _cpuMat = Mat(new Color(0.20f, 0.48f, 0.88f));
            _ballMat = Mat(new Color(0.83f, 0.96f, 0.18f));
            _racketMat = Mat(new Color(0.08f, 0.08f, 0.09f));
        }

        private Material Mat(Color color)
        {
            // The repository can be opened directly as a minimal Unity project
            // before a URP pipeline asset is assigned. Select a shader compatible
            // with the active render pipeline so the first-run scene is not pink.
            var shader = GraphicsSettings.currentRenderPipeline != null
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader);
            material.color = color;
            _ownedMaterials.Add(material);
            return material;
        }

        private void BuildCourt()
        {
            Cube("Court", new Vector3(0, -0.18f, 0), new Vector3(11.8f, 0.35f, 24.8f), _courtMat);
            float singles = 4.115f;
            Line("Left sideline", new Vector3(-singles, 0.01f, 0), new Vector3(0.055f, 0.025f, 23.77f));
            Line("Right sideline", new Vector3(singles, 0.01f, 0), new Vector3(0.055f, 0.025f, 23.77f));
            Line("Left doubles alley", new Vector3(-CourtHalfWidth, 0.01f, 0), new Vector3(0.055f, 0.025f, 23.77f));
            Line("Right doubles alley", new Vector3(CourtHalfWidth, 0.01f, 0), new Vector3(0.055f, 0.025f, 23.77f));
            Line("Near baseline", new Vector3(0, 0.01f, -Baseline), new Vector3(11f, 0.025f, 0.055f));
            Line("Far baseline", new Vector3(0, 0.01f, Baseline), new Vector3(11f, 0.025f, 0.055f));
            Line("Service line near", new Vector3(0, 0.012f, -6.4f), new Vector3(8.23f, 0.025f, 0.055f));
            Line("Service line far", new Vector3(0, 0.012f, 6.4f), new Vector3(8.23f, 0.025f, 0.055f));
            Line("Centre service", new Vector3(0, 0.015f, 0), new Vector3(0.055f, 0.03f, 12.8f));
            Line("Centre mark near", new Vector3(0, 0.02f, -Baseline + 0.12f), new Vector3(0.08f, 0.03f, 0.24f));
            Line("Centre mark far", new Vector3(0, 0.02f, Baseline - 0.12f), new Vector3(0.08f, 0.03f, 0.24f));
            Cube("Net", new Vector3(0, NetHeight * 0.5f, 0), new Vector3(11.1f, NetHeight, 0.12f), _netMat);
            Cube("Net tape", new Vector3(0, NetHeight + 0.025f, 0), new Vector3(11.1f, 0.05f, 0.15f), _lineMat);
            Cylinder("Left net post", new Vector3(-5.6f, 0.55f, 0), 0.09f, 1.1f, _netMat);
            Cylinder("Right net post", new Vector3(5.6f, 0.55f, 0), 0.09f, 1.1f, _netMat);
            Cube("Ground", new Vector3(0, -0.42f, 0), new Vector3(200, 0.2f, 200), Mat(new Color(0.055f, 0.12f, 0.13f)));
        }

        private void BuildPlayers()
        {
            _player = CreatePlayer("YOU", new Vector3(0, 0.95f, -9.4f), _playerMat);
            _cpu = CreatePlayer("CPU", new Vector3(0, 0.95f, 9.4f), _cpuMat);
            _ball = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            _ball.SetParent(_generatedRoot, true);
            _ball.name = "Tennis Ball";
            _ball.localScale = Vector3.one * 0.24f;
            _ball.GetComponent<Renderer>().material = _ballMat;
            _ball.GetComponent<Collider>().enabled = false;
        }

        private Transform CreatePlayer(string label, Vector3 position, Material material)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(_generatedRoot, true);
            body.name = label;
            body.transform.position = position;
            body.transform.localScale = new Vector3(0.72f, 0.95f, 0.55f);
            body.GetComponent<Renderer>().material = material;
            body.GetComponent<Collider>().enabled = false;
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = label + " Head";
            head.transform.SetParent(body.transform, false);
            head.transform.localPosition = new Vector3(0, 0.92f, 0);
            head.transform.localScale = new Vector3(0.52f, 0.52f, 0.52f);
            head.GetComponent<Renderer>().material = Mat(new Color(0.76f, 0.58f, 0.43f));
            head.GetComponent<Collider>().enabled = false;
            var racket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            racket.name = label + " Racket";
            racket.transform.SetParent(body.transform, false);
            racket.transform.localPosition = new Vector3(0.52f, 0.15f, 0.12f);
            racket.transform.localRotation = Quaternion.Euler(90, 0, 18);
            racket.transform.localScale = new Vector3(0.055f, 0.48f, 0.055f);
            racket.GetComponent<Renderer>().material = _racketMat;
            racket.GetComponent<Collider>().enabled = false;
            if (label == "YOU") _playerRacket = racket.transform; else _cpuRacket = racket.transform;
            return body.transform;
        }

        private void BuildCamera()
        {
            foreach (Camera existingCamera in FindObjectsByType<Camera>(FindObjectsSortMode.None)) existingCamera.enabled = false;
            foreach (AudioListener existingListener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) existingListener.enabled = false;
            var go = new GameObject("Match Camera");
            go.tag = "MainCamera";
            go.transform.SetParent(_generatedRoot, false);
            _camera = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            _camera.fieldOfView = 48;
            _camera.transform.position = new Vector3(0, 18.2f, -29.0f);
            _camera.transform.rotation = Quaternion.Euler(28, 0, 0);
            _camera.backgroundColor = new Color(0.035f, 0.07f, 0.09f);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            var lightGo = new GameObject("Court Lighting");
            lightGo.transform.SetParent(_generatedRoot, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.transform.rotation = Quaternion.Euler(48, -32, 0);
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.62f);
        }

        private void ReadMovement(float dt)
        {
            float x = 0f, z = 0f;
            try { x = Input.GetAxisRaw("Horizontal"); z = Input.GetAxisRaw("Vertical"); }
            catch (InvalidOperationException) { }
            x = Mathf.Clamp(x + _touchMove.x, -1f, 1f);
            z = Mathf.Clamp(z + _touchMove.y, -1f, 1f);
            _movementInputX = x; _movementInputZ = z;
            Vector3 input = new Vector3(x, 0, z);
            if (input.sqrMagnitude > 1f) input.Normalize();

            // Tennis movement has acceleration, braking and a turn cost. Releasing
            // the stick does not instantly stop the athlete.
            float speed = _playerSpeed;
            try { if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) speed *= _sprintMultiplier; }
            catch (InvalidOperationException) { }
            float turnFactor = VirtuaTennis.UnityPort.Gameplay.PlayerMovementRules.TurnFactor(
                _playerVelocity.x, _playerVelocity.z, input.x, input.z);
            float directionFactor = VirtuaTennis.UnityPort.Gameplay.PlayerMovementRules.DirectionalSpeedFactor(input.x, input.z);
            Vector3 desiredVelocity = input * speed * turnFactor * directionFactor;
            // Recover towards a neutral backcourt position after striking.
            // Any manual input takes priority over the recovery assist.
            if (input.sqrMagnitude < 0.01f && _recoverAfterShot && _ballLive && _ballVelocity.z > 1.0f)
            {
                Vector3 home = new Vector3(Mathf.Clamp(-_ballVelocity.x * 0.18f, -1.8f, 1.8f), 0f, -9.4f);
                Vector3 toHome = home - _player.position;
                toHome.y = 0f;
                if (toHome.magnitude > 0.35f) desiredVelocity = toHome.normalized * speed * 0.62f;
                else _recoverAfterShot = false;
            }
            float response = VirtuaTennis.UnityPort.Gameplay.PlayerMovementRules.AccelerationResponse(
                input.sqrMagnitude > 0.01f, turnFactor);
            _playerVelocity = Vector3.MoveTowards(_playerVelocity, desiredVelocity, response * dt);
            Vector3 p = _player.position + _playerVelocity * dt;
            p.x = Mathf.Clamp(p.x, -4.25f, 4.25f);
            p.z = Mathf.Clamp(p.z, -13.1f, -0.7f);
            if ((p.x <= -4.249f && _playerVelocity.x < 0f) || (p.x >= 4.249f && _playerVelocity.x > 0f)) _playerVelocity.x = 0f;
            // The player may start a serve behind the baseline. Only stop
            // movement when pushing farther beyond the legal movement limits;
            // do not block forward movement while still behind the baseline.
            if ((p.z <= -13.1f && _playerVelocity.z < 0f) ||
                (p.z >= -0.7f && _playerVelocity.z > 0f))
                _playerVelocity.z = 0f;
            _player.position = p;

            Vector3 facing = _ballLive
                ? new Vector3(_ball.position.x - _player.position.x, 0, _ball.position.z - _player.position.z)
                : Vector3.forward;
            if (facing.sqrMagnitude > 0.01f)
                _player.forward = Vector3.Slerp(_player.forward, facing.normalized, dt * _playerTurnRate);
        }

        private void LateUpdate()
        {
            if (_camera == null || _player == null) return;
            float focusX = _ballLive ? Mathf.Lerp(_player.position.x, _ball.position.x, 0.42f) : _player.position.x * 0.22f;
            float focusY = _ballLive ? Mathf.Clamp(_ball.position.y * 0.10f, 0f, 1.25f) : 0f;
            Vector3 desired;
            Vector3 look;
            if (_cameraMode == 1)
            {
                desired = new Vector3(Mathf.Clamp(focusX * 0.3f, -1.5f, 1.5f), 25f + focusY, -33f);
                look = new Vector3(focusX * 0.2f, 0.4f + focusY * 0.35f, 0.5f);
            }
            else if (_cameraMode == 2)
            {
                desired = new Vector3(-24f, 12.5f + focusY, 0f);
                look = new Vector3(focusX * 0.15f, 0.8f + focusY * 0.3f, 0f);
            }
            else
            {
                desired = new Vector3(Mathf.Clamp(focusX * 0.48f, -2.4f, 2.4f), 18.2f + focusY, -29.0f);
                look = new Vector3(focusX * 0.25f, 0.7f + focusY * 0.55f, 0.8f);
            }
            _camera.transform.position = Vector3.Lerp(_camera.transform.position, desired, Time.deltaTime * 2.8f);
            _camera.transform.rotation = Quaternion.Slerp(_camera.transform.rotation,
                Quaternion.LookRotation(look - _camera.transform.position), Time.deltaTime * 2.2f);
        }

        private void CycleCamera()
        {
            _cameraMode = (_cameraMode + 1) % 3;
            _status = _cameraMode == 0 ? "BASELINE CAMERA" :
                      _cameraMode == 1 ? "HIGH COURT CAMERA" : "SIDE CAMERA";
        }

        private void UpdateSwingAnimation(float dt)
        {
            _playerSwing.Tick(dt);
            float playerSwing = _playerSwing.IsActive ? Mathf.Sin(_playerSwing.Progress * Mathf.PI) : 0f;
            if (_playerRacket != null)
                _playerRacket.localRotation = Quaternion.Euler(90f + playerSwing * 105f, 0f, 18f + playerSwing * 35f);

            if (_cpuSwingTimer > 0f) _cpuSwingTimer = Mathf.Max(0f, _cpuSwingTimer - dt);
            float cpuSwing = _cpuSwingTimer > 0f ? Mathf.Sin((1f - _cpuSwingTimer / 0.22f) * Mathf.PI) : 0f;
            if (_cpuRacket != null)
                _cpuRacket.localRotation = Quaternion.Euler(90f - cpuSwing * 95f, 0f, 18f - cpuSwing * 30f);
        }

        private void UpdateCpu(float dt)
        {
            if (_pointEnding) return;
            if (_cpuThink > 0f) _cpuThink = Mathf.Max(0f, _cpuThink - dt);

            // Recovery position when the CPU is not receiving a shot.
            Vector3 target = new Vector3(0f, _cpu.position.y, 8.9f);
            float interceptTime = 0f;
            bool hasIntercept = false;

            if (_ballLive && _lastHitterWasPlayer)
            {
                // Select a reachable contact point along the incoming trajectory.
                // Unlike landing-point pursuit, this allows the CPU to volley or
                // take the ball after its bounce, as the original game does.
                const float contactHeight = 1.05f;
                float discriminant = _ballVelocity.y * _ballVelocity.y +
                    2f * _gravity * (_ball.position.y - contactHeight);

                if (discriminant >= 0f)
                {
                    float root = Mathf.Sqrt(discriminant);
                    float t1 = (_ballVelocity.y - root) / _gravity;
                    float t2 = (_ballVelocity.y + root) / _gravity;
                    if (t1 > 0.035f) interceptTime = t1;
                    if (t2 > 0.035f && (interceptTime <= 0f || t2 < interceptTime))
                        interceptTime = t2;
                    hasIntercept = interceptTime > 0f && interceptTime < 1.35f;
                }

                // If the ball is already inside the contact band, react now.
                if (!hasIntercept && _ball.position.z > 0.25f &&
                    _ball.position.y >= 0.48f && _ball.position.y <= 2.75f)
                {
                    interceptTime = 0.06f;
                    hasIntercept = true;
                }

                if (hasIntercept)
                {
                    Vector3 future = _ball.position + _ballVelocity * interceptTime;
                    future.y = 0f;
                    // Move to the player's side of the contact point so the
                    // racket can meet the ball in front of the body.
                    target.x = Mathf.Clamp(future.x, -3.95f, 3.95f);
                    target.z = Mathf.Clamp(future.z - 0.72f, 0.9f, 10.8f);
                }
                else
                {
                    // No safe contact height yet: recover centrally rather than
                    // chasing a distant landing point blindly.
                    target.x = Mathf.Clamp(_ball.position.x * 0.35f, -2.6f, 2.6f);
                    target.z = 8.9f;
                }
            }

            Vector3 delta = target - _cpu.position;
            delta.y = 0f;
            Vector3 desired = delta.sqrMagnitude > 0.025f
                ? delta.normalized * (_cpuSpeed * (hasIntercept ? 1.12f : 0.82f))
                : Vector3.zero;
            _cpuVelocity = Vector3.MoveTowards(_cpuVelocity, desired, 12f * dt);
            _cpu.position += _cpuVelocity * dt;
            _cpu.position = new Vector3(
                Mathf.Clamp(_cpu.position.x, -4.15f, 4.15f),
                _cpu.position.y,
                Mathf.Clamp(_cpu.position.z, 0.65f, 12.7f));

            Vector3 facing = _ballLive
                ? new Vector3(_ball.position.x - _cpu.position.x, 0f, _ball.position.z - _cpu.position.z)
                : Vector3.back;
            if (facing.sqrMagnitude > 0.01f)
                _cpu.forward = Vector3.Slerp(_cpu.forward, facing.normalized, dt * 12f);

            // Racket contact is based on side, height, approach and spacing.
            // Requiring a previous player hit prevents double-hits by the CPU.
            if (!_pointEnding && _ballLive && _lastHitterWasPlayer && _cpuThink <= 0f &&
                _ball.position.z > 0.25f &&
                _ball.position.y >= 0.42f && _ball.position.y <= 2.85f)
            {
                Vector3 ballFlat = new Vector3(_ball.position.x, 0f, _ball.position.z);
                Vector3 cpuFlat = new Vector3(_cpu.position.x, 0f, _cpu.position.z);
                float distance = Vector3.Distance(ballFlat, cpuFlat);
                bool approaching = _ballVelocity.z > 0.05f || _bounces > 0;
                if (approaching && distance <= 1.85f)
                    CpuReturn();
            }
        }

        private void UpdateBall(float dt)
        {
            if (!_ballLive) return;

            // Integrate the ball in small physics steps. The match update is
            // frame-rate dependent, but collision decisions should not be.
            // This reduces missed net and ground contacts on fast shots.
            const float maxStep = 1f / 120f;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / maxStep));
            float stepDt = dt / steps;
            for (int i = 0; i < steps && _ballLive; i++)
                UpdateBallStep(stepDt);
        }

        private void UpdateBallStep(float dt)
        {
            if (!_ballLive) return;
            if (_pointEnding)
            {
                _pointEndElapsed += dt;
                _ballVelocity.y -= _gravity * dt;
                _ball.position += _ballVelocity * dt;
                bool outsideCamera = false;
                if (_camera != null)
                {
                    Vector3 view = _camera.WorldToViewportPoint(_ball.position);
                    outsideCamera = view.z <= 0f || view.x < -0.08f || view.x > 1.08f ||
                                    view.y < -0.08f || view.y > 1.08f;
                }
                if ((_pointEndElapsed >= 0.85f && outsideCamera) || _pointEndElapsed >= 3.0f)
                {
                    _ballLive = false;
                    _serveTimer = 0.35f;
                    Invoke(nameof(PrepareNextPoint), _serveTimer);
                }
                return;
            }
            // Lightweight spin model: topspin dips and kicks forward, while slice
            // bends laterally and loses horizontal speed through the bounce.
            Vector3 previousBallPosition = _ball.position;
            _ballVelocity.x += _ballSpin * dt;
            // Topspin adds downward acceleration during flight; slice instead
            // bends the ball laterally through _ballSpin.
            _ballVelocity.y -= (_gravity + _ballTopspin) * dt;
            _ball.position += _ballVelocity * dt;

            // Test the segment crossing the net plane instead of checking only
            // the final frame position. This prevents fast shots tunnelling
            // through the net between rendered frames.
            float netDeltaZ = _ball.position.z - previousBallPosition.z;
            if (Mathf.Abs(netDeltaZ) > 0.0001f &&
                previousBallPosition.z * _ball.position.z <= 0f)
            {
                float crossing = Mathf.Clamp01(-previousBallPosition.z / netDeltaZ);
                float crossingHeight = Mathf.Lerp(previousBallPosition.y, _ball.position.y, crossing);
                if (crossingHeight < NetHeight && crossingHeight > 0.12f)
                {
                    if (_isServe && crossingHeight >= NetHeight - 0.12f)
                    {
                        // A serve that clips the tape and still lands in the
                        // correct service box is replayed without adding a fault.
                        _serveNetTouched = true;
                    }
                    else
                    {
                        if (_isServe) HandleServeFault("SERVE NET");
                        else AwardPoint("NET");
                        return;
                    }
                }
            }

            if (_ball.position.y <= 0.12f)
            {
                bool freshGroundContact = previousBallPosition.y > 0.1201f;
                _ball.position = new Vector3(_ball.position.x, 0.12f, _ball.position.z);

                if (freshGroundContact)
                {
                    _bounces++;
                    float bounceBoost = _ballTopspin > 0.1f ? 0.72f : 0.68f;
                    // Very soft shots can otherwise fail to rise above the
                    // floor on the next substep and be counted as an instant
                    // second bounce. Preserve a small, playable rebound.
                    _ballVelocity.y = Mathf.Max(1.35f, Mathf.Abs(_ballVelocity.y) * bounceBoost);
                    _ballVelocity.x *= 0.91f;
                    _ballVelocity.z *= _ballTopspin > 0.1f ? 1.10f : 0.91f;
                    _ballSpin *= 0.38f;
                    _ballTopspin *= 0.28f;
                }
                else if (_ballVelocity.y < 0f)
                {
                    // Keep a ball resting on the court from accumulating
                    // downward velocity while horizontal motion continues.
                    _ballVelocity.y = 0f;
                }

                bool onPlayerSide = _ball.position.z < 0;
                if (_isServe && _bounces == 1)
                {
                    bool receiverSide = _lastHitterWasPlayer ? _ball.position.z > 0f : _ball.position.z < 0f;
                    bool insideServiceBox = Mathf.Abs(_ball.position.x) <= SinglesHalfWidth && Mathf.Abs(_ball.position.z) >= 6.4f && Mathf.Abs(_ball.position.z) <= Baseline;
                    int courtSide = _serveFromDeuceCourt ? -1 : 1;
                    int expectedWorldSide = _lastHitterWasPlayer ? courtSide : -courtSide;
                    bool diagonalBox = expectedWorldSide * _ball.position.x >= -0.0275f;
                    bool legalServeLanding = TennisServeRules.IsLegalLanding(
                        receiverSide, insideServiceBox, diagonalBox);
                    if (!legalServeLanding)
                    {
                        HandleServeFault("FAULT");
                        return;
                    }
                    if (TennisServeRules.ShouldReplayLet(_isServe, _serveNetTouched, legalServeLanding))
                    {
                        _ballLive = false;
                        _serving = true;
                        _serveNetTouched = false;
                        _status = "LET - REPLAY SERVE";
                        _serveTimer = 0.65f;
                        Invoke(nameof(RetryServe), _serveTimer);
                        return;
                    }
                    _isServe = false;
                    _serveFaults = 0;
                    _status = "RALLY";
                }
                else
                {
                    bool inCourt = Mathf.Abs(_ball.position.x) <= SinglesHalfWidth && Mathf.Abs(_ball.position.z) <= Baseline;
                    if (!inCourt) { AwardPoint("SHOT OUT"); return; }
                }
                if (_bounces >= 2)
                {
                    AwardPoint(onPlayerSide ? "CPU WINS RALLY" : "YOU WIN RALLY");
                    return;
                }
            }

            if (Mathf.Abs(_ball.position.x) > 7f || Mathf.Abs(_ball.position.z) > 14f || _ball.position.y < -2f)
            {
                AwardPoint(_ball.position.z < 0 ? "CPU WINS RALLY" : "YOU WIN RALLY");
            }
        }

        private void HandleServeFault(string reason)
        {
            if (_serveFaults == 0)
            {
                _serveFaults = 1;
                _ballLive = false;
                _serving = true;
                _status = reason + " - SECOND SERVE";
                _serveTimer = 0.9f;
                Invoke(nameof(RetryServe), _serveTimer);
            }
            else
            {
                AwardPoint("DOUBLE FAULT");
            }
        }

        private void RetryServe()
        {
            if (_gameOver || !_serving) return;
            if (_playerServing) Serve(); else CpuServe();
        }

        private void Serve()
        {
            if (!_serving || _gameOver || !_playerServing) return;
            StartServe(true);
        }

        private void CpuServe()
        {
            if (!_serving || _gameOver || _playerServing) return;
            StartServe(false);
        }

        private void StartServe(bool playerServer)
        {
            _serving = false;
            _ballLive = true;
            _bounces = 0;
            _rallyHits = 0;
            _recoverAfterShot = false;
            _lastHitterWasPlayer = playerServer;
            _recoverAfterShot = playerServer;
            _isServe = true;
            _serveNetTouched = false;
            int courtSide = _serveFromDeuceCourt ? -1 : 1;
            // The receiver faces the opposite direction, so the world-space
            // diagonal reverses when the server changes ends.
            int targetSide = playerServer ? courtSide : -courtSide;
            // Stand behind the baseline on the correct half of the court.
            Transform serverTransform = playerServer ? _player : _cpu;
            serverTransform.position = new Vector3(
                -targetSide * 2.4f,
                0.95f,
                playerServer ? -12.6f : 12.6f);
            Vector3 server = serverTransform.position;
            Vector3 start = server + new Vector3(playerServer ? 0.35f : -0.35f, 1.45f, playerServer ? 0.2f : -0.2f);
            _ball.position = start;
            float targetX = targetSide * 2.25f;
            float targetZ = playerServer ? 8.7f : -8.7f;
            Vector3 serveDirection = new Vector3(targetX - start.x, 0f, targetZ - start.z).normalized;
            _ballSpin = 0f;
            _ballTopspin = 0f;
            _ballVelocity = serveDirection * 18.0f + Vector3.up * 8.6f;
            _status = playerServer ? (_serveFaults == 0 ? "YOUR FIRST SERVE" : "YOUR SECOND SERVE") : (_serveFaults == 0 ? "CPU FIRST SERVE" : "CPU SECOND SERVE");
        }

        // Virtua Tennis-style controls: move into position, hold a shot button to
        // build charge, then release to swing. Direction at release influences aim.
        // A single tap arms the selected shot. Once the player reaches the
        // predicted contact area, the gauge fills automatically and the shot
        // is released by the game at the contact window.
        private void ReadShotInput(float dt)
        {
            if (_chargingShot != 0) return;
            if (SafeKeyDown(KeyCode.J)) { _chargingShot = 1; _shotCharge = 0f; _chargingAimX = _movementInputX; }
            else if (SafeKeyDown(KeyCode.K)) { _chargingShot = _movementInputZ > 0.55f ? 4 : 2; _shotCharge = 0f; _chargingAimX = _movementInputX; }
            else if (SafeKeyDown(KeyCode.L)) { _chargingShot = 3; _shotCharge = 0f; _chargingAimX = _movementInputX; }
        }

        private void AdvanceAutoShotCharge(ref int shotType, ref float charge, ref float aimX, float dt)
        {
            if (shotType == 0) return;
            if (Mathf.Abs(_movementInputX) > 0.18f) aimX = _movementInputX;
            else if (shotType != 4) aimX = 0f;
            _shotReadiness = CalculateShotReadiness();
            if (_shotReadiness > 0.12f)
                charge = Mathf.Min(1f, charge + dt * 1.05f * _shotReadiness);

            if ((_shotReadiness > 0.12f && charge >= 0.98f) ||
                (_predictedContactTime > 0f && _predictedContactTime <= 0.16f))
            {
                int selectedShot = shotType;
                float selectedCharge = charge;
                _pendingShotAimX = aimX;
                shotType = 0;
                charge = 0f;
                aimX = 0f;
                TryPlayerHit(selectedShot, selectedCharge);
            }
        }

        // Predict the next playable contact point. Charge builds once the athlete
        // reaches a sensible hitting position, rewarding early preparation.
        private float CalculateShotReadiness()
        {
            _predictedContactDistance = 99f;
            _predictedContactTime = 0f;
            if (!_ballLive || _lastHitterWasPlayer || _ball.position.z > 1.1f || _ballVelocity.z >= -0.05f)
                return 0f;

            const float contactHeight = 1.05f;
            float discriminant = _ballVelocity.y * _ballVelocity.y +
                2f * _gravity * (_ball.position.y - contactHeight);
            float contactTime = 0f;
            if (discriminant >= 0f)
            {
                float root = Mathf.Sqrt(discriminant);
                float t1 = (_ballVelocity.y - root) / _gravity;
                float t2 = (_ballVelocity.y + root) / _gravity;
                if (t1 > 0.035f) contactTime = t1;
                if (t2 > 0.035f && (contactTime <= 0f || t2 < contactTime)) contactTime = t2;
            }
            if (contactTime <= 0f || contactTime > 1.35f) return 0f;

            Vector3 predicted = _ball.position + _ballVelocity * contactTime;
            Vector2 playerFlat = new Vector2(_player.position.x, _player.position.z);
            Vector2 contactFlat = new Vector2(predicted.x, predicted.z);
            _predictedContactDistance = Vector2.Distance(playerFlat, contactFlat);
            _predictedContactTime = contactTime;

            float spacing = 1f - Mathf.Clamp01(Mathf.Abs(_predictedContactDistance - 1.05f) / 1.45f);
            float timeFactor = Mathf.Clamp01(contactTime / 0.28f);
            return spacing * timeFactor;
        }

        private void TryPlayerHit(bool power) => TryPlayerHit(power ? 1 : 2, power ? 0.8f : 0.35f);

        private void TryPlayerHit(int shotType, float charge)
        {
            if (_pointEnding || !_ballLive || _lastHitterWasPlayer || _hitCooldown > 0f ||
                _pendingShotTimer > 0f || _ball.position.z > 1.1f)
            {
                _pendingShotAimX = 0f;
                return;
            }

            // The player has committed to a swing. Do not silently discard it
            // just because the athlete is out of reach; ResolvePendingShot owns
            // the actual contact test and reports a genuine swing-and-miss.
            if (!_playerSwing.Begin(shotType)) return;
            _pendingShotType = shotType;
            _pendingShotCharge = charge;
            _pendingShotTimer = 0.24f;
        }

        private void ResolvePendingShot(float dt)
        {
            if (_pointEnding)
            {
                _pendingShotTimer = 0f;
                _pendingShotAimX = 0f;
                return;
            }
            if (_pendingShotType == 0) return;
            if (!_playerSwing.IsContactWindow)
            {
                _pendingShotTimer = Mathf.Max(0f, _pendingShotTimer - dt);
                if (_pendingShotTimer <= 0f)
                {
                    _pendingShotType = 0;
                    _pendingShotAimX = 0f;
                    _status = "SWING & MISS";
                }
                return;
            }
            _pendingShotTimer = 0f;

            int shotType = _pendingShotType;
            float charge = _pendingShotCharge;
            _pendingShotType = 0;
            if (!_ballLive || _lastHitterWasPlayer || _ball.position.z > 1.1f)
            {
                _status = "SWING & MISS";
                _pendingShotAimX = 0f;
                return;
            }

            Vector3 flatBall = new Vector3(_ball.position.x, 0f, _ball.position.z);
            Vector3 flatPlayer = new Vector3(_player.position.x, 0f, _player.position.z);
            float distance = Vector3.Distance(flatBall, flatPlayer);
            if (distance > 2.25f || _ball.position.y > 3.25f)
            {
                _status = "SWING & MISS";
                _pendingShotAimX = 0f;
                return;
            }

            float heightQuality = 1f - Mathf.Clamp01(Mathf.Abs(_ball.position.y - 1.05f) / 2.2f);
            float spacingQuality = 1f - Mathf.Clamp01(Mathf.Abs(distance - 1.05f) / 1.35f);
            float timing = Mathf.Clamp01(0.20f + heightQuality * 0.30f + spacingQuality * 0.30f);
            float arrivalQuality = CalculateShotReadiness();
            timing = Mathf.Clamp01(timing * 0.72f + arrivalQuality * 0.28f);
            PlayerReturn(shotType, charge, timing, _pendingShotAimX);
            _pendingShotAimX = 0f;
        }

        private void PlayerReturn(int shotType, float charge, float timing, float aimX)
        {
            _hitCooldown = 0.42f;
            _lastHitterWasPlayer = true;
            _recoverAfterShot = true;
            _bounces = 0;
            _rallyHits++;
            // Neutral stick targets the centre lane; held left/right selects
            // the corresponding side, as in Virtua Tennis.
            float aim = Mathf.Abs(aimX) < 0.18f ? 0f : Mathf.Sign(aimX) * 2.85f;
            float intendedDepth = shotType == 4 ? 2.7f : shotType == 3 ? 10.55f : 9.35f;
            // Late/poor contact can leave the ball short, even on the hitter's
            // own side. Better timing earns the intended court depth.
            float depthQuality = Mathf.Clamp01((timing - 0.18f) / 0.62f);
            float depth = Mathf.Lerp(-2.0f, intendedDepth, depthQuality);
            Vector3 target = new Vector3(aim, 0f, depth);
            float chargedPower = Mathf.Lerp(0.90f, 1.10f, charge);
            float contactPenalty = Mathf.Lerp(0.82f, 1.08f, timing);
            float lift = shotType == 4 ? 4.2f : shotType == 3 ? 10.8f : shotType == 2 ? 6.7f : 8.0f;
            _ballSpin = shotType == 2 ? Mathf.Sign(aim - _ball.position.x) * (2.4f + charge * 1.8f) : 0.12f;
            _ballTopspin = shotType == 4 ? 2.8f : shotType == 1 ? 4.2f + charge * 3.0f : shotType == 2 ? 0.35f : 0f;
            LaunchBallAt(target, lift, shotType == 4 ? chargedPower * contactPenalty * 0.72f : chargedPower * contactPenalty);
            if (shotType == 1) _status = "TOPSPIN";
            else if (shotType == 2) _status = "SLICE";
            else if (shotType == 3) _status = "LOB";
            else _status = "DROP SHOT";
        }

        private void CpuReturn()
        {
            _lastHitterWasPlayer = false;
            _cpuSwingTimer = 0.22f;
            _cpuThink = 0.55f;
            _bounces = 0;
            _rallyHits++;
            // Read the player's court position and target the open side. Add a
            // small difficulty-scaled variation so the CPU is not perfectly robotic.
            float openSide = _player.position.x >= 0f ? -1f : 1f;
            float targetX = Mathf.Clamp(openSide * UnityEngine.Random.Range(2.0f, 3.7f) +
                                        UnityEngine.Random.Range(-0.45f, 0.45f), -3.85f, 3.85f);
            bool playerDeep = _player.position.z < -9.7f;
            bool playerNearNet = _player.position.z > -3.0f;
            int cpuShot = playerNearNet ? 3 : playerDeep && UnityEngine.Random.value < 0.35f ? 2 : UnityEngine.Random.Range(0, 2);
            float targetDepth = cpuShot == 3 ? -10.8f : cpuShot == 2 ? -6.0f : UnityEngine.Random.Range(-10.7f, -9.0f);
            Vector3 target = new Vector3(targetX, 0f, targetDepth);
            float cpuLift = cpuShot == 3 ? 10.9f : cpuShot == 2 ? 6.4f : UnityEngine.Random.Range(7.4f, 8.4f);
            _ballSpin = cpuShot == 1 ? UnityEngine.Random.Range(-3.0f, 3.0f) : 0.1f;
            _ballTopspin = cpuShot == 0 ? UnityEngine.Random.Range(2.0f, 3.4f) : cpuShot == 1 ? 0.25f : 0f;
            LaunchBallAt(target, cpuLift, UnityEngine.Random.Range(0.94f, 1.04f));
            _status = "CPU RETURN";
        }

        private void LaunchBallAt(Vector3 target, float lift, float speedScale)
        {
            // Solve horizontal velocity from the intended landing point and
            // ballistic flight time instead of relying on a fixed speed.
            float verticalAcceleration = Mathf.Max(1f, _gravity + _ballTopspin);
            float height = Mathf.Max(0.05f, _ball.position.y - 0.12f);
            float flightTime = (lift + Mathf.Sqrt(lift * lift + 2f * verticalAcceleration * height)) /
                               verticalAcceleration;
            flightTime = Mathf.Max(0.2f, flightTime);
            Vector3 horizontalDistance = new Vector3(target.x - _ball.position.x, 0f, target.z - _ball.position.z);
            _ballVelocity = horizontalDistance / flightTime * speedScale + Vector3.up * lift;
        }

        private void AwardPoint(string reason)
        {
            if (_pointEnding) return;
            _pointEnding = true;
            _pendingShotTimer = 0f;
            _pendingShotAimX = 0f;
            _pointEndElapsed = 0f;
            _pointAnnouncementTimer = PointAnnouncementDuration;
            bool playerWon = TennisScoringRules.IsPlayerPointWinner(reason, _lastHitterWasPlayer);
            if (playerWon) _playerPoints++; else _cpuPoints++;
            _serveFromDeuceCourt = !_serveFromDeuceCourt;
            _lastPoint = reason;
            _status = reason;
            _serveTimer = 0f;
        }

        private void PrepareNextPoint()
        {
            if (_gameOver) return;
            if (_tieBreak)
            {
                int totalTieBreakPoints = _playerPoints + _cpuPoints;
                if (_playerPoints >= 7 && _playerPoints - _cpuPoints >= 2)
                {
                    _playerSets++;
                    FinishMatch(true);
                    return;
                }
                if (_cpuPoints >= 7 && _cpuPoints - _playerPoints >= 2)
                {
                    _cpuSets++;
                    FinishMatch(false);
                    return;
                }
                // First server serves one point; thereafter service changes
                // after every two points (after completed odd-numbered points).
                if ((totalTieBreakPoints & 1) == 1) _playerServing = !_playerServing;
                ResetPoint(false);
                return;
            }

            if (_playerPoints >= 4 && _playerPoints - _cpuPoints >= 2)
            {
                _playerGames++;
                _playerServing = !_playerServing;
                _playerPoints = _cpuPoints = 0;
                if (_playerGames >= 6 && _playerGames - _cpuGames >= 2)
                {
                    _playerSets++;
                    _playerGames = _cpuGames = 0;
                }
            }
            else if (_cpuPoints >= 4 && _cpuPoints - _playerPoints >= 2)
            {
                _cpuGames++;
                _playerServing = !_playerServing;
                _playerPoints = _cpuPoints = 0;
                if (_cpuGames >= 6 && _cpuGames - _playerGames >= 2)
                {
                    _cpuSets++;
                    _playerGames = _cpuGames = 0;
                }
            }
            if (_playerGames == 6 && _cpuGames == 6)
            {
                _tieBreak = true;
                _playerPoints = _cpuPoints = 0;
                ResetPoint(false);
                _status = "TIE-BREAK";
                return;
            }
            if (_playerSets >= 1 || _cpuSets >= 1)
            {
                _gameOver = true;
                _status = _playerSets > _cpuSets ? "MATCH WON" : "MATCH LOST";
                return;
            }
            ResetPoint(false);
        }

        private void FinishMatch(bool playerWon)
        {
            _tieBreak = false;
            _gameOver = true;
            _ballLive = false;
            _serving = false;
            _status = playerWon ? "MATCH WON" : "MATCH LOST";
        }

        private void ResetPoint(bool first)
        {
            _ballLive = false;
            _pointEnding = false;
            _pointEndElapsed = 0f;
            _serving = true;
            _cpuServeTimer = _playerServing ? 0f : 0.85f;
            _recoverAfterShot = false;
            _lastHitterWasPlayer = true;
            _isServe = false;
            _serveNetTouched = false;
            _serveFaults = 0;
            _pendingShotType = 0;
            _pendingShotTimer = 0f;
            // Do not carry an armed/charged shot across a point boundary.
            _chargingShot = 0;
            _shotReadiness = 0f;
            _shotCharge = 0f;
            _chargingAimX = 0f;
            _mobileChargingShot = 0;
            _mobileShotCharge = 0f;
            _mobileChargingAimX = 0f;
            _pendingShotAimX = 0f;
            _dropAimX = 0f;
            _dropGestureTimer = 0f;
            _playerSwing.Reset();
            _cpuSwingTimer = 0f;
            _bounces = 0;
            _player.position = new Vector3(0, 0.95f, -9.4f);
            _cpu.position = new Vector3(0, 0.95f, 9.4f);
            _playerVelocity = Vector3.zero; _cpuVelocity = Vector3.zero;
            _ball.position = _player.position + new Vector3(0.5f, 1.1f, 0);
            _ballVelocity = Vector3.zero;
            _ballSpin = 0f;
            _ballTopspin = 0f;
            _status = first ? "YOUR SERVE" : (_playerServing ? "YOUR SERVE" : "CPU SERVE");
        }

        private void ResetMatch()
        {
            _playerPoints = _cpuPoints = _playerGames = _cpuGames = _playerSets = _cpuSets = 0;
            _playerServing = true;
            _tieBreak = false;
            _serveFaults = 0;
            _serveFromDeuceCourt = true;
            _isServe = false;
            _cpuServeTimer = 0f;
            _gameOver = false;
            ResetPoint(true);
        }

        private void OnGUI()
        {
            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                _scoreStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold };
                _hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, normal = { textColor = new Color(0.85f, 0.9f, 0.92f) } };
            }

            GUI.Label(new Rect(18, 12, 360, 34), "E-TENNIS  |  EXHIBITION", _titleStyle);
            string youPoints = _tieBreak ? _playerPoints.ToString() : PointName(_playerPoints, _cpuPoints);
            string cpuPoints = _tieBreak ? _cpuPoints.ToString() : PointName(_cpuPoints, _playerPoints);
            string serverMark = _playerServing ? "YOU SERVE" : "CPU SERVES";
            string scoreLine = "SETS " + _playerSets + "-" + _cpuSets +
                "   YOU  " + youPoints + " (" + _playerGames + ")" +
                "     CPU  " + cpuPoints + " (" + _cpuGames + ")";
            GUI.Label(new Rect(18, 48, Mathf.Min(Screen.width - 36f, 620f), 28), scoreLine, _scoreStyle);
            GUI.Label(new Rect(18, 80, 460, 30), _status + "  |  " + serverMark, _scoreStyle);

            if (_pointAnnouncementTimer > 0f)
            {
                GUIStyle announcement = new GUIStyle(GUI.skin.box)
                {
                    fontSize = compactAnnouncementFont(),
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.white }
                };
                float bannerWidth = Mathf.Min(Screen.width - 36f, 440f);
                GUI.Box(new Rect((Screen.width - bannerWidth) * 0.5f, Screen.height * 0.24f, bannerWidth, 66f), _lastPoint, announcement);
            }

            if (_chargingShot != 0 || _mobileChargingShot != 0)
            {
                float visibleCharge = _chargingShot != 0 ? _shotCharge : _mobileShotCharge;
                string chargeLabel = _shotReadiness > 0.12f
                    ? "AUTO SHOT GAUGE  " + Mathf.RoundToInt(visibleCharge * 100f) + "%"
                    : "SHOT ARMED  |  MOVE INTO POSITION";
                GUI.Label(new Rect(18, 108, Mathf.Min(Screen.width - 36f, 520f), 24), chargeLabel, _scoreStyle);
            }

            bool compactControls = Screen.width < 760;
            if (Application.isMobilePlatform)
            {
                GUI.Label(new Rect(18, Screen.height - 28, Screen.width - 36, 22),
                    "JOYSTICK TO MOVE  •  TAP SHOT  •  DOWN-SWIPE + SLICE: DROP", _hintStyle);
                DrawMobileControls();
            }
            else
            {
                GUI.Label(new Rect(18, Screen.height - 28, compactControls ? Screen.width - 36 : 720, 22),
                    compactControls ? "MOVE  •  TAP SHOT TO ARM  •  W + K: DROP" :
                    "MOVE: WASD / ARROWS   SHIFT: SPRINT   TAP J: TOPSPIN   TAP K: SLICE (W + K: DROP)   TAP L: LOB   SPACE: SERVE   C: CAMERA", _hintStyle);

                float bw = compactControls ? Mathf.Clamp(Screen.width * 0.24f, 76f, 104f) : Mathf.Clamp(Screen.width * 0.17f, 112f, 160f);
                float bh = compactControls ? 42f : 48f;
                float y = Screen.height - bh - 52f;
                Rect topSpinRect = compactControls
                    ? new Rect(Screen.width - bw - 14f, Screen.height - 190f, bw, bh)
                    : new Rect(Screen.width - bw * 3f - 42f, y, bw, bh);
                Rect sliceRect = compactControls
                    ? new Rect(Screen.width - bw - 14f, Screen.height - 142f, bw, bh)
                    : new Rect(Screen.width - bw * 2f - 30f, y, bw, bh);
                Rect lobRect = compactControls
                    ? new Rect(Screen.width - bw - 14f, Screen.height - 94f, bw, bh)
                    : new Rect(Screen.width - bw - 18f, y, bw, bh);
                if (GUI.Button(topSpinRect, "TOPSPIN", _buttonStyle)) BeginMobileCharge(1);
                if (GUI.Button(sliceRect, "SLICE", _buttonStyle)) BeginMobileCharge(2);
                if (GUI.Button(lobRect, "LOB", _buttonStyle)) BeginMobileCharge(3);
                if (_serving && _playerServing && GUI.Button(
                    new Rect(Screen.width - bw - 14f, compactControls ? Screen.height - 238f : y - 58f, bw, bh), "SERVE", _buttonStyle)) Serve();
                if (GUI.Button(new Rect(Screen.width - bw - 14f, 14f, bw, 40f), "CAMERA", _buttonStyle)) CycleCamera();

                _touchMove = Vector2.zero;
                float padX = 18f, pad = compactControls ? 44f : 48f;
                float padY = Screen.height - (compactControls ? 150f : 178f);
                if (GUI.RepeatButton(new Rect(padX + pad, padY, pad, pad), "↑", _buttonStyle)) _touchMove.y += 1f;
                if (GUI.RepeatButton(new Rect(padX + pad, padY + pad, pad, pad), "↓", _buttonStyle)) _touchMove.y -= 1f;
                if (GUI.RepeatButton(new Rect(padX, padY + pad, pad, pad), "←", _buttonStyle)) _touchMove.x -= 1f;
                if (GUI.RepeatButton(new Rect(padX + pad * 2f, padY + pad, pad, pad), "→", _buttonStyle)) _touchMove.x += 1f;
            }

            if (_gameOver && GUI.Button(new Rect(Screen.width * 0.5f - 90, Screen.height * 0.5f, 180, 52), "PLAY AGAIN", _buttonStyle))
                ResetMatch();
        }

        private void GetMobileControlRects(out Rect topSpin, out Rect slice, out Rect lob, out Rect serve, out Rect camera)
        {
            Rect safe = Screen.safeArea;
            float safeTop = Screen.height - safe.yMax;
            float safeBottom = Screen.height - safe.yMin;
            float safeRight = safe.xMax;
            float bw = Mathf.Clamp(safe.width * 0.19f, 104f, 154f);
            float bh = Mathf.Clamp(safe.height * 0.105f, 48f, 64f);
            float right = safeRight - 18f;
            float gap = 10f;
            float bottom = safeBottom - 48f;
            topSpin = new Rect(right - bw, bottom - (bh + gap) * 2f, bw, bh);
            slice = new Rect(right - bw, bottom - (bh + gap), bw, bh);
            lob = new Rect(right - bw, bottom, bw, bh);
            serve = new Rect(right - bw, bottom - (bh + gap) * 3f, bw, bh);
            camera = new Rect(right - bw, safeTop + 14f, bw, 42f);
        }

        private Vector2 ScreenToGui(Vector2 screenPosition)
        {
            return new Vector2(screenPosition.x, Screen.height - screenPosition.y);
        }

        private void ReadMobileTouchInput(float dt)
        {
            if (!Application.isMobilePlatform) return;
            if (_dropGestureTimer > 0f) _dropGestureTimer = Mathf.Max(0f, _dropGestureTimer - dt);

            try
            {
                GetMobileControlRects(out Rect topSpin, out Rect slice, out Rect lob, out Rect serve, out Rect camera);
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    Vector2 guiPosition = ScreenToGui(touch.position);

                    if (touch.phase == TouchPhase.Began)
                    {
                        if (_gameOver)
                        {
                            if (new Rect(Screen.width * 0.5f - 90f, Screen.height * 0.5f, 180f, 52f).Contains(guiPosition))
                                ResetMatch();
                            continue;
                        }
                        if (topSpin.Contains(guiPosition)) BeginMobileCharge(1);
                        else if (slice.Contains(guiPosition)) BeginMobileCharge(2);
                        else if (lob.Contains(guiPosition)) BeginMobileCharge(3);
                        else if (_serving && _playerServing && serve.Contains(guiPosition)) Serve();
                        else if (camera.Contains(guiPosition)) CycleCamera();
                        else if (_movementFingerId == -1 &&
                                 touch.position.x <= Screen.safeArea.xMin + Screen.safeArea.width * 0.48f &&
                                 touch.position.y <= Screen.safeArea.yMin + Screen.safeArea.height * 0.68f)
                        {
                            _movementFingerId = touch.fingerId;
                            _joystickOrigin = touch.position;
                            _joystickCurrent = touch.position;
                            _touchMove = Vector2.zero;
                        }
                    }
                    else if (touch.fingerId == _movementFingerId &&
                             (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary))
                    {
                        _joystickCurrent = touch.position;
                        float radius = Mathf.Max(54f, Screen.width * 0.075f);
                        Vector2 delta = (_joystickCurrent - _joystickOrigin) / radius;
                        _touchMove = Vector2.ClampMagnitude(delta, 1f);
                    }
                    else if (touch.fingerId == _movementFingerId &&
                             (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled))
                    {
                        Vector2 delta = touch.position - _joystickOrigin;
                        float radius = Mathf.Max(54f, Screen.width * 0.075f);
                        if (delta.y < -radius * 0.72f)
                        {
                            _dropGestureTimer = 0.75f;
                            _dropAimX = Mathf.Abs(delta.x) < radius * 0.18f
                                ? 0f : Mathf.Sign(delta.x);
                        }
                        _movementFingerId = -1;
                        _touchMove = Vector2.zero;
                    }
                }
            }
            catch (InvalidOperationException)
            {
                // The project is configured for Both input backends; keep the
                // match playable if a platform disables the legacy touch API.
            }
        }

        private void DrawMobileControls()
        {
            GetMobileControlRects(out Rect topSpin, out Rect slice, out Rect lob, out Rect serve, out Rect camera);
            GUI.Box(topSpin, "TOPSPIN", _buttonStyle);
            GUI.Box(slice, "SLICE", _buttonStyle);
            GUI.Box(lob, "LOB", _buttonStyle);
            if (_serving && _playerServing) GUI.Box(serve, "SERVE", _buttonStyle);
            GUI.Box(camera, "CAMERA", _buttonStyle);

            Rect safe = Screen.safeArea;
            Vector2 anchor = new Vector2(safe.xMin + safe.width * 0.18f, safe.yMin + safe.height * 0.19f);
            Vector2 centre = _movementFingerId >= 0 ? _joystickOrigin : anchor;
            Vector2 thumb = _movementFingerId >= 0 ? _joystickCurrent : anchor;
            float radius = Mathf.Max(54f, Screen.width * 0.075f);
            Rect baseRect = new Rect(centre.x - radius, Screen.height - centre.y - radius, radius * 2f, radius * 2f);
            Rect thumbRect = new Rect(thumb.x - radius * 0.34f, Screen.height - thumb.y - radius * 0.34f, radius * 0.68f, radius * 0.68f);
            GUI.Box(baseRect, "MOVE");
            GUI.Box(thumbRect, "");
        }

        private void BeginMobileCharge(int shotType)
        {
            if (_mobileChargingShot == 0)
            {
                float swipeRadius = Mathf.Max(54f, Screen.width * 0.075f);
                bool activeDownSwipe = _movementFingerId >= 0 &&
                    _joystickCurrent.y - _joystickOrigin.y < -swipeRadius * 0.72f;
                bool deliberateDrop = shotType == 2 && (_dropGestureTimer > 0f || activeDownSwipe);
                _mobileChargingShot = deliberateDrop ? 4 : shotType;
                _mobileChargingAimX = deliberateDrop
                    ? (activeDownSwipe
                        ? Mathf.Abs(_joystickCurrent.x - _joystickOrigin.x) < swipeRadius * 0.18f
                            ? 0f : Mathf.Sign(_joystickCurrent.x - _joystickOrigin.x)
                        : _dropAimX)
                    : _movementInputX;
                if (deliberateDrop)
                {
                    _dropGestureTimer = 0f;
                    _dropAimX = 0f;
                }
                _mobileShotCharge = 0f;
            }
        }

        private static int compactAnnouncementFont() => Screen.width < 760 ? 18 : 24;

        private static bool SafeKeyDown(KeyCode key)
        {
            try { return Input.GetKeyDown(key); }
            catch (InvalidOperationException) { return false; }
        }

        private static string PointName(int points, int opponentPoints) =>
            TennisScoringRules.PointName(points, opponentPoints);

        private void OnDestroy()
        {
            if (_generatedRoot != null) Destroy(_generatedRoot.gameObject);
            for (int i = 0; i < _ownedMaterials.Count; i++)
                if (_ownedMaterials[i] != null) Destroy(_ownedMaterials[i]);
            _ownedMaterials.Clear();
        }

        private void Cube(string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(_generatedRoot, true);
            go.name = name; go.transform.position = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().material = material;
            go.GetComponent<Collider>().enabled = false;
        }

        private void Line(string name, Vector3 position, Vector3 scale) => Cube(name, position, scale, _lineMat);

        private void Cylinder(string name, Vector3 position, float radius, float height, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.transform.SetParent(_generatedRoot, true);
            go.name = name; go.transform.position = position; go.transform.localScale = new Vector3(radius * 2, height * 0.5f, radius * 2);
            go.GetComponent<Renderer>().material = material;
            go.GetComponent<Collider>().enabled = false;
        }
    }
}
#endif
