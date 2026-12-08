using System;
using CrcMove;
using CrcMove.Controller;
using Scourt.Utility;
using UnityEngine;

namespace Crc3d3.Enhance
{
    internal sealed class FirstPersonController
    {
        internal enum Mode
        {
            None,
            City,
            Romance
        }

        internal static FirstPersonController Instance { get; private set; }

        private readonly ModConfig _config;
        private readonly HeadVisibility _headVisibility = new HeadVisibility();
        private readonly BodySkinCut _bodySkinCut = new BodySkinCut();
        private readonly ViewRig _rig = new ViewRig();
        private readonly MoveAdapter _move;

        private Mode _mode;
        private bool _active;
        private bool _wantRomance;
        private bool _romanceAutoSuppressed;
        private int _romanceSessionKey;

        private Maid _maid;
        private TBody _body;
        private Transform _head;
        private Transform _eyeL;
        private Transform _eyeR;
        private CameraMain _main;
        private Camera _lens;
        private UltimateOrbitCamera _orbit;

        // 城市普通模式站定时冻结的身体朝向（只有这个模式需要它）
        private float _idleBodyYaw;
        private bool _wasMoving;
        private bool _recentering;

        private float _headToEyeY;

        // 夜战不积分类似 yaw/pitch，只在头部局部坐标上叠加偏移
        private float _romanceYawOffset;
        private float _romancePitchOffset;
        private bool _romanceFreeLook;
        private float _romanceIdle;

        private float _savedFov;
        private bool _nearClipWasEnabled;
        private float _savedNearClip;
        private CursorLockMode _savedLock;
        private bool _savedVisible;
        private bool _ownsCursor;
        private bool _menuReleasedCursor;
        private bool _nearClipCaptured;

        private Vector3 _fieldPosition;
        private Quaternion _fieldRotation;
        private bool _hasFieldPose;
        private int _sceneHandle;

        private bool _menuOpen;
        private float _graceUntil;
        private float _nextRefresh;
        private Reason _status = Reason.None;
        private Reason _lastStopReason = Reason.None;
        private Reason _cityReason = Reason.None;
        private Reason _romanceReason = Reason.None;
        private bool _cityOk;
        private bool _romanceOk;
        private bool _debug;

        internal FirstPersonController(ModConfig config)
        {
            _config = config;
            _move = new MoveAdapter(config, _rig);
            Instance = this;
        }

        internal static bool IsActive => Instance != null && Instance._active;

        internal string CityDiagnostic =>
            _cityOk ? S.T("fps.diag.available") : ReasonText(_cityReason, "fps.diag.notChecked");

        internal string RomanceDiagnostic =>
            _romanceOk ? S.T("fps.diag.available") : ReasonText(_romanceReason, "fps.diag.notChecked");

        internal bool FreeLookActive =>
            _active && (_mode == Mode.City ? _rig.FreeLook : _romanceFreeLook);

        internal string StatusText
        {
            get
            {
                if (!_config.Enabled.Value) return S.T("fps.status.modOff");
                if (!_config.FirstPersonEnabled.Value) return S.T("fps.status.fpOff");
                if (_active)
                {
                    string mode = _mode == Mode.City
                        ? S.T("fps.status.cityName")
                        : S.T("fps.status.romanceName");
                    string look = FreeLookActive ? S.T("fps.status.freeLook") : string.Empty;
                    string recenter = _recentering ? S.T("fps.status.recenter") : string.Empty;
                    return mode + S.T("fps.status.active") + look + recenter;
                }
                if (_lastStopReason.IsSet)
                {
                    return S.T("fps.status.retry", _lastStopReason.Text, _config.ToggleHotkey.DisplayName());
                }
                return _status.IsSet ? _status.Text : S.T("fps.status.idle");
            }
        }

        private static string ReasonText(Reason reason, string fallbackKey) =>
            reason.IsSet ? reason.Text : S.T(fallbackKey);

        internal static bool BlocksOrbit(UltimateOrbitCamera camera)
        {
            FirstPersonController instance = Instance;
            return instance != null && instance._active && instance._orbit != null && camera == instance._orbit;
        }

        internal static void AfterPlayerUpdate(PlayerMoveController player)
        {
            FirstPersonController instance = Instance;
            if (instance == null || !instance._active || instance._mode != Mode.City) return;
            if (player == null || player.maid != instance._maid) return;
            if (player.IsHoldingFollow) return; // 被伴侣拉着走时朝向由游戏驱动
            MoveAdapter.WriteBody(instance._maid, instance._rig.BodyYaw);
        }

        internal static bool ShouldSkipDirection(PlayerMoveController player)
        {
            FirstPersonController instance = Instance;
            return instance != null && instance._active && instance._mode == Mode.City &&
                   instance._maid != null && player != null && player.maid == instance._maid;
        }

