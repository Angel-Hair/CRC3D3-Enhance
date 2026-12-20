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
        private readonly BodySkinCut _bodySkinCut = new BodySkinCut();
        private readonly ViewRig _rig = new ViewRig();
        private readonly MoveAdapter _move;

        private Mode _mode;
        private bool _active;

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

        // 城市自由视角回中：只在鼠标静止够久后启动，缓出插值到 0。
        private bool _recentering;
        private float _lastLookAt;
        private float _recenterElapsed;
        private float _recenterDuration;
        private float _recenterStartOffset;
        private float _recenterStartPitch;

        private float _headToEyeY;

        // 夜战第一人称：基准位姿（跟头或冻结）+ 相对偏移；固定机位只冻结基准
        private readonly RomanceViewRig _romanceView = new RomanceViewRig();
        private bool _romanceFixed;

        private bool _nearClipWasEnabled;
        private float _savedNearClip;
        private CursorLockMode _savedLock;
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
            _active && (_mode == Mode.City ? _rig.FreeLook : _mode == Mode.Romance && !_romanceFixed);

        internal Maid VisibilityTarget => _active ? _maid : null;
        internal bool HeadHideRequested => _active && _config.HideMode.Value == 0;
        internal bool WholeBodyHideRequested => _active && _config.HideMode.Value == 1;
        internal bool FixedCameraHideRequested => _active && _mode == Mode.Romance && _romanceFixed;

        internal string ViewModeText
        {
            get
            {
                if (!_active) return S.T("fp.view.mode.normal");
                if (_mode == Mode.City)
                    return _rig.FreeLook ? S.T("fp.view.mode.free") : S.T("fp.view.mode.normal");
                return _romanceFixed ? S.T("fp.view.mode.fixed") : S.T("fp.view.mode.free");
            }
        }

        internal string ToggleViewLabel =>
            _active && _mode == Mode.Romance ? S.T("fp.fixed.button.label") : S.T("fp.freeLook.button.label");

        internal string ToggleViewTip =>
            _active && _mode == Mode.Romance ? S.T("fp.fixed.button.tip") : S.T("fp.freeLook.button.tip");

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
                    string look = _mode == Mode.Romance && _romanceFixed
                        ? S.T("fps.status.fixedCamera")
                        : FreeLookActive ? S.T("fps.status.freeLook") : string.Empty;
                    string recenter = _mode == Mode.City && _recentering ? S.T("fps.status.recenter") : string.Empty;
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
                StopInternal(true, new Reason("fps.stop.sceneChanged"), false);
                return;
            }
            if (_active && _mode == Mode.City && _ownsCursor && !_menuOpen && !CursorForce.Active &&
                Cursor.lockState != CursorLockMode.Locked)
            {
                _ownsCursor = false;
            }

            if (!_config.Enabled.Value || !_config.FirstPersonEnabled.Value)
            {
                if (_active) StopInternal(true,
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

            if (lookToggle && _active)
            {
                if (_mode == Mode.City) ToggleCityFreeLook();
                else if (_mode == Mode.Romance) ToggleRomanceFixedCamera();
            }

            if (sessionToggle)
            {
                if (_active)
                {
                    StopInternal(true, new Reason("fps.stop.manual"));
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
                        StopInternal(true, new Reason("fps.stop.cityLost", cityReason), false);
                        return;
                    }
                    UpdateCity(deltaTime);
                }
                else if (_mode == Mode.Romance)
                {
                    // 维持条件比进入条件宽松：黑屏淡入淡出、部件重载都算正常，换体位不会掉出去。
                    if (!IsRomanceSessionValid(out Maid current, out Reason reason))
                    {
                        if (grace) return;
                        StopInternal(true, new Reason("fps.stop.romanceLost", reason), false);
                        return;
                    }
                    if (current != _maid)
                    {
                        StopInternal(true, new Reason("fps.stop.actorChanged"), false);
                        StartRomance(current);
                        return;
                    }
                    UpdateRomance();
                }
                return;
            }

            if (!romanceOk && !_lastStopReason.IsSet) _status = romanceReason;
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

        /// <summary>
        /// 夜战已激活时的维持条件：只看会话、阶段和演员，不看相机。
        /// 换体位会走 0.2 秒黑屏淡出/淡入，那只是相机上的遮罩，镜头本体没变，
        /// 所以这里不再用 CameraUsable，否则每次换体位都会掉出去再重进。
        /// </summary>
        private bool IsRomanceSessionValid(out Maid actor, out Reason reason)
        {
            actor = null;
            if (!RomanceProbe.TryGetSession(out actor, out reason)) return false;
            try
            {
                if (GameProbe.IsPhotoModeActive) { reason = new Reason("reason.city.photo"); return false; }
                if (GameProbe.IsNativeFpsActive) { reason = new Reason("reason.city.nativeFps"); return false; }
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
                // 牵手/抱臂时玩家是主导方，身体朝向由插件写入；进入第一人称时默认切到
                // 自由视角（只在此刻执行一次），之后玩家可按 B 切回普通视角。
                if (_config.AutoFreeLookInHolding.Value && IsHoldingNow(player))
                    _rig.SetFreeLook(true);
                _idleBodyYaw = _rig.BodyYaw;
                _wasMoving = false;
                ResetRecenter();
                _romanceFixed = false;

                _headToEyeY = _head != null
                    ? EyeHeightWorld() - (_head.position.y - _maid.transform.position.y)
                    : 0f;

                _nearClipWasEnabled = _main.isNearClipUpdateEnabled;
                _savedNearClip = _lens.nearClipPlane;
                _main.isNearClipUpdateEnabled = false;
                _lens.nearClipPlane = _config.NearClip.Value;
                _nearClipCaptured = true;

                SaveAndTakeCursor(!_menuOpen);
                ApplyBodySkinCut();
                _active = true;
                _graceUntil = Time.unscaledTime + 0.3f;
                _status = new Reason("fps.status.startCity");
                Plugin.Log?.LogInfo("[FPS] start city");
            }
            catch (Exception exception)
            {
                StopInternal(true,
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

                _romanceFixed = false;
                _romanceView.Reset();
                ResetRecenter();

                _nearClipWasEnabled = _main.isNearClipUpdateEnabled;
                _savedNearClip = _lens.nearClipPlane;
                _main.isNearClipUpdateEnabled = false;
                _lens.nearClipPlane = _config.NearClip.Value;
                _nearClipCaptured = true;

                // 夜战第一人称也接管鼠标：命令面板要用的鼠标交给 Alt 临时呼出。
                SaveAndTakeCursor(!_menuOpen);

                ApplyBodySkinCut();
                _active = true;
                _graceUntil = Time.unscaledTime + 0.3f;
                _status = new Reason("fps.status.startRomance");
                Plugin.Log?.LogInfo("[FPS] start romance");
            }
            catch (Exception exception)
            {
                StopInternal(true,
                    new Reason("fps.stop.startRomanceFailed", GameProbe.ShortError(exception)), false);
                Plugin.Log?.LogError(exception);
            }
        }

        // ------------------------------------------------------------------ 城市

        private void UpdateCity(float deltaTime)
        {
            if (_maid == null || _body == null) { StopInternal(true, new Reason("fps.stop.playerLost"), false); return; }
            // 强制呼出鼠标时不算"光标被游戏释放"，否则按 Alt 会直接退出第一人称。
            if (!_menuOpen && !CursorForce.Active && Cursor.lockState != CursorLockMode.Locked)
            {
                StopInternal(true, new Reason("fps.stop.cursorReleased"), true);
                return;
            }

            PlayerMoveController player = GameProbe.Player;
            bool canLook = !_menuOpen && GameProbe.IsGameFocused && Cursor.lockState == CursorLockMode.Locked;
            if (canLook)
            {
                ApplyCityLook();
                ApplyFovWheel();
            }

            if (_rig.FreeLook) UpdateCityFreeLook(deltaTime, canLook, player);
            else UpdateCityNormal(player);

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 0.15f;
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
            // 只有真实的鼠标视角输入才重置"鼠标静止"计时并打断回中。
            _lastLookAt = Time.unscaledTime;
            _recentering = false;
        }

        private void UpdateCityFreeLook(float deltaTime, bool canLook, PlayerMoveController player)
        {
            if (canLook && player != null)
            {
                float turn = _move.TurnDelta(MoveAdapter.ReadInput(player), deltaTime);
                if (Mathf.Abs(turn) > 0.0001f) _rig.AddTurn(turn);
            }

            if (!_config.FullFreeLook.Value) _rig.ClampOffset(_config.YawLimit.Value);
            _rig.ClampPitch(_config.PitchUpLimit.Value, _config.PitchDownLimit.Value);
            // 回中只以鼠标是否移动为触发：A/D 转身不重置计时，也不打断回中。
            UpdateCityRecenter(canLook);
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
        }

        private void ResetRecenter()
        {
            _recentering = false;
            _lastLookAt = Time.unscaledTime;
            _recenterElapsed = 0f;
            _recenterDuration = 0f;
            _recenterStartOffset = 0f;
            _recenterStartPitch = 0f;
        }

        /// <summary>
        /// 城市自由视角回中：鼠标静止达到等待时间且存在待回正的偏角/俯仰时启动，
        /// 以 EaseOut 曲线（速度逐渐变慢）在 angle/speed 秒内收回到 0。
        /// 鼠标输入会打断并重置计时；A/D 转身不算鼠标活动，不打断也不重置。
        /// </summary>
        private void UpdateCityRecenter(bool canLook)
        {
            if (!_config.Recenter.Value || _menuOpen || !canLook)
            {
                _recentering = false;
                _lastLookAt = Time.unscaledTime;
                return;
            }

            if (_recentering)
            {
                _recenterElapsed += Time.unscaledDeltaTime;
                float progress = _recenterDuration > 0f
                    ? Mathf.Clamp01(_recenterElapsed / _recenterDuration)
                    : 1f;
                float eased = 1f - Mathf.Pow(1f - progress, 3f);
                float remaining = 1f - eased;
                bool withPitch = _config.RecenterPitch.Value;
                float pitch = withPitch ? _recenterStartPitch * remaining : _rig.ViewPitch;
                _rig.ApplyView(_rig.BodyYaw + _recenterStartOffset * remaining, pitch);
                if (progress >= 1f)
                {
                    _rig.ApplyView(_rig.BodyYaw, withPitch ? 0f : _rig.ViewPitch);
                    _recentering = false;
                }
                return;
            }

            if (Time.unscaledTime - _lastLookAt < Mathf.Max(0f, _config.RecenterDelay.Value)) return;

            float startOffset = _rig.Offset;
            float startPitch = _rig.ViewPitch;
            bool recenterPitch = _config.RecenterPitch.Value;
            if (Mathf.Abs(startOffset) <= 0.5f && (!recenterPitch || Mathf.Abs(startPitch) <= 0.5f)) return;

            _recenterStartOffset = startOffset;
            _recenterStartPitch = startPitch;
            _recenterElapsed = 0f;
            float speed = Mathf.Max(10f, _config.RecenterSpeed.Value);
            float angle = Mathf.Max(Mathf.Abs(startOffset), recenterPitch ? Mathf.Abs(startPitch) : 0f);
            _recenterDuration = Mathf.Max(0.05f, angle / speed);
            _recentering = true;
        }

        /// <summary>
        /// 第一人称下用鼠标滚轮微调第一人称 FOV 偏移（每格 1°），持久化到配置；
        /// 只改 System/FpFovOffset，不碰第三人称与游戏基线。
        /// </summary>
        private void ApplyFovWheel()
        {
            if (!_config.WheelFov.Value) return;
            float scroll = Input.mouseScrollDelta.y;
            if (!float.IsFinite(scroll) || Mathf.Abs(scroll) < 0.0001f) return;

            int notches = Mathf.Abs(scroll) >= 0.99f ? Mathf.RoundToInt(Mathf.Abs(scroll)) : 1;
            // 上滚（正值）= 拉近 = FOV 减小 = 偏移减小；下滚反之。
            int step = scroll > 0f ? -notches : notches;
            int current = _config.FpFovOffset.Value;
            int next = Mathf.Clamp(current + step, FovController.MinOffset, FovController.MaxOffset);
            if (next == current) return;
            _config.FpFovOffset.Value = next;
            _config.SaveIfNeeded();
        }

        // ------------------------------------------------------------------ 夜战

        private void UpdateRomance()
        {
            if (_maid == null) { StopInternal(true, new Reason("fps.stop.romanceActorLost"), false); return; }
            RefreshRomanceBones();
            if (!_romanceFixed && (_body == null || _head == null))
            {
                StopInternal(true, new Reason("fps.stop.romanceActorLost"), false);
                return;
            }

            bool canLook = !_menuOpen && Cursor.lockState == CursorLockMode.Locked && GameProbe.IsGameFocused;
            if (canLook && ReadLook(out float dx, out float dy))
            {
                ApplySensitivity(out float sensX, out float sensY);
                _romanceView.AddLook(dx * sensX, -dy * sensY);
            }
            if (canLook) ApplyFovWheel();
            _romanceView.ClampOffsets(_config.FullFreeLook.Value, _config.YawLimit.Value,
                _config.PitchUpLimit.Value, _config.PitchDownLimit.Value);

            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 0.15f;
                RefreshBodySkinCut();
            }
        }

        private static bool ReadLook(out float dx, out float dy)
        {
            dx = InputUtility.NInput.GetAxis("Mouse X");
            dy = InputUtility.NInput.GetAxis("Mouse Y");
            return float.IsFinite(dx) && float.IsFinite(dy) &&
                   (Mathf.Abs(dx) > 0.0001f || Mathf.Abs(dy) > 0.0001f);
        }

        private void ApplySensitivity(out float sensX, out float sensY)
        {
            sensX = (_orbit != null ? _orbit.xSpeed * _orbit.invertXValue : 1f) * _config.Sensitivity.Value;
            sensY = (_orbit != null ? _orbit.ySpeed * _orbit.invertYValue : 1f) * _config.Sensitivity.Value;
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
            else if (_mode == Mode.Romance) ToggleRomanceFixedCamera();
        }

        private void ToggleCityFreeLook()
        {
            if (!_active || _mode != Mode.City) return;
            bool enable = !_rig.FreeLook;
            _rig.SetFreeLook(enable);
            _recentering = false;
            _lastLookAt = Time.unscaledTime;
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

        private void ToggleRomanceFixedCamera()
        {
            if (!_active || _mode != Mode.Romance) return;
            SetRomanceFixed(!_romanceFixed);
        }

        private void SetRomanceFixed(bool enable)
        {
            if (enable == _romanceFixed) return;
            if (enable)
            {
                if (_main == null || !_romanceView.HasBase) return;
                _romanceFixed = true;
            }
            else
            {
                _romanceFixed = false;
            }
            Plugin.Instance?.SyncVisibility(true);
            if (_debug) Plugin.Log?.LogInfo("[FPS] romance fixed camera=" + enable);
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
                    StopInternal(true, new Reason("fps.stop.cameraTakenOver"), false);
                    return;
                }
                _main.isNearClipUpdateEnabled = false;
                _lens.nearClipPlane = Mathf.Clamp(_config.NearClip.Value, 0.01f, 0.2f);
                // FOV 由 FovController 在 Present 之后统一写入（系统基线 + 第一人称偏移）。

                if (_mode == Mode.City) PresentCity();
                else if (_mode == Mode.Romance) PresentRomance();
            }
            catch (Exception exception)
            {
                LogError(exception);
                StopInternal(true,
                    new Reason("fps.stop.cameraFailed", GameProbe.ShortError(exception)), false);
            }
        }

        private void PresentCity()
        {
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
            if (_romanceFixed)
            {
                if (!_romanceView.HasBase) return;
                _main.transform.SetPositionAndRotation(_romanceView.BasePosition, _romanceView.Rotation);
                return;
            }

            if (_head == null) return;
            Vector3 eye = _head.position;
            if (_eyeL != null && _eyeR != null) eye = (_eyeL.position + _eyeR.position) * 0.5f;
            else if (_eyeL != null) eye = _eyeL.position;

            // 头骨局部 +Y 才是面朝方向，+Z 是头顶（见 FaceOverdrawController / OverdrawFace 的约定）。
            // 右向量用世界上方向重建，避免依赖头骨 X 轴的符号，画面也不会跟着头部侧倾翻滚。
            Vector3 forward = _head.up;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude < 0.0001f) right = Vector3.Cross(_head.forward, forward);
            right.Normalize();
            Vector3 up = Vector3.Cross(forward, right);

            Vector3 position = eye + right * _config.OffsetX.Value + up * _config.OffsetY.Value +
                               forward * _config.OffsetZ.Value;
            Quaternion baseRotation = Quaternion.LookRotation(forward, up);
            _romanceView.SetBase(position, baseRotation);
            _main.transform.SetPositionAndRotation(_romanceView.BasePosition, _romanceView.Rotation);
        }

        /// <summary>
        /// 换体位时游戏可能重建骨架：缓存的头/眼骨被销毁后要重新取，
        /// 取不到就跳过本帧（画面在黑屏里，无所谓），避免把会话停掉。
        /// </summary>
        private void RefreshRomanceBones()
        {
            try
            {
                TBody body = _maid != null ? _maid.body0 : null;
                if (body == null) return;
                if (!ReferenceEquals(_body, body))
                {
                    _body = body;
                    _head = body.trsHead;
                    _eyeL = body.trsEyeL;
                    _eyeR = body.trsEyeR;
                    return;
                }
                _body = body;
                if (_head == null) _head = body.trsHead;
                if (_eyeL == null) _eyeL = body.trsEyeL;
                if (_eyeR == null) _eyeR = body.trsEyeR;
            }
            catch { }
        }

        // ------------------------------------------------------------------ 隐藏与裁剪

        internal void RefreshHideMode()
        {
            try
            {
                ApplyBodySkinCut();
                Plugin.Instance?.SyncVisibility(true);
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
            ResetRecenter();
            if (_ownsCursor)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                _menuReleasedCursor = true;
            }
        }

        internal void OnMenuClosed()
        {
            _menuOpen = false;
            ResetRecenter();
            if (!_active) return;
            if (_ownsCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
            }
            _menuReleasedCursor = false;
        }

        // ------------------------------------------------------------------ 停止

        /// <summary>由外部（插件、菜单、场景切换）停止，reasonKey 是 <see cref="StringTable"/> 的 key。</summary>
        internal void StopExternally(string reasonKey, bool restoreCameraPose = true)
        {
            StopInternal(true, new Reason(reasonKey), restoreCameraPose);
        }

        private void StopInternal(bool restoreCursor, Reason reason, bool restoreCameraPose = true)
        {
            bool wasActive = _active;
            Mode stopMode = _mode;
            _active = false;
            _mode = Mode.None;
            _rig.SetFreeLook(false);
            _romanceFixed = false;
            _romanceView.Reset();
            ResetRecenter();

            if (restoreCursor) RestoreCursor(stopMode == Mode.City);
            if (_main != null)
            {
                if (_nearClipCaptured)
                {
                    try { _main.isNearClipUpdateEnabled = _nearClipWasEnabled; } catch { }
                    if (_lens != null)
                    {
                        try { _lens.nearClipPlane = _savedNearClip; } catch { }
                    }
                }
                if (restoreCameraPose && _hasFieldPose)
                {
                    try { _main.transform.SetPositionAndRotation(_fieldPosition, _fieldRotation); } catch { }
                }
            }
            _nearClipCaptured = false;
            _bodySkinCut.Restore();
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
            Plugin.Instance?.SyncVisibility(true);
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
            _ownsCursor = true;
            _menuReleasedCursor = false;
            if (take)
            {
                // 锁定即隐藏，不写 visible。
                Cursor.lockState = CursorLockMode.Locked;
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
                if (forceFieldLock) LockOrShow(field);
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
                    LockOrShow(field);
                    return;
                }
                Cursor.lockState = _savedLock;
                if (_savedLock != CursorLockMode.Locked) Cursor.visible = true;
            }
            catch { }
        }

        /// <summary>
        /// 场地内锁回光标，其余情况解锁并显示。
        /// 关键：锁定时不要写 visible，否则光标会出现在屏幕中心；解锁时补 visible 即可。
        /// </summary>
        private static void LockOrShow(bool lockCursor)
        {
            if (lockCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                return;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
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