        internal static void ModifyMoveVector(BaseMoveController controller, ref Vector3 vector)
        {
            FirstPersonController instance = Instance;
            if (instance == null || !instance._active || instance._mode != Mode.City) return;
            instance.ModifyMoveVectorInternal(controller, ref vector);
        }

        private void ModifyMoveVectorInternal(BaseMoveController controller, ref Vector3 vector)
        {
            PlayerMoveController player = GameProbe.Player;
            if (player == null || controller != player || player.playerInput == null) return;

            Vector2 input = MoveAdapter.ReadInput(player);
            if (input.sqrMagnitude < 0.0001f) return;
            if (vector.sqrMagnitude < 0.000001f) return;

            vector = _rig.FreeLook
                ? _move.BodyRelativeVector(vector, input, _rig.BodyYaw)
                : _move.CameraRelativeVector(vector, input, _rig.ViewYaw);
        }

        internal void BeforeOrbit(UltimateOrbitCamera camera)
        {
            try
            {
                if (!_active || camera == null || camera != _orbit || !_hasFieldPose) return;
                if (_mode == Mode.City && (GameProbe.IsAdvMode || !GameProbe.IsFieldOperationEnabled)) return;
                camera.transform.SetPositionAndRotation(_fieldPosition, _fieldRotation);
            }
            catch (Exception exception)
            {
                LogError(exception);
            }
        }

        internal void AfterOrbit(UltimateOrbitCamera camera)
        {
            try
            {
                if (!_active || camera == null || camera != _orbit) return;
                if (_mode == Mode.City && (GameProbe.IsAdvMode || !GameProbe.IsFieldOperationEnabled)) return;
                _fieldPosition = camera.transform.position;
                _fieldRotation = camera.transform.rotation;
                _hasFieldPose = true;
            }
            catch (Exception exception)
            {
                LogError(exception);
            }
        }

        // ------------------------------------------------------------------ 每帧推进

        internal void Tick(float deltaTime)
        {
            if (!GameProbe.IsReady) return;
            _debug = _config.Debug.Value;
            GameProbe.DebugEnabled = _debug;

            if (_active && (_maid == null || !_maid.gameObject.scene.isLoaded ||
                            _maid.gameObject.scene.handle != _sceneHandle))
            {
                StopInternal(true, true, new Reason("fps.stop.sceneChanged"), false);
                return;
            }
            if (_active && _mode == Mode.City && _ownsCursor && !_menuOpen &&
                Cursor.lockState != CursorLockMode.Locked)
            {
                _ownsCursor = false;
            }

            if (!_config.Enabled.Value || !_config.FirstPersonEnabled.Value)
            {
                if (_active) StopInternal(true, true,
                    new Reason(_config.Enabled.Value ? "fps.stop.fpOff" : "fps.stop.modOff"));
                return;
            }

            bool sessionToggle = !_menuOpen && _config.ToggleHotkey.IsDown();
            bool lookToggle = !_menuOpen && GameProbe.IsGameFocused && _config.FreeLookHotkey.IsDown();

            bool cityOk = TryCity(sessionToggle, out Reason cityReason);
            bool romanceOk = TryRomance(out Maid romanceActor, out Reason romanceReason);
            _cityOk = cityOk;
            _romanceOk = romanceOk;
            _cityReason = cityReason;
            _romanceReason = romanceReason;

            int sessionKey = RomanceProbe.SessionKey();
            if (sessionKey != _romanceSessionKey)
            {
                _romanceSessionKey = sessionKey;
                _romanceAutoSuppressed = false;
            }

            if (lookToggle && _active)
            {
                if (_mode == Mode.City) ToggleCityFreeLook();
                else if (_mode == Mode.Romance) ToggleRomanceFreeLook();
            }

            if (sessionToggle)
            {
                if (_active)
                {
                    if (_mode == Mode.Romance) _romanceAutoSuppressed = true;
                    StopInternal(true, _mode != Mode.Romance, new Reason("fps.stop.manual"));
                    return;
                }
                if (cityOk)
                {
                    StartCity();
                    return;
                }
                if (romanceOk)
                {
                    StartRomance(romanceActor);
                    return;
                }
                _status = new Reason("fps.stop.cannotEnter", cityOk ? romanceReason : cityReason);
                _lastStopReason = Reason.None;
                return;
            }

            if (_active)
            {
                bool grace = Time.unscaledTime < _graceUntil;
                if (_mode == Mode.City)
                {
                    if (!cityOk)
                    {
                        if (grace) return;
                        StopInternal(true, true, new Reason("fps.stop.cityLost", cityReason), false);
                        return;
                    }
                    UpdateCity(deltaTime);
                }
                else if (_mode == Mode.Romance)
                {
                    if (!romanceOk)
                    {
                        if (grace) return;
                        SuspendRomance(new Reason("fps.stop.romanceLost", romanceReason));
                        return;
                    }
                    if (romanceActor != _maid)
                    {
                        StopInternal(true, false, new Reason("fps.stop.actorChanged"), false);
                        StartRomance(romanceActor);
                        return;
                    }
                    UpdateRomance(deltaTime);
                }
                return;
            }

            if (romanceOk && _config.RomanceAutoEnter.Value && !_romanceAutoSuppressed)
            {
                StartRomance(romanceActor);
                return;
            }
            if (_wantRomance && romanceOk && !_romanceAutoSuppressed)
            {
                StartRomance(romanceActor);
            }
            else if (!romanceOk && !_lastStopReason.IsSet)
            {
                _status = romanceReason;
            }
        }

        private bool TryCity(bool forceChase, out Reason reason)
        {
            reason = Reason.None;
            try
            {
                if (!GameProbe.IsReady) { reason = new Reason("reason.city.notReady"); return false; }
                if (GameProbe.IsAdvMode) { reason = new Reason("reason.city.adv"); return false; }
                if (!GameProbe.IsFieldOperationEnabled) { reason = new Reason("reason.city.noField"); return false; }
                PlayerMoveController player = GameProbe.Player;
                if (player == null || player.maid == null) { reason = new Reason("reason.city.noPlayer"); return false; }
                Maid maid = player.maid;
                if (!maid.Visible) { reason = new Reason("reason.city.invisible"); return false; }
                if (maid.body0 == null || !maid.body0.isLoadedBody || maid.body0.trsHead == null)
                {
                    reason = new Reason("reason.city.noBody");
                    return false;
                }
                PlayerMoveController.CameraMode mode = player.GetCurrentCameraMode();
                bool holding = IsHoldingNow(player);
                bool validMode = mode == PlayerMoveController.CameraMode.TPS_Head ||
                                 mode == PlayerMoveController.CameraMode.TPS_Shoulder ||
                                 (holding && mode == PlayerMoveController.CameraMode.TPS_HoldingHand);
                if (!validMode)
                {
                    reason = new Reason(holding ? "reason.city.cameraModeHolding" : "reason.city.cameraMode");
                    return false;
                }
                if (!player.isChasePlayerCamera) { reason = new Reason("reason.city.notChasing"); return false; }
                if (player.IsMoveSuppressed) { reason = new Reason("reason.city.moveSuppressed"); return false; }
                CameraMain camera = player.Camera;
                if (!GameProbe.CameraUsable(camera)) { reason = new Reason("reason.city.noCamera"); return false; }
                if (GameProbe.HasCameraTween(camera)) { reason = new Reason("reason.city.tween"); return false; }
                // 追走相机要遍历全部对象，只在激活、开菜单或按切换键时才查。
                if ((_active || SettingsMenu.IsOpen || forceChase) && GameProbe.HasCameraChase(forceChase))
                {
                    reason = new Reason("reason.city.chase");
                    return false;
                }
                if (GameProbe.IsPhotoModeActive) { reason = new Reason("reason.city.photo"); return false; }
                if (GameProbe.IsNativeFpsActive) { reason = new Reason("reason.city.nativeFps"); return false; }
                return true;
            }
            catch (Exception exception)
            {
                reason = new Reason("reason.city.readFailed", GameProbe.ShortError(exception));
                return false;
            }
        }

        private bool TryRomance(out Maid actor, out Reason reason)
        {
            actor = null;
            if (!RomanceProbe.TryGet(out actor, out reason)) return false;
            try
            {
                CameraMain camera = GameProbe.MainCamera;
                if (!GameProbe.CameraUsable(camera)) { reason = new Reason("reason.city.noCamera"); return false; }
                if (GameProbe.IsPhotoModeActive) { reason = new Reason("reason.city.photo"); return false; }
                if (GameProbe.IsNativeFpsActive) { reason = new Reason("reason.city.nativeFps"); return false; }
                if (actor == null || actor.body0 == null || actor.body0.trsHead == null)
                {
                    reason = new Reason("reason.romance.bodyNotLoaded");
                    return false;
                }
                return true;
            }
            catch (Exception exception)
            {
                reason = new Reason("reason.romance.cameraReadFailed", GameProbe.ShortError(exception));
                return false;
            }
        }

        // ------------------------------------------------------------------ 会话生命周期

        private void StartCity()
        {
            try
            {
                PlayerMoveController player = GameProbe.Player;
                if (player == null) return;
                _mode = Mode.City;
                _lastStopReason = Reason.None;
                _maid = player.maid;
                _body = _maid.body0;
                _head = _body.trsHead;
                _eyeL = _body.trsEyeL;
                _eyeR = _body.trsEyeR;
                _main = player.Camera;
                _lens = _main != null ? _main.camera : null;
                _orbit = _main != null ? _main.GetComponent<UltimateOrbitCamera>() : null;
                if (_orbit == null || _lens == null) throw new InvalidOperationException("main camera is missing the orbit/camera component");

                _sceneHandle = maidSceneHandle();
                _fieldPosition = _main.transform.position;
                _fieldRotation = _main.transform.rotation;
                _hasFieldPose = true;

                _rig.Reset(_maid.transform.eulerAngles.y);
                _idleBodyYaw = _rig.BodyYaw;
                _wasMoving = false;
                _recentering = false;

                _headToEyeY = _head != null
                    ? EyeHeightWorld() - (_head.position.y - _maid.transform.position.y)
                    : 0f;

                _savedFov = _lens.fieldOfView;
                _nearClipWasEnabled = _main.isNearClipUpdateEnabled;
                _savedNearClip = _lens.nearClipPlane;
                _main.isNearClipUpdateEnabled = false;
                _lens.nearClipPlane = _config.NearClip.Value;
                _nearClipCaptured = true;

                SaveAndTakeCursor(!_menuOpen);
                try { _headVisibility.Start(_body, _head, _maid, _config.HideMode.Value); }
                catch (Exception headException) { Plugin.Log?.LogWarning("[FPS] city head hide failed: " + headException.Message); }
                ApplyBodySkinCut();
                _active = true;
                _graceUntil = Time.unscaledTime + 0.3f;
                _wantRomance = false;
                _status = new Reason("fps.status.startCity");
                Plugin.Log?.LogInfo("[FPS] start city");
            }
            catch (Exception exception)
            {
                StopInternal(true, true,
                    new Reason("fps.stop.startCityFailed", GameProbe.ShortError(exception)), false);
                Plugin.Log?.LogError(exception);
            }
        }

        private void StartRomance(Maid actor)
        {
            try
            {
                if (actor == null) return;
                _mode = Mode.Romance;
                _lastStopReason = Reason.None;
                _maid = actor;
                _body = actor.body0;
                _head = _body.trsHead;
                _eyeL = _body.trsEyeL;
                _eyeR = _body.trsEyeR;
                _main = GameProbe.MainCamera;
                _lens = _main != null ? _main.camera : null;
                _orbit = _main != null ? _main.GetComponent<UltimateOrbitCamera>() : null;
                if (_lens == null) throw new InvalidOperationException("main camera unavailable");

                _sceneHandle = maidSceneHandle();
                _fieldPosition = _main.transform.position;
                _fieldRotation = _main.transform.rotation;
                _hasFieldPose = true;

                _romanceFreeLook = false;
                _romanceIdle = 0f;
                _recentering = false;
                _romanceYawOffset = 0f;
                _romancePitchOffset = 0f;

                _savedFov = _lens.fieldOfView;
                _nearClipWasEnabled = _main.isNearClipUpdateEnabled;
                _savedNearClip = _lens.nearClipPlane;
                _main.isNearClipUpdateEnabled = false;
                _lens.nearClipPlane = _config.NearClip.Value;
                _nearClipCaptured = true;

                _savedLock = Cursor.lockState;
                _savedVisible = Cursor.visible;
                _ownsCursor = false;
                _menuReleasedCursor = false;

                try { _headVisibility.Start(_body, _head, _maid, _config.HideMode.Value); }
                catch (Exception headException) { Plugin.Log?.LogWarning("[FPS] romance head hide failed: " + headException.Message); }
                ApplyBodySkinCut();
                _active = true;
                _graceUntil = Time.unscaledTime + 0.3f;
                _wantRomance = true;
                _status = new Reason("fps.status.startRomance");
                Plugin.Log?.LogInfo("[FPS] start romance");
            }
            catch (Exception exception)
            {
                StopInternal(true, false,
                    new Reason("fps.stop.startRomanceFailed", GameProbe.ShortError(exception)), false);
                Plugin.Log?.LogError(exception);
            }
        }

        // ------------------------------------------------------------------ 城市

        private void UpdateCity(float deltaTime)
        {
            if (_maid == null || _body == null) { StopInternal(true, true, new Reason("fps.stop.playerLost"), false); return; }
            if (!_menuOpen && Cursor.lockState != CursorLockMode.Locked)
            {
                StopInternal(true, true, new Reason("fps.stop.cursorReleased"), true);
                return;
            }

            PlayerMoveController player = GameProbe.Player;
            bool canLook = !_menuOpen && GameProbe.IsGameFocused && Cursor.lockState == CursorLockMode.Locked;
            if (canLook) ApplyCityLook();

            if (_rig.FreeLook) UpdateCityFreeLook(deltaTime, canLook, player);
            else UpdateCityNormal(player);

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 0.15f;
                try { _headVisibility.Refresh(_maid); }
                catch (Exception exception) { Plugin.Log?.LogWarning("[FPS] city head hide refresh failed: " + exception.Message); }
                RefreshBodySkinCut();
            }
        }

        private void ApplyCityLook()
        {
            float dx = InputUtility.NInput.GetAxis("Mouse X");
            float dy = InputUtility.NInput.GetAxis("Mouse Y");
            if (!float.IsFinite(dx) || !float.IsFinite(dy)) return;
            if (Mathf.Abs(dx) < 0.0001f && Mathf.Abs(dy) < 0.0001f) return;

            float sensX = (_orbit != null ? _orbit.xSpeed * _orbit.invertXValue : 1f) * _config.Sensitivity.Value;
            float sensY = (_orbit != null ? _orbit.ySpeed * _orbit.invertYValue : 1f) * _config.Sensitivity.Value;
            _rig.AddLook(dx * sensX, -dy * sensY);
        }

        private void UpdateCityFreeLook(float deltaTime, bool canLook, PlayerMoveController player)
        {
            if (canLook && player != null && !player.IsHoldingFollow)
            {
                float turn = _move.TurnDelta(MoveAdapter.ReadInput(player), deltaTime);
                if (Mathf.Abs(turn) > 0.0001f) _rig.AddTurn(turn);
            }

            if (!_config.FullFreeLook.Value) _rig.ClampOffset(_config.YawLimit.Value);
            _rig.ClampPitch(_config.PitchUpLimit.Value, _config.PitchDownLimit.Value);
            UpdateCityRecenter(deltaTime);
        }

        private void UpdateCityNormal(PlayerMoveController player)
        {
            if (IsMoving(player))
            {
                _rig.FollowView();
                _wasMoving = true;
            }
            else
            {
                if (_wasMoving)
                {
                    _idleBodyYaw = ViewRig.Normalize(_maid.transform.eulerAngles.y);
                    _wasMoving = false;
                }
                _rig.SetBody(_idleBodyYaw);
                // 站定时身体冻结，镜头相对身体的左右偏转才需要限位。
                if (!_config.FullFreeLook.Value) _rig.ClampOffset(_config.YawLimit.Value);
            }
            _rig.ClampPitch(85f, 85f);
            _recentering = false;
            _rig.ResetIdle();
        }

        private void UpdateCityRecenter(float deltaTime)
        {
            _rig.TickIdle(deltaTime);
            if (!_config.Recenter.Value || _menuOpen)
            {
                _recentering = false;
                return;
            }

            bool wanted = _rig.IdleTime >= Mathf.Max(0f, _config.RecenterDelay.Value) &&
                          (Mathf.Abs(_rig.Offset) > 0.5f ||
                           (_config.RecenterPitch.Value && Mathf.Abs(_rig.ViewPitch) > 0.5f));
            if (!wanted)
            {
                _recentering = false;
                return;
            }

            _recentering = _rig.StepRecenter(deltaTime, _config.RecenterSpeed.Value, _config.RecenterPitch.Value);
        }

        // ------------------------------------------------------------------ 夜战

        private void UpdateRomance(float deltaTime)
        {
            if (_maid == null || _body == null || _head == null) { SuspendRomance(new Reason("fps.stop.romanceActorLost")); return; }

            if (!_config.RomanceFreeLook.Value && _romanceFreeLook)
            {
                SetRomanceFreeLook(false, !_menuOpen);
            }

            if (_romanceFreeLook)
            {
                bool looking = false;
                if (!_menuOpen && Cursor.lockState == CursorLockMode.Locked && GameProbe.IsGameFocused)
                {
                    float dx = InputUtility.NInput.GetAxis("Mouse X");
                    float dy = InputUtility.NInput.GetAxis("Mouse Y");
                    if (float.IsFinite(dx) && float.IsFinite(dy) &&
                        (Mathf.Abs(dx) > 0.0001f || Mathf.Abs(dy) > 0.0001f))
                    {
                        float sensX = (_orbit != null ? _orbit.xSpeed * _orbit.invertXValue : 1f) *
                                      _config.Sensitivity.Value;
                        float sensY = (_orbit != null ? _orbit.ySpeed * _orbit.invertYValue : 1f) *
                                      _config.Sensitivity.Value;
                        _romanceYawOffset += dx * sensX;
                        _romancePitchOffset -= dy * sensY;
                        _romanceIdle = 0f;
                        looking = true;
                    }
                }

                if (!_config.FullFreeLook.Value)
                {
                    float limit = Mathf.Clamp(_config.YawLimit.Value, 0f, 180f);
                    _romanceYawOffset = Mathf.Clamp(_romanceYawOffset, -limit, limit);
                }
                _romancePitchOffset = Mathf.Clamp(_romancePitchOffset,
                    -Mathf.Clamp(_config.PitchUpLimit.Value, 0f, 85f),
                    Mathf.Clamp(_config.PitchDownLimit.Value, 0f, 85f));

                if (!looking) _romanceIdle += deltaTime;
                UpdateRomanceRecenter(deltaTime);
            }
            else
            {
                _recentering = false;
            }

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 0.15f;
                try { _headVisibility.Refresh(_maid); }
                catch (Exception exception) { Plugin.Log?.LogWarning("[FPS] romance head hide refresh failed: " + exception.Message); }
                RefreshBodySkinCut();
            }
        }

        private void UpdateRomanceRecenter(float deltaTime)
        {
            if (!_config.Recenter.Value || _menuOpen)
            {
                _recentering = false;
                return;
            }
            if (_romanceIdle < Mathf.Max(0f, _config.RecenterDelay.Value))
            {
                _recentering = false;
                return;
            }

            float step = Mathf.Max(10f, _config.RecenterSpeed.Value) * deltaTime;
            _romanceYawOffset = Mathf.MoveTowards(_romanceYawOffset, 0f, step);
            if (_config.RecenterPitch.Value)
                _romancePitchOffset = Mathf.MoveTowards(_romancePitchOffset, 0f, step);

            bool done = Mathf.Abs(_romanceYawOffset) < 0.5f &&
                        (!_config.RecenterPitch.Value || Mathf.Abs(_romancePitchOffset) < 0.5f);
            if (done)
            {
                _romanceYawOffset = 0f;
                if (_config.RecenterPitch.Value) _romancePitchOffset = 0f;
            }
            _recentering = !done;
        }

        // ------------------------------------------------------------------ 自由视角切换

        internal void ToggleFreeLookFromMenu()
        {
            if (!_active)
            {
                _status = new Reason("fps.status.notActiveToggle");
                return;
            }
            if (_mode == Mode.City) ToggleCityFreeLook();
            else if (_mode == Mode.Romance) ToggleRomanceFreeLook();
        }

        private void ToggleCityFreeLook()
        {
            if (!_active || _mode != Mode.City) return;
            bool enable = !_rig.FreeLook;
            _rig.SetFreeLook(enable);
            _recentering = false;
            if (enable)
            {
                _wasMoving = false;
            }
            else
            {
                _idleBodyYaw = _rig.BodyYaw;
                _wasMoving = IsMoving(GameProbe.Player);
            }
            _status = new Reason(enable ? "fps.status.cityFree" : "fps.status.startCity");
            if (_debug) Plugin.Log?.LogInfo("[FPS] city free-look=" + enable);
        }

        private void ToggleRomanceFreeLook()
        {
            if (!_active || _mode != Mode.Romance) return;
            if (!_config.RomanceFreeLook.Value)
            {
                _status = new Reason("fps.status.romanceFreeDisabled");
                return;
            }
            SetRomanceFreeLook(!_romanceFreeLook, !_menuOpen);
            _status = new Reason(_romanceFreeLook ? "fps.status.romanceFree" : "fps.status.startRomance");
        }

        private void SetRomanceFreeLook(bool enable, bool handleCursor)
        {
            if (enable == _romanceFreeLook) return;
            _romanceFreeLook = enable;
            _romanceIdle = 0f;
            _recentering = false;
            _romanceYawOffset = 0f;
            _romancePitchOffset = 0f;
            if (handleCursor)
            {
                if (enable) AcquireRomanceCursor();
                else ReleaseRomanceCursor();
            }
        }

        private void AcquireRomanceCursor()
        {
            if (_ownsCursor) return;
            _savedLock = Cursor.lockState;
            _savedVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            _ownsCursor = true;
        }

        private void ReleaseRomanceCursor()
        {
            if (!_ownsCursor) return;
            Cursor.lockState = _savedLock;
            Cursor.visible = _savedVisible;
            _ownsCursor = false;
        }

        // ------------------------------------------------------------------ 相机位姿

        internal void Present()
        {
            if (!_active || _main == null || _lens == null || _maid == null) return;
            try
            {
                if (_mode == Mode.City && (GameProbe.IsAdvMode || !GameProbe.IsFieldOperationEnabled))
                {
                    if (Time.unscaledTime < _graceUntil) return;
                    StopInternal(true, true, new Reason("fps.stop.cameraTakenOver"), false);
                    return;
                }
                _main.isNearClipUpdateEnabled = false;
                _lens.nearClipPlane = Mathf.Clamp(_config.NearClip.Value, 0.01f, 0.2f);
                float desiredFov = _config.Fov.Value > 0f ? _config.Fov.Value : _savedFov;
                if (Mathf.Abs(_lens.fieldOfView - desiredFov) > 0.01f) _lens.fieldOfView = desiredFov;

                if (_mode == Mode.City) PresentCity();
                else if (_mode == Mode.Romance) PresentRomance();
            }
            catch (Exception exception)
            {
                LogError(exception);
                StopInternal(true, true,
                    new Reason("fps.stop.cameraFailed", GameProbe.ShortError(exception)), false);
            }
        }

        private void PresentCity()
        {
            PlayerMoveController player = GameProbe.Player;
            if (player == null || !player.IsHoldingFollow)
                MoveAdapter.WriteBody(_maid, _rig.BodyYaw);

            Quaternion flat = Quaternion.Euler(0f, _rig.ViewYaw, 0f);
            Vector3 position = _head != null
                ? _head.position + Vector3.up * _headToEyeY
                : _maid.transform.position + Vector3.up * 1.5f;
            position += flat * Vector3.right * _config.OffsetX.Value;
            position += Vector3.up * _config.OffsetY.Value;
            position += flat * Vector3.forward * _config.OffsetZ.Value;

            _main.transform.SetPositionAndRotation(position,
                Quaternion.Euler(_rig.ViewPitch, _rig.ViewYaw, 0f));
        }

        private void PresentRomance()
        {
            if (_head == null) return;
            Vector3 eye = _head.position;
            if (_eyeL != null && _eyeR != null) eye = (_eyeL.position + _eyeR.position) * 0.5f;
            else if (_eyeL != null) eye = _eyeL.position;

            Vector3 forward = _head.forward;
            Vector3 up = _head.up;
            Vector3 right = _head.right;
            Vector3 position = eye + right * _config.OffsetX.Value + up * _config.OffsetY.Value +
                               forward * _config.OffsetZ.Value;
            Quaternion baseRotation = Quaternion.LookRotation(forward, up);
            Quaternion rotation = baseRotation * Quaternion.Euler(_romancePitchOffset, _romanceYawOffset, 0f);
            _main.transform.SetPositionAndRotation(position, rotation);
        }

        // ------------------------------------------------------------------ 隐藏与裁剪

        internal void RefreshHideMode()
        {
            try
            {
                if (_active && _maid != null) _headVisibility.SetMode(_config.HideMode.Value, _maid);
                ApplyBodySkinCut();
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("[FPS] switch hide mode failed: " + exception.Message);
            }
        }

        private void ApplyBodySkinCut()
        {
            try
            {
                if (_body == null || _maid == null)
                {
                    _bodySkinCut.Restore();
                    return;
                }
                _bodySkinCut.Apply(_body, _config.BodySkinHidePercent.Value,
                    _config.HideMode.Value == 0);
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("[FPS] apply body skin cut failed: " + exception.Message);
            }
        }

        private void RefreshBodySkinCut()
        {
            try
            {
                if (_body == null || _maid == null)
                {
                    _bodySkinCut.Restore();
                    return;
                }
                _bodySkinCut.Refresh(_body, _config.BodySkinHidePercent.Value,
                    _config.HideMode.Value == 0);
            }
            catch (Exception exception)
            {
                Plugin.Log?.LogWarning("[FPS] refresh body skin cut failed: " + exception.Message);
            }
        }

        // ------------------------------------------------------------------ 菜单

        internal void OnMenuOpened()
        {
            _menuOpen = true;
            _recentering = false;
            _rig.ResetIdle();
            if (_mode == Mode.City && _ownsCursor)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                _menuReleasedCursor = true;
            }
            else if (_mode == Mode.Romance && _ownsCursor)
            {
                ReleaseRomanceCursor();
            }
        }

        internal void OnMenuClosed()
        {
            _menuOpen = false;
            _rig.ResetIdle();
            if (!_active) return;
            if (_mode == Mode.City && _ownsCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else if (_mode == Mode.Romance)
            {
                if (_romanceFreeLook) AcquireRomanceCursor();
                else
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
            _menuReleasedCursor = false;
        }

        // ------------------------------------------------------------------ 停止

        /// <summary>由外部（插件、菜单、场景切换）停止，reasonKey 是 <see cref="StringTable"/> 的 key。</summary>
        internal void StopExternally(string reasonKey, bool restoreCameraPose = true)
        {
            StopInternal(true, true, new Reason(reasonKey), restoreCameraPose);
        }

        private void SuspendRomance(Reason reason)
        {
            StopInternal(true, false, reason, false);
            _wantRomance = true;
        }

        private void StopInternal(bool restoreCursor, bool clearWant, Reason reason, bool restoreCameraPose = true)
        {
            bool wasActive = _active;
            Mode stopMode = _mode;
            _active = false;
            _mode = Mode.None;
            _rig.SetFreeLook(false);
            _romanceFreeLook = false;
            _recentering = false;

            if (restoreCursor) RestoreCursor(stopMode == Mode.City);
            if (_main != null)
            {
                if (_nearClipCaptured)
                {
                    try { _main.isNearClipUpdateEnabled = _nearClipWasEnabled; } catch { }
                    if (_lens != null)
                    {
                        try { _lens.nearClipPlane = _savedNearClip; } catch { }
                        try { _lens.fieldOfView = _savedFov; } catch { }
                    }
                }
                if (restoreCameraPose && _hasFieldPose)
                {
                    try { _main.transform.SetPositionAndRotation(_fieldPosition, _fieldRotation); } catch { }
                }
            }
            _nearClipCaptured = false;
            _bodySkinCut.Restore();
            try { _headVisibility.Stop(); }
            catch (Exception exception) { Plugin.Log?.LogWarning("[FPS] restore head visibility failed: " + exception.Message); }
            _maid = null;
            _body = null;
            _head = null;
            _eyeL = null;
            _eyeR = null;
            _main = null;
            _lens = null;
            _orbit = null;
            _hasFieldPose = false;
            _ownsCursor = false;
            _menuReleasedCursor = false;
            _rig.Reset(0f);
            if (clearWant) _wantRomance = false;
            if (wasActive)
            {
                _status = reason;
                _lastStopReason = reason;
                Plugin.Log?.LogInfo("[FPS] stop: " + reason.English);
            }
        }

        // ------------------------------------------------------------------ 光标

        private void SaveAndTakeCursor(bool take)
        {
            _savedLock = Cursor.lockState;
            _savedVisible = Cursor.visible;
            _ownsCursor = true;
            _menuReleasedCursor = false;
            if (take)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void RestoreCursor(bool forceFieldLock = false)
        {
            bool field = forceFieldLock && GameProbe.IsFieldOperationEnabled && !SettingsMenu.IsOpen;
            if (!_ownsCursor)
            {
                if (forceFieldLock)
                {
                    if (field) Cursor.lockState = CursorLockMode.Locked;
                    else Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = !field;
                }
                return;
            }
            bool stillOurs = Cursor.lockState == CursorLockMode.Locked ||
                             (_menuReleasedCursor && Cursor.lockState == CursorLockMode.None && Cursor.visible);
            _ownsCursor = false;
            _menuReleasedCursor = false;
            if (!stillOurs && !forceFieldLock) return;
            try
            {
                if (forceFieldLock)
                {
                    Cursor.lockState = field ? CursorLockMode.Locked : CursorLockMode.None;
                    Cursor.visible = !field;
                    return;
                }
                Cursor.lockState = _savedLock;
                Cursor.visible = _savedVisible;
            }
            catch { }
        }

        // ------------------------------------------------------------------ 辅助

        private bool IsMoving(PlayerMoveController player)
        {
            if (player == null) return false;
            if (player.IsMove) return true;
            return player.playerInput != null && player.playerInput.HasMoveDirection;
        }

        private static bool IsHoldingNow(PlayerMoveController player)
        {
            if (player == null) return false;
            if (player.HoldingManager != null && player.HoldingManager.IsHolding) return true;
            try { return player.maid != null && WalkTogether.handHoldingMaid == player.maid; }
            catch { return false; }
        }

        private float EyeHeightWorld()
        {
            if (_maid == null) return 0f;
            Vector3 eye;
            if (_eyeL != null && _eyeR != null) eye = (_eyeL.position + _eyeR.position) * 0.5f;
            else if (_eyeL != null) eye = _eyeL.position;
            else if (_head != null) eye = _head.position;
            else return 0f;
            float height = eye.y - _maid.transform.position.y;
            if (!float.IsFinite(height)) return 0f;
            return Mathf.Clamp(height, 0.3f, 3f);
        }

        private int maidSceneHandle()
        {
            try { return _maid != null ? _maid.gameObject.scene.handle : 0; }
            catch { return 0; }
        }

        private void LogError(Exception exception)
        {
            if (exception == null) return;
            Plugin.Log?.LogError(exception);
            if (_debug) Plugin.Log?.LogError(exception.StackTrace);
        }
    }
}
